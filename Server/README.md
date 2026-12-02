# 古墟大陆游戏服务器

Node.js 24.x + 内置 SQLite，单进程 HTTP JSON 服务，生产通过本机 HTTPS 反向代理访问。复用原账号服务和数据库，提供登录验证、角色改名、世界聊天、好友私聊与好友管理。不依赖 Redis、外部数据库或 WebSocket。

2026-12-02 客户端变更：玩家“改名”现在只修改当前账号的本机存档，离线可用，不请求本服务，也不同步给其他玩家。服务器 `rename` 接口及联网身份保留；社交快照不再覆盖本地昵称。下文 2026-11-27 客户端联调及操作说明中的“服务器改名/同步昵称”属于历史行为，当前实现与证据见 `Reference/LocalRename20261202/DELIVERY.md`。

## 启动

在项目根目录执行：

```powershell
cd Server
npm ci --ignore-scripts
Copy-Item .env.example .env
node -e "console.log(require('node:crypto').randomBytes(32).toString('hex'))"
```

将最后生成的随机值写入 `.env` 的 `AUTH_SECRET`。该密钥必须稳定保存，与数据库一起备份；修改它会使现有会话失效，并改变手机号和 TapTap 账号的身份映射，不能随重启重新生成。

可配置三种正式认证方式：

- TapTap：设置 `TAPTAP_CLIENT_ID`，与 Unity 的中国大陆应用 Client ID 一致。服务器向固定的 TapTap 官方 HTTPS 地址验证 SDK 提供的动态凭据，不需要 Server Secret 或 Master Key。
- 手机短信：完整设置 `ALIBABA_CLOUD_ACCESS_KEY_ID`、`ALIBABA_CLOUD_ACCESS_KEY_SECRET`、`SMS_SIGN_NAME`、`SMS_TEMPLATE_CODE`。采用既有阿里云短信发送器，模板变量为 `code`、有效期文案为 5 分钟。只填写一部分会拒绝启动。
- 账号密码：在服务端按需创建账号。在 Bash 终端进入 Server 目录，使用下面的命令从不回显的输入读取密码，再通过标准输入传给建号工具。使用与服务进程相同的 `.env`、`DATABASE_PATH` 和 `AUTH_SECRET`。

```bash
read -rs account_password
printf '%s' "$account_password" | node --env-file=.env create-password-account.cjs 用户名
unset account_password
```

用户名为 3–64 位 ASCII 字母、数字或 `._@+-`，不区分大小写。初始密码为 12–128 位，数据库保存随机盐和 scrypt 校验值。客户端通过 HTTPS 提交凭据，Android 仍须走实名认证和防沉迷。此入口登录已创建账号。

```powershell
npm test
npm start
```

默认监听 `127.0.0.1:8080`。参照 `Caddyfile.example` 配置自己的域名，保留 `TRUST_LOCAL_PROXY=true`。生产入口始终要求可信本机代理提供 `X-Forwarded-Proto: https` 和有效的 `X-Real-IP`，直接 HTTP 请求被拒绝；不要把 Node 端口暴露到公网。`GET https://你的域名/health` 返回 `{"status":"ok"}`，同时检查数据库可读。

未配置 TapTap 时其登录接口返回 `503 TAP_NOT_CONFIGURED`。未配置短信时发送接口返回 `503 SMS_UNAVAILABLE`。已有 `experience-social.cjs` 是显式启用的本机独立测试入口。

## 认证接口

请求/响应均为 JSON。POST 请求须设置 `Content-Type: application/json`，请求体上限 4096 字节。除登录、发短信、健康检查之外，必须带 `Authorization: Bearer <accessToken>`。

| 方法与路径 | 请求 | 成功响应 |
| --- | --- | --- |
| POST `/v1/auth/sms/send` | `{"phone":"13800138000"}` | `challengeId, retryAfterSeconds` |
| POST `/v1/auth/sms/login` | `phone, code, challengeId` | `userId, accessToken, expiresInSeconds` |
| POST `/v1/auth/password/login` | `username, password` | `userId, accessToken, expiresInSeconds` |
| POST `/v1/auth/taptap` | `kid, mac_key, mac_algorithm` | `userId, accessToken, expiresInSeconds` |
| GET `/v1/auth/session` | Bearer 凭据 | `userId, expiresInSeconds` |
| POST `/v1/auth/logout` | Bearer 凭据，`{}` | `{}` |

短信校验成功即注册/登录；验证码 5 分钟有效、单次使用、最多 5 次错误。账号 ID 是服务端 UUID，会话有效期 24 小时，退出立即撤销当前会话。数据库不保存手机号、验证码、会话 token 的原文；只存带服务端密钥的 HMAC。TapTap 与手机号仍是两个独立账号，不自动绑定或合并。

TapTap 请求示例（这些值必须来自当前 SDK 登录结果，不能填写用户 ID）：

```json
{"kid":"SDK返回的kid","mac_key":"SDK返回的macKey","mac_algorithm":"hmac-sha-1"}
```

支持 `hmac-sha-1` 和 `hmac-sha-256`，省略算法时使用前者。服务器固定请求 `https://open.tapapis.cn/account/basic-info/v1?client_id=配置值`，只采用官方响应 `data.openid`；客户端传入的 `openid/userId/url/clientId` 不能指定登录身份或验证地址。验证超时 8 秒、禁止重定向，异常响应不签发会话。动态 TapTap 凭据不落库、不打印日志。此实现针对中国大陆 SDK，未接入海外区域。

协议依据：[TapTap OAuth 官方说明](https://developer.taptap.cn/docs/sdk/taptap-login/taptap-oauth/)，并核对工程内 TapSDK Login/Core 4.11.1 的 `LoginService.cs`、`AccessToken.cs` 和 `TapHttpResponse.cs`。测试使用官方 MAC 固定向量，不向真实账号发送请求。

## 改名、好友及聊天接口

以下接口均为 `POST /v1/social/<动作>`，且由 Bearer 会话确定操作者，不能通过请求体冒充他人。

| 动作 | 请求体 | 行为/响应 |
| --- | --- | --- |
| `rename` | `{"nickname":"青玉剑仙"}` | 返回 `profile: {id,nickname}` |
| `snapshot` | `{}` | 返回自己的 `profile`（未改名时为 null）、`friends`（包含待处理申请） |
| `search` | `{"nickname":"青玉剑仙"}` | 精确匹配，返回 `players: [{id,nickname}]`，排除自己 |
| `request` | `{"target":"对方UUID"}` | 申请好友 |
| `accept` | 同上 | 仅申请接收方可同意 |
| `reject` | 同上 | 仅接收方可拒绝未处理申请 |
| `cancel` | 同上 | 仅发起方可撤销未处理申请 |
| `remove` | 同上 | 双向删除好友；兼容旧客户端的拒绝/撤销操作 |
| `send` | `{"target":"好友UUID","message":"你好"}` | 发送私聊，返回 `message` |
| `messages` | `{"target":"好友UUID"}` | 查看自己与该好友的私聊 |
| `worldsend` | `{"message":"大家好"}` | 发送世界消息，返回 `message` |
| `worldmessages` | `{}` | 查看世界消息 |

昵称先 NFKC 规范化并去除首尾空格，限制 2—12 个汉字、ASCII 字母或数字；规范化后的昵称唯一、区分英文大小写。改名当前不扣游戏货币。除 `rename/snapshot` 外需先设置昵称。好友及待处理申请合计每人最多 100 个；重复/互相申请返回冲突，不偷偷自动同意。`friends` 保留旧客户端字段 `id,nickname,accepted,requester`，`accepted` 为数字 0 或 1。

聊天每条 1—200 个 Unicode 码点，不接受控制字符。私聊必须是已接受的好友，删除后不能继续读取或发送该会话；历史保留在数据库中，重新成为好友后可见。世界和私聊数据分表存储，不会通过世界接口返回私聊。消息按纯文本处理；客户端展示应关闭富文本解析。消息响应字段为 `id,sender,nickname,body,sent_at`，时间为 Unix 秒，昵称展示为发送者当前昵称。

历史接口默认返回最新 50 条，按 ID 升序排列，保持旧客户端行为。可选字段：

```json
{"target":"仅私聊需要","limit":20,"before":123}
```

`limit` 为 1—50；`before` 读取更早消息；`after` 从指定 ID 向后读（首次完整向前遍历可用 0）。`before/after` 不能同时提供。响应为 `messages,hasMore,nextBefore,nextAfter`；游标不包含对应 ID，空页游标为 null。世界和私聊 ID 分属不同表，游标不能混用。当前使用 HTTP 轮询，例如每 3—5 秒用 `after` 拉取新消息；没有在线推送或已读状态。

## 错误、限流与数据

错误结构：`{"code":"错误代码","message":"提示","retryAfterSeconds":0}`。常见 HTTP 状态：400 输入错误、401 会话/凭据失效、403 非好友私聊、404 玩家/接口不存在、409 昵称冲突或好友状态冲突、413 请求过大、415 非 JSON、429 限流、503 外部服务不可用。限流响应同时给出 `Retry-After`。

- 社交请求：每账号每分钟 120 次（包括失败操作）。世界与私聊发送合计每账号每分钟 20 条。
- TapTap 换票：同 IP 每 15 分钟 30 次。
- 短信：同号间隔 60 秒/每日 10 次，同 IP 每小时 20 次，全服务每日 1000 次；短信登录同 IP 每 15 分钟 30 次。发送失败同样占额度。
- 限流采用固定时间窗口。过期挑战、会话和限流记录每 60 秒清理，带过期时间索引。

SQLite 默认位于 `Server/data/accounts.db`，首次运行自动建表；本轮只增加世界消息表与索引，不重建原账号/好友/私聊表。停服后备份数据库和密钥；在线备份须使用 SQLite 一致性备份方式，不要只拷贝正在写入的主 db 而遗漏 WAL。`.env`、`data/`、`*.db*`、`node_modules/` 已排除 Git，源码与锁文件可纳管。

## 验证及接线边界

`npm test` 覆盖短信、防伪造/失效会话、TapTap 签名与失败关闭、改名冲突、好友权限、聊天隔离与分页、限流、数据库重新打开，以及独立进程的真实启动入口。测试使用内存库或临时目录，不修改 `Server/data`，不发真实短信，不请求真实 TapTap 账号。

2026-11-27 客户端后续接入已完成：改名以服务器确认结果保存并刷新主界面；好友申请/接受/拒绝/撤回/删除；世界与好友私聊 UI、历史分页、4 秒自动刷新、失败保留草稿与重试。沿用已有手机号/体验账号 token，后台读取不会吞掉发送或加载历史的点击。客户端联调 43 项通过，含真实体验密码登录链路、UnityWebRequest、隔离 SQLite 和指针跨轮询测试，详见[客户端开发交接](../Reference/ClientServerIntegration20261127/DEVELOPER-HANDOFF.md)。

TapTap 客户端换票按用户最新要求暂缓，原 TapTap 登录方法未改；仍需将 SDK 凭据提交新换票接口并持有返回的服务端 token，不能将仅有客户端 openId 的账号当成已接通社交服务。服务端身份验证不替代原实名认证/防沉迷流程。本轮未部署外网、配置真实短信/TapTap 凭据、打包或真机联调。

### 在 Unity 编辑器手动体验社交

1. 在 `Server` 目录的独立 PowerShell 终端执行 `$env:ENABLE_EXPERIENCE_SOCIAL='1'`，然后 `node experience-social.cjs`。它仅监听 `127.0.0.1:18081`，使用 `data/experience-social/` 独立数据库，不是生产服务器入口。
2. Unity 停止状态执行 `GXDL/QA/Submission Social Preview`。此既有菜单备份体验账号存档/偏好并进入体验账号模式。
3. 登录页切换到“体验账号密码”，使用已有体验账号 `gxdl_new`、`gxdl_mid` 或 `gxdl_high` 登录（开发测试凭据在 `Assets/Scripts/GuxuExperienceAccounts.cs`）。普通“高级体验账号登录”预览没有体验密码社交会话，不能代替这一步。
4. 在主界面设置打开“好友与聊天”：改名、搜索对方完整昵称、申请/接受好友，进入好友私聊或顶部“世界聊天”。通过账号面板退出后用另一体验账号检查双向状态。每次打开社交页会从服务器同步昵称。
5. 结束使用 `GXDL/QA/Submission Social Preview End`，等待退出 Play，确认 `Reference/SubmissionFeedback20261117/social-review-session.txt` 指向目录存在新的 `restored.txt`；终端按 Ctrl+C 停止本机服务。不要与其它角色同时操作 Unity。

自动联调采用随机端口/本批临时库，可复跑命令与恢复步骤同样见[客户端开发交接](../Reference/ClientServerIntegration20261127/DEVELOPER-HANDOFF.md)。正式包不包含 Editor 的测试地址覆盖，也不新增免认证入口。

当前为单实例持久服务，聊天记录不会自动过期；未包含运营审核/举报/封禁、账号绑定、云存档、多服同步或负载验证。公网运营前应按实际运营要求补齐这些能力和数据保留策略。

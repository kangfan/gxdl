# -*- coding: utf-8 -*-
# 向 full-md5.txt 追加 H1 收尾全账号清单。
import io

path = r"G:\demos\gxdl\Logs\qa\full-md5.txt"
lines = [
    "== H1 收尾（全账号，2026-11-27 01:29）==",
    "high e7a96b...  cur=93375548bec91e81d4be4c27650bd821  bak=93375548bec91e81d4be4c27650bd821  == 基线一致（S2 消耗项经文件级字节还原，零残留）",
    "fd22b182...  cur=bdef582a6a3baa8a3c3d1ca52d5e9eb1  bak=bdef582a6a3baa8a3c3d1ca52d5e9eb1  == 与计划开始前(01:11)一致；较 11-26 基线 f2b9fbc7 的变化为 11-27 跨天 RefreshDaily 清空 dungeonClaims（Play 启动自动恢复会话的正常日刷新语义，发生于 01:11 本计划首轮误启动 Play 期间，非测试用例写入；本计划 S2/S3 会话期间零变化）",
    "c9a32cff...  cur=6aa8fc6af0826e1d81e839ce9142f9d2  == 未被本轮触碰（00:26 起）",
    "",
]
with io.open(path, "a", encoding="utf-8") as f:
    f.write("\n".join(lines))
print("appended")

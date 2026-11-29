const { AuthError } = require('./accounts.cjs');

class Social {
  constructor(accounts) {
    this.accounts = accounts;
    this.db = accounts.db;
    this.db.exec(`
      CREATE TABLE IF NOT EXISTS profiles(user_id TEXT PRIMARY KEY, nickname TEXT NOT NULL UNIQUE);
      CREATE TABLE IF NOT EXISTS friendships(a TEXT NOT NULL,b TEXT NOT NULL,requester TEXT NOT NULL,accepted INTEGER NOT NULL DEFAULT 0,PRIMARY KEY(a,b));
      CREATE TABLE IF NOT EXISTS messages(id INTEGER PRIMARY KEY AUTOINCREMENT,sender TEXT NOT NULL,recipient TEXT NOT NULL,body TEXT NOT NULL,sent_at INTEGER NOT NULL);
      CREATE INDEX IF NOT EXISTS message_pair ON messages(sender,recipient,id);
      CREATE TABLE IF NOT EXISTS world_messages(id INTEGER PRIMARY KEY AUTOINCREMENT,sender TEXT NOT NULL,body TEXT NOT NULL,sent_at INTEGER NOT NULL);
    `);
  }

  profile(id) { return this.db.prepare('SELECT user_id AS id,nickname FROM profiles WHERE user_id=?').get(id); }

  nickname(value) {
    if (typeof value !== 'string') throw new AuthError(400, 'BAD_NAME', '请输入昵称');
    value = value.normalize('NFKC').trim();
    if (!/^[\p{Script=Han}A-Za-z0-9]{2,12}$/u.test(value)) throw new AuthError(400, 'BAD_NAME', '昵称需为2至12个汉字、字母或数字');
    return value;
  }

  message(value) {
    if (typeof value !== 'string') throw new AuthError(400, 'BAD_MESSAGE', '请输入消息');
    const message = value.trim();
    if (!message || [...message].length > 200 || /[\u0000-\u001f\u007f-\u009f]/u.test(message))
      throw new AuthError(400, 'BAD_MESSAGE', '消息需为1至200字且不含控制字符');
    return message;
  }

  history(input, world, me, target) {
    const limit = input.limit ?? 50;
    if (!Number.isSafeInteger(limit) || limit < 1 || limit > 50 ||
        (input.before !== undefined && (!Number.isSafeInteger(input.before) || input.before < 1)) ||
        (input.after !== undefined && (!Number.isSafeInteger(input.after) || input.after < 0)) ||
        (input.before !== undefined && input.after !== undefined))
      throw new AuthError(400, 'BAD_CURSOR', '分页参数错误');
    const forward = input.after !== undefined;
    const cursor = forward ? input.after : (input.before ?? Number.MAX_SAFE_INTEGER);
    const table = world ? 'world_messages' : 'messages';
    const pair = world ? '' : '((m.sender=? AND m.recipient=?) OR (m.sender=? AND m.recipient=?)) AND ';
    const args = world ? [] : [me, target, target, me];
    const rows = this.db.prepare(`SELECT m.id,m.sender,p.nickname,m.body,m.sent_at FROM ${table} m
      JOIN profiles p ON p.user_id=m.sender WHERE ${pair}m.id ${forward ? '>' : '<'} ?
      ORDER BY m.id ${forward ? 'ASC' : 'DESC'} LIMIT ?`).all(...args, cursor, limit + 1);
    const hasMore = rows.length > limit;
    rows.length = Math.min(rows.length, limit);
    if (!forward) rows.reverse();
    return { messages: rows, hasMore, nextBefore: rows[0]?.id ?? null, nextAfter: rows.at(-1)?.id ?? null };
  }

  call(token, action, input) {
    const me = this.accounts.session(token).userId;
    // Commit rate accounting even when the requested operation is rejected.
    this.accounts.transaction(() => this.accounts.limit('social:' + me, 120, 60));
    if (!input || typeof input !== 'object' || Array.isArray(input)) throw new AuthError(400, 'INVALID_JSON', '请求格式错误');
    return this.accounts.transaction(() => this.perform(me, action, input));
  }

  perform(me, action, input) {
    if (action === 'rename') {
      const nickname = this.nickname(input.nickname);
      const other = this.db.prepare('SELECT user_id FROM profiles WHERE nickname=?').get(nickname);
      if (other && other.user_id !== me) throw new AuthError(409, 'NAME_TAKEN', '昵称已被使用');
      this.db.prepare('INSERT INTO profiles VALUES(?,?) ON CONFLICT(user_id) DO UPDATE SET nickname=excluded.nickname').run(me, nickname);
      return { profile: this.profile(me) };
    }
    if (action === 'snapshot') {
      return { profile: this.profile(me) || null, friends: this.db.prepare(`
        SELECT p.user_id AS id,p.nickname,f.accepted,f.requester FROM friendships f
        JOIN profiles p ON p.user_id=CASE WHEN f.a=? THEN f.b ELSE f.a END
        WHERE f.a=? OR f.b=? ORDER BY p.nickname LIMIT 100`).all(me, me, me) };
    }
    if (!['search', 'request', 'accept', 'reject', 'cancel', 'remove', 'send', 'messages', 'worldsend', 'worldmessages'].includes(action))
      throw new AuthError(404, 'NOT_FOUND', '接口不存在');
    if (!this.profile(me)) throw new AuthError(400, 'NAME_REQUIRED', '请先设置昵称');
    if (action === 'search') {
      return { players: this.db.prepare('SELECT user_id AS id,nickname FROM profiles WHERE nickname=? AND user_id<>? LIMIT 1').all(this.nickname(input.nickname), me) };
    }
    if (action === 'worldmessages') return this.history(input, true);
    if (action === 'worldsend') return this.send(me, null, input.message);

    const target = input.target;
    if (typeof target !== 'string' || target === me || !this.profile(target)) throw new AuthError(404, 'PLAYER_NOT_FOUND', '玩家不存在');
    const [a, b] = [me, target].sort();
    const relation = this.db.prepare('SELECT * FROM friendships WHERE a=? AND b=?').get(a, b);
    if (action === 'request') {
      if (relation) throw new AuthError(409, 'ALREADY_REQUESTED', '已是好友或申请正在处理中');
      for (const user of [me, target]) {
        if (this.db.prepare('SELECT count(*) AS n FROM friendships WHERE a=? OR b=?').get(user, user).n >= 100)
          throw new AuthError(409, 'FRIENDS_FULL', '好友及申请数量已达上限');
      }
      this.db.prepare('INSERT INTO friendships(a,b,requester) VALUES(?,?,?)').run(a, b, me);
      return {};
    }
    if (['accept', 'reject', 'cancel'].includes(action)) {
      if (!relation || relation.accepted || (action === 'cancel' ? relation.requester !== me : relation.requester === me))
        throw new AuthError(409, 'NO_REQUEST', '没有可处理的好友申请');
      if (action === 'accept') this.db.prepare('UPDATE friendships SET accepted=1 WHERE a=? AND b=?').run(a, b);
      else this.db.prepare('DELETE FROM friendships WHERE a=? AND b=?').run(a, b);
      return {};
    }
    // Keep the existing client's remove action usable for declining/cancelling requests too.
    if (action === 'remove') { this.db.prepare('DELETE FROM friendships WHERE a=? AND b=?').run(a, b); return {}; }
    if (!relation || !relation.accepted) throw new AuthError(403, 'FRIEND_REQUIRED', '成为好友后才能私聊');
    if (action === 'send') return this.send(me, target, input.message);
    return this.history(input, false, me, target);
  }

  send(me, target, value) {
    const body = this.message(value), sent_at = this.accounts.now();
    this.accounts.limit('message:' + me, 20, 60);
    const row = target
      ? this.db.prepare('INSERT INTO messages(sender,recipient,body,sent_at) VALUES(?,?,?,?)').run(me, target, body, sent_at)
      : this.db.prepare('INSERT INTO world_messages(sender,body,sent_at) VALUES(?,?,?)').run(me, body, sent_at);
    return { message: { id: Number(row.lastInsertRowid), sender: me, nickname: this.profile(me).nickname, body, sent_at } };
  }
}

module.exports = { Social };

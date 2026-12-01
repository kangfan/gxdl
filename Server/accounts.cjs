const { DatabaseSync } = require('node:sqlite');
const { createHmac, randomBytes, randomInt, randomUUID, timingSafeEqual } = require('node:crypto');
const derivePassword = require('node:util').promisify(require('node:crypto').scrypt);

class AuthError extends Error {
  constructor(status, code, message, retryAfterSeconds = 0) {
    super(message); Object.assign(this, { status, code, retryAfterSeconds });
  }
}
function phoneNumber(value) {
  if (typeof value !== 'string') throw new AuthError(400, 'INVALID_PHONE', '请输入中国大陆手机号码');
  const phone = value.trim().replace(/^\+86/, '');
  if (!/^1[3-9][0-9]{9}$/.test(phone)) throw new AuthError(400, 'INVALID_PHONE', '请输入正确的11位手机号码');
  return phone;
}
function passwordUsername(value) {
  const name = typeof value === 'string' ? value.trim() : '';
  return /^[A-Za-z0-9._@+\-]{3,64}$/.test(name) ? name.toLowerCase() : null;
}

class Accounts {
  constructor({ databasePath, secret, sendSms, now = () => Math.floor(Date.now() / 1000) }) {
    if (typeof secret !== 'string' || !/^[a-f0-9]{64,}$/i.test(secret)) throw new Error('AUTH_SECRET must be a random hex secret of at least 32 bytes');
    if (typeof sendSms !== 'function') throw new Error('SMS sender is required');
    Object.assign(this, { secret, sendSms, now });
    this.db = new DatabaseSync(databasePath);
    this.db.exec(`PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;
      CREATE TABLE IF NOT EXISTS users (id TEXT PRIMARY KEY, phone_hash TEXT NOT NULL UNIQUE, created_at INTEGER NOT NULL);
      CREATE TABLE IF NOT EXISTS challenges (id TEXT PRIMARY KEY, phone_hash TEXT NOT NULL, code_hash TEXT NOT NULL,
        expires_at INTEGER NOT NULL, attempts INTEGER NOT NULL DEFAULT 0, delivered INTEGER NOT NULL DEFAULT 0);
      CREATE INDEX IF NOT EXISTS challenge_phone ON challenges(phone_hash);
      CREATE TABLE IF NOT EXISTS sessions (token_hash TEXT PRIMARY KEY, user_id TEXT NOT NULL, expires_at INTEGER NOT NULL);
      CREATE TABLE IF NOT EXISTS password_credentials (username_hash TEXT PRIMARY KEY, salt TEXT NOT NULL, verifier TEXT NOT NULL);
      CREATE TABLE IF NOT EXISTS limits (key TEXT PRIMARY KEY, count INTEGER NOT NULL, expires_at INTEGER NOT NULL);
      CREATE INDEX IF NOT EXISTS challenges_expiry ON challenges(expires_at);
      CREATE INDEX IF NOT EXISTS sessions_expiry ON sessions(expires_at);
      CREATE INDEX IF NOT EXISTS limits_expiry ON limits(expires_at);`);
  }
  async createPasswordAccount(username, password) {
    const name = passwordUsername(username);
    if (!name || typeof password !== 'string' || password.length < 12 || password.length > 128)
      throw new AuthError(400, 'INVALID_CREDENTIALS', '账号需为3至64位字母、数字或 ._@+-，密码需为12至128位');
    const identity = this.hash('password', name), salt = randomBytes(16);
    const verifier = await derivePassword(password, salt, 64);
    const result = this.db.prepare('INSERT INTO password_credentials VALUES(?,?,?) ON CONFLICT(username_hash) DO NOTHING')
      .run(identity, salt.toString('hex'), verifier.toString('hex'));
    if (!result.changes) throw new AuthError(409, 'ACCOUNT_EXISTS', '该账号已存在');
  }
  async loginPassword({ username, password }, ip) {
    const name = passwordUsername(username);
    const reject = () => new AuthError(401, 'PASSWORD_REJECTED', '账号或密码不正确');
    this.transaction(() => {
      this.limit('password-login:all', 240, 60);
      this.limit('password-login:ip:' + ip, 30, 900);
    });
    if (!name || typeof password !== 'string' || !password || password.length > 128) throw reject();
    const identity = this.hash('password', name);
    this.transaction(() => this.limit('password-login:account:' + identity, 10, 900));
    const row = this.db.prepare('SELECT salt,verifier FROM password_credentials WHERE username_hash=?').get(identity);
    const verifier = await derivePassword(password, row ? Buffer.from(row.salt, 'hex') : Buffer.alloc(16), 64);
    if (!row || !timingSafeEqual(verifier, Buffer.from(row.verifier, 'hex'))) throw reject();
    return this.externalLogin('password', name);
  }
  hash(kind, value) { return createHmac('sha256', this.secret).update(kind + ':' + value).digest('hex'); }
  transaction(action) {
    this.db.exec('BEGIN IMMEDIATE');
    try { const result = action(); this.db.exec('COMMIT'); return result; }
    catch (error) { this.db.exec('ROLLBACK'); throw error; }
  }
  limit(key, maximum, seconds) {
    const now = this.now(), window = Math.floor(now / seconds), id = this.hash('limit', `${key}:${window}`);
    const row = this.db.prepare('SELECT count FROM limits WHERE key=?').get(id);
    if (row && row.count >= maximum) throw new AuthError(429, 'RATE_LIMITED', '操作过于频繁，请稍后再试', (window + 1) * seconds - now);
    this.db.prepare(`INSERT INTO limits VALUES (?,1,?) ON CONFLICT(key) DO UPDATE SET count=count+1`).run(id, (window + 1) * seconds);
  }
  cleanup() {
    const now = this.now();
    for (const table of ['challenges', 'sessions', 'limits']) this.db.prepare(`DELETE FROM ${table} WHERE expires_at<=?`).run(now);
  }
  async send(phoneInput, ip) {
    const phone = phoneNumber(phoneInput), phoneHash = this.hash('phone', phone), now = this.now();
    const challengeId = randomUUID(), code = String(randomInt(0, 1000000)).padStart(6, '0');
    this.transaction(() => {
      this.cleanup();
      const cooldownKey = this.hash('cooldown', phoneHash);
      const cooldown = this.db.prepare('SELECT expires_at FROM limits WHERE key=?').get(cooldownKey);
      if (cooldown && cooldown.expires_at > now) throw new AuthError(429, 'RATE_LIMITED', '请稍后再获取验证码', cooldown.expires_at - now);
      this.limit('send:phone:' + phoneHash, 10, 86400);
      this.limit('send:ip:' + ip, 20, 3600);
      this.limit('send:all', 1000, 86400);
      this.db.prepare('INSERT OR REPLACE INTO limits VALUES (?,1,?)').run(cooldownKey, now + 60);
      this.db.prepare('INSERT INTO challenges(id,phone_hash,code_hash,expires_at) VALUES(?,?,?,?)')
        .run(challengeId, phoneHash, this.hash('otp', challengeId + ':' + code), now + 300);
    });
    try { await this.sendSms(phone, code); }
    catch {
      this.db.prepare('DELETE FROM challenges WHERE id=?').run(challengeId);
      throw new AuthError(503, 'SMS_UNAVAILABLE', '短信发送失败，请稍后重试');
    }
    this.transaction(() => {
      this.db.prepare('DELETE FROM challenges WHERE phone_hash=? AND id<>?').run(phoneHash, challengeId);
      this.db.prepare('UPDATE challenges SET delivered=1 WHERE id=?').run(challengeId);
    });
    return { challengeId, retryAfterSeconds: 60 };
  }
  login({ phone, code, challengeId }, ip) {
    const phoneHash = this.hash('phone', phoneNumber(phone));
    if (typeof code !== 'string' || !/^[0-9]{6}$/.test(code) || typeof challengeId !== 'string' || challengeId.length > 64)
      throw new AuthError(400, 'INVALID_CODE', '请输入6位短信验证码');
    // Count failures outside the transaction that may reject the login.
    this.transaction(() => this.limit('login:ip:' + ip, 30, 900));
    const result = this.transaction(() => {
      const now = this.now(), row = this.db.prepare('SELECT * FROM challenges WHERE id=?').get(challengeId);
      if (!row || row.phone_hash !== phoneHash || row.expires_at <= now || !row.delivered || row.attempts >= 5) return null;
      const valid = timingSafeEqual(Buffer.from(row.code_hash, 'hex'), Buffer.from(this.hash('otp', challengeId + ':' + code), 'hex'));
      if (!valid) { this.db.prepare('UPDATE challenges SET attempts=attempts+1 WHERE id=?').run(challengeId); return null; }
      this.db.prepare('DELETE FROM challenges WHERE id=?').run(challengeId);
      this.db.prepare('INSERT INTO users VALUES(?,?,?) ON CONFLICT(phone_hash) DO NOTHING').run(randomUUID(), phoneHash, now);
      const userId = this.db.prepare('SELECT id FROM users WHERE phone_hash=?').get(phoneHash).id;
      const accessToken = randomBytes(32).toString('base64url'), expiresInSeconds = 86400;
      this.db.prepare('INSERT INTO sessions VALUES(?,?,?)').run(this.hash('session', accessToken), userId, now + expiresInSeconds);
      return { userId, accessToken, expiresInSeconds };
    });
    if (!result) throw new AuthError(401, 'CODE_REJECTED', '验证码错误或已失效，请重新获取');
    return result;
  }
  session(token) {
    if (typeof token !== 'string' || !/^[A-Za-z0-9_-]{43}$/.test(token)) throw new AuthError(401, 'SESSION_EXPIRED', '登录已失效，请重新登录');
    const row = this.db.prepare('SELECT user_id,expires_at FROM sessions WHERE token_hash=?').get(this.hash('session', token));
    if (!row || row.expires_at <= this.now()) throw new AuthError(401, 'SESSION_EXPIRED', '登录已失效，请重新登录');
    return { userId: row.user_id, expiresInSeconds: row.expires_at - this.now() };
  }
  externalLogin(provider, subject) {
    // Only call with the subject returned by the trusted upstream verifier.
    return this.transaction(() => {
      const identity = this.hash(provider, subject), now = this.now();
      this.db.prepare('INSERT INTO users VALUES(?,?,?) ON CONFLICT(phone_hash) DO NOTHING').run(randomUUID(), identity, now);
      const userId = this.db.prepare('SELECT id FROM users WHERE phone_hash=?').get(identity).id;
      const accessToken = randomBytes(32).toString('base64url'), expiresInSeconds = 86400;
      this.db.prepare('INSERT INTO sessions VALUES(?,?,?)').run(this.hash('session', accessToken), userId, now + expiresInSeconds);
      return { userId, accessToken, expiresInSeconds };
    });
  }
  logout(token) { this.db.prepare('DELETE FROM sessions WHERE token_hash=?').run(this.hash('session', token || '')); }
  close() { this.db.close(); }
}
module.exports = { Accounts, AuthError, phoneNumber };

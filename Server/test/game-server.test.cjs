const { test } = require('node:test');
const assert = require('node:assert/strict');
const { mkdtempSync, rmSync, writeFileSync } = require('node:fs');
const { tmpdir } = require('node:os');
const { join } = require('node:path');
const { spawn } = require('node:child_process');
const { Accounts } = require('../accounts.cjs');
const { Social } = require('../social.cjs');
const { createServer } = require('../server.cjs');
const { authorization, taptapAuthenticator } = require('../taptap.cjs');

const credentials = { kid: 'demo_kid', mac_key: 'demo_mac_key', mac_algorithm: 'hmac-sha-1' };
function fixture(t, databasePath = ':memory:') {
  let now = 1000000;
  const accounts = new Accounts({ databasePath, secret: 'c'.repeat(64), sendSms: async () => {}, now: () => now });
  t.after(() => accounts.close());
  const social = new Social(accounts);
  const users = ['甲', '乙', '丙'].map(name => {
    const user = accounts.externalLogin('fixture', name);
    social.call(user.accessToken, 'rename', { nickname: '玩家' + name });
    return user;
  });
  return { accounts, social, users, advance: () => now += 60 };
}

test('TapTap official MAC sample and header injection rejection', () => {
  const url = new URL('https://open.tapapis.cn/account/basic-info/v1?client_id=demo_client_id');
  const header = authorization(credentials, url, 1618221750, 'adssd');
  assert.equal(header, 'MAC id="demo_kid",ts="1618221750",nonce="adssd",mac="oYWjWxKzPBbeK2xKY7+ADJKAlmE="');
  for (const kid of ['injected"', 'a\r\nHeader: value', '', 'x'.repeat(1025)])
    assert.throws(() => authorization({ ...credentials, kid }, url, 1, 'nonce'), e => e.code === 'INVALID_TAP_TOKEN');
  assert.throws(() => authorization({ ...credentials, mac_algorithm: 'none' }, url, 1, 'nonce'));
});

test('TapTap verification owns endpoint and identity; rejection never creates an account', async t => {
  const { accounts } = fixture(t);
  let response = () => new Response(JSON.stringify({ data: { openid: 'upstream-user' } }));
  const login = taptapAuthenticator(accounts, 'client_id', async (url, options) => {
    assert.equal(String(url), 'https://open.tapapis.cn/account/basic-info/v1?client_id=client_id');
    assert.equal(options.redirect, 'error');
    assert.ok(options.signal instanceof AbortSignal);
    assert.match(options.headers.Authorization, /^MAC id="demo_kid"/);
    return response();
  });
  const first = await login({ ...credentials, openid: 'forged-victim', url: 'http://evil.example' }, '127.0.0.1');
  const second = await login(credentials, '127.0.0.1');
  assert.equal(first.userId, second.userId);
  assert.notEqual(first.accessToken, second.accessToken);
  assert.equal(accounts.session(first.accessToken).userId, first.userId);
  const count = accounts.db.prepare('SELECT count(*) AS n FROM users').get().n;
  for (const bad of [() => new Response('{}', { status: 401 }), () => new Response('{"error":"access_denied"}'),
    () => new Response('{"data":{"openid":42}}'), () => new Response('not json'),
    () => new Response('x'.repeat(16385)), () => { throw new Error('network contains secret'); }]) {
    response = bad;
    await assert.rejects(login(credentials, '127.0.0.1'), e => [401, 503].includes(e.status) && !e.message.includes('secret'));
  }
  assert.equal(accounts.db.prepare('SELECT count(*) AS n FROM users').get().n, count);
  assert.throws(() => taptapAuthenticator(accounts, ''), /TAPTAP_CLIENT_ID/);
});

test('friend request recipient/requester permissions, duplicate requests and bidirectional delete', t => {
  const { social: s, users: [a, b, c] } = fixture(t);
  const call = (user, action, target) => s.call(user.accessToken, action, { target: target.userId });
  call(a, 'request', b);
  for (const user of [a, b]) assert.throws(() => call(user, 'request', user === a ? b : a), e => e.code === 'ALREADY_REQUESTED');
  assert.throws(() => call(a, 'reject', b), e => e.code === 'NO_REQUEST');
  assert.throws(() => call(b, 'cancel', a), e => e.code === 'NO_REQUEST');
  assert.throws(() => call(c, 'accept', a), e => e.code === 'NO_REQUEST');
  call(b, 'reject', a);
  call(a, 'request', b); call(a, 'cancel', b);
  call(a, 'request', b); call(b, 'accept', a);
  for (const user of [a, b]) assert.equal(s.call(user.accessToken, 'snapshot', {}).friends[0].accepted, 1);
  call(a, 'remove', b);
  for (const user of [a, b]) assert.equal(s.call(user.accessToken, 'snapshot', {}).friends.length, 0);
  assert.throws(() => call(a, 'request', a), e => e.code === 'PLAYER_NOT_FOUND');
});

test('world/private history pagination, injection-safe text, shared send limit and expired auth', t => {
  const { social: s, accounts, users: [a, b, c], advance } = fixture(t);
  s.call(a.accessToken, 'request', { target: b.userId }); s.call(b.accessToken, 'accept', { target: a.userId });
  for (let i = 0; i < 55; i++) {
    if (i % 15 === 0) advance();
    s.call(a.accessToken, 'worldsend', { message: '世界' + i });
  }
  const latest = s.call(c.accessToken, 'worldmessages', {});
  assert.equal(latest.messages.length, 50); assert.equal(latest.messages[0].body, '世界5'); assert.equal(latest.hasMore, true);
  const older = s.call(c.accessToken, 'worldmessages', { before: latest.nextBefore });
  assert.equal(older.messages.length, 5); assert.equal(older.hasMore, false);
  const first = s.call(c.accessToken, 'worldmessages', { after: 0, limit: 3 });
  const next = s.call(c.accessToken, 'worldmessages', { after: first.nextAfter, limit: 3 });
  assert.deepEqual([...first.messages, ...next.messages].map(m => m.body), Array.from({ length: 6 }, (_, i) => '世界' + i));
  const sent = s.call(a.accessToken, 'send', { target: b.userId, message: "<b>你好</b> ' OR 1=1 --", userId: c.userId });
  assert.equal(sent.message.sender, a.userId);
  assert.equal(s.call(b.accessToken, 'messages', { target: a.userId }).messages[0].body, sent.message.body);
  assert.throws(() => s.call(c.accessToken, 'messages', { target: a.userId }), e => e.status === 403);
  assert.equal(s.call(c.accessToken, 'worldmessages', {}).messages.some(m => m.body === sent.message.body), false);
  for (const cursor of [{ limit: 51 }, { before: 0 }, { after: -1 }, { before: 4, after: 2 }, { after: '1' }])
    assert.throws(() => s.call(a.accessToken, 'worldmessages', cursor), e => e.code === 'BAD_CURSOR');
  advance();
  for (let i = 0; i < 20; i++) s.call(a.accessToken, i % 2 ? 'send' : 'worldsend', { target: b.userId, message: '限流' });
  assert.throws(() => s.call(a.accessToken, 'worldsend', { message: '超额' }), e => e.status === 429);
  accounts.db.prepare('UPDATE sessions SET expires_at=0 WHERE user_id=?').run(a.userId);
  for (const action of ['snapshot', 'rename', 'worldmessages', 'worldsend'])
    assert.throws(() => s.call(a.accessToken, action, { nickname: '伪造', message: '伪造' }), e => e.status === 401);
});

test('real HTTP social contract rejects impersonation, missing auth and revoked token', async t => {
  const { accounts, users: [a, b] } = fixture(t);
  const server = createServer(accounts, { requireHttps: false });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  t.after(() => new Promise(resolve => { server.closeAllConnections(); server.close(resolve); }));
  const base = 'http://127.0.0.1:' + server.address().port;
  const post = (action, payload, token) => fetch(base + '/v1/social/' + action, { method: 'POST',
    headers: { 'content-type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) }, body: JSON.stringify(payload) });
  assert.equal((await post('rename', { nickname: '攻击', userId: b.userId })).status, 401);
  assert.equal((await post('snapshot', {}, 'x'.repeat(43))).status, 401);
  const renamed = await post('rename', { nickname: '新名字', userId: b.userId }, a.accessToken);
  assert.equal((await renamed.json()).profile.id, a.userId);
  assert.equal((await (await post('snapshot', {}, b.accessToken)).json()).profile.nickname, '玩家乙');
  assert.equal((await post('rename', { nickname: '新名字' }, b.accessToken)).status, 409);
  assert.equal((await post('unknown', {}, a.accessToken)).status, 404);
  accounts.logout(a.accessToken);
  assert.equal((await post('worldmessages', {}, a.accessToken)).status, 401);
  assert.equal((await fetch(base + '/health')).status, 200);
});

test('world history and stable TapTap identity survive database reopening', async t => {
  const directory = mkdtempSync(join(tmpdir(), 'gxdl-server-world-'));
  const path = join(directory, 'accounts.db');
  t.after(() => { for (const suffix of ['', '-wal', '-shm']) rmSync(path + suffix, { force: true }); require('node:fs').rmdirSync(directory); });
  const open = () => new Accounts({ databasePath: path, secret: 'd'.repeat(64), sendSms: async () => {} });
  let a = open();
  const user = a.externalLogin('taptap:app', 'verified-openid');
  const s = new Social(a); s.call(user.accessToken, 'rename', { nickname: '持久世界' }); s.call(user.accessToken, 'worldsend', { message: '重启保留' });
  a.close(); a = open();
  try {
    const next = a.externalLogin('taptap:app', 'verified-openid');
    assert.equal(next.userId, user.userId);
    assert.equal(new Social(a).call(next.accessToken, 'worldmessages', {}).messages[0].body, '重启保留');
    assert.notEqual(a.externalLogin('taptap:other-app', 'verified-openid').userId, user.userId);
  } finally { a.close(); }
});

test('production entry point fails closed without providers and starts TapTap-only with HTTPS gate', { timeout: 15000 }, async t => {
  const directory = mkdtempSync(join(tmpdir(), 'gxdl-server-start-'));
  const path = join(directory, 'accounts.db'), envFile = join(directory, '.env');
  writeFileSync(envFile, 'AUTH_SECRET=' + 'e'.repeat(64) + '\n');
  t.after(() => { for (const suffix of ['', '-wal', '-shm']) rmSync(path + suffix, { force: true }); rmSync(envFile); require('node:fs').rmdirSync(directory); });
  const env = { ...process.env, AUTH_SECRET: 'e'.repeat(64), DATABASE_PATH: path, HOST: '127.0.0.1', PORT: '0', TRUST_LOCAL_PROXY: 'true', TAPTAP_CLIENT_ID: '',
    ALIBABA_CLOUD_ACCESS_KEY_ID: '', ALIBABA_CLOUD_ACCESS_KEY_SECRET: '', SMS_SIGN_NAME: '', SMS_TEMPLATE_CODE: '' };
  const launch = overrides => spawn(process.execPath, ['--env-file=' + envFile, join(__dirname, '..', 'server.cjs')], { env: { ...env, ...overrides }, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] });
  const failed = launch({}); let errors = ''; failed.stderr.on('data', b => errors += b);
  assert.notEqual(await new Promise(resolve => failed.once('exit', resolve)), 0); assert.match(errors, /Configure SMS or TAPTAP_CLIENT_ID/);
  const child = launch({ TAPTAP_CLIENT_ID: 'configured_app' });
  const exited = new Promise(resolve => child.once('exit', resolve));
  t.after(async () => { if (child.exitCode === null) child.kill(); await exited; });
  const port = await new Promise((resolve, reject) => {
    child.stdout.on('data', data => { const match = /port (\d+)/.exec(String(data)); if (match) resolve(match[1]); });
    child.once('error', reject); child.once('exit', () => reject(new Error('Server exited before listen')));
  });
  try {
    const base = 'http://127.0.0.1:' + port;
    assert.equal((await fetch(base + '/health')).status, 400);
    const headers = { 'x-forwarded-proto': 'https', 'x-real-ip': '192.0.2.1' };
    assert.equal((await fetch(base + '/health', { headers })).status, 200);
    assert.equal((await fetch(base + '/v1/auth/session', { headers })).status, 401);
    assert.equal((await fetch(base + '/v1/auth/taptap', { method: 'POST', headers: { ...headers, 'content-type': 'application/json' }, body: '{"openid":"forged"}' })).status, 400);
    assert.equal((await fetch(base + '/v1/auth/experience', { method: 'POST', headers: { ...headers, 'content-type': 'application/json' }, body: '{}' })).status, 404);
  } finally { child.kill(); await exited; }
});

test('additive schema upgrade preserves existing users, sessions, names, friendships and private messages', t => {
  const directory = mkdtempSync(join(tmpdir(), 'gxdl-server-migrate-')), path = join(directory, 'accounts.db');
  t.after(() => { for (const suffix of ['', '-wal', '-shm']) rmSync(path + suffix, { force: true }); require('node:fs').rmdirSync(directory); });
  const legacy = new (require('node:sqlite').DatabaseSync)(path);
  const token = 'z'.repeat(43), secret = 'f'.repeat(64);
  const hash = require('node:crypto').createHmac('sha256', secret).update('session:' + token).digest('hex');
  legacy.exec(`CREATE TABLE users(id TEXT PRIMARY KEY,phone_hash TEXT NOT NULL UNIQUE,created_at INTEGER NOT NULL);
    CREATE TABLE sessions(token_hash TEXT PRIMARY KEY,user_id TEXT NOT NULL,expires_at INTEGER NOT NULL);
    CREATE TABLE profiles(user_id TEXT PRIMARY KEY,nickname TEXT NOT NULL UNIQUE);
    CREATE TABLE friendships(a TEXT NOT NULL,b TEXT NOT NULL,requester TEXT NOT NULL,accepted INTEGER NOT NULL DEFAULT 0,PRIMARY KEY(a,b));
    CREATE TABLE messages(id INTEGER PRIMARY KEY AUTOINCREMENT,sender TEXT NOT NULL,recipient TEXT NOT NULL,body TEXT NOT NULL,sent_at INTEGER NOT NULL);
    INSERT INTO users VALUES('old-a','old-hash-a',1),('old-b','old-hash-b',1);
    INSERT INTO profiles VALUES('old-a','旧玩家甲'),('old-b','旧玩家乙');
    INSERT INTO friendships VALUES('old-a','old-b','old-a',1);
    INSERT INTO messages VALUES(7,'old-a','old-b','旧私聊保留',2);`);
  legacy.prepare('INSERT INTO sessions VALUES(?,?,?)').run(hash, 'old-a', 2000000);
  legacy.close();
  const accounts = new Accounts({ databasePath: path, secret, sendSms: async () => {}, now: () => 1000000 });
  try {
    const s = new Social(accounts), snapshot = s.call(token, 'snapshot', {});
    assert.equal(snapshot.profile.nickname, '旧玩家甲');
    assert.equal(snapshot.friends[0].id, 'old-b'); assert.equal(snapshot.friends[0].accepted, 1);
    const message = s.call(token, 'messages', { target: 'old-b' }).messages[0];
    assert.equal(message.id, 7); assert.equal(message.body, '旧私聊保留');
    assert.equal(accounts.db.prepare('SELECT count(*) AS n FROM users').get().n, 2);
    assert.deepEqual(s.call(token, 'worldmessages', {}).messages, []);
    s.call(token, 'worldsend', { message: '新世界可用' });
    assert.equal(s.call(token, 'worldmessages', {}).messages[0].body, '新世界可用');
  } finally { accounts.close(); }
});

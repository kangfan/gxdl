const { test } = require('node:test');
const assert = require('node:assert/strict');
const { mkdtempSync, rmSync, rmdirSync } = require('node:fs');
const { join } = require('node:path');
const { tmpdir } = require('node:os');
const { Accounts, AuthError, phoneNumber } = require('../accounts.cjs');
const { createServer } = require('../server.cjs');
const phone = '13800138000', secret = 'a'.repeat(64);
function fixture(t, overrides = {}) {
  let time = 1000000; const messages = [];
  const accounts = new Accounts({ databasePath: ':memory:', secret, now: () => time,
    sendSms: async (number, code) => messages.push({ number, code }), ...overrides });
  t.after(() => accounts.close());
  return { accounts, messages, advance: seconds => time += seconds };
}
function rejected(action, status) { assert.throws(action, error => error instanceof AuthError && error.status === status); }
test('register, stable account on later login, one-use code, session expiry and logout', async t => {
  const { accounts: a, messages, advance } = fixture(t);
  const first = await a.send(phone, 'a');
  assert.equal(first.retryAfterSeconds, 60); assert.equal(messages.length, 1); assert.match(messages[0].code, /^[0-9]{6}$/);
  const payload = { phone, code: messages[0].code, challengeId: first.challengeId };
  const user = a.login(payload, 'a'); assert.match(user.userId, /^[a-f0-9-]{36}$/);
  assert.equal(a.session(user.accessToken).userId, user.userId);
  rejected(() => a.login(payload, 'a'), 401);
  advance(60);
  const second = await a.send(phone, 'a');
  const again = a.login({ phone, code: messages[1].code, challengeId: second.challengeId }, 'a');
  assert.equal(again.userId, user.userId); assert.notEqual(again.accessToken, user.accessToken);
  a.logout(user.accessToken); rejected(() => a.session(user.accessToken), 401);
  advance(86400); rejected(() => a.session(again.accessToken), 401);
});
test('phone validation, cooldown and concurrent requests cannot send twice', async t => {
  const { accounts: a, messages } = fixture(t);
  assert.equal(phoneNumber('+86' + phone), phone);
  for (const bad of [null, 13800138000, '1380013800', '１３８００１３８０００', '../13800138000']) rejected(() => phoneNumber(bad), 400);
  const results = await Promise.allSettled([a.send(phone, 'a'), a.send(phone, 'b')]);
  assert.equal(results.filter(x => x.status === 'fulfilled').length, 1);
  assert.equal(results.find(x => x.status === 'rejected').reason.status, 429); assert.equal(messages.length, 1);
});
test('wrong codes consume attempts; expiry, wrong phone and superseded code cannot log in', async t => {
  const { accounts: a, messages, advance } = fixture(t);
  const one = await a.send(phone, 'a');
  const payload = { phone, challengeId: one.challengeId, code: messages[0].code };
  rejected(() => a.login({ ...payload, phone: '13900139000' }, 'a'), 401);
  const wrong = payload.code === '000000' ? '000001' : '000000';
  for (let i = 0; i < 5; i++) rejected(() => a.login({ ...payload, code: wrong }, 'a'), 401);
  rejected(() => a.login(payload, 'a'), 401);
  advance(60); const two = await a.send(phone, 'a');
  rejected(() => a.login(payload, 'a'), 401);
  advance(301); rejected(() => a.login({ phone, challengeId: two.challengeId, code: messages[1].code }, 'a'), 401);
  assert.equal(a.db.prepare('SELECT count(*) AS n FROM users').get().n, 0);
});
test('failed SMS is never usable and does not reset the rate limit', async t => {
  const { accounts: a } = fixture(t, { sendSms: async () => { throw new Error('provider secret'); } });
  await assert.rejects(a.send(phone, 'a'), error => error.status === 503 && !error.message.includes('secret'));
  assert.equal(a.db.prepare('SELECT count(*) AS n FROM challenges').get().n, 0);
  await assert.rejects(a.send(phone, 'a'), error => error.status === 429);
});
test('per-phone daily, per-IP hourly and failed login limits apply across numbers', async t => {
  const { accounts: a, advance } = fixture(t);
  for (let i = 0; i < 10; i++) { await a.send(phone, 'a'); advance(60); }
  await assert.rejects(a.send(phone, 'b'), error => error.status === 429);
  for (let i = 0; i < 10; i++) await a.send('139001390' + String(i).padStart(2, '0'), 'a');
  await assert.rejects(a.send('13900139999', 'a'), error => error.status === 429);
  for (let i = 0; i < 30; i++) rejected(() => a.login({ phone, challengeId: 'none', code: '123456' }, 'c'), 401);
  rejected(() => a.login({ phone, challengeId: 'none', code: '123456' }, 'c'), 429);
});
test('database persists identity and limits without storing raw phone, OTP or access token', async t => {
  const dir = mkdtempSync(join(tmpdir(), 'gxdl-accounts-'));
  t.after(() => { for (const suffix of ['', '-wal', '-shm']) rmSync(join(dir, 'accounts.db' + suffix), { force: true }); rmdirSync(dir); });
  const path = join(dir, 'accounts.db'); let code;
  const a = new Accounts({ databasePath: path, secret, sendSms: async (_, value) => code = value });
  const challenge = await a.send(phone, 'a');
  const stored = a.db.prepare('SELECT * FROM challenges').get(); assert.notEqual(stored.code_hash, code); assert.notEqual(stored.phone_hash, phone);
  const user = a.login({ phone, code, challengeId: challenge.challengeId }, 'a');
  assert.notEqual(a.db.prepare('SELECT token_hash FROM sessions').get().token_hash, user.accessToken); a.close();
  const b = new Accounts({ databasePath: path, secret, sendSms: async () => {} });
  try { assert.equal(b.session(user.accessToken).userId, user.userId); await assert.rejects(b.send(phone, 'a'), error => error.status === 429); }
  finally { b.close(); }
});
test('HTTP wire contract, bad JSON, bearer handling, cache protection and TLS enforcement', async t => {
  const { accounts: a, messages } = fixture(t);
  const server = createServer(a, { requireHttps: false }); await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  t.after(() => new Promise(resolve => { server.closeAllConnections(); server.close(resolve); }));
  const url = 'http://127.0.0.1:' + server.address().port;
  const post = (path, value) => fetch(url + path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(value) });
  const sent = await post('/v1/auth/sms/send', { phone }); assert.equal(sent.status, 200); assert.equal(sent.headers.get('cache-control'), 'no-store');
  const challenge = await sent.json(); assert.equal('code' in challenge, false);
  const login = await post('/v1/auth/sms/login', { phone, code: messages[0].code, challengeId: challenge.challengeId });
  assert.equal(login.status, 200); const account = await login.json();
  assert.equal((await fetch(url + '/v1/auth/session', { headers: { Authorization: 'Bearer ' + account.accessToken } })).status, 200);
  assert.equal((await fetch(url + '/v1/auth/session')).status, 401);
  assert.equal((await post('/v1/auth/sms/send', [])).status, 400);
  assert.equal((await post('/v1/auth/sms/send', { phone, huge: 'x'.repeat(5000) })).status, 413);
  const secure = createServer(a, { trustLocalProxy: true }); await new Promise(resolve => secure.listen(0, '127.0.0.1', resolve));
  t.after(() => new Promise(resolve => { secure.closeAllConnections(); secure.close(resolve); }));
  const secureUrl = 'http://127.0.0.1:' + secure.address().port;
  assert.equal((await fetch(secureUrl + '/v1/auth/session')).status, 400);
  assert.equal((await fetch(secureUrl + '/v1/auth/session', { headers: { 'X-Forwarded-Proto': 'https', 'X-Real-IP': '192.0.2.1' } })).status, 401);
});

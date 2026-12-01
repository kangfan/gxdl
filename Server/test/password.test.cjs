const test = require('node:test');
const assert = require('node:assert/strict');
const { once } = require('node:events');
const { randomBytes } = require('node:crypto');
const { Accounts } = require('../accounts.cjs');
const { createServer } = require('../server.cjs');

test('password accounts are provisioned, rate limited and use ordinary revocable sessions', async t => {
  const secret = randomBytes(32).toString('hex');
  const accounts = new Accounts({ databasePath: ':memory:', secret, sendSms: async () => {} });
  t.after(() => accounts.close());
  const credentials = { username: 'fixture.user', password: randomBytes(18).toString('hex') + ' ' };
  await accounts.createPasswordAccount(credentials.username, credentials.password);
  await assert.rejects(accounts.createPasswordAccount('FIXTURE.USER', credentials.password), { status: 409 });
  const row = accounts.db.prepare('SELECT * FROM password_credentials').get();
  assert.equal(row.salt.length, 32);
  assert.equal(row.verifier.length, 128);
  assert.ok(!JSON.stringify(row).includes(credentials.password.trim()));
  const server = createServer(accounts, { requireHttps: false }).listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(() => new Promise(resolve => server.close(resolve)));
  const base = 'http://127.0.0.1:' + server.address().port + '/v1/auth/';
  const post = (path, body, headers = {}) => fetch(base + path, {
    method: 'POST', headers: { 'content-type': 'application/json', ...headers }, body: JSON.stringify(body)
  });
  const wrong = await post('password/login', { ...credentials, password: credentials.password.trim() });
  const missing = await post('password/login', { ...credentials, username: 'missing-user' });
  assert.equal(wrong.status, 401);
  assert.equal(missing.status, 401);
  assert.deepEqual(await wrong.json(), await missing.json());
  const response = await post('password/login', { ...credentials, username: ' FIXTURE.USER ' });
  assert.equal(response.status, 200);
  const account = await response.json();
  const second = await (await post('password/login', credentials)).json();
  assert.equal(second.userId, account.userId);
  assert.notEqual(account.userId, accounts.externalLogin('tap', credentials.username).userId);
  const headers = { authorization: 'Bearer ' + account.accessToken };
  assert.equal((await (await fetch(base + 'session', { headers })).json()).userId, account.userId);
  assert.equal((await post('logout', {}, headers)).status, 200);
  assert.equal((await fetch(base + 'session', { headers })).status, 401);
  for (let i = 0; i < 7; i++) {
    await assert.rejects(accounts.loginPassword({ ...credentials, password: 'wrong' }, '127.0.0.1'), { status: 401 });
  }
  assert.equal((await post('password/login', credentials)).status, 429);
});

// Isolated loopback QA only. Never imported by the production entry point.
const { resolve, join } = require('node:path');
const { mkdirSync, writeFileSync } = require('node:fs');
const { randomBytes, createHash } = require('node:crypto');
const { Accounts } = require('../../Server/accounts.cjs');
const { Social } = require('../../Server/social.cjs');
const { createServer } = require('../../Server/server.cjs');
const { experienceAuthenticator } = require('../../Server/experience-social.cjs');
const directory = resolve(process.argv[2] || '');
const allowed = resolve(__dirname, '../../Reference/ClientServerIntegration20261127') + require('node:path').sep;
if (!directory.startsWith(allowed)) throw new Error('Use a unique directory within this QA batch');
mkdirSync(directory, { recursive: true });
const secret = randomBytes(32).toString('hex');
const credentials = [{username:'gxdl_new',password:'GxdlNew123!',profile:'new'}, {username:'gxdl_mid',password:'GxdlMid123!',profile:'mid'}, {username:'gxdl_high',password:'GxdlHigh123!',profile:'high'}];
const profiles = require('../../Server/experience-social-profiles.json');
const accounts = new Accounts({ databasePath: join(directory, 'test.db'), secret, sendSms: async () => { throw new Error('No SMS in QA'); } });
const login = experienceAuthenticator(accounts, profiles), social = new Social(accounts);
const users = credentials.map(c => login(c, '127.0.0.1'));
users.forEach((u, i) => social.call(u.accessToken, 'rename', { nickname: ['联调甲', '联调乙', '联调丙'][i] }));
// Seed pagination without consuming the production send rate budget.
for (let i = 0; i < 65; i++) accounts.db.prepare('INSERT INTO world_messages(sender,body,sent_at) VALUES(?,?,?)').run(users[1].userId, '历史世界消息' + i, accounts.now());
const controlKey = randomBytes(24).toString('hex');
const server = createServer(accounts, { requireHttps: false, experienceLogin: login });
const handler = server.listeners('request')[0]; server.removeAllListeners('request');
let delayNext = 0, unavailable = false, requests = 0;
server.on('request', async (req, res) => {
 if (req.url === '/qa/control') {
  if (req.headers.authorization !== 'Bearer ' + controlKey) { res.writeHead(403); return res.end('{}'); }
  let data = ''; for await (const chunk of req) data += chunk;
  const input = JSON.parse(data || '{}');
  if (input.action === 'expire') accounts.db.prepare('UPDATE sessions SET expires_at=0 WHERE user_id=?').run(users[input.account || 0].userId);
  if (input.action === 'delay') delayNext = 1500;
  if (input.action === 'offline') unavailable = !!input.value;
  if (input.action === 'resetlimits') accounts.db.exec('DELETE FROM limits');
  res.setHeader('Content-Type', 'application/json');return res.end(JSON.stringify({ requests }));
 }
 if (req.url.startsWith('/v1/social/') || req.url === '/v1/auth/experience') {
  requests++;
  if (unavailable) { res.writeHead(503, { 'Content-Type': 'application/json' }); return res.end(JSON.stringify({ message: '联调服务暂不可用', code: 'QA_OFFLINE' })); }
  if (delayNext) { const delay = delayNext; delayNext = 0; await new Promise(r => setTimeout(r, delay)); }
 }
 handler(req, res);
});
server.listen(0, '127.0.0.1', () => {
 const config = { baseUrl: 'http://127.0.0.1:' + server.address().port, credentials, controlKey, users: users.map(u => ({ userId: u.userId })) };
 writeFileSync(join(directory, 'fixture.json'), JSON.stringify(config), { mode: 0o600 });
 writeFileSync(join(directory, 'server-state.json'), JSON.stringify({ pid: process.pid, port: server.address().port, started: new Date().toISOString(), database: join(directory, 'test.db') }));
 console.log('Isolated social fixture ready');
});
for (const signal of ['SIGINT', 'SIGTERM']) process.on(signal, () => server.close(() => { accounts.close(); process.exit(0); }));

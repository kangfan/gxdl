const http = require('node:http');
const { mkdirSync } = require('node:fs');
const { resolve, dirname } = require('node:path');
const { Accounts, AuthError } = require('./accounts.cjs');

async function body(request) {
  if (!/^application\/json(?:;|$)/i.test(request.headers['content-type'] || '')) throw new AuthError(415, 'JSON_REQUIRED', '请求格式错误');
  let size = 0; const chunks = [];
  for await (const chunk of request) {
    size += chunk.length;
    if (size > 4096) throw new AuthError(413, 'BODY_TOO_LARGE', '请求过大');
    chunks.push(chunk);
  }
  try {
    const value = JSON.parse(Buffer.concat(chunks).toString('utf8'));
    if (!value || Array.isArray(value) || typeof value !== 'object') throw new Error();
    return value;
  } catch { throw new AuthError(400, 'INVALID_JSON', '请求格式错误'); }
}
function createServer(accounts, { trustLocalProxy = false, requireHttps = true, experienceLogin = null, taptapLogin = null } = {}) {
  const social = new (require('./social.cjs').Social)(accounts);
  const server = http.createServer(async (request, response) => {
    response.setHeader('Content-Type', 'application/json; charset=utf-8');
    response.setHeader('Cache-Control', 'no-store');
    response.setHeader('X-Content-Type-Options', 'nosniff');
    try {
      const peer = request.socket.remoteAddress;
      const proxy = trustLocalProxy && ['127.0.0.1', '::1', '::ffff:127.0.0.1'].includes(peer);
      if (requireHttps && (!proxy || request.headers['x-forwarded-proto'] !== 'https')) throw new AuthError(400, 'HTTPS_REQUIRED', '请使用安全连接');
      const clientIp = proxy ? request.headers['x-real-ip'] : peer;
      if (typeof clientIp !== 'string' || !require('node:net').isIP(clientIp)) throw new AuthError(400, 'INVALID_PROXY', '代理配置错误');
      const token = /^Bearer ([A-Za-z0-9_-]{43})$/.exec(request.headers.authorization || '')?.[1];
      let result;
      if (request.method === 'GET' && request.url === '/health') { accounts.db.prepare('SELECT 1').get(); result = { status: 'ok' }; }
      else if (request.method === 'POST' && request.url === '/v1/auth/taptap') {
        if (!taptapLogin) throw new AuthError(503, 'TAP_NOT_CONFIGURED', 'TapTap 服务暂未配置');
        result = await taptapLogin(await body(request), clientIp);
      }
      else if (experienceLogin && request.method === 'POST' && request.url === '/v1/auth/experience') result = experienceLogin(await body(request), clientIp);
      else if (request.method === 'POST' && request.url === '/v1/auth/password/login') result = await accounts.loginPassword(await body(request), clientIp);
      else if (request.method === 'POST' && request.url === '/v1/auth/sms/send') result = await accounts.send((await body(request)).phone, clientIp);
      else if (request.method === 'POST' && request.url === '/v1/auth/sms/login') result = accounts.login(await body(request), clientIp);
      else if (request.method === 'GET' && request.url === '/v1/auth/session') result = accounts.session(token);
      else if (request.method === 'POST' && request.url === '/v1/auth/logout') { accounts.logout(token); result = {}; }
      else if (request.method === 'POST' && /^\/v1\/social\/[a-z]+$/.test(request.url)) result = social.call(token, request.url.split('/').pop(), await body(request));
      else throw new AuthError(404, 'NOT_FOUND', '接口不存在');
      response.writeHead(200); response.end(JSON.stringify(result));
    } catch (error) {
      const known = error instanceof AuthError;
      if (!known) console.error('Account service failed:', error.name); // Never log SMS bodies or credentials.
      response.statusCode = known ? error.status : 500;
      if (error.retryAfterSeconds) response.setHeader('Retry-After', String(error.retryAfterSeconds));
      response.end(JSON.stringify({ code: known ? error.code : 'INTERNAL_ERROR', message: known ? error.message : '服务暂不可用', retryAfterSeconds: error.retryAfterSeconds || 0 }));
    }
  });
  server.requestTimeout = 15000; server.headersTimeout = 10000; server.maxHeadersCount = 30;
  const cleanup = setInterval(() => {
    try { accounts.cleanup(); } catch (error) { console.error('Account cleanup failed:', error.name); }
  }, 60000);
  cleanup.unref();
  server.once('close', () => clearInterval(cleanup));
  return server;
}
if (require.main === module) {
  const smsKeys = ['ALIBABA_CLOUD_ACCESS_KEY_ID', 'ALIBABA_CLOUD_ACCESS_KEY_SECRET', 'SMS_SIGN_NAME', 'SMS_TEMPLATE_CODE'];
  const configured = smsKeys.filter(key => process.env[key]?.trim());
  if (configured.length && configured.length !== smsKeys.length) throw new Error('SMS configuration is incomplete');
  const sendSms = configured.length ? require('./sms.cjs').aliyunSender(process.env) : async () => {
    throw new AuthError(503, 'SMS_NOT_CONFIGURED', '短信服务暂未配置');
  };
  const databasePath = resolve(process.env.DATABASE_PATH || './data/accounts.db');
  mkdirSync(dirname(databasePath), { recursive: true, mode: 0o700 });
  const accounts = new Accounts({ databasePath, secret: process.env.AUTH_SECRET, sendSms });
  if (!configured.length && !process.env.TAPTAP_CLIENT_ID?.trim() && !accounts.db.prepare('SELECT 1 FROM password_credentials LIMIT 1').get()) {
    accounts.close();
    throw new Error('Configure SMS or TAPTAP_CLIENT_ID, or provision a password account before starting');
  }
  const taptapLogin = process.env.TAPTAP_CLIENT_ID?.trim() ? require('./taptap.cjs').taptapAuthenticator(accounts, process.env.TAPTAP_CLIENT_ID.trim()) : null;
  const server = createServer(accounts, { trustLocalProxy: process.env.TRUST_LOCAL_PROXY === 'true', taptapLogin });
  server.listen(Number(process.env.PORT || 8080), process.env.HOST || '127.0.0.1', () => console.log('Game server listening on port ' + server.address().port));
  for (const signal of ['SIGTERM', 'SIGINT']) process.on(signal, () => server.close(() => { accounts.close(); process.exit(0); }));
}
module.exports = { createServer };



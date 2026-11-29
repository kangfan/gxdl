const { createHmac, randomBytes } = require('node:crypto');
const { AuthError } = require('./accounts.cjs');

function authorization({ kid, mac_key, mac_algorithm = 'hmac-sha-1' }, url, ts, nonce) {
  if (typeof kid !== 'string' || !/^[A-Za-z0-9._~+\/-]{1,1024}$/.test(kid) ||
      typeof mac_key !== 'string' || !/^[\x21-\x7e]{1,1024}$/.test(mac_key) ||
      !['hmac-sha-1', 'hmac-sha-256'].includes(mac_algorithm))
    throw new AuthError(400, 'INVALID_TAP_TOKEN', 'TapTap 登录凭据格式错误');
  const normalized = `${ts}\n${nonce}\nGET\n${url.pathname}${url.search}\n${url.hostname}\n443\n\n`;
  const mac = createHmac(mac_algorithm === 'hmac-sha-1' ? 'sha1' : 'sha256', mac_key).update(normalized).digest('base64');
  return `MAC id="${kid}",ts="${ts}",nonce="${nonce}",mac="${mac}"`;
}

function taptapAuthenticator(accounts, clientId, fetchProfile = fetch) {
  if (typeof clientId !== 'string' || !/^[A-Za-z0-9_-]{1,128}$/.test(clientId)) throw new Error('Invalid TAPTAP_CLIENT_ID');
  const url = new URL('https://open.tapapis.cn/account/basic-info/v1');
  url.searchParams.set('client_id', clientId);
  return async (input, ip) => {
    accounts.transaction(() => accounts.limit('taptap-login:' + ip, 30, 900));
    const header = authorization(input, url, accounts.now(), randomBytes(16).toString('hex'));
    let profile;
    try {
      // The destination and application ID are server-owned, never supplied by the caller.
      const response = await fetchProfile(url, {
        method: 'GET', headers: { Authorization: header }, redirect: 'error', signal: AbortSignal.timeout(8000)
      });
      if (response.status === 401 || response.status === 403) throw new AuthError(401, 'TAP_TOKEN_REJECTED', 'TapTap 登录已失效，请重新登录');
      if (!response.ok) throw new Error('Upstream unavailable');
      let size = 0; const chunks = [];
      for await (const chunk of response.body) {
        size += chunk.length;
        if (size > 16384) throw new Error('Upstream response too large');
        chunks.push(chunk);
      }
      profile = JSON.parse(Buffer.concat(chunks).toString('utf8'));
    } catch (error) {
      if (error instanceof AuthError) throw error;
      throw new AuthError(503, 'TAP_UNAVAILABLE', 'TapTap 验证服务暂不可用，请稍后重试');
    }
    const openid = profile?.data?.openid;
    if (profile?.error || typeof openid !== 'string' || !/^[A-Za-z0-9_-]{1,256}$/.test(openid))
      throw new AuthError(401, 'TAP_TOKEN_REJECTED', 'TapTap 登录凭据验证失败');
    return accounts.externalLogin('taptap:' + clientId, openid);
  };
}

module.exports = { authorization, taptapAuthenticator };

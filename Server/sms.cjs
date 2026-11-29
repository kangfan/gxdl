const Dysmsapi = require('@alicloud/dysmsapi20170525');
const OpenApi = require('@alicloud/openapi-client');
const Util = require('@alicloud/tea-util');

function aliyunSender(env) {
  for (const key of ['ALIBABA_CLOUD_ACCESS_KEY_ID', 'ALIBABA_CLOUD_ACCESS_KEY_SECRET', 'SMS_SIGN_NAME', 'SMS_TEMPLATE_CODE'])
    if (!env[key]?.trim()) throw new Error('Missing configuration: ' + key);
  const client = new Dysmsapi.default(new OpenApi.Config({
    accessKeyId: env.ALIBABA_CLOUD_ACCESS_KEY_ID,
    accessKeySecret: env.ALIBABA_CLOUD_ACCESS_KEY_SECRET,
    endpoint: 'dysmsapi.aliyuncs.com'
  }));
  return async (phone, code) => {
    const result = await client.sendSmsWithOptions(new Dysmsapi.SendSmsRequest({
      phoneNumbers: phone, signName: env.SMS_SIGN_NAME, templateCode: env.SMS_TEMPLATE_CODE,
      templateParam: JSON.stringify({ code })
    }), new Util.RuntimeOptions({ connectTimeout: 5000, readTimeout: 10000, autoretry: false }));
    if (result.body?.code !== 'OK') throw new Error('SMS provider rejected request');
  };
}
module.exports = { aliyunSender };

// Explicit loopback-only internal-test entry point. Production server.cjs never imports it.
const {readFileSync,mkdirSync,existsSync,writeFileSync}=require('node:fs');
const {join}=require('node:path');
const {randomBytes,randomUUID,createHash,timingSafeEqual}=require('node:crypto');
const {Accounts,AuthError}=require('./accounts.cjs');
const {createServer}=require('./server.cjs');
function experienceAuthenticator(accounts,profiles){
 return (input,ip)=>{
  accounts.limit('experience-login:'+ip,20,60);
  if(typeof input.username!=='string'||typeof input.password!=='string'||input.username.length>40||input.password.length>64)throw new AuthError(401,'LOGIN_REJECTED','体验账号或密码不正确');
  const profile=profiles.find(p=>p.username===input.username);
  const hash=createHash('sha256').update(input.username+':'+input.password).digest();
  if(!profile||!timingSafeEqual(hash,Buffer.from(profile.passwordHash,'hex')))throw new AuthError(401,'LOGIN_REJECTED','体验账号或密码不正确');
  return accounts.transaction(()=>{
   const identity=accounts.hash('experience-social',profile.profile),now=accounts.now();
   accounts.db.prepare('INSERT INTO users VALUES(?,?,?) ON CONFLICT(phone_hash) DO NOTHING').run(randomUUID(),identity,now);
   const userId=accounts.db.prepare('SELECT id FROM users WHERE phone_hash=?').get(identity).id;
   const accessToken=randomBytes(32).toString('base64url'),expiresInSeconds=86400;
   accounts.db.prepare('INSERT INTO sessions VALUES(?,?,?)').run(accounts.hash('session',accessToken),userId,now+expiresInSeconds);
   return {userId,accessToken,expiresInSeconds};
  });
 };
}
if(require.main===module){
 if(process.env.ENABLE_EXPERIENCE_SOCIAL!=='1')throw new Error('Explicit ENABLE_EXPERIENCE_SOCIAL=1 required');
 const directory=join(__dirname,'data','experience-social');mkdirSync(directory,{recursive:true});
 const secretFile=join(directory,'secret');if(!existsSync(secretFile))writeFileSync(secretFile,randomBytes(32).toString('hex'),{mode:0o600,flag:'wx'});
 const profiles=JSON.parse(readFileSync(join(__dirname,'experience-social-profiles.json'),'utf8'));
 const accounts=new Accounts({databasePath:join(directory,'accounts.db'),secret:readFileSync(secretFile,'utf8').trim(),sendSms:async()=>{throw new Error('No SMS in isolated social service');}});
 const server=createServer(accounts,{requireHttps:false,experienceLogin:experienceAuthenticator(accounts,profiles)});
 server.listen(18081,'127.0.0.1',()=>console.log('Isolated experience social listening on 127.0.0.1:18081'));
 for(const signal of ['SIGINT','SIGTERM'])process.on(signal,()=>server.close(()=>{accounts.close();process.exit(0);}));
}
module.exports={experienceAuthenticator};

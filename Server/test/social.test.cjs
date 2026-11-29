const {test}=require('node:test');
const assert=require('node:assert/strict');
const {Accounts,AuthError}=require('../accounts.cjs');
const {Social}=require('../social.cjs');
const {createServer}=require('../server.cjs');
const {experienceAuthenticator}=require('../experience-social.cjs');
const {createHash}=require('node:crypto');
const {mkdtempSync,rmSync}=require('node:fs');
const {tmpdir}=require('node:os');
const {join,resolve,dirname,basename}=require('node:path');
async function fixture(t){
 const codes=new Map();const accounts=new Accounts({databasePath:':memory:',secret:'a'.repeat(64),sendSms:async(phone,code)=>codes.set(phone,code)});t.after(()=>accounts.close());
 const users=[];for(const phone of ['13800138001','13800138002','13800138003']){const sent=await accounts.send(phone,'127.0.0.1');users.push(accounts.login({phone,code:codes.get(phone),challengeId:sent.challengeId},'127.0.0.1'));}
 const social=new Social(accounts);for(let i=0;i<3;i++)social.call(users[i].accessToken,'rename',{nickname:'测试玩家'+i});return {social,users,accounts};
}
test('only recipient accepts; accepted friends can chat; outsiders and removed friends cannot',async t=>{
 const {social:s,users:[a,b,c]}=await fixture(t);
 const fail=(fn,status)=>assert.throws(fn,e=>e instanceof AuthError&&e.status===status);
 fail(()=>s.call(a.accessToken,'send',{target:b.userId,message:'未加好友'}),403);
 s.call(a.accessToken,'request',{target:b.userId});
 s.call(b.accessToken,'remove',{target:a.userId});
 assert.equal(s.call(a.accessToken,'snapshot',{}).friends.length,0);
 assert.equal(s.call(b.accessToken,'snapshot',{}).friends.length,0);
 fail(()=>s.call(a.accessToken,'send',{target:b.userId,message:'已拒绝'}),403);
 s.call(a.accessToken,'request',{target:b.userId});
 fail(()=>s.call(a.accessToken,'accept',{target:b.userId}),409);
 s.call(b.accessToken,'accept',{target:a.userId});
 s.call(a.accessToken,'send',{target:b.userId,message:'你好'});
 assert.equal(s.call(b.accessToken,'messages',{target:a.userId}).messages[0].body,'你好');
 fail(()=>s.call(c.accessToken,'messages',{target:a.userId}),403);
 s.call(b.accessToken,'remove',{target:a.userId});
 fail(()=>s.call(a.accessToken,'send',{target:b.userId,message:'已删除'}),403);
});
test('nickname uniqueness, input boundaries, expired auth and no private account fields',async t=>{
 const {social:s,users:[a,b],accounts}=await fixture(t);
 assert.throws(()=>s.call(a.accessToken,'rename',{nickname:'测试玩家1'}),e=>e.code==='NAME_TAKEN');
 for(const name of ['<b>','a','a'.repeat(13),'用户\n名'])assert.throws(()=>s.call(a.accessToken,'rename',{nickname:name}),e=>e.code==='BAD_NAME');
 const found=s.call(a.accessToken,'search',{nickname:'测试玩家1'}).players[0];assert.deepEqual(Object.keys(found).sort(),['id','nickname']);
 s.call(a.accessToken,'request',{target:b.userId});s.call(b.accessToken,'accept',{target:a.userId});
 for(const message of ['', 'x'.repeat(201),'a\u0000b'])assert.throws(()=>s.call(a.accessToken,'send',{target:b.userId,message}),e=>e.code==='BAD_MESSAGE');
 accounts.logout(a.accessToken);assert.throws(()=>s.call(a.accessToken,'snapshot',{}),e=>e.status===401);
});
test('file database survives close, new Accounts instance and fresh experience login',t=>{
 const directory=mkdtempSync(join(tmpdir(),'gxdl-social-persistence-'));
 let accounts;
 t.after(()=>{try{accounts?.close();}finally{assert.equal(dirname(resolve(directory)),resolve(tmpdir()));assert.ok(basename(directory).startsWith('gxdl-social-persistence-'));rmSync(directory,{recursive:true,force:true});}});
 const credentials=[{username:'fixture_a',password:'fixture_a_password'},{username:'fixture_b',password:'fixture_b_password'}];
 const profiles=credentials.map((c,i)=>({username:c.username,passwordHash:createHash('sha256').update(c.username+':'+c.password).digest('hex'),profile:'persistence-'+i}));
 const open=()=>new Accounts({databasePath:join(directory,'accounts.db'),secret:'b'.repeat(64),sendSms:async()=>{throw new Error('Persistence fixture must not send SMS');}});
 accounts=open();let login=experienceAuthenticator(accounts,profiles);
 const [a,b]=credentials.map(c=>login(c,'127.0.0.1'));const s=new Social(accounts);
 s.call(a.accessToken,'rename',{nickname:'持久玩家甲'});s.call(b.accessToken,'rename',{nickname:'持久玩家乙'});
 s.call(a.accessToken,'request',{target:b.userId});s.call(b.accessToken,'accept',{target:a.userId});
 s.call(a.accessToken,'send',{target:b.userId,message:'重启前发出'});s.call(b.accessToken,'send',{target:a.userId,message:'重启前回复'});
 accounts.logout(a.accessToken);accounts.logout(b.accessToken);accounts.close();accounts=null;
 accounts=open();login=experienceAuthenticator(accounts,profiles);
 const [freshA,freshB]=credentials.map(c=>login(c,'127.0.0.1'));const reopened=new Social(accounts);
 assert.equal(freshA.userId,a.userId);assert.equal(freshB.userId,b.userId);
 assert.notEqual(freshA.accessToken,a.accessToken);assert.notEqual(freshB.accessToken,b.accessToken);
 assert.throws(()=>reopened.call(a.accessToken,'snapshot',{}),e=>e.status===401);
 assert.equal(reopened.call(freshA.accessToken,'snapshot',{}).profile.nickname,'持久玩家甲');
 const snapshot=reopened.call(freshB.accessToken,'snapshot',{});
 assert.equal(snapshot.profile.nickname,'持久玩家乙');assert.equal(snapshot.friends.length,1);
 assert.equal(snapshot.friends[0].id,a.userId);assert.equal(snapshot.friends[0].accepted,1);
 for(const [me,other] of [[freshA,freshB],[freshB,freshA]])assert.deepEqual(reopened.call(me.accessToken,'messages',{target:other.userId}).messages.map(m=>m.body),['重启前发出','重启前回复']);
});
test('experience login exists only in explicitly supplied isolated server; real tokens and stable identities',async t=>{
 const {accounts}=await fixture(t);
 const credentials={username:'fixture_user',password:'fixture_password'};
 const profiles=[{username:credentials.username,passwordHash:createHash('sha256').update(credentials.username+':'+credentials.password).digest('hex'),profile:'new'}];
 async function listen(options){const server=createServer(accounts,options);await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));t.after(()=>new Promise(resolve=>server.close(resolve)));return 'http://127.0.0.1:'+server.address().port;}
 const production=await listen({requireHttps:false});
 const send=(base,payload)=>fetch(base+'/v1/auth/experience',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(payload)});
 assert.equal((await send(production,credentials)).status,404);
 const isolated=await listen({requireHttps:false,experienceLogin:experienceAuthenticator(accounts,profiles)});
 assert.equal((await send(isolated,{...credentials,password:'incorrect'})).status,401);
 const first=await (await send(isolated,credentials)).json(),second=await(await send(isolated,credentials)).json();
 assert.equal(first.userId,second.userId);assert.notEqual(first.accessToken,second.accessToken);assert.equal(accounts.session(first.accessToken).userId,first.userId);
});

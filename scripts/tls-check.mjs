import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import {join} from 'node:path';
import https from 'node:https';
import {root,command,inspect} from './backup-lib.mjs';
const id=randomUUID().slice(0,8),name='integrationhub-phase4-tls-'+id,directory=join(root,'artifacts','tls',id);let created=false,checks=0;
function pass(ok,label){assert.ok(ok,label);checks++;console.log('PASS '+label)}
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
function fetch(port,{ca,minVersion='TLSv1.2',maxVersion='TLSv1.3'}={}){return new Promise((resolve,reject)=>{const request=https.get({hostname:'127.0.0.1',port,path:'/health',ca,rejectUnauthorized:true,minVersion,maxVersion,timeout:5000},response=>{let body='';response.on('data',x=>body+=x);response.on('end',()=>resolve({status:response.statusCode,body,protocol:response.socket?.getProtocol?.()}))});request.on('error',reject);request.on('timeout',()=>request.destroy(new Error('TLS request timeout')))});}
try{
 mkdirSync(directory,{recursive:true,mode:0o700});
 const generated=JSON.parse(command(['run','--rm','--log-driver','none','--network','none','--read-only','--cap-drop','ALL','--security-opt','no-new-privileges:true','--entrypoint','python','--mount',`type=bind,source=${join(root,'deploy','tls')},target=/tool,readonly`,'integrationhub-protocol-mock','/tool/generate-test-certificate.py']));
 writeFileSync(join(directory,'server.crt'),generated.certificate,{flag:'wx',mode:0o644});writeFileSync(join(directory,'server.key'),generated.key,{flag:'wx',mode:0o600});
 const common=['--read-only','--cap-drop','ALL','--security-opt','no-new-privileges:true','--user','101:101','--tmpfs','/tmp:rw,noexec,nosuid,size=32m','--mount',`type=bind,source=${directory},target=/run/tls,readonly`,'--mount',`type=bind,source=${join(root,'deploy','tls','nginx.conf')},target=/etc/nginx/nginx.conf,readonly`];
 command(['run','--rm','--network','none',...common,'--entrypoint','nginx','nginx:1.30.8-alpine@sha256:8eb04fe3b385090e9aa02961f77398ad09b6bf33ab07f6669a5bb7acce22c0d3','-t']);pass(true,'Nginx TLS configuration validates with generated certificate');
 command(['run','-d','--name',name,'--label','com.docker.compose.project=integrationhub-phase4-tls','--cpus','0.25','--memory','64m','-p','127.0.0.1::8443',...common,'nginx:1.30.8-alpine@sha256:8eb04fe3b385090e9aa02961f77398ad09b6bf33ab07f6669a5bb7acce22c0d3']);created=true;
 const bindings=JSON.parse(command(['inspect',name]))[0].NetworkSettings.Ports['8443/tcp'];assert.equal(bindings[0].HostIp,'127.0.0.1');const port=Number(bindings[0].HostPort),ca=readFileSync(join(directory,'server.crt'));
 let response;for(let i=0;i<20;i++){try{response=await fetch(port,{ca});break}catch(e){if(i===19)throw e;await sleep(250)}}pass(response.status===200&&JSON.parse(response.body).transport==='TLS','TLS request succeeds with explicit local trust and hostname verification');
 await assert.rejects(()=>fetch(port),/self-signed|certificate/i);pass(true,'Untrusted certificate is rejected; no TLS verification bypass');
 const tls12=await fetch(port,{ca,minVersion:'TLSv1.2',maxVersion:'TLSv1.2'});pass(tls12.status===200,'TLS1.2 remains available');
 const tls13=await fetch(port,{ca,minVersion:'TLSv1.3',maxVersion:'TLSv1.3'});pass(tls13.status===200,'TLS1.3 negotiates successfully');
 console.log(`TLS checks passed: ${checks}. Private test key remains only in ignored artifacts/tls/${id}; no production certificate was issued.`);
}finally{if(created){try{const info=inspect(name);if(info.Config.Labels?.['com.docker.compose.project']!=='integrationhub-phase4-tls'||info.Name!==('/'+name))throw new Error('Unexpected TLS fixture identity.');command(['rm','-f',info.Id])}catch{console.error('Task TLS container cleanup deferred: '+name)}}}

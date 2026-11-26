import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const base=process.env.API_URL||'http://localhost:5180';
const proxyBase=process.env.WEB_URL||'http://localhost:4280';
const login=await fetch(base+'/api/auth/login',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({username:'admin',password:process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local'})});
assert.equal(login.status,200);const {token}=await login.json();
async function read(path){
 for(let attempt=0;attempt<4;attempt++){
  try{const r=await fetch(base+path,{headers:{Authorization:`Bearer ${token}`,Connection:'close'},signal:AbortSignal.timeout(5000)});assert.equal(r.status,200);return await r.json();}
  catch(error){if(attempt===3)throw error;await new Promise(resolve=>setTimeout(resolve,250));}
 }
}
const before=await read('/api/dashboard');
async function throughProxy(){
 const deadline=Date.now()+15000;let lastError;
 do{
  try{const r=await fetch(proxyBase+'/api/dashboard',{headers:{Authorization:`Bearer ${token}`,Connection:'close'},signal:AbortSignal.timeout(Math.max(1,Math.min(3000,deadline-Date.now())))});assert.equal(r.status,200,'Web proxy must reach API after restart/Docker DNS refresh');return await r.json();}
  catch(error){lastError=error;if(Date.now()<deadline)await new Promise(resolve=>setTimeout(resolve,250));}
 }while(Date.now()<deadline);
 throw lastError;
}
assert.equal((await throughProxy()).total,before.total,'Web proxy must expose actual persisted dashboard before restart');
const mappings=await read('/api/mappings');
const paths=['/api/workflows','/api/users','/api/partners','/api/schemas','/api/schedules'];
const snapshots=await Promise.all(paths.map(read));
const workflow=snapshots[0][0];
const executions=workflow?await read(`/api/workflows/${workflow.id}/executions`):[];
const retention=await read('/api/operations/retention');
const docker=process.env.DOCKER_EXE||(process.platform==='win32'?'C:\\Program Files\\Docker\\Docker\\resources\\bin\\docker.exe':'docker');
function compose(args){const p=spawnSync(docker,['compose',...args],{cwd:root,encoding:'utf8',timeout:120000});process.stdout.write(p.stdout||'');process.stderr.write(p.stderr||'');assert.equal(p.status,0,p.error?.message||p.stderr);}
compose(['restart','postgres','api','worker','protocol-mock']);
compose(['up','-d','--wait','--wait-timeout','90','api','worker','web']);
const after=await read('/api/dashboard');const restored=await read('/api/mappings');
assert.equal((await throughProxy()).total,after.total,'Web proxy must recover API routing after service restart');
assert.equal(after.total,before.total,'Messages must survive service restart');
assert.deepEqual(restored.map(x=>x.id).sort(),mappings.map(x=>x.id).sort(),'Mapping versions must survive restart');
for(let i=0;i<paths.length;i++){const restored=await read(paths[i]);assert.deepEqual(restored.map(x=>x.id).sort(),snapshots[i].map(x=>x.id).sort(),`${paths[i]} must survive restart`);}
if(workflow){const restored=await read(`/api/workflows/${workflow.id}/executions`);assert.deepEqual(restored.map(x=>x.id).sort(),executions.map(x=>x.id).sort(),'Workflow history must survive restart');}
assert.equal((await read('/api/operations/retention')).retentionDays,retention.retentionDays,'Retention settings must survive restart');
const file=await fetch(base+'/api/connectors/local-sftp-key/execute',{method:'POST',headers:{Authorization:`Bearer ${token}`,'Content-Type':'application/json'},body:JSON.stringify({operation:'download',fileName:'customers.csv'}),signal:AbortSignal.timeout(15000)});
assert.equal(file.status,200);assert.equal((await file.json()).statusCode,200,'Encrypted credentials/private key and host pin survive mock restart');
console.log(`PASS service-restart persistence: web proxy recovery, workflow/user/partner/schema/schedule/history/retention and encrypted SFTP credentials verified; ${after.total} messages and ${restored.length} immutable mapping versions retained.`);

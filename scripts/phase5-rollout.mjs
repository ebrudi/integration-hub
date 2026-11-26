import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {randomUUID,createHash,createDecipheriv,scryptSync} from 'node:crypto';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import {join,resolve,relative} from 'node:path';
import {root,command,inspect,seal} from './backup-lib.mjs';
assert.ok(process.argv.includes('--confirm-exclusive-main-rollout'),'Explicit root-coordinated main rollout acknowledgement required');
const directory=join(root,'artifacts','phase5','main-rollout-'+randomUUID().slice(0,8));mkdirSync(directory,{recursive:true});
const compose=(...args)=>command(['compose','-p','integrationhub','-f',join(root,'docker-compose.yml'),...args]);
const service=name=>inspect(compose('ps','-a','-q',name));
const before=Object.fromEntries(['postgres','rabbitmq','api','worker','web','erp-mock','protocol-mock'].map(name=>[name,service(name)]));
for(const c of Object.values(before))assert.equal(c.Config.Labels['com.docker.compose.project'],'integrationhub');
const broker=JSON.parse(readFileSync(join(root,'artifacts','phase5','broker-identity-before.json'),'utf8'));assert.equal(before.rabbitmq.Config.Hostname,broker.hostname);
const configured=JSON.parse(compose('config','--format','json'));assert.equal(configured.services.rabbitmq.hostname,broker.hostname,'Stable original broker hostname required');
const custody=JSON.parse(readFileSync(join(root,'artifacts','phase5','predeploy-backup-custody.json'),'utf8'));assert.equal(custody.scope,'Windows DPAPI CurrentUser');assert.equal(custody.entropy,'IntegrationHub.PhaseV.Predeploy');
const wrapped=resolve(custody.wrappedPassphrase);assert.ok(relative(root,wrapped).startsWith('artifacts'));
const ps=`Add-Type -AssemblyName System.Security; $b=[System.Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes('${wrapped.replaceAll("'","''")}'),[Text.Encoding]::UTF8.GetBytes('IntegrationHub.PhaseV.Predeploy'),[System.Security.Cryptography.DataProtectionScope]::CurrentUser); [Console]::OpenStandardOutput().Write($b,0,$b.Length)`;
const unwrapped=spawnSync('powershell.exe',['-NoProfile','-Command',ps],{cwd:root,timeout:20000,maxBuffer:4096,windowsHide:true});assert.equal(unwrapped.status,0,'Private local backup custody unwrap failed');const password=unwrapped.stdout.toString('utf8');unwrapped.stdout.fill(0);assert.ok(password.length>=24);
const volumeNames=c=>c.Mounts.filter(m=>m.Type==='volume').map(m=>m.Name).sort(),volumes=Object.fromEntries(Object.entries(before).map(([name,c])=>[name,volumeNames(c)]));
const pg=before.postgres.Id,sql=text=>command(['exec','-i',pg,'psql','-X','-A','-t','-v','ON_ERROR_STOP=1','-U','integrationhub','-d','integrationhub'],{input:text});
function authenticate(entry){const bytes=readFileSync(join(directory,entry.file));assert.equal(createHash('sha256').update(bytes).digest('hex'),entry.sha256);const key=scryptSync(password,Buffer.from(entry.salt,'hex'),32,{N:32768,r:8,p:1,maxmem:64*1024*1024});try{const d=createDecipheriv('aes-256-gcm',key,Buffer.from(entry.nonce,'hex'));d.setAAD(Buffer.from(entry.name));d.setAuthTag(Buffer.from(entry.tag,'hex'));return Buffer.concat([d.update(bytes),d.final()]);}finally{key.fill(0);}}
const countQuery=`SELECT json_build_object('messages',(SELECT count(*) FROM "Messages"),'mappings',(SELECT count(*) FROM "Mappings"),'users',(SELECT count(*) FROM "Users"),'partners',(SELECT count(*) FROM "Partners"),'workflows',(SELECT count(*) FROM "WorkflowDefinitions"),'executions',(SELECT count(*) FROM "WorkflowExecutions"),'schemas',(SELECT count(*) FROM "SchemaVersions"),'schedules',(SELECT count(*) FROM "Schedules"));`;
let quiesced=false;
try{
 compose('stop','--timeout','35','api','worker');quiesced=true;
 const counts=JSON.parse(sql(countQuery));
 const ledger=command(['exec',before['erp-mock'].Id,'python','-c',"import json,urllib.request;print(json.dumps(json.load(urllib.request.urlopen('http://localhost:8080/orders',timeout=5))))"],{binary:true});const records=JSON.parse(ledger.toString('utf8'));assert.ok(Array.isArray(records));
 const ledgerEntry=seal(ledger,password,'erp-ledger.json',directory);assert.deepEqual(JSON.parse(authenticate(ledgerEntry)),records);ledger.fill(0);
 compose('stop','--timeout','35','rabbitmq');
 const brokerVolume=volumes.rabbitmq;assert.equal(brokerVolume.length,1);assert.equal(brokerVolume[0],broker.volumes[0]);
 const helper=['--log-driver','none','--network','none','--read-only','--cap-drop','ALL','--security-opt','no-new-privileges:true','--memory','256m','--cpus','0.5','--mount','type=volume,source='+brokerVolume[0]+',target=/source,readonly','--entrypoint','python'];
 const owner=command(['run','--name','integrationhub-phase5-broker-stat-'+randomUUID().slice(0,8),'--user','0:0',...helper,before['protocol-mock'].Config.Image,'-c',"import os;s=os.stat('/source');print(str(s.st_uid)+':'+str(s.st_gid))"]);assert.match(owner,/^\d+:\d+$/);
 const tar=command(['run','--name','integrationhub-phase5-broker-backup-'+randomUUID().slice(0,8),'--user',owner,...helper,before['protocol-mock'].Config.Image,'-c',"import sys,tarfile; t=tarfile.open(fileobj=sys.stdout.buffer,mode='w|');t.add('/source',arcname='rabbitmq');t.close()"],{binary:true});
 const brokerEntry=seal(tar,password,'rabbitmq-state.tar',directory);const verified=authenticate(brokerEntry);assert.equal(createHash('sha256').update(verified).digest('hex'),createHash('sha256').update(tar).digest('hex'));verified.fill(0);tar.fill(0);
 const evidence={phase:'backed-up',at:new Date().toISOString(),counts,receiptCount:records.length,volumes,broker:{hostname:broker.hostname,node:broker.node},entries:[ledgerEntry,brokerEntry],custodyReference:'artifacts/phase5/predeploy-backup-custody.json'};writeFileSync(join(directory,'manifest.json'),JSON.stringify(evidence,null,2));console.log('PASS quiesced encrypted broker-volume and ERP-ledger backups authenticated; persistent volumes retained');
 compose('up','-d','--no-build','--pull','never','--wait','--wait-timeout','300');
 const after=Object.fromEntries(Object.keys(before).map(name=>[name,service(name)]));for(const [name,c] of Object.entries(after)){assert.deepEqual(volumeNames(c),volumes[name],name+' volume identities');assert.equal(c.State.Health?.Status,'healthy',name+' health');}
 assert.equal(after.rabbitmq.Config.Hostname,broker.hostname);const node=command(['exec',after.rabbitmq.Id,'rabbitmqctl','eval','node().']).replaceAll("'",'').replace(/\.$/,'').trim();assert.equal(node,broker.node);
 const restore="import json,sys,urllib.request\nfor receipt in json.load(sys.stdin):\n request=urllib.request.Request('http://localhost:8080/orders',data=json.dumps(receipt['payload']).encode(),headers={'Content-Type':'application/json','Idempotency-Key':receipt['receiptId']},method='POST')\n with urllib.request.urlopen(request,timeout=5) as response:\n  assert response.status in (200,201)\nprint('ERP_LEDGER_RESTORED')\n";
 command(['exec','-i',after['erp-mock'].Id,'python','-c',restore],{input:JSON.stringify(records)});
 const retained=JSON.parse(command(['exec',after['erp-mock'].Id,'python','-c',"import json,urllib.request;print(json.dumps(json.load(urllib.request.urlopen('http://localhost:8080/orders',timeout=5))))"]));
 const normalize=rows=>JSON.stringify(rows.sort((a,b)=>a.receiptId.localeCompare(b.receiptId)));assert.equal(normalize(retained),normalize(records),'Every prior ERP receipt and payload must survive recreation');
 const afterCounts=JSON.parse(command(['exec','-i',after.postgres.Id,'psql','-X','-A','-t','-v','ON_ERROR_STOP=1','-U','integrationhub','-d','integrationhub'],{input:countQuery}));assert.deepEqual(afterCounts,counts,'Pre-existing primary record counts retained');
 evidence.phase='verified';evidence.finishedAt=new Date().toISOString();evidence.afterCounts=afterCounts;evidence.afterImages=Object.fromEntries(Object.entries(after).map(([name,c])=>[name,c.Image]));writeFileSync(join(directory,'manifest.json'),JSON.stringify(evidence,null,2));console.log('PASS all seven patched main services healthy; exact volumes, broker hostname/node, primary counts and '+records.length+' ERP receipts preserved');console.log('Ignored rollout evidence: '+relative(root,directory));
}catch(error){console.error('Rollout stopped at a failed gate; backups and all volumes retained. Root must review service state before further changes.');throw error;}

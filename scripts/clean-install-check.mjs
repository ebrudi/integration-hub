import assert from 'node:assert/strict';
import {randomBytes,randomUUID} from 'node:crypto';
import {mkdirSync,writeFileSync} from 'node:fs';
import {join} from 'node:path';
import {spawnSync} from 'node:child_process';
import {root,docker,command,inspect} from './backup-lib.mjs';
const project='integrationhub-phase4-clean-'+randomUUID().slice(0,8),dir=join(root,'artifacts','clean-install',project);mkdirSync(dir,{recursive:true});
const env={...process.env,POSTGRES_PASSWORD:randomBytes(24).toString('hex'),RABBITMQ_PASSWORD:randomBytes(24).toString('hex'),JWT_KEY:randomBytes(48).toString('hex'),DEMO_PASSWORD:'Synthetic!'+randomBytes(18).toString('hex')};
const file=join(dir,'compose.json');let checks=0,started=false;const startedAt=Date.now();
function run(args,input){const p=spawnSync(docker,args,{cwd:root,env,encoding:'utf8',input,timeout:600000,maxBuffer:32*1024*1024,windowsHide:true});if(p.status!==0)throw Error('Scoped Docker operation failed: '+args[0]+'; configuration withheld.');return p.stdout.trim()}
function compose(...args){return run(['compose','-p',project,'-f',file,...args])}
function check(value,label){assert.ok(value,label);checks++;console.log('PASS '+label)}
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
try{
 const config=JSON.parse(run(['compose','-p','integrationhub','-f',join(root,'docker-compose.yml'),'config','--format','json']));config.name=project;
 for(const [name,service] of Object.entries(config.services)){delete service.build;service.image=JSON.parse(run(['image','inspect',service.image||'integrationhub-'+name]))[0].Id;delete service.container_name;delete service.ports;if(name==='api'||name==='web')service.ports=[{target:8080,published:'0',host_ip:'127.0.0.1',protocol:'tcp'}];}
 config.services.rabbitmq.hostname='rabbitmq';if(config.services.rabbitmq.environment?.RABBITMQ_NODENAME)config.services.rabbitmq.environment.RABBITMQ_NODENAME='rabbit@rabbitmq';
 config.services.api.environment.Retention__ExecutionEnabled='true';
 // A second stack shares this workstation; allow bounded startup grace without weakening endpoint checks.
 for(const service of Object.values(config.services)){service.healthcheck={...(service.healthcheck||{}),timeout:'10s',start_period:'40s',retries:24};}
 for(const [name,volume] of Object.entries(config.volumes||{})){delete volume.name;delete volume.external;}
 for(const network of Object.values(config.networks||{})){delete network.name;delete network.external;}
 // Resolved config contains only fresh synthetic credentials and remains ignored.
 writeFileSync(file,JSON.stringify(config,null,2),{mode:0o600});
 const resolved=JSON.parse(compose('config','--format','json'));
 assert.equal(resolved.name,project,'Resolved Compose project must match isolated fixture');
 for(const resource of [...Object.values(resolved.networks||{}),...Object.values(resolved.volumes||{})])assert.ok(!resource.external&&resource.name?.startsWith(project+'_'),'Resolved network/volume must belong to isolated project before startup');
 check(true,'Exact existing final patched image IDs pinned without rebuilds');
 started=true;compose('up','-d','--no-build','--wait','--wait-timeout','240');
 const ids=compose('ps','-q').split(/\r?\n/).filter(Boolean);check(ids.length===7&&ids.every(id=>inspect(id).State.Health?.Status==='healthy'),'All seven isolated fresh Compose services healthy');
 check(ids.every(id=>{const c=inspect(id);return c.Config.Labels['com.docker.compose.project']===project&&Object.keys(c.NetworkSettings.Networks).every(n=>n.startsWith(project+'_'))&&c.Mounts.filter(m=>m.Type==='volume').every(m=>m.Name.startsWith(project+'_'));}),'Every container network and persistent volume belongs exclusively to isolated project');
 const pg=compose('ps','-q','postgres');const sql=query=>run(['exec','-i',pg,'psql','-X','-A','-t','-v','ON_ERROR_STOP=1','-U','integrationhub','-d','integrationhub'],query);
 for(const table of ['__EFMigrationsHistory','__WorkflowMigrationsHistory','__OperationsMigrationsHistory']){const count=Number(sql('SELECT count(*) FROM "'+table+'";'));if(table==='__EFMigrationsHistory'){assert.equal(count,4);assert.equal(sql('SELECT count(*) FROM "__EFMigrationsHistory" WHERE "MigrationId"=\'20261126205204_WorkflowMonitoring\';'),'1');}check(count>0,'Fresh '+table+' migration history exists (hub requires four and canonical workflow monitoring ID)');}
 const port=JSON.parse(run(['inspect',compose('ps','-q','api')]))[0].NetworkSettings.Ports['8080/tcp'][0].HostPort,base='http://127.0.0.1:'+port;
 async function api(method,path,body,token,status=200){const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body),signal:AbortSignal.timeout(20000)});assert.equal(r.status,status,method+' '+path+' status');return r.headers.get('content-type')?.includes('json')?r.json():null;}
 const token=(await api('POST','/api/auth/login',{username:'admin',password:env.DEMO_PASSWORD})).token;check(!!token,'Fresh synthetic administrator authentication');
 const viewer=(await api('POST','/api/auth/login',{username:'viewer',password:env.DEMO_PASSWORD})).token;
 await api('POST','/api/operations/retention/preview',{batchLimit:20},viewer,403);check(true,'Viewer retention preview forbidden');
 await api('POST','/api/operations/retention/execute',{approvalToken:'invalid',confirmation:'ERASE APPROVED CONTENT'},viewer,403);check(true,'Viewer retention execution forbidden');
 check((await api('GET','/api/operations/retention/capabilities',undefined,token)).executionEnabled,'Retention enabled only in isolated fixture');
 // Stop this project's worker to keep a deliberately pending outbox record untouched.
 compose('stop','worker');
 const rows=[['Successful','old',true],['Failed','failed',true],['Pending','pending',true],['Successful','fresh',false],['Successful','outbox',true]].map(([status,kind,old])=>({id:randomUUID(),status,kind,old}));
 for(const r of rows)sql(`INSERT INTO "Messages" ("Id","CorrelationId","Source","Target","SourceFormat","TargetFormat","Status","CreatedAt","DurationMs","Attempts","Payload","IdempotencyKey","SendToErp","AsyncProcessing","DispatchGeneration") VALUES ('${r.id}','${r.id}','synthetic','synthetic','JSON','JSON','${r.status}',now()-interval '${r.old?90:0} days',0,0,'protected-${r.kind}','${r.id}',false,false,0);`);
 const old=rows[0],outbox=rows[4];sql(`INSERT INTO "Outbox" ("Id","MessageId","Generation","Attempt","Destination","CorrelationId","CreatedAt","PublishAttempts") VALUES ('${randomUUID()}','${outbox.id}',0,0,'process','synthetic',now(),0);`);
 const preview=await api('POST','/api/operations/retention/preview',{batchLimit:1},token);check(preview.dryRun&&preview.candidates.length===1&&preview.candidates[0].id===old.id,'Bounded preview selects only eligible old successful content');
 check(sql(`SELECT "Payload" FROM "Messages" WHERE "Id"='${old.id}';`)==='protected-old','Dry-run preserves content');
 const body={approvalToken:preview.approvalToken,confirmation:'ERASE APPROVED CONTENT'};const result=await api('POST','/api/operations/retention/execute',body,token);check(result.messagesErased===1,'Explicit approved retention erases selected synthetic content');
 await api('POST','/api/operations/retention/execute',body,token,409);check(true,'Consumed approval replay rejected');
 check(sql(`SELECT "IdempotencyKey" FROM "Messages" WHERE "Id"='${old.id}';`)===old.id,'Identity and idempotency key preserved');
 check(Number(sql(`SELECT count(*) FROM "Messages" WHERE "Id" IN (${rows.slice(1).map(r=>`'${r.id}'`).join(',')}) AND "Payload" LIKE 'protected-%';`))===4,'Failed pending fresh and unpublished-outbox content protected');
 check(Number(sql(`SELECT count(*) FROM "Audit" WHERE "Action"='RetentionApplied' AND "Resource"='${preview.planId}';`))===1,'Single committed retention audit preserved');
 compose('start','worker');
 for(const name of ['smoke.mjs','phase2-smoke.mjs','phase3-smoke.mjs']){const p=spawnSync(process.execPath,[join(root,'scripts',name)],{cwd:root,env:{...env,API_URL:base,COMPOSE_PROJECT_NAME:project,COMPOSE_FILE:file,DOCKER_EXE:docker},encoding:'utf8',timeout:240000,maxBuffer:8*1024*1024});writeFileSync(join(dir,name+'.log'),p.stdout+'\n'+p.stderr);check(p.status===0,name+' passes against fresh isolated stack');}
 console.log(`Clean-install checks passed: ${checks}; elapsed ${Date.now()-startedAt} ms. Project ${project}; fresh volumes retained, own services stopped. Logs: artifacts/clean-install/${project}`);
}finally{if(started){compose('stop','--timeout','35');console.log('Scoped fixture services stopped; persistent volumes retained.');}}

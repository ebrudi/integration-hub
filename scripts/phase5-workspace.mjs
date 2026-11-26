import assert from 'node:assert/strict';
import {randomBytes,randomUUID} from 'node:crypto';
import {mkdirSync,readFileSync,writeFileSync,lstatSync} from 'node:fs';
import {join,resolve,relative,isAbsolute} from 'node:path';
import {spawnSync} from 'node:child_process';
import {root,docker,inspect} from './backup-lib.mjs';
const base=join(root,'artifacts','phase5','workspaces'),args=process.argv.slice(2),mode=args[0],arg=k=>args.includes(k)?args[args.indexOf(k)+1]:undefined;
function run(arguments_,{env=process.env,input}={}){const r=spawnSync(docker,arguments_,{cwd:root,env,input,encoding:'utf8',timeout:360000,maxBuffer:16*1024*1024,windowsHide:true});if(r.status!==0)throw Error('Scoped Docker operation failed; configuration details withheld. Review task-owned service health.');return r.stdout.trim();}
function scopedFile(value){const path=resolve(value),rel=relative(base,path);assert.ok(rel&&!isAbsolute(rel)&&rel!=='..'&&!rel.startsWith('../')&&!rel.startsWith('..\\'),'Context must be under ignored phase5/workspaces');let current=root;for(const part of relative(root,path).split(/[\\/]/)){current=join(current,part);assert.ok(!lstatSync(current).isSymbolicLink(),'Context path must not follow symlinks/junctions');}return path;}
function compose(context,...arguments_){assert.match(context.project,/^integrationhub-phase5-qa-[a-f0-9]{8}$/);return run(['compose','-p',context.project,'-f',context.composeFile,...arguments_]);}
function ownership(context,ids){for(const id of ids){const c=inspect(id);assert.equal(c.Config.Labels['com.docker.compose.project'],context.project);assert.ok(Object.keys(c.NetworkSettings.Networks).every(n=>n.startsWith(context.project+'_')));assert.ok(c.Mounts.filter(m=>m.Type==='volume').every(m=>m.Name.startsWith(context.project+'_')));}}
if(mode==='verify'){
 const context=JSON.parse(readFileSync(scopedFile(arg('--context')),'utf8'));const ids=compose(context,'ps','-q').split(/\r?\n/).filter(Boolean);assert.equal(ids.length,7);ownership(context,ids);assert.ok(ids.every(id=>inspect(id).State.Health?.Status==='healthy'));
 const pg=compose(context,'ps','-q','postgres');const count=Number(run(['exec','-i',pg,'psql','-X','-A','-t','-v','ON_ERROR_STOP=1','-U','integrationhub','-d','integrationhub'],{input:'BEGIN READ ONLY;\nSELECT count(*) FROM "__EFMigrationsHistory";\nROLLBACK;'}).split(/\r?\n/).find(x=>/^\d+$/.test(x)));assert.equal(count,4,'Current four hub migrations required');console.log('PASS seven healthy exclusively owned workspace services and four hub migrations; read-only verification.');
}else if(mode==='stop'){
 const file=scopedFile(arg('--context'));const context=JSON.parse(readFileSync(file,'utf8'));const ids=compose(context,'ps','-a','-q').split(/\r?\n/).filter(Boolean);ownership(context,ids);compose(context,'stop','--timeout','35');context.state='stopped';context.stoppedAt=new Date().toISOString();writeFileSync(file,JSON.stringify(context,null,2),{mode:0o600});console.log('PASS only this isolated workspace stopped; containers and persistent volumes retained.');
}else{
 assert.equal(mode,'create','Use create --confirm-final-images, or stop --context <ignored-context>');assert.ok(args.includes('--confirm-final-images'),'Root must explicitly acknowledge final images before creating the workspace');
 const project='integrationhub-phase5-qa-'+randomUUID().slice(0,8),directory=join(base,project);mkdirSync(directory,{recursive:true});const composeFile=join(directory,'compose.json'),contextFile=join(directory,'context.json');
 const credentials={POSTGRES_PASSWORD:randomBytes(24).toString('hex'),RABBITMQ_PASSWORD:randomBytes(24).toString('hex'),JWT_KEY:randomBytes(48).toString('hex'),DEMO_PASSWORD:'Synthetic!'+randomBytes(18).toString('hex')},env={...process.env,...credentials};
 const config=JSON.parse(run(['compose','-p','integrationhub','-f',join(root,'docker-compose.yml'),'config','--format','json'],{env}));config.name=project;const images={};
 assert.deepEqual(Object.keys(config.services).sort(),['api','erp-mock','postgres','protocol-mock','rabbitmq','web','worker'].sort(),'Expected current seven-service architecture');
 for(const [name,service] of Object.entries(config.services)){
  const tag=service.image||'integrationhub-'+name;const image=JSON.parse(run(['image','inspect',tag]))[0];images[name]={source:tag,id:image.Id};service.image=image.Id;delete service.build;delete service.container_name;delete service.ports;delete service.hostname;
  assert.ok(!service.network_mode&&!service.volumes_from&&!service.privileged&&!service.pid,'Shared/host isolation bypass refused');assert.ok((service.volumes||[]).every(v=>v.type==='volume'),'Host bind mounts refused in synthetic workspace');
  if(name==='api'||name==='web')service.ports=[{target:8080,published:'0',host_ip:'127.0.0.1',protocol:'tcp'}];
  service.restart='no';service.healthcheck={...(service.healthcheck||{}),timeout:'10s',start_period:'40s',retries:24};
 }
 // Stable broker hostname is fixture-owned; no old project hostname/node identity is reused.
 config.services.rabbitmq.hostname='rabbitmq';
 if(config.services.rabbitmq.environment?.RABBITMQ_NODENAME)config.services.rabbitmq.environment.RABBITMQ_NODENAME='rabbit@rabbitmq';
 for(const name of ['api','worker']){config.services[name].environment.DOTNET_ENVIRONMENT='Development';config.services[name].environment.ASPNETCORE_ENVIRONMENT='Development';}
 config.services.api.environment.Retention__ExecutionEnabled=args.includes('--enable-retention')?'true':'false';
 for(const resource of [...Object.values(config.volumes||{}),...Object.values(config.networks||{})]){delete resource.name;delete resource.external;}
 writeFileSync(composeFile,JSON.stringify(config,null,2),{mode:0o600});
 const context={format:'IntegrationHub.PhaseV.SyntheticWorkspace.v1',project,composeFile,contextFile,state:'prepared',createdAt:new Date().toISOString(),images,credentials,environment:{COMPOSE_PROJECT_NAME:project,COMPOSE_FILE:composeFile,DEMO_PASSWORD:credentials.DEMO_PASSWORD,DOCKER_EXE:docker}};writeFileSync(contextFile,JSON.stringify(context,null,2),{mode:0o600});
 const resolved=JSON.parse(compose(context,'config','--format','json'));assert.equal(resolved.name,project);
 for(const resource of [...Object.values(resolved.networks||{}),...Object.values(resolved.volumes||{})])assert.ok(!resource.external&&resource.name?.startsWith(project+'_'),'Resolved foreign/external network or volume rejected BEFORE startup');
 let started=false;
 try{
  started=true;compose(context,'up','-d','--no-build','--pull','never','--wait','--wait-timeout','300');const ids=compose(context,'ps','-q').split(/\r?\n/).filter(Boolean);assert.equal(ids.length,7);ownership(context,ids);assert.ok(ids.every(id=>inspect(id).State.Health?.Status==='healthy'),'All seven fixture services must be healthy');
  function url(name){const c=inspect(compose(context,'ps','-q',name)),bindings=c.NetworkSettings.Ports['8080/tcp'];assert.equal(bindings.length,1);assert.equal(bindings[0].HostIp,'127.0.0.1');return 'http://127.0.0.1:'+bindings[0].HostPort;}
  context.apiUrl=url('api');context.webUrl=url('web');context.environment.API_URL=context.apiUrl;context.environment.BASE_URL=context.webUrl;context.state='running';context.readyAt=new Date().toISOString();writeFileSync(contextFile,JSON.stringify(context,null,2),{mode:0o600});
  console.log('PASS seven healthy services on unique guarded networks/volumes; exact current image IDs pinned; synthetic workspace remains RUNNING.');console.log('Ignored context: '+relative(root,contextFile));console.log('API: '+context.apiUrl+'; Web: '+context.webUrl);console.log('Credentials withheld; read context only in local test orchestration.');
 }catch(error){if(started){const ids=compose(context,'ps','-a','-q').split(/\r?\n/).filter(Boolean);ownership(context,ids);compose(context,'stop','--timeout','35');}context.state='failed-stopped';writeFileSync(contextFile,JSON.stringify(context,null,2),{mode:0o600});throw error;}
}

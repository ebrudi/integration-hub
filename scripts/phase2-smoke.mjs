import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const base=process.env.API_URL||'http://localhost:5180';
const password=process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local';
const suffix=crypto.randomUUID().replaceAll('-','').slice(0,12);
let checks=0;
function check(ok,label){assert.ok(ok,label);checks++;console.log('PASS '+label)}
async function request(method,path,body,token,status=200,rateLimitRetry=true){
 const r=await fetch(base+path,{method,headers:{...(token?{Authorization:'Bearer '+token}:{}),...(body===undefined?{}:{'Content-Type':'application/json'})},body:body===undefined?undefined:JSON.stringify(body),signal:AbortSignal.timeout(30000)});
 if(r.status===429&&path==='/api/auth/login'&&rateLimitRetry&&status!==429){
  await r.text();console.log('WAIT authentication rate-limit window; server policy remains enabled.');
  await new Promise(resolve=>setTimeout(resolve,61000));
  return request(method,path,body,token,status,false);
 }
 const text=await r.text();assert.equal(r.status,status,`${method} ${path}: expected${status}, got${r.status}: ${text.slice(0,1000)}`);
 return text&&r.headers.get('content-type')?.includes('json')?JSON.parse(text):text;
}
const login=async(name,pwd=password,status=200)=>request('POST','/api/auth/login',{username:name,password:pwd},undefined,status);
const admin=(await login('admin')).token,operator=(await login('operator')).token,viewer=(await login('viewer')).token;
const read=(path,token=admin)=>request('GET',path,undefined,token);
const post=(path,body,token=admin,status=200)=>request('POST',path,body,token,status);
const sample=path=>new TextDecoder().decode(readFileSync(root+path));
const mapping=await post('/api/mappings',{name:'PhaseII mapping '+suffix,rules:[{source:'Order.OrderId',target:'orderId',operation:'copy',required:true}]});
const graph={name:'PhaseII workflow '+suffix,nodes:[{id:'start',type:'Start'},{id:'receive',type:'ReceiveMessage',config:{sourceFormat:'XML'}},{id:'validate',type:'Validate',config:{requiredPaths:'Order.OrderId'}},{id:'mapping',type:'Mapping',config:{mappingId:mapping.id}},{id:'send',type:'Send',config:{connection:'local-erp-orders',method:'POST'}},{id:'end',type:'End'}],edges:[{from:'start',to:'receive'},{from:'receive',to:'validate'},{from:'validate',to:'mapping'},{from:'mapping',to:'send'},{from:'send',to:'end'}]};
const validation=await post('/api/workflows/validate',graph);check(validation.valid,'Workflow DAG and immutable mapping reference validate');
const workflow=await post('/api/workflows',graph),version2=await post('/api/workflows',graph);check(workflow.version===1&&version2.version===2&&workflow.id!==version2.id,'Workflow versions are immutable');
const run=await post(`/api/workflows/${workflow.id}/run`,{payload:sample('samples/xml/order.xml'),sourceFormat:'XML'},operator);
check(run.status==='Completed'&&run.results.length===6&&run.results.every(x=>x.status==='Completed'),'All six workflow nodes actually execute including mapping and ERP send');
check(JSON.parse(run.output).orderId==='DEMO-1001','Workflow output derives from actual XML mapping');
const history=await read(`/api/workflows/${workflow.id}/executions`);check(history.some(x=>x.id===run.id),'Workflow execution history persisted');
const detail=await read('/api/workflow-executions/'+run.id);check(detail.results.some(x=>x.type==='Send'&&x.attempts===1),'Per-node attempt and duration history available');
await request('GET','/api/workflow-executions/'+run.id,undefined,viewer,403);check(true,'Viewer cannot read workflow payload history');
await post('/api/workflows',graph,viewer,403);await post(`/api/workflows/${workflow.id}/run`,{payload:'{}',sourceFormat:'JSON'},viewer,403);check(true,'Viewer cannot save or run workflows');
const cyclic=structuredClone(graph);cyclic.edges.push({from:'send',to:'receive'});const invalid=await post('/api/workflows/validate',cyclic);check(!invalid.valid&&invalid.errors.some(x=>x.code==='cycle'),'Cycles rejected before execution');
const ssrf=structuredClone(graph);ssrf.nodes.find(x=>x.id==='send').config.url='http://169.254.169.254/';await post('/api/workflows',ssrf,admin,400);check(true,'Arbitrary URL/credential configuration rejected');
for(const path of ['samples/edi/orders-d96a.edi','samples/edi/purchase-order-850-004010.edi']){
 const parsed=await post('/api/edi/parse',{payload:sample(path),outputFormat:'JSON'},operator);
 const serialized=await post('/api/edi/serialize',{document:parsed.document},operator);
 const replay=await post('/api/edi/parse',{payload:serialized.payload,outputFormat:'XML'},operator);
 check(parsed.document.segments.length===replay.document.segments.length&&replay.output.startsWith('<'),'Scoped EDI parse/serialize/XML roundtrip '+parsed.document.profile);
}
await post('/api/edi/parse',{payload:sample('samples/edi/orders-d96a.edi').replace('UNT+9+1','UNT+999+1'),outputFormat:'JSON'},operator,400);check(true,'EDI invalid envelope counts rejected');
const profiles=await read('/api/connections');check(profiles.length===2&&profiles.every(x=>x.editable===false),'Only actual configured local mock connection profiles exposed');
check((await post('/api/connections/local-erp-health/test',{})).success,'Configured local HTTP connection test reaches mock');
await post('/api/connections/metadata-service/test',{},admin,400);await post('/api/connections/local-erp-health/test',{},viewer,403);check(true,'Unknown connection destination and Viewer connection tests denied');
const partner=await post('/api/partners',{code:'QA-'+suffix,name:'Synthetic PhaseII partner',email:'qa@example.invalid',isActive:true,messageTypes:'XML,JSON',mappingId:mapping.id,workflowId:workflow.id,connectionProfile:'local-erp-orders'});
const pdetails=await read(`/api/partners/${partner.id}/details`);check(pdetails.mapping.id===mapping.id&&pdetails.workflow.id===workflow.id,'Partner associations resolve immutable mapping and workflow');
async function waitMessage(id,status,deadline=65000){const until=Date.now()+deadline;while(Date.now()<until){const m=await read('/api/messages/'+id);if(m.status===status)return m;if(m.status==='DeadLettered'&&status==='Successful')throw Error('Unexpected DLQ '+id);await new Promise(resolve=>setTimeout(resolve,2000))}throw Error('Message status timeout '+id+' '+status)}
const asyncBody={source:'PhaseII async',target:partner.code,sourceFormat:'XML',targetFormat:'JSON',payload:sample('samples/xml/order.xml'),sendToErp:true,asyncProcessing:true,idempotencyKey:'async-'+suffix};
const asyncMessage=await post('/api/messages',asyncBody,operator,202);const completed=await waitMessage(asyncMessage.id,'Successful');check(completed.asyncProcessing&&completed.attempts===1&&JSON.parse(completed.output).orderId==='DEMO-1001','RabbitMQ async path applies partner mapping and delivers to ERP');
const duplicate=await post('/api/messages',asyncBody,operator);check(duplicate.id===asyncMessage.id,'Async duplicate key does not create new work');
const stats=await read(`/api/partners/${partner.id}/details`);check(stats.stats.total===1&&stats.stats.successful===1&&stats.history[0].payload===null,'Partner statistics/history use real messages without bulk payloads');
const update={code:partner.code,name:'Updated synthetic partner',email:partner.email,isActive:false,messageTypes:partner.messageTypes,mappingId:mapping.id,workflowId:workflow.id,connectionProfile:'local-erp-orders'};
await post(`/api/partners/${partner.id}/update`,update);await post('/api/messages',{...asyncBody,idempotencyKey:'inactive-'+suffix},operator,409);check(true,'Inactive partner blocks new messages');
await post(`/api/partners/${partner.id}/update`,{...update,isActive:true});
await post(`/api/partners/${partner.id}/update`,{...update,isActive:true,code:'RENAMED-'+suffix},admin,409);check(true,'History-bearing partner code cannot silently orphan history');
const sensitive=await post('/api/messages',{source:'Mask QA',target:'Internal',sourceFormat:'JSON',targetFormat:'JSON',payload:'{"\\u0070assword":"synthetic-private","email":"private@example.invalid","safe":42}'},operator);
check(sensitive.payloadMasked&&!sensitive.payload.includes('synthetic-private')&&!sensitive.output.includes('private@example.invalid'),'Escaped JSON keys and contact fields masked by default');
const restricted=await read('/api/messages/'+sensitive.id,viewer);check(restricted.payload===null&&restricted.output===null&&!restricted.payloadAccess,'Viewer cannot inspect payloads');
await request('GET',`/api/messages/${sensitive.id}/payload`,undefined,operator,403);
const raw=await read(`/api/messages/${sensitive.id}/payload`);check(raw.payload.includes('synthetic-private')&&!raw.payloadMasked,'Write-role explicit raw reveal returns actual payload');
check((await read('/api/audit')).some(x=>x.action==='PayloadReveal'&&x.resource===sensitive.id),'Raw reveal is audited');
const users=await read('/api/users');check(users.some(x=>x.username==='admin'&&x.isDevelopmentDemo)&&!JSON.stringify(users).includes('passwordHash'),'Admin user listing marks demo accounts and excludes hashes');
await request('GET','/api/users',undefined,viewer,403);check(true,'User administration is server-role protected');
const newPassword='Synthetic!'+crypto.randomUUID(),nextPassword='Rotated!'+crypto.randomUUID(),username='phase2-'+suffix;
const user=await post('/api/users',{username,password:newPassword,role:'Viewer'},admin,201);let userToken=(await login(username,newPassword)).token;
await post(`/api/users/${user.id}/update`,{role:'Operator',isActive:true});await request('GET','/api/dashboard',undefined,userToken,401);check(true,'Role update immediately revokes old JWT');
userToken=(await login(username,newPassword)).token;await post(`/api/users/${user.id}/update`,{role:'Operator',isActive:false});await request('GET','/api/dashboard',undefined,userToken,401);await login(username,newPassword,401);check(true,'Deactivation revokes tokens and prevents login');
await post(`/api/users/${user.id}/password`,{password:nextPassword});await post(`/api/users/${user.id}/update`,{role:'Viewer',isActive:true});await login(username,newPassword,401);const finalLogin=await login(username,nextPassword);check(finalLogin.role==='Viewer','Password reset uses new credential without default password');
const own=users.find(x=>x.username==='admin');await post(`/api/users/${own.id}/update`,{role:'Viewer',isActive:true},admin,409);check(true,'Administrator cannot demote own account');
const bad=await post('/api/messages',{source:'PhaseII retry',target:'ERP schema rejection',sourceFormat:'JSON',targetFormat:'JSON',payload:'42',sendToErp:true,asyncProcessing:true,idempotencyKey:'dead-'+suffix},operator,202);
const dead=await waitMessage(bad.id,'DeadLettered',75000);check(dead.attempts===3&&dead.history.some(x=>x.status==='DeadLettered'),'Actual ERP rejection retries then reaches DLQ after three attempts');
await post(`/api/messages/${bad.id}/reprocess`,{payload:'{"corrected":true,"synthetic":true}'},operator,202);const recovered=await waitMessage(bad.id,'Successful');check(recovered.dispatchGeneration===dead.dispatchGeneration+1&&recovered.attempts===1,'Operator reprocesses corrected DLQ message with fresh generation');
check(recovered.history.every((event,index)=>index===0||Date.parse(recovered.history[index-1].at)<=Date.parse(event.at))&&recovered.history.at(-1).status==='Successful','Recovered message timeline is chronological and ends in its actual successful state');
const queues=await read('/api/queues');check(queues.available&&queues.queues.length===4,'Live RabbitMQ queue monitoring reads all four queues');
await post(`/api/users/${user.id}/update`,{role:'Viewer',isActive:false});
console.log(`Phase II smoke: ${checks} checks passed. Workflow=${workflow.id}; message=${asyncMessage.id}`);

import assert from 'node:assert/strict';
const base=process.env.API_URL||'http://localhost:5180',password=process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local';
const suffix=crypto.randomUUID().slice(0,8);let checks=0;
function check(ok,label){assert.ok(ok,label);checks++;console.log('PASS '+label)}
async function req(method,path,body,token,status=200,retry=true){
 const r=await fetch(base+path,{method,headers:{...(token?{Authorization:`Bearer ${token}`} : {}),...(body===undefined?{}:{'Content-Type':'application/json'})},body:body===undefined?undefined:JSON.stringify(body),signal:AbortSignal.timeout(35000)});
 if(r.status===429&&retry){await r.text();console.log('WAIT real rate-limit window');await new Promise(resolve=>setTimeout(resolve,61000));return req(method,path,body,token,status,false)}
 const text=await r.text();assert.equal(r.status,status,`${method} ${path}: ${r.status}, ${text.slice(0,500)}`);return text&&r.headers.get('content-type')?.includes('json')?JSON.parse(text):text;
}
const admin=(await req('POST','/api/auth/login',{username:'admin',password})).token;
const viewer=(await req('POST','/api/auth/login',{username:'viewer',password})).token;
const get=p=>req('GET',p,undefined,admin),post=(p,b,status=200)=>req('POST',p,b,admin,status);
async function waitState(id,status,generation){const end=Date.now()+15000;do{const message=await get(`/api/messages/${id}`);if(message.status===status&&(generation===undefined||message.dispatchGeneration===generation))return message;await new Promise(resolve=>setTimeout(resolve,500))}while(Date.now()<end);throw new Error(`Message did not reach ${status} generation ${generation}`)}
const execute=(id,body)=>post(`/api/connectors/${id}/execute`,body);
const profiles=await get('/api/connectors');check(profiles.length===6,'Six actual local protocol profiles available');
for(const operation of ['GET','POST','PUT','PATCH','DELETE']){
 const r=await execute('local-http',{operation,body:'{"synthetic":true}',query:{source:'phase3'},headers:{'X-Correlation-ID':suffix}});
 check(r.statusCode===200&&JSON.parse(r.body).method===operation,`HTTP ${operation} reaches authenticated local mock`);
}
for(const id of ['local-soap11','local-soap12']){
 const wsdl=await get(`/api/connectors/${id}/wsdl`);check(wsdl.operations.some(x=>x.name==='Echo'),'Self-contained WSDL operations inspected '+id);
 const ok=await execute(id,{operation:'Echo',body:'Synthetic SOAP '+suffix});check(ok.statusCode===200&&ok.format==='XML'&&ok.body.includes(suffix),'Actual SOAP request/response '+id);
 const fault=await execute(id,{operation:'Fault',body:'Synthetic fault'});check(fault.fault&&fault.statusCode===500,'SOAP Fault parsed '+id);
}
const csv='id,name\nC01,Synthetic Ada\nC02,Synthetic Deniz',file=`phase3-${suffix}.csv`;
for(const id of ['local-ftp','local-sftp','local-sftp-key']){
 await execute(id,{operation:'upload',fileName:file,body:csv});
 const list=await execute(id,{operation:'list',pattern:file});const downloaded=await execute(id,{operation:'download',fileName:file});
 check(list.files.some(x=>x.name===file)&&downloaded.body===csv&&downloaded.format==='CSV','Upload/list/filter/download '+id);
}
await post('/api/connectors/local-sftp/execute',{operation:'download',fileName:'../private'},400);check(true,'Traversal rejected before any file operation');
await post('/api/connectors/local-http/execute',{operation:'GET',headers:{Authorization:'synthetic'}},400);check(true,'User authentication header injection rejected');
const hidden=await execute('local-http',{operation:'POST',body:'{"password":"synthetic-sensitive-value"}'});check(!hidden.body.includes('synthetic-sensitive-value'),'Nested echoed sensitive payload is masked');
const xml='<?xml version="1.0" encoding="UTF-8"?><o:Order xmlns:o="urn:synthetic:order" o:id="A"><o:Line/>before<![CDATA[<&>]]><o:Line>ürün</o:Line>after</o:Order>';
const parsed=await post('/api/xml/parse',{payload:xml});const serialized=await post('/api/xml/serialize',{document:parsed.document});
check(serialized.xml.includes('xmlns:o="urn:synthetic:order"')&&serialized.xml.includes('o:id="A"')&&serialized.xml.includes('<![CDATA[<&>]]>')&&serialized.xml.includes('ürün'),'Namespace/prefix/attribute/mixed/Unicode XML infoset roundtrip');
await post('/api/xml/parse',{payload:'<!DOCTYPE x [<!ENTITY e SYSTEM "file:///etc/passwd">]><x>&e;</x>'},400);check(true,'XML external entities rejected');
const examples=await get('/api/edi/examples');check(examples.length===8,'All eight declared synthetic EDI profiles have fixtures');
for(const example of examples){const r=await post('/api/edi/parse',{payload:example.payload,outputFormat:'XML'});const back=await post('/api/edi/serialize',{document:r.document});const again=await post('/api/edi/parse',{payload:back.payload});check(again.document.profile===example.profile&&r.output.startsWith('<'),'EDI parse/XML/validated serialize '+example.profile)}
const schema='{"type":"object","required":["id"],"properties":{"id":{"type":"string"}},"additionalProperties":false}';
const schema1=await post('/api/schemas',{name:'Phase III schema '+suffix,kind:'JSON',definition:schema});const schema2=await post('/api/schemas',{name:schema1.name,kind:'JSON',definition:schema});check(schema1.version===1&&schema2.version===2,'Immutable schema version history');
check((await post('/api/schemas/validate',{kind:'JSON',definition:schema,payload:'{"id":"A"}'})).valid&&!(await post('/api/schemas/validate',{kind:'JSON',definition:schema,payload:'{"other":1}'})).valid,'JSON Schema subset validates actual required fields/types');
check(!(await post('/api/schemas/validate',{kind:'XSD',definition:'<xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"><xs:import schemaLocation="http://example.invalid/schema"/></xs:schema>',payload:'<x/>'})).valid,'Schema imports prohibited without network access');
function graph(name,middle){const nodes=[{id:'start',type:'Start'},...middle,{id:'end',type:'End'}];return{name:'Phase III '+name+' '+suffix,nodes,edges:nodes.slice(1).map((n,i)=>({from:nodes[i].id,to:n.id}))}}
const validatedFlow=await post('/api/workflows',graph('Schema validated',[{id:'validate',type:'Validate',config:{schemaId:schema2.id}}]));
const validRun=await post(`/api/workflows/${validatedFlow.id}/run`,{payload:'{"id":"A"}',sourceFormat:'JSON'}),invalidRun=await post(`/api/workflows/${validatedFlow.id}/run`,{payload:'{}',sourceFormat:'JSON'});
check(validRun.status==='Completed'&&invalidRun.status==='Failed','Immutable registry schema controls actual workflow execution');
const retryFlow=await post('/api/workflows',graph('Protocol retry',[{id:'retry',type:'Retry',config:{maxAttempts:'3'}},{id:'http',type:'HttpRequest',config:{connection:'local-http',operation:'GET',query:'{"status":"503"}'}}]));
const retryRun=await post(`/api/workflows/${retryFlow.id}/run`,{payload:'{}',sourceFormat:'JSON'});check(retryRun.status==='Failed'&&retryRun.results.find(x=>x.nodeId==='http').attempts===3,'Workflow Retry node makes three actual protocol attempts with per-node evidence');
const wrongProfile=await post('/api/workflows/validate',graph('Invalid SOAP operation',[{id:'soap',type:'HttpRequest',config:{connection:'local-soap11',operation:'GET'}}]));check(!wrongProfile.valid&&wrongProfile.errors.some(x=>x.nodeId==='soap'),'Incompatible profile operation rejected before workflow save/execution');
const fileFlow=await post('/api/workflows',graph('SFTP',[{id:'file',type:'HttpRequest',config:{connection:'local-sftp-key',operation:'download',fileName:file}},{id:'transform',type:'Transform',config:{targetFormat:'JSON'}}]));
const fileRun=await post(`/api/workflows/${fileFlow.id}/run`,{payload:'{}',sourceFormat:'JSON'});check(fileRun.status==='Completed'&&JSON.parse(fileRun.output)[0].id==='C01','Demo C: real pinned SFTP CSV to workflow transformation JSON');
const soapMap=await post('/api/mappings',{name:'SOAP mapped '+suffix,rules:[{source:'EchoResponse.message',target:'response',operation:'copy',required:true}]});
const soapFlow=await post('/api/workflows',graph('SOAP',[{id:'soap',type:'HttpRequest',config:{connection:'local-soap12',operation:'Echo'}},{id:'mapping',type:'Mapping',config:{mappingId:soapMap.id}}]));
const soapPayload=JSON.stringify({synthetic:'SOAP mapping'});
const soapRun=await post(`/api/workflows/${soapFlow.id}/run`,{payload:soapPayload,sourceFormat:'JSON'});check(soapRun.status==='Completed'&&JSON.parse(soapRun.output).response===soapPayload,'Demo F: SOAP response mapped to JSON by actual workflow');
const ediMap=await post('/api/mappings',{name:'EDI mapped '+suffix,rules:[{source:'profile',target:'profile',operation:'copy',required:true},{source:'segments.2.elements.1.0',target:'orderId',operation:'copy',required:true}]});
const ediFlow=await post('/api/workflows',graph('EDI',[{id:'parse',type:'Transform',config:{targetFormat:'JSON'}},{id:'mapping',type:'Mapping',config:{mappingId:ediMap.id}},{id:'send',type:'Send',config:{connection:'local-erp-orders',method:'POST'}}]));
const ediRun=await post(`/api/workflows/${ediFlow.id}/run`,{payload:examples.find(x=>x.profile.startsWith('ORDERS-')).payload,sourceFormat:'EDIFACT'});check(ediRun.status==='Completed'&&JSON.parse(ediRun.output).orderId==='DEMO-1001','Demo B: ORDERS parsing/mapping/ERP delivery through real workflow');
for(const path of ['/api/schemas','/api/schedules','/api/operations/reprocess']) await req('POST',path,path.endsWith('reprocess')?{ids:[crypto.randomUUID()]}:{},viewer,403);
check(true,'Viewer cannot mutate schemas, schedules or batch reprocessing');
await post('/api/operations/reprocess',{ids:Array.from({length:21},()=>crypto.randomUUID())},400);const batch=await post('/api/operations/reprocess',{ids:[crypto.randomUUID()]});check(batch.items[0].status==='Missing','Batch limits and per-item results enforced');
const failedMessage=await post('/api/messages',{source:'PhaseIII batch '+suffix,target:'Synthetic rejection',sourceFormat:'JSON',targetFormat:'JSON',payload:'42',asyncProcessing:true,sendToErp:true,idempotencyKey:'batch-'+suffix},202);
const failed=await waitState(failedMessage.id,'Failed');const replay=await post('/api/operations/reprocess',{ids:[failedMessage.id]});check(replay.items[0].status==='Queued','Authorized batch actually enqueues a failed asynchronous message');
await waitState(failedMessage.id,'Failed',failed.dispatchGeneration+1);
await post(`/api/messages/${failedMessage.id}/reprocess`,{payload:'{"corrected":true,"synthetic":true}'},202);const recovered=await waitState(failedMessage.id,'Successful',failed.dispatchGeneration+2);check(recovered.attempts===1,'Corrected replay succeeds with stale retry generations suppressed');
const retention=await get('/api/operations/retention');await post('/api/operations/retention',{retentionDays:retention.retentionDays});check(retention.mode==='PreviewOnly','Retention settings persist with explicit no-deletion preview');
const schedule=await post('/api/schedules',{name:'Phase III scheduled SFTP '+suffix,workflowId:fileFlow.id,kind:'Interval',expression:'60',timezone:'UTC',isEnabled:false,payload:'{}',sourceFormat:'JSON'});
const triggered=await post(`/api/schedules/${schedule.id}/trigger`,{});check(triggered.status==='Completed'&&triggered.executionId,'Manual schedule trigger uses real workflow and records execution ID');
try{
 await post(`/api/schedules/${schedule.id}/toggle`,{isEnabled:true});const started=Date.now();let runs=[];
 do{await new Promise(resolve=>setTimeout(resolve,5000));runs=await get(`/api/schedules/${schedule.id}/runs`)}while(runs.length<2&&Date.now()-started<85000);
 check(runs.length>=2&&runs[0].status==='Completed','Demo E: real 60-second scheduled workflow fires automatically');
}finally{await post(`/api/schedules/${schedule.id}/toggle`,{isEnabled:false})}
const audit=await get('/api/audit?search=ScheduleRun&limit=20');check(audit.some(x=>x.resource===triggered.id),'Server-side audit search returns actual scheduled operation');
console.log(`Phase III smoke: ${checks} checks passed. All integrations used local synthetic mocks.`);

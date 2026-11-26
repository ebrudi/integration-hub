import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const base=process.env.API_URL||'http://localhost:5180';
const password=process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local';
let checks=0;
function check(value,message){assert.ok(value,message);checks++;console.log(`PASS ${message}`);}
async function api(method,path,body,token,status=200){
 const response=await fetch(base+path,{method,headers:{...(body!==undefined?{'Content-Type':'application/json'}:{}),...(token?{Authorization:`Bearer ${token}`}:{})},body:body===undefined?undefined:JSON.stringify(body),signal:AbortSignal.timeout(20000)});
 assert.equal(response.status,status,`${method} ${path}: ${response.status} ${await response.clone().text()}`);
 if(status>=400)return;
 return response.json();
}
const health=await api('GET','/health');check(health.status==='Healthy','API/PostgreSQL readiness');
await api('GET','/api/dashboard',undefined,undefined,401);check(true,'Unauthenticated dashboard rejected');
await api('POST','/api/auth/login',{username:'admin',password:'incorrect'},undefined,401);check(true,'Incorrect password rejected');
const login=await api('POST','/api/auth/login',{username:'admin',password});const token=login.token;check(login.role==='Admin','Development admin login');
await api('POST','/api/mappings',{name:'Null rules',rules:null},token,400);check(true,'Null mapping rules rejected');
await api('POST','/api/mappings',{name:'Null rule entry',rules:[null]},token,400);check(true,'Null mapping entry rejected');
await api('POST','/api/mappings/preview',{payload:'{"amount":"999999999999999999999999999999999999999999"}',sourceFormat:'JSON',rules:[{source:'amount',target:'total',operation:'number'}]},token,400);check(true,'Decimal overflow returns validation error');
await api('POST','/api/mappings/preview',{payload:'{}',sourceFormat:'JSON',rules:[{target:'x',operation:'eval'}]},token,400);check(true,'Executable rule rejected');
const viewer=await api('POST','/api/auth/login',{username:'viewer',password});
await api('POST','/api/messages',{source:'test',target:'test',sourceFormat:'JSON',targetFormat:'XML',payload:'{}'},viewer.token,403);check(true,'Viewer mutation rejected');
const before=await api('GET','/api/dashboard',undefined,token);
const key='smoke-'+crypto.randomUUID();
const send=body=>api('POST','/api/messages',body,token);
const xml=readFileSync(resolve(root,'samples/xml/order.xml'),'utf8');
const orderBody={source:'Synthetic supplier',target:'Local ERP',sourceFormat:'XML',targetFormat:'JSON',payload:xml,idempotencyKey:key,sendToErp:true};
const order=await send(orderBody);check(order.status==='Successful','XML to JSON and local ERP delivery');
const duplicate=await send(orderBody);check(duplicate.id===order.id,'Duplicate message key reuses durable ID');
const csv=await send({source:'Synthetic CRM',target:'Customers',sourceFormat:'CSV',targetFormat:'JSON',payload:readFileSync(resolve(root,'samples/csv/customers.csv'),'utf8')});
check(csv.status==='Successful'&&JSON.parse(csv.output).length===3,'Quoted Unicode CSV produces three JSON customers');
const product=await send({source:'Synthetic PIM',target:'Catalog',sourceFormat:'JSON',targetFormat:'XML',payload:readFileSync(resolve(root,'samples/json/products.json'),'utf8')});
check(product.status==='Successful'&&product.output.includes('<Root>'),'JSON products to XML');
const failed=await send({source:'Malformed demo',target:'Error queue',sourceFormat:'XML',targetFormat:'JSON',payload:'<invalid>'});check(failed.status==='Failed','Malformed XML failure persisted');
const retry=await api('POST',`/api/messages/${failed.id}/retry`,{payload:'<Corrected><Id>DEMO-REPAIRED</Id></Corrected>'},token);
check(retry.status==='Successful'&&retry.attempts===2,'Corrected retry succeeds on attempt two');
const rules=[{source:'Order.Id',target:'erp.orderId',operation:'copy',required:true},{source:null,target:'erp.currency',operation:'constant',value:'TRY',required:true}];
const preview=await api('POST','/api/mappings/preview',{payload:'{"Order":{"Id":"SYN-42"}}',sourceFormat:'JSON',rules},token);
const mapped=JSON.parse(preview.output);check(mapped.erp.orderId==='SYN-42'&&mapped.erp.currency==='TRY','Constrained nested mapping preview');
const mapping=await api('POST','/api/mappings',{name:key,rules},token);const mapping2=await api('POST','/api/mappings',{name:key,rules},token);
check(mapping.version===1&&mapping2.version===2&&mapping.id!==mapping2.id,'Immutable persisted mapping versions');
const mappedMessage=await send({source:'Mapping source',target:'Mapping target',sourceFormat:'JSON',targetFormat:'JSON',payload:'{"Order":{"Id":"SYN-42"}}',mappingId:mapping.id});check(mappedMessage.status==='Successful','Saved mapping executes in message processing');
const extendedInput=JSON.stringify({order:{id:'SYN-42',createdAt:'2026-11-26T10:30:00Z',total:'25.50',active:'true',status:'ready'}});
const extendedRules=[
 {source:'order.createdAt',target:'date',operation:'date',value:'yyyyMMdd'},
 {source:'order.total',target:'sum',operation:'add',value:'10'},
 {source:'order.total',target:'product',operation:'multiply',value:'2'},
 {source:'order.active',target:'active',operation:'boolean'},
 {source:'order.status',target:'route',operation:'conditional',value:'{"equals":"ready","then":"send","else":"hold"}'},
 {source:'order.id,order.status',target:'label',operation:'concat',value:'/'}
];
const extended=JSON.parse((await api('POST','/api/mappings/preview',{payload:extendedInput,sourceFormat:'JSON',rules:extendedRules},token)).output);
check(extended.date==='20261126','Allowlisted date formatting');
check(extended.sum===35.5&&extended.product===51,'Invariant bounded decimal arithmetic');
check(extended.active===true,'Boolean conversion produces typed output');
check(extended.route==='send'&&extended.label==='SYN-42/ready','Declarative condition and multi-source concatenation');
const extendedMapping=await api('POST','/api/mappings',{name:'Advanced '+key,rules:extendedRules},token);
check(extendedMapping.version===1,'Data-dependent mapping configuration saves without sample payload');
const extendedMessage=await send({source:'Advanced mapping source',target:'Advanced mapping target',sourceFormat:'JSON',targetFormat:'JSON',payload:extendedInput,mappingId:extendedMapping.id});
check(extendedMessage.status==='Successful'&&JSON.parse(extendedMessage.output).route==='send','Saved advanced rules execute through durable message processing');
await api('POST','/api/mappings',{name:'Disallowed format',rules:[{source:'order.createdAt',target:'date',operation:'date',value:'arbitrary-format'}]},token,400);check(true,'Unsupported date configuration rejected before save');
const xxe=await send({source:'Security fixture',target:'Reject',sourceFormat:'XML',targetFormat:'JSON',payload:'<!DOCTYPE foo [<!ENTITY xxe SYSTEM "file:///etc/passwd">]><foo>&xxe;</foo>'});check(xxe.status==='Failed'&&!xxe.output?.includes('root:'),'DTD and XXE rejected');
const detail=await api('GET',`/api/messages/${failed.id}`,undefined,token);check(detail.history.length>=5,'Processing and retry history persisted');
const list=await api('GET','/api/messages?page=1&pageSize=2&status=Successful',undefined,token);check(list.items.length<=2&&list.total>0,'Monitor filters and pagination');
const after=await api('GET','/api/dashboard',undefined,token);check(after.total>=before.total+7&&after.daily.length===7,'Dashboard reflects stored messages');
const audit=await api('GET','/api/audit',undefined,token);check(audit.length>0,'Admin audit records');
const docker=process.env.DOCKER_EXE||(process.platform==='win32'?'C:\\Program Files\\Docker\\Docker\\resources\\bin\\docker.exe':'docker');
const receipt=spawnSync(docker,['compose','exec','-T','erp-mock','python','-'],{cwd:root,encoding:'utf8',input:"import json,urllib.request\ndata=json.load(urllib.request.urlopen('http://localhost:8080/orders'))\nprint(json.dumps([x['receiptId'] for x in data]))\n"});
assert.equal(receipt.status,0,receipt.stderr);check(JSON.parse(receipt.stdout).includes(order.id),'ERP receipt matches durable message ID');
console.log(`Authenticated smoke: ${checks} checks passed.`);

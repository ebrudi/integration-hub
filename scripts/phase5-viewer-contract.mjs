import assert from 'node:assert/strict';
const id=process.argv[2];assert.match(id||'',/^[a-f0-9-]{36}$/i,'Explicit existing synthetic workflow message ID required');
const base=process.env.API_URL||'http://localhost:5180';let count=0;
async function request(method,path,body,token,status){const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body),signal:AbortSignal.timeout(15000)});assert.equal(r.status,status);return r.headers.get('content-type')?.includes('json')?r.json():null;}
const token=(await request('POST','/api/auth/login',{username:'viewer',password:process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local'},undefined,200)).token;
const message=await request('GET','/api/messages/'+id,undefined,token,200);assert.equal(message.origin,'Workflow');assert.equal(message.workflowExecutionId,id);assert.equal(message.payloadAccess,false);assert.equal(message.payload,null);assert.equal(message.output,null);console.log('PASS Viewer sees truthful workflow identity without payload or output access');count++;
await request('POST','/api/messages/'+id+'/retry',{},token,403);console.log('PASS Viewer workflow message retry forbidden');count++;
await request('POST','/api/messages/'+id+'/reprocess',{},token,403);console.log('PASS Viewer workflow message reprocess forbidden');count++;
await request('GET','/api/workflow-executions/'+id,undefined,token,403);console.log('PASS Viewer detailed workflow execution access forbidden');count++;
console.log(`Phase V Viewer contract: ${count} checks passed; no mutation authorized.`);

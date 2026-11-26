import assert from 'node:assert/strict';
import {performance} from 'node:perf_hooks';
import {spawnSync} from 'node:child_process';
const base=process.env.API_URL||'http://localhost:5180',password=process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local';
const login=await fetch(base+'/api/auth/login',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({username:'admin',password}),signal:AbortSignal.timeout(10000)});assert.equal(login.status,200);
const {token}=await login.json();const headers={Authorization:`Bearer ${token}`,'Content-Type':'application/json'};
async function request(path,body){const r=await fetch(base+path,{method:body?'POST':'GET',headers,body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(15000)});assert.ok(r.ok,`HTTP ${r.status} ${path}`);return r.json()}
const latency=[];
for(let i=0;i<20;i++){const start=performance.now();await request(i%2?'/api/messages?pageSize=20':'/api/dashboard');latency.push(performance.now()-start)}
latency.sort((a,b)=>a-b);
const suffix=crypto.randomUUID(),source='Performance '+suffix;const start=performance.now();let accepted=0;
// Exactly eight small jobs, with four concurrent submissions; one bulk metadata poll per second.
for(let offset=0;offset<8;offset+=4) await Promise.all(Array.from({length:4},async(_,j)=>{await request('/api/messages',{source,target:'Synthetic ERP performance',sourceFormat:'XML',targetFormat:'JSON',payload:`<Order><Id>${offset+j}</Id><Synthetic>true</Synthetic></Order>`,asyncProcessing:true,sendToErp:true,idempotencyKey:`perf-${suffix}-${offset+j}`});accepted++}));
let messages=[];do{await new Promise(resolve=>setTimeout(resolve,1000));messages=(await request('/api/messages?search='+encodeURIComponent(source)+'&pageSize=20')).items}while(messages.filter(x=>x.status==='Successful').length<8&&performance.now()-start<45000);
assert.equal(messages.length,8);assert.ok(messages.every(x=>x.status==='Successful'),'All broker jobs must actually complete');
const queueElapsedMs=performance.now()-start;
const docker=process.env.DOCKER_EXE||(process.platform==='win32'?'C:\\Program Files\\Docker\\Docker\\resources\\bin\\docker.exe':'docker');
function command(args){const result=spawnSync(docker,args,{encoding:'utf8',timeout:30000});assert.equal(result.status,0,result.stderr);return result.stdout.trim()}
const explain=JSON.parse(command(['compose','exec','-T','postgres','psql','-U','integrationhub','-d','integrationhub','-t','-A','-c','EXPLAIN (ANALYZE,BUFFERS,FORMAT JSON) SELECT "Id","Status","CorrelationId","CreatedAt" FROM "Messages" ORDER BY "CreatedAt" DESC LIMIT 20']));
const ids=command(['compose','ps','-q']).split(/\r?\n/).filter(Boolean);
const containers=command(['stats','--no-stream','--format','{{json .}}',...ids]).split(/\r?\n/).map(x=>JSON.parse(x)).map(x=>({name:x.Name,memory:x.MemUsage,cpu:x.CPUPerc}));
console.log(JSON.stringify({measuredAt:new Date().toISOString(),apiRequests:20,apiMedianMs:latency[9],apiP95Ms:latency[18],queueJobs:accepted,submitConcurrency:4,queueElapsedMs,observedJobsPerSecond:accepted/(queueElapsedMs/1000),sqlPlanningMs:explain[0]['Planning Time'],sqlExecutionMs:explain[0]['Execution Time'],sqlPlan:explain[0].Plan['Node Type'],containers,caveat:'Small local synthetic smoke, running seven services, one-second queue observation granularity; no sustained-capacity or production SLO claim.'},null,2));

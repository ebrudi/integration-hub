import assert from 'node:assert/strict';
import {performance} from 'node:perf_hooks';
const base=process.env.API_URL||'http://localhost:5180';
const response=await fetch(base+'/api/auth/login',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({username:'admin',password:process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local'})});
assert.equal(response.status,200);
const {token}=await response.json();
const times=[];let total;
for(let i=0;i<20;i++){
 const start=performance.now();
 const result=await fetch(base+'/api/dashboard',{headers:{Authorization:`Bearer ${token}`},signal:AbortSignal.timeout(10000)});
 assert.equal(result.status,200);total=(await result.json()).total;times.push(performance.now()-start);
}
times.sort((a,b)=>a-b);
console.log(JSON.stringify({scenario:'20 sequential authenticated dashboard reads',messages:total,requests:times.length,meanMs:+(times.reduce((a,b)=>a+b)/times.length).toFixed(2),p95Ms:+times[Math.ceil(times.length*.95)-1].toFixed(2),maxMs:+times.at(-1).toFixed(2),limitation:'Local synthetic smoke baseline; not a capacity or production load benchmark'},null,2));

import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

const root=fileURLToPath(new URL('../',import.meta.url));
const docker=process.env.DOCKER_EXE||(process.platform==='win32'?'C:/Program Files/Docker/Docker/resources/bin/docker.exe':'docker');
const runId=String(Date.now()),prefix='integrationhub-dns-'+runId,network=prefix+'-net';
const names={web:prefix+'-web',one:prefix+'-one',two:prefix+'-two',park:prefix+'-park'};
const webImage=process.env.WEB_IMAGE||'integrationhub-web:latest';
const mockImage=process.env.ERP_IMAGE||'integrationhub-erp-mock:latest';
const created=[];let networkCreated=false,checks=0;
function command(args,allowFailure=false){const result=spawnSync(docker,args,{cwd:root,encoding:'utf8',timeout:30000,maxBuffer:1024*1024});if(!allowFailure)assert.equal(result.status,0,result.error?.message||result.stderr);return result}
const check=(condition,message)=>{assert.ok(condition,message);checks++;console.log('PASS '+message)};
const pause=milliseconds=>new Promise(resolve=>setTimeout(resolve,milliseconds));
function run(name,args){created.push(name);command(['run','-d','--name',name,'--label','integrationhub.audit=dns-recovery','--label','integrationhub.audit.run='+runId,'--network',network,'--memory','64m','--cpus','0.25','--pids-limit','32','--read-only','--cap-drop','ALL','--security-opt','no-new-privileges:true',...args])}
function removeOwned(name){const result=command(['inspect','--format','{{ index .Config.Labels "integrationhub.audit.run" }}',name],true);if(result.status===0){assert.equal(result.stdout.trim(),runId,'Refuse cleanup of a container not owned by this exact audit');command(['rm','-f',name])}}
const server=generation=>`from http.server import BaseHTTPRequestHandler,HTTPServer\nclass Handler(BaseHTTPRequestHandler):\n def do_GET(self):\n  body=b'${generation}';self.send_response(200);self.send_header('Content-Length',str(len(body)));self.end_headers();self.wfile.write(body)\n def log_message(self,*args): pass\nHTTPServer(('0.0.0.0',8080),Handler).serve_forever()`;
const address=name=>command(['inspect','--format','{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}',name]).stdout.trim();
function read(path){return command(['exec',names.web,'wget','-q','-T','2','-O','-','http://127.0.0.1:8080'+path],true)}
async function waitBody(path,expected){for(let attempt=0;attempt<15;attempt++){const response=read(path);if(response.status===0&&response.stdout.includes(expected))return;await pause(1000)}throw new Error('Expected actual response after bounded DNS recovery: '+path+' '+expected)}
try{
 command(['image','inspect',webImage]);command(['image','inspect',mockImage]);
 command(['network','create','--internal','--label','integrationhub.audit.run='+runId,network]);networkCreated=true;
 run(names.one,['--network-alias','api','--no-healthcheck','--entrypoint','python',mockImage,'-c',server('generation-one')]);
 run(names.web,['--tmpfs','/tmp:rw,noexec,nosuid,size=16m',webImage]);
 await waitBody('/','<app-root>');check(true,'Current web image serves its actual application health page');
 await waitBody('/api/health','generation-one');await waitBody('/api/probe','generation-one');check(true,'Fixed internal API alias proxies first actual backend generation');
 const firstIp=address(names.one);removeOwned(names.one);
 // Occupy the old address: the replacement must not accidentally pass by reusing it.
 run(names.park,['--ip',firstIp,'--no-healthcheck','--entrypoint','sleep',webImage,'120']);
 run(names.two,['--network-alias','api','--no-healthcheck','--entrypoint','python',mockImage,'-c',server('generation-two')]);
 const secondIp=address(names.two);check(firstIp!==secondIp,'API replacement has a different IP while original address remains occupied');
 await waitBody('/api/health','generation-two');await waitBody('/api/probe','generation-two');check(true,'Unrestarted web proxy re-resolves alias and returns only replacement API responses');
 await waitBody('/','<app-root>');check(true,'Application remains available after actual backend address replacement');
 console.log(`Nginx Docker DNS recovery: ${checks} checks passed; isolated network, no host ports or volumes.`);
}finally{
 for(const name of created.reverse())removeOwned(name);
 if(networkCreated){const owned=command(['network','inspect','--format','{{ index .Labels "integrationhub.audit.run" }}',network]).stdout.trim();assert.equal(owned,runId);command(['network','rm',network])}
}

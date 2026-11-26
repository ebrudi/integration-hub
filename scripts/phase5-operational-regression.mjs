import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {join} from 'node:path';
import {randomUUID} from 'node:crypto';
import {root,docker,command,inspect} from './backup-lib.mjs';
const directory=join(root,'artifacts','phase5','operational-final');mkdirSync(directory,{recursive:true});const results=[];
function node(name,args,timeout=540000){const started=Date.now();const r=spawnSync(process.execPath,args,{cwd:root,encoding:'utf8',timeout,maxBuffer:16*1024*1024,windowsHide:true});writeFileSync(join(directory,name+'.log'),(r.stdout||'')+'\n'+(r.stderr||'')+'\nNATIVE_EXIT='+r.status);results.push({name,status:r.status,elapsedMs:Date.now()-started});writeFileSync(join(directory,'results.json'),JSON.stringify(results,null,2));console.log(name+' native exit='+r.status+' elapsedMs='+(Date.now()-started));assert.equal(r.status,0,name+' must pass; inspect ignored log');}
node('backup-unit',['--test','tests/backup/backup.test.mjs']);
node('backup-restore',['scripts/backup-restore-check.mjs']);
node('tls',['scripts/tls-check.mjs']);
node('clean-install',['scripts/clean-install-check.mjs']);
node('dns',['scripts/nginx-dns-check.mjs']);
node('production-config',['scripts/production-config-check.mjs']);
node('production-identity',['scripts/production-security-check.mjs']);
const name='integrationhub-phase5-erp-contract-'+randomUUID().slice(0,8),label='integrationhub.audit.run='+name;
try{
 command(['run','-d','--name',name,'--label',label,'--network','none','--memory','128m','--cpus','0.5','--read-only','--cap-drop','ALL','--security-opt','no-new-privileges:true','integrationhub-erp-mock']);
 let ready=false;for(let n=0;n<20;n++){try{command(['exec',name,'python','health.py']);ready=true;break}catch{}await new Promise(r=>setTimeout(r,1000));}assert.ok(ready,'Own isolated ERP fixture must be ready');
 const r=spawnSync(docker,['exec','-i',name,'python','-'],{cwd:root,input:readFileSync(join(root,'tests','erp-mock','test_http.py')),encoding:'utf8',timeout:45000,maxBuffer:1024*1024,windowsHide:true});writeFileSync(join(directory,'erp.log'),(r.stdout||'')+'\n'+(r.stderr||'')+'\nNATIVE_EXIT='+r.status);assert.equal(r.status,0);console.log('erp native exit=0 (six actual isolated contract tests)');
}finally{const c=inspect(name);assert.equal(c.Config.Labels['integrationhub.audit.run'],name);command(['stop','-t','10',c.Id]);}
console.log('Final patched operational suite completed; no main HTTP or persistent-data deletion. Repeated clean-install smoke assertions are separate evidence, not additional operational counts.');

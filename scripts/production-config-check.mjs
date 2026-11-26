import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import {spawnSync} from 'node:child_process';
import {join} from 'node:path';
import {root,docker} from './backup-lib.mjs';

const variables=['PRODUCTION_JWT_KEY','PRODUCTION_DATABASE_PASSWORD','PRODUCTION_BROKER_PASSWORD'];
const env={...process.env};for(const name of variables)delete env[name];
const args=['compose','--env-file',join(root,'.env.example'),'-f',join(root,'docker-compose.yml'),'-f',join(root,'docker-compose.production.yml'),'config','--quiet'];
const resolve=()=>spawnSync(docker,args,{cwd:root,env,encoding:'utf8',timeout:30000,windowsHide:true});
const absent=resolve();
assert.ok(absent.status!==null&&absent.status!==0&&/Provide a private/.test(absent.stderr),'Production configuration must reject missing private values');
console.log('PASS Production Compose rejects missing private configuration');
for(const name of variables)env[name]=randomBytes(48).toString('hex');
const supplied=resolve();assert.equal(supplied.status,0,'Production configuration failed with ephemeral private values; output withheld');
console.log('PASS Production Compose validates with process-only random private values');
console.log('Production configuration: 2 checks passed; no services started, resolved secrets printed or files persisted.');

import {randomUUID} from 'node:crypto';
import {join} from 'node:path';
import {root,command,createBackup} from './backup-lib.mjs';
const args=process.argv.slice(2);function option(name){const i=args.indexOf(name);return i<0?undefined:args[i+1]}
try{const container=option('--container')||command(['compose','ps','-q','postgres']);const directory=option('--output')||join(root,'artifacts','backups',randomUUID());const result=createBackup({container,directory,protocolContainer:option('--protocol-container')});console.log(`PASS encrypted backup created: ${result.directory}; ${result.manifest.entries.length} authenticated archive(s). Keep the passphrase separately. No restore/deletion performed.`)}catch(e){console.error(e.message);process.exitCode=1}

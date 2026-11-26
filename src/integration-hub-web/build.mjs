import {execFileSync} from 'node:child_process';
import {mkdir,readFile,writeFile,copyFile,rm} from 'node:fs/promises';
import path from 'node:path';
import {build} from 'esbuild';
import {transformAsync} from '@babel/core';
import angularLinker from '@angular/compiler-cli/linker/babel';

// Angular's own compiler performs template checking and AOT generation.
// The linker resolves Angular libraries' partial declarations before bundling.
// No runtime template compiler, eval, or relaxed script CSP is required.
await rm('.aot',{recursive:true,force:true});
execFileSync(process.execPath,['node_modules/@angular/compiler-cli/bundles/src/bin/ngc.js','-p','tsconfig.json'],{stdio:'inherit'});
const output='dist/integration-hub-web/browser';
await rm(output,{recursive:true,force:true});
await mkdir(output,{recursive:true});
const result=await build({
 entryPoints:['.aot/main.js'],outdir:output,bundle:true,format:'esm',target:'es2022',
 minify:true,treeShaking:true,metafile:true,entryNames:'main-[hash]',legalComments:'eof',
 define:{ngDevMode:'false',ngJitMode:'false',ngI18nClosureMode:'false'},
 plugins:[{name:'angular-aot-linker',setup(builder){
  builder.onLoad({filter:/node_modules[\\/]@angular[\\/].*\.(mjs|js)$/},async(args)=>{
   const source=await readFile(args.path,'utf8');
   const linked=await transformAsync(source,{filename:args.path,configFile:false,babelrc:false,plugins:[angularLinker],compact:false});
   return {contents:linked?.code||source,loader:'js',resolveDir:path.dirname(args.path)};
  });
 }}]
});
const entry=Object.entries(result.metafile.outputs).find(([,info])=>info.entryPoint)?.[0];
if(!entry)throw new Error('Application entry output was not generated.');
const html=(await readFile('src/index.html','utf8'))
 .replace('</head>','<link rel="stylesheet" href="styles.css"></head>')
 .replace('</body>',`<script type="module" src="${path.basename(entry)}"></script></body>`);
await writeFile(path.join(output,'index.html'),html);
await copyFile('src/styles.css',path.join(output,'styles.css'));
await copyFile('THIRD_PARTY_NOTICES.md',path.join(output,'THIRD_PARTY_NOTICES.md'));
await writeFile('dist/build-metadata.json',JSON.stringify(result.metafile,null,2));
console.log(`Angular AOT production build: ${Object.values(result.metafile.outputs).reduce((total,file)=>total+file.bytes,0)} JavaScript bytes.`);

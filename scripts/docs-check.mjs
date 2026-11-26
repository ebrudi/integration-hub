import {readFile,readdir,stat} from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
const root=path.resolve(fileURLToPath(new URL('../',import.meta.url)));
function withoutFences(text){return text.replace(/^\s*(`{3,}|~{3,})[^\n]*\n[\s\S]*?^\s*\1\s*$/gm,'');}
function prose(text){return withoutFences(text).replace(/`[^`\n]*`/g,'');}
function anchors(text){
 const ids=new Set();const counts=new Map();
 for(const match of withoutFences(text).replace(/`([^`\n]*)`/g,'$1').matchAll(/^ {0,3}#{1,6}\s+(.+?)\s*#*\s*$/gm)){
  const slug=match[1].replace(/!?(\[([^\]]+)\])\([^)]*\)/g,'$2').toLowerCase().replace(/<[^>]*>/g,'').replace(/[^\p{L}\p{N}_\-\s]/gu,'').replace(/ /g,'-');
  const count=counts.get(slug)||0;counts.set(slug,count+1);ids.add(slug+(count?'-'+count:''));
 }
 for(const match of text.matchAll(/\b(?:id|name)=["']([^"']+)["']/g))ids.add(match[1]);
 return ids;
}
function links(text){
 const clean=prose(text),found=[];
 for(const match of clean.matchAll(/!?\[[^\]\n]*\]\((<[^>\n]+>|[^\s)]+)(?:\s+["'][^\n]*?["'])?\)/g))found.push(match[1].replace(/^<|>$/g,''));
 for(const match of clean.matchAll(/^ {0,3}\[[^\]]+\]:\s*(<[^>]+>|\S+)/gm))found.push(match[1].replace(/^<|>$/g,''));
 return found;
}
if(process.argv.includes('--self-test')){
 assert.deepEqual(links('Text [a](docs/a.md#hello) ![x](<a b.png>)\n```md\n[x](fake)\n```'),['docs/a.md#hello','a b.png']);
 assert.deepEqual([...anchors('# Hello, world!\n## Hello, world!\n# Türkçe örnek\n# `code` heading\n<a id="custom">')],['hello-world','hello-world-1','türkçe-örnek','code-heading','custom']);
 console.log('PASS docs-check parser: inline/image/angle links, fenced examples, Unicode/duplicate headings and explicit anchors.');
 process.exit(0);
}
async function walk(folder){let result=[];for(const item of await readdir(folder,{withFileTypes:true})){const p=path.join(folder,item.name);if(item.isDirectory())result.push(...await walk(p));else if(item.name.endsWith('.md'))result.push(p);}return result;}
const files=(await readdir(root)).filter(x=>x.endsWith('.md')).map(x=>path.join(root,x));files.push(...await walk(path.join(root,'docs')));
const issues=[];let checked=0,external=0;
for(const file of files){
 for(const href of links(await readFile(file,'utf8'))){
  if(/^[a-z][a-z0-9+.-]*:/i.test(href)||href.startsWith('//')){external++;continue;}
  const [raw,fragment]=href.split('#');const decoded=decodeURIComponent(raw.split('?')[0]);
  const target=raw?path.resolve(path.dirname(file),decoded):file;
  if(target!==root&&!target.startsWith(root+path.sep)){issues.push(`${path.relative(root,file)}: outside-project target ${href}`);continue;}
  checked++;
  try{await stat(target);}catch{issues.push(`${path.relative(root,file)}: missing ${href}`);continue;}
  if(fragment&&path.extname(target).toLowerCase()==='.md'&&!anchors(await readFile(target,'utf8')).has(decodeURIComponent(fragment)))issues.push(`${path.relative(root,file)}: missing heading ${href}`);
 }
}
for(const issue of issues)console.error(issue);
console.log(`${issues.length?'FAIL':'PASS'} documentation links: ${files.length} Markdown files, ${checked} local targets, ${external} external targets skipped, ${issues.length} issues.`);
console.log('Scope: inline/image/reference-definition paths and ATX/explicit anchors. External URLs, runtime API endpoints, unreferenced code examples and setext headings are not validated.');
process.exitCode=issues.length?1:0;

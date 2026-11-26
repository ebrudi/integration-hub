import type {Rule} from './models';
const operationNames=new Set(['copy','constant','uppercase','lowercase','concat','default','number','date','add','multiply','boolean','conditional','array','lookup']);
export interface MappingDefinition {schemaVersion:1;name:string;rules:Rule[]}
/** Validate JSON syntax and duplicate decoded keys before materializing configuration. */
function strictJson(text:string):unknown {
 let at=0;const space=()=>{while(/\s/.test(text[at]||'')&&at<text.length)at++};
 const string=()=>{const start=at++;while(at<text.length){const c=text[at++];if(c==='\\'){at++;continue}if(c==='"')return JSON.parse(text.slice(start,at)) as string}throw new Error('Unterminated JSON string.')};
 const value=(depth:number):void=>{if(depth>20)throw new Error('JSON nesting exceeds 20 levels.');space();const c=text[at];if(c==='"'){string();return}if(c==='{'||c==='['){at++;space();const end=c==='{'?'}':']',keys=new Set<string>();if(text[at]===end){at++;return}while(at<text.length){if(c==='{'){if(text[at]!=='"')throw new Error('JSON object key required.');const key=string();if(keys.has(key))throw new Error('Duplicate JSON key: '+key);keys.add(key);space();if(text[at++]!==':')throw new Error('JSON colon required.')}value(depth+1);space();if(text[at]===end){at++;return}if(text[at++]!==',')throw new Error('JSON comma required.');space()}throw new Error('Unterminated JSON container.')}const start=at;while(at<text.length&&!/[\s,}\]]/.test(text[at]))at++;if(at===start)throw new Error('JSON value required.');JSON.parse(text.slice(start,at))};
 value(0);space();if(at!==text.length)throw new Error('Unexpected trailing JSON content.');return JSON.parse(text);
}
function record(value:unknown):value is Record<string,unknown>{return !!value&&typeof value==='object'&&!Array.isArray(value)}
function exact(value:Record<string,unknown>,keys:string[]){if(Object.keys(value).some(k=>!keys.includes(k)))throw new Error('Unknown configuration property.');}
function rules(value:unknown,depth=0):Rule[]{
 if(!Array.isArray(value)||value.length>200||depth>4)throw new Error('Rules require an array of at most 200 entries and four array levels.');
 return value.map(item=>{if(!record(item))throw new Error('Rule must be an object.');exact(item,['source','target','operation','value','required']);if(typeof item.source!=='string'||item.source.length>200||typeof item.target!=='string'||!item.target.trim()||item.target.length>200||typeof item.operation!=='string'||!operationNames.has(item.operation)||item.value!==undefined&&item.value!==null&&typeof item.value!=='string'||typeof item.value==='string'&&item.value.length>100000||item.required!==undefined&&typeof item.required!=='boolean')throw new Error('Invalid rule path, operation, value or required flag.');
  if(item.target.split('.').some(part=>!part||['__proto__','prototype','constructor'].includes(part)))throw new Error('Unsafe target path.');
  if(item.operation==='array')rules(strictJson(String(item.value||'')),depth+1);
  if(item.operation==='lookup'){const config=strictJson(String(item.value||''));if(!record(config))throw new Error('Lookup configuration must be an object.');exact(config,['values','default']);if(!record(config.values)||typeof config.default!=='string'||Object.keys(config.values).length>200||Object.values(config.values).some(v=>typeof v!=='string'))throw new Error('Lookup requires string values and a string default.');}
  if(item.operation==='conditional'){const config=strictJson(String(item.value||''));if(!record(config))throw new Error('Conditional configuration must be an object.');exact(config,['equals','then','else']);if(['equals','then','else'].some(key=>typeof config[key]!=='string'))throw new Error('Conditional requires equals, then and else strings.');}
  return {source:item.source,target:item.target,operation:item.operation,value:typeof item.value==='string'?item.value:null,required:item.required===true};});
}
export function parseMappingDefinition(text:string):MappingDefinition {
 if(text.length>512000)throw new Error('Mapping import maximum 512000 characters.');const parsed=strictJson(text.replace(/^\uFEFF/,''));if(!record(parsed))throw new Error('Mapping definition must be an object.');exact(parsed,['schemaVersion','name','rules']);if(parsed.schemaVersion!==1||typeof parsed.name!=='string'||!parsed.name.trim()||parsed.name.length>100)throw new Error('Schema version 1 and a mapping name of 1–100 characters are required.');return {schemaVersion:1,name:parsed.name,rules:rules(parsed.rules)};
}
export function exportMappingDefinition(name:string,items:Rule[]):string {return JSON.stringify({schemaVersion:1,name,rules:items},null,2)}

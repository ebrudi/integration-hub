export function discoverFields(value:unknown,prefix='',depth=0):string[]{
 if(depth>16)throw new Error('Schema nesting exceeds 16 levels.');
 if(value===null||typeof value!=='object'||Array.isArray(value))return prefix?[prefix]:[];
 return Object.entries(value).flatMap(([key,item])=>{
  if(!key||key.includes('.')||['__proto__','constructor','prototype'].includes(key))throw new Error('Schema contains an unsupported field name.');
  return discoverFields(item,prefix?`${prefix}.${key}`:key,depth+1);
 });
}
export function classifyStatus(status:string):string{return /success|completed/i.test(status)?'success':/fail|dead|error/i.test(status)?'failed':'pending'}

export type JsonFieldType='string'|'number'|'boolean'|'null'|'array'|'object'|'unknown';

/** Inspect JSON values, never field names or string contents, to label source types. */
export function inferSourceTypes(payload:string,paths:readonly string[]):ReadonlyMap<string,JsonFieldType>{
 const selected=paths.slice(0,200);
 const result=new Map<string,JsonFieldType>(selected.map(path=>[path,'unknown']));
 if(payload.length>2_000_000)return result;
 let root:unknown;
 try{root=JSON.parse(payload)}catch{return result}
 for(const path of selected){
  const parts=path.split('.');
  if(!path||path.length>200||parts.length>16||parts.some(part=>!part||['__proto__','constructor','prototype'].includes(part)))continue;
  let value:unknown=root;
  let found=true;
  for(const part of parts){
   if(value===null||typeof value!=='object'||Array.isArray(value)||!Object.hasOwn(value,part)){found=false;break}
   value=(value as Record<string,unknown>)[part];
  }
  if(!found)continue;
  if(value===null)result.set(path,'null');
  else if(Array.isArray(value))result.set(path,'array');
  else if(typeof value==='object')result.set(path,'object');
  else if(typeof value==='string')result.set(path,'string');
  else if(typeof value==='number')result.set(path,'number');
  else if(typeof value==='boolean')result.set(path,'boolean');
 }
 return result;
}

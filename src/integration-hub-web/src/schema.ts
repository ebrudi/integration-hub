export function discoverFields(value:unknown,prefix='',depth=0):string[]{
 if(depth>16)throw new Error('Schema nesting exceeds 16 levels.');
 if(value===null||typeof value!=='object'||Array.isArray(value))return prefix?[prefix]:[];
 return Object.entries(value).flatMap(([key,item])=>{
  if(!key||key.includes('.')||['__proto__','constructor','prototype'].includes(key))throw new Error('Schema contains an unsupported field name.');
  return discoverFields(item,prefix?`${prefix}.${key}`:key,depth+1);
 });
}
export function classifyStatus(status:string):string{return /success|completed/i.test(status)?'success':/fail|dead|error/i.test(status)?'failed':'pending'}

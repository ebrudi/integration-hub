export interface SchemaDefinition {name:string;kind:'JSON'|'XSD'|'CSV'|'EDI';definition:string;mappingId?:string|null;workflowId?:string|null}
/** File imports contain schema contracts only. Server-side definition validation remains authoritative. */
export function parseSchemaDefinition(text:string):SchemaDefinition {
 if(text.length>512000)throw new Error('Schema import maximum 512000 characters.');
 const value:unknown=JSON.parse(text.replace(/^\uFEFF/,''));
 if(!value||typeof value!=='object'||Array.isArray(value))throw new Error('Schema import requires an object.');
 const item=value as Record<string,unknown>;
 if(Object.keys(item).some(key=>!['name','kind','definition','mappingId','workflowId'].includes(key)))throw new Error('Unknown schema import property.');
 if(typeof item.name!=='string'||!item.name.trim()||item.name.length>100||/[\u0000-\u001f]/.test(item.name))throw new Error('Schema name requires 1–100 printable characters.');
 if(typeof item.kind!=='string'||!['JSON','XSD','CSV','EDI'].includes(item.kind)||typeof item.definition!=='string'||!item.definition.trim()||item.definition.length>64000)throw new Error('Schema kind and definition of 1–64000 characters required.');
 for(const key of ['mappingId','workflowId'])if(item[key]!=null&&(typeof item[key]!=='string'||! /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(String(item[key]))))throw new Error('Schema associations require version GUIDs or null.');
 return {name:item.name,kind:item.kind as SchemaDefinition['kind'],definition:item.definition,mappingId:item.mappingId as string|null|undefined,workflowId:item.workflowId as string|null|undefined};
}

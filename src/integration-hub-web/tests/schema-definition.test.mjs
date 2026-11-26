import test from 'node:test';
import assert from 'node:assert/strict';
import {parseSchemaDefinition} from '../src/schema-definition.ts';
test('schema imports round-trip all supported contract kinds and Unicode within the definition budget',()=>{
 for(const kind of ['JSON','XSD','CSV','EDI']){const input={name:'Synthetic schema',kind,definition:'İstanbul 漢字 '.repeat(1000),mappingId:'12345678-1234-1234-1234-123456789abc',workflowId:null};assert.deepEqual(JSON.parse(JSON.stringify(parseSchemaDefinition(JSON.stringify(input)))),input)}
 const large={name:'Large Unicode',kind:'JSON',definition:'漢'.repeat(64000)};assert.equal(parseSchemaDefinition(JSON.stringify(large)).definition.length,64000);
});
test('schema imports reject oversized input definitions and nonprintable names before editor state changes',()=>{
 for(const value of [{name:' ',kind:'JSON',definition:'{}'},{name:'bad\0name',kind:'JSON',definition:'{}'},{name:'Synthetic',kind:'JSON',definition:'x'.repeat(64001)}])assert.throws(()=>parseSchemaDefinition(JSON.stringify(value)));
 assert.throws(()=>parseSchemaDefinition(' '.repeat(512001)));
});
test('schema imports reject unknown properties and invalid association objects instead of binding them to selectors',()=>{
 const valid={name:'Synthetic',kind:'XSD',definition:'<schema/>'};for(const extra of [{mappingId:{}},{workflowId:12},{mappingId:'not-a-version'},{password:'private'},{__unexpected__:true}])assert.throws(()=>parseSchemaDefinition(JSON.stringify({...valid,...extra})));
});
test('schema imports require an object supported kind and nonempty string definition',()=>{
 for(const input of ['null','[]','{"name":"Synthetic","kind":"code","definition":"eval()"}','{"name":"Synthetic","kind":"JSON","definition":{}}','{"name":"Synthetic","kind":"EDI","definition":""}'])assert.throws(()=>parseSchemaDefinition(input));
});

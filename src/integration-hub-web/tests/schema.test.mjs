import {test} from 'node:test';
import assert from 'node:assert/strict';
import {discoverFields,classifyStatus,inferSourceTypes} from '../src/schema.ts';
test('discovers nested fields while preserving null and arrays as leaves',()=>{assert.deepEqual(discoverFields({order:{id:'1',lines:[{sku:'A'}],note:null,total:1.2}}),['order.id','order.lines','order.note','order.total'])});
test('rejects ambiguous names and excessive recursion',()=>{assert.throws(()=>discoverFields({'a.b':1}),/unsupported/);let value={leaf:1};for(let i=0;i<18;i++)value={child:value};assert.throws(()=>discoverFields(value),/16 levels/)});
test('classifies processing and dead-letter statuses for operational visibility',()=>{assert.equal(classifyStatus('Successful'),'success');assert.equal(classifyStatus('DeadLetter'),'failed');assert.equal(classifyStatus('Pending'),'pending')});
test('source labels preserve a decimal-looking string and identify native JSON types',()=>{
 const payload=JSON.stringify({order:{total:'25.50',amount:25.5,active:true,disabled:false,note:null,lines:[],metadata:{}}});
 const fields=['order.total','order.amount','order.active','order.disabled','order.note','order.lines','order.metadata'];
 assert.deepEqual([...inferSourceTypes(payload,fields).values()],['string','number','boolean','boolean','null','array','object']);
});
test('source labels return unknown for invalid, missing, unsafe or oversized input',()=>{
 assert.equal(inferSourceTypes('<invalid>',['order.total']).get('order.total'),'unknown');
 const labels=inferSourceTypes('{"order":{"total":"25.50"}}',['order.missing','order.constructor','order.total.child']);
 for(const type of labels.values())assert.equal(type,'unknown');
 assert.equal(inferSourceTypes(' '.repeat(2_000_001),['order.total']).get('order.total'),'unknown');
 assert.equal(inferSourceTypes('{}',Array.from({length:201},(_,index)=>'field'+index)).size,200);
});

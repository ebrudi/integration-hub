import {test} from 'node:test';
import assert from 'node:assert/strict';
import {discoverFields,classifyStatus} from '../src/schema.ts';
test('discovers nested fields while preserving null and arrays as leaves',()=>{assert.deepEqual(discoverFields({order:{id:'1',lines:[{sku:'A'}],note:null,total:1.2}}),['order.id','order.lines','order.note','order.total'])});
test('rejects ambiguous names and excessive recursion',()=>{assert.throws(()=>discoverFields({'a.b':1}),/unsupported/);let value={leaf:1};for(let i=0;i<18;i++)value={child:value};assert.throws(()=>discoverFields(value),/16 levels/)});
test('classifies processing and dead-letter statuses for operational visibility',()=>{assert.equal(classifyStatus('Successful'),'success');assert.equal(classifyStatus('DeadLetter'),'failed');assert.equal(classifyStatus('Pending'),'pending')});

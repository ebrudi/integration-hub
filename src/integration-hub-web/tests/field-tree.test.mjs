import {test} from 'node:test';
import assert from 'node:assert/strict';
import {fieldTree} from '../src/field-tree.ts';
test('schema tree groups actual dot paths and collapse preserves sibling branches',()=>{const paths=['order.id','order.customer.name','order.customer.email','metadata.version'];const tree=fieldTree(paths,new Set(['order.customer']));assert.deepEqual(tree.map(node=>node.path),['order','order.id','order.customer','metadata','metadata.version']);assert.equal(tree.find(node=>node.path==='order.customer').branch,true);assert.deepEqual(fieldTree(paths,new Set(['order'])).map(node=>node.path),['order','metadata','metadata.version']);assert.equal(paths.length,4)});
test('schema presentation bounds paths and nesting independently of payload contents',()=>{assert.equal(fieldTree(Array.from({length:201},(_,i)=>'field'+i),new Set()).length,200);assert.deepEqual(fieldTree(['x'.repeat(201),'a.'.repeat(17)+'x'],new Set()),[])});

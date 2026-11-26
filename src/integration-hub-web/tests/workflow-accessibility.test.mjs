import {test} from 'node:test';
import assert from 'node:assert/strict';
import {keyboardNodePosition} from '../src/workflow-accessibility.ts';
test('keyboard graph movement uses bounded world coordinates and Shift precision',()=>{assert.deepEqual(keyboardNodePosition('ArrowRight',true,310,170),{x:320,y:170});assert.deepEqual(keyboardNodePosition('ArrowUp',false,310,170),{x:310,y:169});assert.deepEqual(keyboardNodePosition('ArrowLeft',true,0,0),{x:0,y:0});assert.deepEqual(keyboardNodePosition('ArrowDown',true,2200,1400),{x:2200,y:1400})});
test('nonmovement keys remain native keyboard actions rather than changing graph coordinates',()=>{for(const key of ['Tab','Enter',' ','Escape','Delete'])assert.equal(keyboardNodePosition(key,false,310,170),null)});

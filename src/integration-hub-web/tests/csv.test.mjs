import {test} from 'node:test';
import assert from 'node:assert/strict';
import {metadataCsv} from '../src/csv.ts';
test('metadata CSV preserves quoted multiline text and neutralizes spreadsheet formulas after whitespace',()=>{
 const csv=metadataCsv([['ID','Source'],['synthetic-id','Partner "A", Istanbul\nBranch'],['=HYPERLINK("synthetic")','  +123'],['\t=1+1','@SUM(1)']]);
 assert.ok(csv.startsWith('\uFEFF"ID","Source"\r\n'));
 assert.ok(csv.includes('"Partner ""A"", Istanbul\nBranch"'));
 assert.ok(csv.includes('"\'=HYPERLINK(""synthetic"")"'));
 assert.ok(csv.includes('"\'  +123"'));
 assert.ok(csv.includes('"\'\t=1+1"'));
 assert.ok(csv.includes('"\'@SUM(1)"'));
});

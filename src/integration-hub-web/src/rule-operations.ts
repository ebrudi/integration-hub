export type RuleOperation='copy'|'constant'|'uppercase'|'lowercase'|'concat'|'default'|'number'|'date'|'add'|'multiply'|'boolean'|'conditional'|'array'|'lookup';
export interface OperationHint {
 value:RuleOperation;
 label:string;
 placeholder:string;
 help:string;
 outputType:string;
 usesValue:boolean;
 inputMode:'text'|'decimal';
}
export const RULE_OPERATIONS:readonly OperationHint[]=[
 {value:'copy',label:'Copy',placeholder:'No value needed',help:'Copy the source value, preserving its JSON type.',outputType:'source type',usesValue:false,inputMode:'text'},
 {value:'constant',label:'Constant',placeholder:'Fixed text',help:'Assign Value as literal text. No expressions or scripts are evaluated.',outputType:'string',usesValue:true,inputMode:'text'},
 {value:'uppercase',label:'Uppercase',placeholder:'No value needed',help:'Convert source text to uppercase using invariant casing.',outputType:'string',usesValue:false,inputMode:'text'},
 {value:'lowercase',label:'Lowercase',placeholder:'No value needed',help:'Convert source text to lowercase using invariant casing.',outputType:'string',usesValue:false,inputMode:'text'},
 {value:'concat',label:'Concatenate',placeholder:'Separator, e.g. /',help:'Enter comma-separated source paths in Source field. Value is the literal separator between their values.',outputType:'string',usesValue:true,inputMode:'text'},
 {value:'default',label:'Default value',placeholder:'Fallback text',help:'Use Value when the source is missing or empty; otherwise preserve the source value.',outputType:'source / string',usesValue:true,inputMode:'text'},
 {value:'number',label:'To number',placeholder:'No value needed',help:'Parse the source as an invariant decimal number. Use a dot as the decimal separator.',outputType:'number',usesValue:false,inputMode:'text'},
 {value:'date',label:'Format date',placeholder:'yyyy-MM-dd',help:'Format a source date. Allowed formats: yyyy-MM-dd, yyyyMMdd, O, dd.MM.yyyy. Use an ISO 8601 source date.',outputType:'string',usesValue:true,inputMode:'text'},
 {value:'add',label:'Add number',placeholder:'10.00',help:'Add the invariant decimal in Value to the numeric source. Use a dot as the decimal separator.',outputType:'number',usesValue:true,inputMode:'decimal'},
 {value:'multiply',label:'Multiply number',placeholder:'2',help:'Multiply the numeric source by the invariant decimal in Value. No formulas are evaluated.',outputType:'number',usesValue:true,inputMode:'decimal'},
 {value:'boolean',label:'To boolean',placeholder:'No value needed',help:'Convert a source boolean or the literal text true / false to a JSON boolean.',outputType:'boolean',usesValue:false,inputMode:'text'},
 {value:'conditional',label:'Conditional text',placeholder:'{"equals":"approved","then":"READY","else":"HOLD"}',help:'Value must be JSON with equals, then and else text fields. The source is compared exactly; the selected text is returned.',outputType:'string',usesValue:true,inputMode:'text'},
 {value:'array',label:'Map array items',placeholder:'[{"source":"sku","target":"code","operation":"uppercase","required":true}]',help:'Value is an array of mapping rules relative to each source item. Maximum 200 items, four array levels and 2000 total rule evaluations.',outputType:'array',usesValue:true,inputMode:'text'},
 {value:'lookup',label:'Lookup table',placeholder:'{"values":{"A":"Active","H":"Hold"},"default":"Unknown"}',help:'Value requires a values object with at most 200 string entries and a default string. Keys match exactly; no expressions run.',outputType:'string',usesValue:true,inputMode:'text'}
];
export function operationHint(operation:string):OperationHint{return RULE_OPERATIONS.find(item=>item.value===operation)||RULE_OPERATIONS[0]}

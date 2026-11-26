export interface Message {
 id:string;
 origin?:string;workflowExecutionId?:string;
 correlationId:string;
 source:string;
 target:string;
 sourceFormat:string;
 targetFormat:string;
 status:string;
 createdAt:string;
 durationMs:number;
 attempts:number;
 asyncProcessing?:boolean;
 error:string|null;
 payload:string|null;
 payloadAccess?:boolean;
 payloadMasked?:boolean;
 output:string|null;
 history:{at:string;status:string;detail:string}[];
}
export interface Rule {source:string;target:string;operation:string;value:string|null;required:boolean}
export interface Mapping {id:string;name:string;version:number;rules:Rule[]}
export interface Partner {id:string;code:string;name:string;email:string;isActive:boolean;messageTypes:string;mappingId:string|null;workflowId:string|null;connectionProfile:string}
export interface WorkflowSummary {id:string;name:string;version:number}
export interface PartnerDetails {partner:Partner;mapping:WorkflowSummary|null;workflow:WorkflowSummary|null;stats:{total:number;successful:number;failed:number;pending:number;successRate:number;averageDurationMs:number};history:Message[]}
export interface Dashboard {
 total:number;successful:number;failed:number;pending:number;successRate:number;averageDurationMs:number;
 daily:{date:string;total:number;successful:number;failed:number}[];
 recentMessages:Message[];
}

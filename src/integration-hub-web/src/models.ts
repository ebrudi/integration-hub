export interface Message {
 id:string;
 correlationId:string;
 source:string;
 target:string;
 sourceFormat:string;
 targetFormat:string;
 status:string;
 createdAt:string;
 durationMs:number;
 attempts:number;
 error:string|null;
 payload:string;
 output:string|null;
 history:{at:string;status:string;detail:string}[];
}
export interface Rule {source:string;target:string;operation:string;value:string|null;required:boolean}
export interface Mapping {id:string;name:string;version:number;rules:Rule[]}
export interface Partner {id:string;code:string;name:string;email:string;isActive:boolean;messageTypes:string}
export interface Dashboard {
 total:number;successful:number;failed:number;pending:number;successRate:number;averageDurationMs:number;
 daily:{date:string;total:number;successful:number;failed:number}[];
 recentMessages:Message[];
}

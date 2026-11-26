import {Component,Input,OnInit,ViewChild,ElementRef,ChangeDetectorRef,inject} from '@angular/core';
import {CommonModule} from '@angular/common';
import {FormsModule} from '@angular/forms';
import {ApiClient} from './api-client';

interface Node {id:string;type:string;x:number;y:number;config:Record<string,string>}
interface Edge {from:string;to:string;label?:string}
interface Graph {name:string;nodes:Node[];edges:Edge[]}
interface Version {id:string;name:string;version:number;createdAt:string;graph:Graph}
interface Execution {id:string;workflowId:string;status:string;startedAt:string;durationMs:number;output:string|null;results:{nodeId:string;type:string;status:string;attempts:number;durationMs:number;input:string;output:string;error:string|null}[]}
export const NODE_TYPES=['Start','ReceiveMessage','HttpRequest','Webhook','Validate','Transform','Mapping','Filter','Condition','Router','Split','Aggregate','Send','Retry','ErrorHandler','End'];
const labels:Record<string,string>={ReceiveMessage:'Receive Message',HttpRequest:'HTTP Request',ErrorHandler:'Error Handler'};
const defaults:Record<string,Record<string,string>>={ReceiveMessage:{sourceFormat:'JSON'},HttpRequest:{connection:'local-erp-health',method:'GET'},Webhook:{connection:'local-erp-orders',method:'POST'},Validate:{requiredPaths:'order.id,order.total'},Transform:{targetFormat:'JSON'},Mapping:{mappingId:''},Filter:{path:'order.status',operator:'equals',value:'approved'},Condition:{path:'order.status',operator:'equals',value:'approved'},Router:{path:'order.region'},Split:{path:'lines'},Send:{connection:'local-erp-orders',method:'POST'},Retry:{maxAttempts:'3'}};
const hints:Record<string,[string,string]>={Start:['One entry point per graph.','Grafik başına bir giriş noktası.'],ReceiveMessage:['sourceFormat: JSON, XML, CSV, EDIFACT or X12.','sourceFormat: JSON, XML, CSV, EDIFACT veya X12.'],HttpRequest:['Select a configured local HTTP, SOAP, FTP or SFTP profile. Use operation for adapters; HTTP legacy profiles retain method.','Yapılandırılmış yerel HTTP, SOAP, FTP veya SFTP profilini seçin. Adaptörler için operation; eski HTTP profilleri için method kullanılır.'],Webhook:['POST to the local-erp-orders connection.','local-erp-orders bağlantısına POST.'],Validate:['requiredPaths: comma-separated required JSON paths. Optional schemaId: immutable registry schema version GUID.','requiredPaths: virgülle ayrılmış zorunlu JSON yolları. İsteğe bağlı schemaId: kayıtlı değişmez şema sürüm GUID değeri.'],Transform:['targetFormat: JSON, XML or CSV.','targetFormat: JSON, XML veya CSV.'],Mapping:['mappingId: an existing immutable mapping version ID.','mappingId: mevcut değişmez eşleme sürüm kimliği.'],Filter:['Operators: equals, notEquals, exists, greaterThan. Optional false edge.','İşleçler: equals, notEquals, exists, greaterThan. İsteğe bağlı false bağlantısı.'],Condition:['Connect both true and false labeled edges.','true ve false etiketli bağlantıları ekleyin.'],Router:['Label edges with matching values; add a default edge.','Bağlantıları eşleşen değerlerle etiketleyin; default bağlantısı ekleyin.'],Split:['path must resolve to an array with at most 100 items.','path en fazla 100 öğeli bir diziye karşılık gelmelidir.'],Aggregate:['Merges completed active upstream values.','Tamamlanan etkin üst akış değerlerini birleştirir.'],Send:['POST to the local synthetic ERP using local-erp-orders.','local-erp-orders ile yerel sentetik ERP örneğine POST.'],Retry:['maxAttempts: 1–3 for downstream delivery.','maxAttempts: sonraki gönderim için 1–3.'],ErrorHandler:['Connect failures using an edge labeled error.','Hataları error etiketli bağlantı ile bağlayın.'],End:['At least one reachable End is required.','En az bir erişilebilir Bitiş gereklidir.']};
const turkish:Record<string,string>={Start:'Başlangıç',ReceiveMessage:'Mesaj Al',HttpRequest:'HTTP İsteği',Webhook:'Webhook',Validate:'Doğrula',Transform:'Dönüştür',Mapping:'Eşleme',Filter:'Filtre',Condition:'Koşul',Router:'Yönlendirici',Split:'Böl',Aggregate:'Birleştir',Send:'Gönder',Retry:'Yeniden Dene',ErrorHandler:'Hata İşleyici',End:'Bitiş'};
@Component({selector:'workflow-designer',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./workflow.html'})
export class WorkflowDesigner implements OnInit {
 @ViewChild('viewport') viewport?:ElementRef<HTMLElement>;
 @Input() token='';@Input() language='en';@Input() canDesign=false;@Input() canOperate=false;
 private client=inject(ApiClient);private cdr=inject(ChangeDetectorRef);types=NODE_TYPES;
 graph:Graph={name:'Order delivery',nodes:[{id:'start',type:'Start',x:70,y:170,config:{}},{id:'transform',type:'Transform',x:310,y:170,config:{targetFormat:'JSON'}},{id:'send',type:'Send',x:550,y:170,config:{connection:'local-erp-orders',method:'POST'}},{id:'end',type:'End',x:790,y:170,config:{}}],edges:[{from:'start',to:'transform'},{from:'transform',to:'send'},{from:'send',to:'end'}]};
 versions:Version[]=[];savedId='';executions:Execution[]=[];execution:Execution|null=null;selectedId='';configText='{}';configError='';error='';notice='';busy=false;validation:{valid:boolean;errors:{nodeId?:string;code:string;message:string}[]}|null=null;
 focusMode=false;
 payload='{"order":{"id":"WF-1001","total":42.50}}';sourceFormat='JSON';scale=.6;panX=10;panY=10;connecting='';edgeLabel='';
 undoStack:string[]=[];redoStack:string[]=[];private gesture:{kind:'node'|'pan';x:number;y:number;node?:Node;ox:number;oy:number;dirty?:boolean}|null=null;
 t(en:string,tr:string){return this.language==='tr'?tr:en} label(type:string){return this.language==='tr'?turkish[type]:labels[type]||type}
 get selected(){return this.graph.nodes.find(n=>n.id===this.selectedId)}
 hint(type:string){const h=hints[type];return h?this.t(h[0],h[1]):''}
 propertyKeys(node:Node){return [...new Set([...Object.keys(defaults[node.type]||{}),...(node.type==='Validate'?['schemaId']:[]),...Object.keys(node.config)])]}
 propertyValue(key:string){try{return JSON.parse(this.configText)[key]||''}catch{return ''}}
 setProperty(key:string,value:string){try{const config=JSON.parse(this.configText);if(key==='schemaId'&&!value.trim())delete config[key];else config[key]=value;this.configText=JSON.stringify(config,null,2)}catch{this.configError=this.t('Repair the JSON configuration first.','Önce JSON yapılandırmasını düzeltin.')}}
 ngOnInit(){void this.action(()=>this.load())}
 async api(path:string,body?:unknown){return this.client.request(path,this.token,body)}
 async action(fn:()=>Promise<void>){this.busy=true;this.error='';try{await fn()}catch(e){this.error=e instanceof Error?e.message:String(e)}finally{this.busy=false;this.cdr.markForCheck()}}
 connectorProfiles:{id:string;name:string;operations:string[]}[]=[];
 async load(){[this.versions,this.connectorProfiles]=await Promise.all([this.api('/workflows'),this.api('/connectors')]);this.cdr.markForCheck()}
 chooseConnector(id:string){const node=this.selected;if(!node||node.type!=='HttpRequest')return;this.checkpoint();const profile=this.connectorProfiles.find(p=>p.id===id);node.config=profile?{connection:id,operation:profile.operations[0],...(id.includes('ftp')?{fileName:'customers.csv',pattern:'*.csv'}:{})}:{connection:id,method:id==='local-erp-health'?'GET':'POST'};this.configText=JSON.stringify(node.config,null,2);this.configError=''}
 checkpoint(){this.undoStack.push(JSON.stringify(this.graph));if(this.undoStack.length>50)this.undoStack.shift();this.redoStack=[];this.validation=null;this.savedId=''}
 undo(){if(!this.undoStack.length)return;this.redoStack.push(JSON.stringify(this.graph));this.graph=JSON.parse(this.undoStack.pop()!);this.resetSelection()}
 redo(){if(!this.redoStack.length)return;this.undoStack.push(JSON.stringify(this.graph));this.graph=JSON.parse(this.redoStack.pop()!);this.resetSelection()}
 resetSelection(){this.selectedId='';this.savedId='';this.validation=null;this.connecting=''}
 rename(name:string){if(name!==this.graph.name){this.checkpoint();this.graph.name=name}}
 add(type:string,x=100+this.graph.nodes.length*35,y=80+this.graph.nodes.length*35){if(!this.canDesign||this.graph.nodes.length>=32)return;this.checkpoint();const node={id:crypto.randomUUID().slice(0,8),type,x:Math.max(0,x),y:Math.max(0,y),config:{...(defaults[type]||{})}};this.graph.nodes.push(node);this.select(node)}
 paletteDrag(event:DragEvent,type:string){event.dataTransfer?.setData('text/plain',type)}
 drop(event:DragEvent){event.preventDefault();const type=event.dataTransfer?.getData('text/plain');if(type&&this.types.includes(type)){const r=(event.currentTarget as HTMLElement).getBoundingClientRect();this.add(type,(event.clientX-r.left-this.panX)/this.scale,(event.clientY-r.top-this.panY)/this.scale)}}
 select(node:Node){this.selectedId=node.id;this.configText=JSON.stringify(node.config,null,2);this.configError=''}
 applyConfig(){try{const value:unknown=JSON.parse(this.configText);if(!value||Array.isArray(value)||typeof value!=='object'||Object.values(value).some(v=>typeof v!=='string'))throw new Error(this.t('Use a JSON object with string values.','Metin değerleri içeren JSON nesnesi kullanın.'));if(this.selected){this.checkpoint();this.selected.config=value as Record<string,string>;this.notice=this.t('Node properties applied.','Düğüm özellikleri uygulandı.')}}catch(e){this.configError=e instanceof Error?e.message:String(e)}}
 remove(){if(!this.selected||!this.canDesign)return;this.checkpoint();this.graph.nodes=this.graph.nodes.filter(n=>n.id!==this.selectedId);this.graph.edges=this.graph.edges.filter(e=>e.from!==this.selectedId&&e.to!==this.selectedId);this.resetSelection()}
 port(node:Node,input:boolean){if(!this.canDesign)return;if(input&&this.connecting&&this.connecting!==node.id){if(!this.graph.edges.some(e=>e.from===this.connecting&&e.to===node.id)){this.checkpoint();this.graph.edges.push({from:this.connecting,to:node.id,...(this.edgeLabel?{label:this.edgeLabel}:{})})}this.connecting=''}else if(!input){this.connecting=node.id}}
 deleteEdge(index:number){if(this.canDesign){this.checkpoint();this.graph.edges.splice(index,1)}}
 startNode(event:PointerEvent,node:Node){if((event.target as HTMLElement).closest('button'))return;event.stopPropagation();this.select(node);if(!this.canDesign)return;this.gesture={kind:'node',x:event.clientX,y:event.clientY,node,ox:node.x,oy:node.y};(event.currentTarget as HTMLElement).setPointerCapture(event.pointerId)}
 startPan(event:PointerEvent){if((event.target as HTMLElement).closest('.wf-node,button'))return;this.gesture={kind:'pan',x:event.clientX,y:event.clientY,ox:this.panX,oy:this.panY};(event.currentTarget as HTMLElement).setPointerCapture(event.pointerId)}
 move(event:PointerEvent){const g=this.gesture;if(!g)return;if(g.kind==='node'&&g.node){if(!g.dirty){if(Math.abs(event.clientX-g.x)+Math.abs(event.clientY-g.y)<4)return;this.checkpoint();g.dirty=true}g.node.x=Math.max(0,Math.min(2200,g.ox+(event.clientX-g.x)/this.scale));g.node.y=Math.max(0,Math.min(1400,g.oy+(event.clientY-g.y)/this.scale))}else{this.panX=g.ox+event.clientX-g.x;this.panY=g.oy+event.clientY-g.y}}
 stop(){this.gesture=null}
 zoom(delta:number){this.scale=Math.max(.35,Math.min(2,this.scale+delta))}
 wheel(event:WheelEvent){event.preventDefault();this.zoom(event.deltaY>0?-.1:.1)}
 toggleFocus(){this.focusMode=!this.focusMode;requestAnimationFrame(()=>{this.fit();this.cdr.markForCheck()})}
 fit(){const width=this.viewport?.nativeElement.clientWidth||650,height=this.viewport?.nativeElement.clientHeight||660;const maxX=Math.max(300,...this.graph.nodes.map(n=>n.x+200)),maxY=Math.max(250,...this.graph.nodes.map(n=>n.y+100));this.scale=Math.max(.35,Math.min(1,(width-40)/maxX,(height-70)/maxY));this.panX=20;this.panY=20}
 minimap(event:MouseEvent){const r=(event.currentTarget as SVGElement).getBoundingClientRect();this.panX=300-(event.clientX-r.left)/r.width*2400*this.scale;this.panY=220-(event.clientY-r.top)/r.height*1600*this.scale}
 edgePath(edge:Edge){const a=this.graph.nodes.find(n=>n.id===edge.from),b=this.graph.nodes.find(n=>n.id===edge.to);if(!a||!b)return '';return `M ${a.x+176} ${a.y+38} C ${a.x+235} ${a.y+38},${b.x-60} ${b.y+38},${b.x} ${b.y+38}`}
 edgeX(edge:Edge){return ((this.graph.nodes.find(n=>n.id===edge.from)?.x||0)+176+(this.graph.nodes.find(n=>n.id===edge.to)?.x||0))/2}
 edgeY(edge:Edge){return ((this.graph.nodes.find(n=>n.id===edge.from)?.y||0)+(this.graph.nodes.find(n=>n.id===edge.to)?.y||0))/2+27}
 async validate(){await this.action(async()=>{this.validation=await this.api('/workflows/validate',this.graph)})}
 async save(){await this.action(async()=>{const version:Version=await this.api('/workflows',this.graph);this.savedId=version.id;await this.load();this.notice=this.t('Workflow version saved.','İş akışı sürümü kaydedildi.')})}
 use(version:Version){this.graph=structuredClone(version.graph);this.resetSelection();this.savedId=version.id;this.undoStack=[];this.redoStack=[];this.execution=null;void this.history()}
 async history(){if(this.savedId)await this.action(async()=>{this.executions=await this.api('/workflows/'+this.savedId+'/executions')})}
 async run(){if(!this.savedId)return;await this.action(async()=>{this.execution=await this.api('/workflows/'+this.savedId+'/run',{payload:this.payload,sourceFormat:this.sourceFormat});this.executions=await this.api('/workflows/'+this.savedId+'/executions')})}
 async inspect(id:string){await this.action(async()=>{this.execution=await this.api('/workflow-executions/'+id)})}
}

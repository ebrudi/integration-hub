export interface FieldTreeNode {path:string;label:string;depth:number;branch:boolean}
/** Bounded hierarchy from canonical dot paths; collapse affects presentation only. */
export function fieldTree(paths:readonly string[],collapsed:ReadonlySet<string>):FieldTreeNode[]{
 const nodes=new Map<string,FieldTreeNode>();for(const path of paths.slice(0,200)){if(!path||path.length>200)continue;const parts=path.split('.');if(parts.length>16)continue;for(let i=0;i<parts.length;i++){const key=parts.slice(0,i+1).join('.');if(!nodes.has(key))nodes.set(key,{path:key,label:parts[i],depth:i,branch:i<parts.length-1});else if(i<parts.length-1)nodes.get(key)!.branch=true}}
 const children=new Map<string,FieldTreeNode[]>();for(const node of nodes.values()){const parent=node.path.includes('.')?node.path.slice(0,node.path.lastIndexOf('.')):'';const group=children.get(parent)||[];group.push(node);children.set(parent,group)}
 const result:FieldTreeNode[]=[];const visit=(parent:string)=>{for(const node of children.get(parent)||[]){result.push(node);if(node.branch&&!collapsed.has(node.path))visit(node.path)}};visit('');return result;
}

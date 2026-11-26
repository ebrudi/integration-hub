/** Graph bounds are independent of viewport zoom and panning. */
export function keyboardNodePosition(key:string,shift:boolean,x:number,y:number):{x:number;y:number}|null {
 const step=shift?10:1;
 const vectors:Record<string,[number,number]>={ArrowLeft:[-step,0],ArrowRight:[step,0],ArrowUp:[0,-step],ArrowDown:[0,step]};
 const delta=vectors[key];
 return delta?{x:Math.max(0,Math.min(2200,x+delta[0])),y:Math.max(0,Math.min(1400,y+delta[1]))}:null;
}

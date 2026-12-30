const {Art,mix,R}=require('./pixel.cjs');
// One seamless panorama per region. The upper sky remains transparent for the clock.
const palettes=[
 'df9e9b f7c399 bb849d 96769d 746590 615884 494669 383954 2c2c49 e7a197 ffe1b3',
 'eaa184 ffd098 ca7876 b25f6a 95556d 784865 5c405f 483950 362c46 e69673 ffdd98',
 'bda2c4 ffd3b1 9889b1 817298 676092 564d7c 494368 383657 2e2c4d efa18d ffe6be',
 'a2afd9 ffe1e0 918fc1 7c80b1 6576a6 556391 424e79 333e63 282f51 e2b6cc fff0e8'
].map(s=>s.split(' '));
function draw(i){
 const a=new Art(512,320,9127+i*719),r=n=>a.rand(n),p=palettes[i],W=a.w,H=a.h;
 a.wrap=true;
 let winter=i===3,desert=i===1,alpine=i===2;
 const wave=(x,n,phase=0)=>Math.sin(2*Math.PI*x*n/W+phase);
 // High cirrus, with a sun-facing underside. The skyline crosses the two edges at the same height.
 for(let n=0;n<13;n++){
  let x=r(W),y=29+r(92),w=19+r(64);
  for(let j=0;j<3;j++){let ll=j*w/5; a.box(x+ll+r(10),y-3*j,w-ll-r(12),j===2?2:3,j===0?'ffdfbc77':'fbe1d943')}
  a.box(x-11,y+4,w/2,1,'fff1d791');a.box(x+w+2,y,9,2,'ffe6c966')
 }
 function profile(n,base,high,sharpness,rag){
  const row=[];for(let j=0;j<n;j++)row.push(r(20)+((j&1)?-high*(.52+r(74)*.01):high*.38));
  return Array.from({length:W},(_,x)=>{let u=(x*n/W+.22*wave(x,3,i)+.11*wave(x,2,i+1)+n)%n,k=Math.floor(u),m=u-k;
   return R(base+row[k]+(row[(k+1)%n]-row[k])*(m*(1-sharpness)+sharpness*.5*(1-Math.cos(m*Math.PI)))+wave(x,31,i)*rag+wave(x,56,4)*rag*.47+wave(x,6)*4+r(2))});
 }
 const back=profile(desert?8:alpine?8:winter?14:10,desert?149:137,alpine?57:winter?45:desert?21:30,desert?.95:.12,1.7);
 for(let x=0;x<W;x++){
  let y=back[x],up=back[(x+W-4)%W]-y,h=R(5+Math.max(-2,up*1.8)+wave(x,13)*2);
  a.box(x,y,1,H-y,mix(p[0],p[2],.38));a.box(x,y,1,h,up>0?p[1]:p[0]);
  if(!desert&&up>0){a.box(x,y+h+4,1,r(4)+2,p[0]);if(winter||alpine)a.box(x,y,1,2+h*.52,p[10])}
 }
 for(let z=0;z<17;z++){let x=r(W),y=114+r(48);a.box(x,y,r(80),1+r(2),'ffe0c263');a.box(x+7,y-2,r(32),1,'ffe0c247')}
 if(desert)for(let x of [23,65,78,218,253,279,442])spire(x,166,45+r(26),12+r(18),p[2],p[0]);
 let mid=profile(10,163,desert?13:26,alpine?.13:.74,1.2);
 for(let x=0;x<W;x++){let y=mid[x],d=mid[(x+W-6)%W]-y;a.box(x,y,1,H-y,p[3]);a.box(x,y,1,Math.max(1,4+d*2),d>0?p[2]:mix(p[3],p[2],.45))}
 function spire(x,y,h,w,c,lit){
  let g=R(w*.2);a.poly([x-w,y+2,x-w+g,y-h+9,x-w+g+2,y-h,x+w-3,y-h+1,x+w,y-2,x+w+2,y+3],c);
  a.poly([x-w,y,x-w+g,y-h+7,x-w+g+3,y-h,x+1,y-h,x-1,y-h/2,x-6,y-h/2+4,x-6,y-6],lit);
  for(let k=0;k<5;k++)a.box(x-w+g,y-r(h-6),r(w+1)+3,1,c);
 }
 function fir(x,y,h,c){a.box(x,y-h,1,h,c);for(let j=3;j<h*.92;j+=2){let w=R(j*.19+r(3)*.72);a.box(x-w,y-h+j,w*2+1,1,c);a.box(x-w+1,y-h+j+1,w*2-1,1,c)}}
 function lodge(x,y,h,c){
  a.box(x-5,y-h,11,h,c);a.poly([x-8,y-h,x,y-h-8,x+7,y-h],c);a.box(x-6,y-h,3,1,p[1]);a.box(x-2,y-h+3,2,3,p[10]);a.box(x+2,y-h+3,1,3,p[9]);
  if(h>14){a.l(x,y-h-7,x,y-h-16,c);a.box(x+1,y-h-16,5,2,p[2]);a.box(x-6,y-h+7,13,2,c)}
 }
 for(let x=0;x<W;x+=2+r(6)){
  let y=mid[x];if(desert){if(r(11)==0)spire(x,y+5,15+r(26),5+r(12),p[3],p[2]);}
  else if(!alpine)fir(x,y+3,5+r(10),p[3]);
 }
 if(alpine){
  for(let k=0;k<6;k++){let x=186+k*24;a.box(x,148,24,3,p[4]);a.box(x,147,24,1,p[1]);a.box(x,150,4,37,p[4]);for(let q=0;q<7;q++){a.box(x+4,151+q,7-q,1,p[4]);a.box(x+17+q,151+q,7-q,1,p[4]);}}
 }
 let front=profile(8,185,12,.88,.7);
 for(let x=0;x<W;x++){
  let y=front[x];
  a.box(x,y,1,320-y,p[4]);
  if(x%3==0&&!desert)fir(x,y+4,5+r(13),p[4]);
  if(desert&&x%18==0&&r(4)==1)spire(x,y+2,10+r(20),r(9)+6,p[4],p[3])
 }
 for(let k of [77,283,410]){
  let y=front[k];if(desert){a.box(k-9,y-10,21,12,p[4]);a.box(k-6,y-14,7,4,p[4]);a.box(k+5,y-19,5,10,p[4]);a.box(k+4,y-21,7,2,p[4]);}
  else {lodge(k,y+2,k===283?20:8,p[4]);if(k===283)lodge(k+10,y+2,6,p[4])}
 }
 // Long horizontal specular strokes on the lake, broken by two promontories.
 let water=196;
 for(let y=water;y<H;y++){
  let d=y-water,t=Math.min(1,d/66);a.box(0,y,W,1,mix(p[9],p[5],t));
  for(let k=0;k<10;k++){let x=r(W),width=r(28)+2;
   a.box(x,y,width,1,mix((d<35&&r(2))?p[10]:p[4],p[5],t*.74))}
  if(d<38){a.box(215+r(56)-28,y,6+r(40),1,mix(p[10],p[9],t));a.box(469+r(27),y,3+r(11),1,p[1])}
 }
 if(winter)for(let n=0;n<42;n++){let x=r(W),y=197+r(52),d=5+r(31);a.box(x,y,d,4,p[4]);a.box(x-2,y-1,d+4,2,p[10]);a.box(x+3,y-3,d-5,2,p[1]);}
 if(desert)for(let x=0;x<W;x++){
    let y=R(194+wave(x,2,1)*10+wave(x,4,2)*4);a.box(x,y,1,H-y,p[2]);a.box(x,y,1,2,p[1]);
    let k=R(221+wave(x,3)*19+wave(x,5)*6);a.box(x,k,1,H-k,p[4]);a.box(x,k,1,3,p[0]);a.box(x,k+6,1,4,p[3])
 }
 for(let j=0;j<2&&!desert;j++){
  let c=p[5+j],base=204+17*j;
  for(let x=0;x<W;x++){
   let shape=wave(x,3,2*j+1)+.57*wave(x,7,j+1)+.28*wave(x,11)-.03;
   if(shape<0)continue;
   let y=base-R(shape*(10+j*7));a.box(x,y,1,base-y+2,c);
   if(!desert&&x%3===0)fir(x,y+3,4+r(16+j*6),c);
   if(x%11===0)a.box(x-5,base+3+r(7),r(16),1,c)
  }
 }
 for(let x=0;x<W;x++){
  let y=R(262+wave(x,2)*17+wave(x,7)*5);
  a.box(x,y,1,H-y,p[7]);if(!desert&&x%6===0)fir(x,y+8,10+r(34),p[7]);
  if(desert&&x%21===0)spire(x,y+5,9+r(15),5+r(16),p[7],p[6]);
  a.box(x,y+28+R(wave(x,5)*11),1,H-y,p[8])
 }
 return a
}
module.exports=draw;

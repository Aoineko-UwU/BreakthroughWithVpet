// 营地木作。梯档中心线和木台顶面保持既有位置，木纹按每根木料的弯曲和节疤走向起稿。
const {Art,R}=require('./pixel.cjs');
const {ink,night,aubergine,plum,wood,rust,coral,amber,honey,milk,pen,leaves}=require('./grove.cjs');
const {studio}=require('./woodland.cjs');
const {finish,tendril,turf,soil}=require('./strata.cjs');

function ladder(){
 const a=new Art(28,121,890);
 const {rect,line,shape}=pen(a);
 // 两根立柱的明暗面一致，凿口与剥皮各画各的。
 for(const x of [1,21]){
   rect(ink,x,0,6,121);rect(plum,x+1,1,4,119);rect(wood,x+2,1,3,118);
   for(let j=1;j<119;){
     const h=4+a.rand(16);
     line(rust,x+4,j,x+4,j+R(h*.6),x+3,j+h);j+=h+a.rand(9);
   }
   rect(ink,x,116,6,5);rect(aubergine,x+1,117,4,3);
 }
 for(const [x,y,d] of [[3,17,1],[4,82,1],[24,45,-1],[23,91,1]]){
   line(plum,x,y-4,x+d,y-2,x+d,y+2,x,y+4);
   line(ink,x,y-1,x,y+1);
 }
 for(let n=0;n<10;n++){
   const y=n*12+3,dx=8+a.rand(10);
   rect(ink,1,y,26,6);rect(plum,2,y+1,23,4);
   rect(rust,3,y+1,21,2);rect(wood,dx-2,y+2,7,2);
   line(coral,6,y+1,dx,y+1);rect(amber,dx+1,y+1,2+a.rand(3));
   if(n===3||n===8)line(plum,dx-2,y+1,dx,y+2,dx+3,y+2);
   for(const x of [2,22]){
     rect(aubergine,x,y,4,6);rect(wood,x,y+1,4,3);
     if(n===0||n===9||n===5){
       line(rust,x-1,y+3,x+4,y);line(amber,x-1,y+5,x+4,y+2);
       line(rust,x+2,y+5,x+4,y+4);
     }else{
       rect(night,x+1,y+2,2,2);rect('c29079',x+1,y+1,2);
     }
   }
 }
 for(const [x,y,j] of [[0,16,1],[26,75,-1],[0,101,1]]){
   line(leaves[1],x,y-4,x+2*j,y+1,x,y+6);
   shape(leaves[3],x,y+1,x+4*j,y-1,x+3*j,y+2,x,y+3);
   line(leaves[4],x,y+2,x+3*j,y);
 }
 return finish(a);
}
function timber(a,x,u,y,id){
 const {rect,line,shape}=pen(a),w=u-x;
 rect(ink,x,y,w,14);
 shape(plum,x,y+4,x+2,y+1,u-3,y+1,u-1,y+3,u-1,y+11,u-5,y+12,x+1,y+12);
 shape(wood,x+1,y+2,x+3,y+1,u-2,y+1,u-2,y+8,u-8,y+10,u-17,y+8,x+6,y+9,x+2,y+7);
 rect(rust,x+1,y+1,w-3,3);
 line(coral,x+2,y+1,u-4,y+1);
 const k=R(x+w*(id%2?.32:.65));
 line(wood,x+2,y+3,k-10,y+3,k-5,y+2,k+4,y+3,u-3,y+3);
 line(plum,x+4,y+7,k-9,y+6,k-6,y+8,k,y+9,k+11,y+7,u-3,y+7);
 line(aubergine,x+1,y+10,x+7,y+10,x+10,y+11,x+18,y+11);
 if(id%3!==2){
   shape(rust,k-9,y+5,k-4,y+3,k+3,y+3,k+6,y+6,k+1,y+8,k-5,y+7);
   a.oval(k-1,y+6,4,2,plum);a.oval(k,y+6,2,1,night);
   line(coral,k-3,y+4,k+1,y+4,k+4,y+5);
 }else line(night,k+11,y+10,k+2,y+9,k-4,y+6,k-10,y+6);
 for(let j=x+3;j<u-4;){
   const l=2+a.rand(6);rect(amber,j,y+1,Math.min(l,u-j-2));j+=l+3+a.rand(14);
 }
}
function binding(a,x,y,rope){
 const {rect,line}=pen(a);
 rect(ink,x-1,y,7,14);rect(aubergine,x,y+1,5,12);rect(plum,x+1,y+1,3,11);
 if(rope){
   for(let i=0;i<3;i++){
     line(wood,x-1,y+5+i*3,x+5,y+2+i*3);
     line(rust,x-1,y+4+i*3,x+5,y+1+i*3);line(amber,x,y+3+i*3,x+2,y+2+i*3);
   }
 }else{
   for(const i of [2,9]){rect(ink,x+1,y+i,3,3);rect(rust,x+1,y+i,2,2);rect(honey,x+1,y+i,2);}
   rect('947075',x+1,y+1,3);
 }
}
function beam(platform){
 const w=platform?276:152,a=new Art(w,platform?40:14,277),{line,shape}=pen(a);
 const {limb}=studio(a);
 if(!platform){
   timber(a,0,w,0,1);
   line(plum,86,8,91,6,103,6,109,4,122,5,126,6,134,6);
   line(rust,75,5,91,4,107,5,115,4,119,5);
   line(night,99,12,107,10,122,11,134,9);
   for(const x of [4,12,135,143])binding(a,x,0,x===4||x===143);
 }else{
   // 由承重弯枝托住错缝木板，遮挡较深处压暗。两端保持玩家可辨的平面。
   const branch=[ink,night,aubergine,plum,wood];
   limb(branch,3,6,14,8,35,23,11,71,16,9,121,16,6);
   limb(branch,3,50,17,8,71,25,7,89,24,5,107,14,4);
   limb(branch,3,117,16,6,152,24,10,203,16,10,223,19,11,266,17,8);
   limb(branch,3,194,16,4,212,26,7,244,15,5);
   line(wood,30,22,41,22,54,19);line(plum,134,23,151,26,177,21);
   const cuts=[0,48,119,171,234,276];
   for(let i=1;i<cuts.length;i++)timber(a,cuts[i-1],cuts[i],4,i);
   for(const x of [4,46,117,169,232,267])binding(a,x,4,x===46||x===232);
   for(const [x,len] of [[1,16],[57,22],[97,9],[145,32],[183,5],[227,16],[251,23]]){
     shape(turf[1],x,5,x+len,4,x+len-1,9,x+R(len*.73),8,x+R(len*.56),12,x+6,8,x+3,10);
     for(let i=x;i<x+len;i++){
       const t=a.rand(4);
       a.box(i,4,1,3+t,turf[3]);a.box(i,4,1,1+R(t*.4),turf[5]);
       if(t===1)line(turf[6],i,4,i-1,2-a.rand(2));
     }
   }
   for(const q of [[16,18,11,2,-4],[53,14,20,2,-2],[64,12,11,2,4],[152,15,21,2,4],
     [157,10,20,2,2],[165,13,10,2,1],[218,21,11,2,-4],[245,15,19,2,2],[262,14,10,2,4]])tendril(a,...q);
 }
 return finish(a);
}
module.exports={ladder,beam};

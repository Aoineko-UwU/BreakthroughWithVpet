// 林下近景。每张图单独安排结构与落脚面，苔色朝右上，朝地的面保留冷暗色。
const {R} = require('./pixel.cjs');
const {ink,night,aubergine:violet,plum,wood,rust,coral,amber,honey,moss,stone,leaves} = require('./grove.cjs');

function stump(s,k){
 const {shape,line,rect,foot}=s;
 if(k===6){
   shape(ink,2,24,7,17,6,6,11,3,21,2,26,6,25,13,28,20,31,23,30,25,9,24);
   shape(violet,4,24,9,17,8,7,24,6,24,13,27,22,23,21,18,23,10,22);
   shape(plum,13,9,24,6,23,13,27,22,22,18,21,13,18,18,20,23,14,22,15,17);
   shape(wood,18,8,25,6,24,14,28,21,24,18,22,12,19,14);
   shape(rust,6,7,9,4,14,2,21,2,26,5,25,8,20,10,12,10);
   shape(amber,8,6,13,3,20,3,24,5,23,8,18,10,11,9);
   shape(ink,10,6,14,4,20,4,22,6,21,8,15,9,11,8);
   line(plum,13,7,17,8,20,7);line(honey,21,3,24,5,23,6);
   line(plum,13,8,11,12,12,15,10,17);line(night,19,9,18,12,19,14);
   line(rust,24,9,24,12,27,17);line(wood,14,22,16,19,16,16);
   foot(8,24,[[-1,0,4]]);
 }else{
   shape(ink,1,18,5,14,7,5,11,2,19,3,22,6,21,10,25,17,16,17,12,18);
   shape(plum,3,17,8,12,8,6,21,6,20,11,24,17,17,15,11,17,14,9,10,13);
   shape(wood,14,8,21,6,20,10,22,14,19,12,18,10,16,13);
   shape(rust,6,6,10,3,14,2,20,3,22,6,18,9,12,9);
   shape(amber,7,6,12,3,17,3,21,5,19,7,14,8,10,7);
   line(rust,16,5,13,5,12,6,17,6,19,4);line(honey,18,3,21,5);
   line(violet,16,8,15,11,16,13,13,16);line(rust,20,9,21,12,24,15);
   shape(leaves[2],3,15,6,9,11,10,9,12,9,16);line(leaves[4],4,12,7,10,10,11);
 }
}

function rock(s,k){
 const {shape,line,rect}=s;
 function facet(x,y,w,h,tilt,grass){
   const p=(c,...v)=>shape(c,...v.map((n,i)=>i%2?y+R(h*n/10):x+R(w*n/10)));
   p(stone[0],0,8,1,4,tilt,1,7,0,9,3,10,8,9,10,2,10,0,9);
   p(stone[1],0,8,1,5,tilt,1,7,1,9,3,9,7,6,9,2,9);
   p(stone[2],tilt,1,7,0,9,3,9,6,7,7,5,4,3,5,1,4);
   p(stone[3],tilt,1,7,0,9,3,7,4,5,3,3,4);
   if(!grass)return;
   p(moss[1],0,6,1,3,tilt,0,7,0,9,3,7,3,6,5,6,3,4,5,4,4,2,6);
   p(moss[2],1,4,tilt,0,7,0,9,2,7,2,6,3,4,2,3,4);
   line(moss[3],x+R(w*.33),y+1,x+R(w*.65),y,x+R(w*.81),y+1);
   rect(moss[4],x+R(w*.63),y,2);
 }
 if(k===3){
   facet(19,3,24,22,4,true);facet(1,11,29,16,3,true);facet(30,17,17,10,5,false);
   line(stone[1],36,10,33,14,34,16,31,19);line(stone[3],34,15,35,17);
   shape(stone[2],7,22,11,18,18,17,22,22,17,21,14,23);
   line(stone[3],21,19,23,18,25,19);line(stone[1],14,16,16,18,15,21,18,23);line(moss[2],3,17,6,14,11,14);
   rect(moss[3],8,13,3);rect(moss[3],22,15,2);rect(moss[2],21,16,2);
 }else if(k===28){facet(10,2,16,14,3,true);facet(1,8,12,8,4,true)}
 else {facet(1,2,12,5,4,false);facet(12,3,8,4,2,false);facet(22,5,4,2,5,false)}
}
// 沿叶轴长出成对的羽片。三张蕨的主叶弯曲程度和高低不同。
function ferns(s,k){
 const {shape,line,roll}=s;
 function leaf(x,y,u,v,b,c){
   const n=Math.max(3,R(Math.hypot(u,v)/2.5));
   let X=x,Y=y;
   for(let i=1;i<=n;i++){
     const t=i/n,d=R(x+u*t),e=R(y+v*t-b*4*t*(1-t));
     const h=t>.85?1:t>.5?2:3;
     line(leaves[c],X,Y,d,e);
     const sign=u<0?-1:1;
     shape(leaves[c],X,Y,d-sign*h,e-h,d,e,d+sign*h,e+1,d,e+2);
     line(leaves[Math.min(5,c+1)],d,e,d+sign*h,e+roll(2)-1);
     X=d;Y=e;
   }
 }
 if(k===4){
   leaf(12,20,-11,-8,4,1);leaf(12,20,-4,-17,2,2);leaf(13,20,11,-12,5,3);leaf(13,20,7,-3,4,2);
 }else if(k===20){
   leaf(7,12,-5,-8,1,1);leaf(7,12,5,-9,2,3);leaf(7,12,7,-3,1,2);
 }else{
   leaf(12,20,-10,-11,3,1);leaf(12,20,4,-13,3,2);leaf(26,20,-5,-16,1,2);
   leaf(26,20,7,-13,3,3);leaf(36,20,9,-5,4,3);leaf(23,20,-7,-3,4,1);
   leaf(35,20,-1,-7,2,1);
 }
}
function fungi(s,k){
 const {shape,line,a,rect}=s;
 function cap(x,y,w,h,lean,sun){
   const u=x+lean,v=y-h,r=R(w*.78);
   shape(night,x-2,y+1,u-2,v,u+2,v,x+2,y,x+1,y+1);
   line(rust,x-1,y,u-1,v);line(sun?honey:amber,x,y,u,v);
   a.oval(u,v,w,R(w*.38),plum);
   shape(sun?rust:wood,u-w,v,u-w+1,v-r*.67,u+1,v-r-1,u+w-1,v-r*.62,u+w,v+1,u,v);
   shape(sun?amber:coral,u-w+2,v-1,u-2,v-r+1,u+1,v-r,u+w-1,v-2,u+w,v,u+1,v-1);
   rect(honey,u+1,v-r+1,2);if(w>4)rect(sun?coral:amber,u-3,v-2,2);
 }
 if(k===7){cap(13,15,6,8,0,false);cap(6,15,3,4,-1,false)}
 if(k===17)cap(9,17,8,9,1,false);
 if(k===18){cap(13,17,6,10,-2,false);cap(19,17,4,5,2,false);cap(6,17,3,3,-2,false)}
 if(k===27){cap(7,15,5,8,-1,true);cap(16,15,4,7,0,true);cap(20,15,3,3,2,true)}
}

function thicket(s,k){
 const {branch,line,shape,foot,rect,crown,a}=s;
 if(k===9){
   const small=a.w===37;
   crown(leaves,small?[[11,15,8,6,-.24],[20,12,9,8,.08,2],[27,15,6,5,.05],[18,18,6,4,-.27]]:
     [[14,16,11,6,-.22],[29,13,13,9,.04,3],[42,15,9,6,.12,-1],[25,18,11,5,-.31]]);
   const flowers=small?[[11,14],[22,10],[26,14]]:[[9,16],[17,14],[34,10],[37,14],[42,17]];
   for(const [x,y] of flowers){
     rect(coral,x-1,y,3,2);rect(amber,x,y-1,2);a.p(x+1,y,honey);
   }
 }else if(k===12){
   branch(1,1,5,15,5,7,33,3,6,50,1,6);
   branch(4,1,6,7,9,4,5,15,2,10,21,1);
   branch(17,1,6,14,11,4,19,21,3,18,32,1,15,37,1);
   branch(18,20,2,24,18,2,26,13,1);
   branch(31,1,6,33,7,3,31,12,1,34,20,1);
   branch(47,1,7,40,11,4,43,23,2,38,28,1);
   line(wood,15,2,16,9,20,19,21,24);line(wood,46,4,42,10,44,20);
   for(const [x,y,n] of [[9,5,8],[27,4,4],[38,6,6]]){
     for(let i=0;i<n;i++){
       const d=R(x+Math.sin(i*.84)*2),b=y+i*4,m=i%2?1:-1;
       line(leaves[1],d,b,R(x+Math.sin((i+1)*.84)*2),b+4);
       shape(leaves[i%3?2:3],d,b,d+3*m,b+1,d+4*m,b+4,d+m,b+3);
     }
   }
 }else if(k===26){
   branch(3,17,1,11,15,4,24,14,5,34,10,4,42,2,1);
   branch(17,15,4,12,10,2,11,5,1);branch(32,11,3,37,12,2,42,9,1);
   line(wood,14,13,22,12,27,13,35,8);line(rust,34,9,38,6);
   foot(22,18,[[-15,0,4],[8,0,3],[13,0,3]]);
 }else{
   branch(1,17,3,12,13,5,21,16,4,36,11,4,43,17,2);
   for(const [x,y,t] of [[6,6,-4],[13,2,4],[22,5,-1],[31,1,6],[39,6,3]]){
     shape(violet,x-5,18,x-2,12,x+t,y,x+2,11,x+4,18);
     shape(wood,x-1,15,x+t,y,x+2,12,x+4,17);
     line(coral,x-3,14,x+t,y,x+1,9);line(amber,x+t,y,x+t,2+y);
   }
 }
}
function crate(s,k){
 const {rect,line}=s;
 rect(ink,1,1,26,25);rect(wood,2,2,24,22);
 for(const x of [4,9,15,21]){rect(plum,x,5,2,17);line(violet,x,18,x,14,x+1,11,x,6)}
 line(rust,7,20,7,14,8,11);line(rust,13,5,12,9,13,13);
 line(plum,17,21,19,17,18,13,19,8);line(rust,20,14,20,17,19,19);
 for(const [x,u] of k===19?[[5,22],[22,5]]:[[22,5]]){
   for(const [i,c] of [rust,wood,plum,night].entries())line(c,x,3+i,u,20+i);
 }
 for(const x of [2,23]){rect(rust,x,2,3,22);rect(wood,x,3,1,21)}
 for(const y of [2,21]){
   rect(wood,2,y,24,4);rect(rust,2,y,24,2);rect(coral,3,y,21);
   for(const x of [3,22]){rect(violet,x,y,3,3);rect(stone[3],x+1,y,2)}
 }
 if(k===19){rect(stone[1],11,11,6,5);rect(stone[3],12,11,4,3);rect(honey,14,12,1)}
}
module.exports=function understory(s,k){
 if([6,21].includes(k))return stump(s,k);
 if([3,22,28].includes(k))return rock(s,k);
 if([4,20,25].includes(k))return ferns(s,k);
 if([7,17,18,27].includes(k))return fungi(s,k);
 if([9,11,12,26].includes(k))return thicket(s,k);
 if([10,19].includes(k))return crate(s,k);
 throw Error('没有原稿 '+k);
};

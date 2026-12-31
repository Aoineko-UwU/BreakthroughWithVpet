// Terrain is painted continuously across an entire contour. All dimensions are world units.
const fs=require('node:fs'),{Art,R,mix,themes,folder}=require('./pixel.cjs');
const palette=[
 '271f37 432c41 624052 805060 aa685c d78c63 35454b 537657 99b956 ffe58e',
 '37213b 663149 934653 bb5b50 e28252 f89e57 863b46 c95841 f7aa4f ffe19b',
 '24223c 383046 504560 685574 86708c b4989b 383e53 557071 98a87a ffdda2',
 '23213e 363053 48446b 615f89 7578aa a0aed5 54649f 95b3de e1e8fb fff7f1'
].map(x=>x.split(' '));
// Hand-specified walking surfaces. Endpoints have at least two flat units on either side.
const profiles={
 Glade:[[0,0],[12,0]],
 Rise:[[0,0],[3,0],[9,3],[12,3]],
 Hollow:[[0,0],[2,0],[5,-1.5],[9,-1.5],[12,0],[14,0]],
 Descent:[[0,0],[2,0],[6,-2],[8,-2],[10,-3],[12,-3]]
};
function paint(mask,i,seed=265){
 const {w,h}=mask,a=new Art(w,h,seed),g=palette[i],r=n=>a.rand(n);
 // Large fractured rock faces. The strata tilt from one formation to the next.
 a.box(0,0,w,h,g[2]);
 for(let y=-6;y<h+20;){
  let height=6+r(i===1?6:16);
  for(let x=-20;x<w;){
   let dx=10+r(i===1?55:31),k=r(5),line=y+r(4),b=line+height,slant=i==1?6:3+r(6);
   let c=mix(g[2],g[k<2?1:3],.15+r(70)/100);
   a.poly([x,line+4,x+slant,line,x+dx-6,line,x+dx,line+3,x+dx-4,b-2,x+dx-10,b,x,b],c);
   a.l(x+slant,line,x+dx-6,line,mix(c,g[4],.3));
   if(!r(3))a.l(x+dx-6,line,x+dx-2,line+3,g[1]);
   if(!r(3))a.box(x+4,line+5,3+r(6),1,mix(c,g[4],.45));
   if(i===3&&!r(3)){a.l(x+6,line,x+9,b-4,g[4]);a.l(x+9,b-4,x+7,b,g[1])}
   x+=dx-2;
  }y+=height-2;
 }
 for(let k=0;k<w*h/180;k++){
  let x=r(w),y=r(h),dx=2+r(5);
  a.box(x,y,dx,1,g[1]);a.box(x+1,y-1,dx-1,1,g[3]);a.box(x+1,y-2,dx-2,1,g[4]);
 }
 // Shade by distance to exposed edges, including cave ceilings and hollows.
 let dist=new Uint16Array(w*h);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  let k=y*w+x;if(mask.get(x,y)&255)dist[k]=1+Math.min(x?dist[k-1]:254,y?dist[k-w]:0);
 }
 for(let y=h-1;y>=0;y--)for(let x=w-1;x>=0;x--){
  let k=y*w+x;
  dist[k]=Math.min(dist[k],1+(x<w-1?dist[k+1]:254),1+(y<h-1?dist[k+w]:254));
 }
 let fringe=4;
 for(let x=0;x<w;x++){
  if(!r(4))fringe=3+r(4);
  let depth=fringe+(!r(6)?r(3):0),d=0;
  if(x<4||x>=w-4)depth=4;
  for(let y=0;y<h;y++){
   let k=y*w+x,n=dist[k];if(!n){a.p(x,y,0);d=0;continue}
   let c=mix(a.get(x,y),g[0],Math.min(.94,Math.floor(n/7)*.12));
   if(n<=2)c=g[n-1];
   if(d<=depth+4){
    if(d===depth+4&&r(4)===0)c=g[4];
    if(d===depth+2)c=g[3];if(d===depth+1)c=g[0];
    if(d<=depth)c=g[d===0?9:d===1?8:d===depth?6:7];
    if(d===1&&x%13<5)c=g[9];
    if(d===2&&(x%9<3||i===3))c=g[8];
   }
   a.p(x,y,c);d++;
  }
 }
 return a;
}
function sprite(a,file,write){
 write(a,file,'Assets/Textures/Map/Briar.png');
 let f=file+'.meta',src=fs.readFileSync(f,'utf8');
 let m=src.replace(/spritePixelsToUnits: .*/,'spritePixelsToUnits: 16').replace('spriteMeshType: 1','spriteMeshType: 0')
 .replace('spriteGenerateFallbackPhysicsShape: 1','spriteGenerateFallbackPhysicsShape: 0');
 if(m!==src)fs.writeFileSync(f,m)
}
function modules(i,write){
 let dir=folder(i)+'Surfaces/';fs.mkdirSync(dir,{recursive:true});
 for(let [j,[name,line]] of Object.entries(profiles).entries()){
  let [w,end]=line.at(-1),top=Math.max(...line.map(p=>p[1])),bottom=Math.min(...line.map(p=>p[1]))-10;
  let mask=new Art(w*16,16*(top-bottom));
  for(let k=1;k<line.length;k++){
   let [x,y]=line[k-1],[xx,yy]=line[k];
   for(let q=x*16;q<xx*16;q++){
    let edge=R(16*(top-y)-(q+.5-x*16)*(yy-y)/(xx-x));mask.box(q,edge,1,160,'ffffff');
   }
  }
  let a=paint(mask,i,539+71*j+11*i);
  // Both cut ends fade into the same core, regardless of the height change.
  for(let x=0;x<a.w;x++)for(let y=0;y<a.h;y++){
   let c=a.get(x,y);if(!(c&255))continue;
   let u=Math.min(x,a.w-1-x),d=y-16*(top-(x<a.w/2?0:end)),g=palette[i];
   if(u<10&&d>=0)a.p(x,y,mix(c,d<6?g[[9,8,7,7,6,0][d]]:mix(g[2],g[0],Math.floor(d/6)*.1),1-u/10));
  }
  sprite(a,dir+themes[i]+'_'+name+'.png',write)
 }
}
// 森林路面上下各多留 4 像素，中心与碰撞均不随草尖高度变化。
const forestPadding=4;
module.exports=Object.assign(modules,{profiles,paint,sprite,forestPadding});

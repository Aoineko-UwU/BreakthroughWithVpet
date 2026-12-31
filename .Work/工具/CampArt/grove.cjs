// 森林共用色板与笔触。各层均以原生像素绘制，不依赖概念稿或任意比例采样。
const ink='1a1830',night='24203e',aubergine='352647',plum='563351',wood='794058',rust='ae5a54',
  coral='eb795b',amber='ffb461',honey='ffdc83',milk='fff1b0';
const leaves=['19213b','20334b','26505a','367064','609060','9bab60','d2bd67','ffe38b'];
const fire=['42233f','693046','a74346','d15c43','ef804b','ffae59','ffda79','fff0aa'];
const stone=['201c35','30294a','47405d','645773','947075','c29079'];
const moss=['23263d','284550','426656','697e50','a29d4c','dbc75c','ffe391'];
const palette=[ink,night,aubergine,plum,wood,rust,coral,amber,honey,milk,...leaves,...fire,...stone,...moss];
function pen(a){
 const line=(c,...v)=>{for(let i=2;i<v.length;i+=2)a.l(v[i-2],v[i-1],v[i],v[i+1],c)};
 const shape=(c,...p)=>a.poly(p,c);
 const rect=(c,x,y,w,h=1)=>a.box(x,y,w,h,c);
 return {line,shape,rect};
}
function blossom(a,x,y,c){
 a.box(x-2,y-1,5,2,c);a.box(x-1,y-2,2,4,c);a.box(x,y-1,2,1,honey);
}
function lantern(a,x,y){
 const {rect,line,shape}=pen(a);
 rect(ink,x-1,y-12,3,5);
 shape(ink,x-8,y-5,x-3,y-9,x+3,y-9,x+8,y-5,x+5,y+6,x+3,y+9,x-3,y+9,x-5,y+6);
 rect(wood,x-8,y-6,17,2);rect(coral,x-5,y-8,10);
 rect(rust,x-5,y-4,11,10);rect(amber,x-4,y-4,9,9);rect(honey,x-3,y-3,7,7);
 rect(milk,x-2,y-2,4,5);
 for(const u of [-3,3])rect(rust,x+u,y-4,1,9);
 rect(ink,x-6,y+5,13,2);rect(rust,x-3,y+7,7);
 rect(coral,x-1,y+9,3,5);rect(rust,x,y+13,2,3);
}
// 石缝以大块面分开，崩口仅画在石面顶部
function block(a,x,y,w,h,tone=2){
 const {rect,shape,line}=pen(a);
 const bevel=Math.min(4,Math.floor(h/4),Math.floor(w/5));
 const b=bevel,c=stone[tone],ht=stone[tone+1];
 shape(c,x+b,y,x+w-2,y,x+w,y+b,x+w-1,y+h-b,x+w-b-1,y+h,x+b,y+h,x,y+h-2,x,y+b);
 shape(stone[tone-1],x,y+h-b-2,x+w*.52,y+h-3,x+w-2,y+h-6,x+w-1,y+h-b,x+w-b-1,y+h,x+b,y+h,x,y+h-2);
 line(ht,x,y+b,x+b,y,x+w-3,y);
 if(w>15){
  rect(ht,x+3,y+1,Math.floor(w*.4),2);
  rect(stone[tone-1],x+w-7,y+Math.floor(h/2),4,2);
  if(a.rand(3)===0)line(stone[tone-1],x+8,y+1,x+7,y+4,x+10,y+5,x+8,y+9);
 }
}
module.exports={palette,pen,blossom,lantern,block,leaves,fire,stone,moss,ink,night,aubergine,plum,wood,rust,coral,amber,honey,milk};

// 林灯湖岸第二稿。各层均以原生像素绘制，不依赖概念稿或任意比例采样。
const {Art}=require('./pixel.cjs');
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
// 台阶状的叶尖与负形，分层描出树冠转折
function spray(a,x,y,side,c,n=1){
 const s=side; const {shape}=pen(a);
 shape(c,x,y,x+s*2*n,y-n,x+s*5*n,y-n*3,x+s*4*n,y,x+s*n,y+n);
}
function crown(a,x,y,rx,ry,cl,light,side=1){
 const m=Math.max(7,Math.floor(rx/2.7));
 const knots=[];
 for(let j=0;j<=m;j++){
   const t=j/m, xx=x+Math.round(rx*(t*2-1));
   const h=Math.sqrt(1-(t*2-1)**2);
   const d=ry*h*(.92+a.rand(20)/100);
   knots.push([xx,Math.round(y-d-ry*.14*(2*t-1)*side),Math.round(y+d*.78+a.rand(4)-2)]);
 }
 // 用错位的前后两排叶片区分背光面
 const base=cl[0],mid=cl[1];
 a.poly([...knots.flatMap(q=>[q[0],q[1]]),...knots.slice().reverse().flatMap(q=>[q[0],q[2]])],base);
 for(let j=0;j<m;j++){
   const [u,top,bottom]=knots[j], [v,next,bot]=knots[j+1];
   const d=bottom-top,depth=Math.round(d*(.36+a.rand(35)*.01));
   const end=Math.round((bot-next)*.52);
   a.poly([u,top,v,next,v+1,next+end,u+3,top+depth+2,u,top+depth],mid);
   if(d>3){
    spray(a,u+1,bottom-1,side,base);
    if(a.rand(3))spray(a,u,top+depth,side,mid);
   }
 }
 for(let j=0;j<m;j++){
   const [u,top,bottom]=knots[j], [v,next,bot]=knots[j+1];
   const direct=side*(u-x)/rx;
   if(direct<-.45&&a.rand(3))continue;
   const band=light+(direct>.35&&light>1?1:0);
   const color=cl[Math.min(band,cl.length-2)];
   const h=Math.min(9,Math.ceil((bottom-top)*(.15+.15*direct)))+a.rand(3);
   if(h<2)continue;
   a.poly([u,top,v,next,v+1,next+h,u+1,top+h-1],color);
   spray(a,u,top+1,side,color);
   if((direct>.15||a.rand(4)===0)&&light>1) {
    const hi=cl[Math.min(band+1,cl.length-1)];
    if(j%4===1 || j%4===2)spray(a,u+1,top+1,side,hi);else a.box(u+1,top,2+(h%3),2,hi);
    if(a.rand(2))a.box(u-2,top+2,3,2,hi);
   }
 }
}
function vine(a,x,y,len,side=1){
 const {line}=pen(a);
 let dx=x;
 for(let j=0;j<len;j++){
  const d=j%11===0?a.rand(3)-1:0;
  line(leaves[0],dx,y+j,dx+d,y+j+1);dx+=d;
  if(j%5===0){
   const k=(j%2?1:-1)*side;
   a.poly([dx,y+j,dx+4*k,y+j+1,dx+3*k,y+j+5,dx,y+j+3],leaves[j<len*.35?1:2]);
   if(k===side)line(leaves[3],dx+2*k,y+j+1,dx+3*k,y+j+3);
  }
 }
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
function alder(){
 const a=new Art(232,218,41),{shape,line,rect}=pen(a);
 // 三处开口让树冠间能透出天空
 for(const [x,y,u,v] of [[14,103,30,30],[42,75,41,18],[93,68,44,21],[162,56,38,17],[199,63,30,17],[188,31,34,17]])
  crown(a,x,y,u,v,leaves,2);
 for(const q of [[185,60,35],[190,70,15],[209,59,21],[58,83,35],[116,65,49],[122,69,24],[25,112,41]])vine(a,...q);
 // 树干与上扬的主枝
 shape(ink,0,42,36,57,60,83,58,45,78,41,80,75,94,104,113,96,138,91,163,69,169,43,176,49,174,70,159,87,186,85,202,79,190,88,156,94,141,104,118,111,104,128,100,153,108,180,128,197,158,209,176,217,20,217,39,186,52,158,50,134,41,111,0,80);
 shape(aubergine,2,50,39,67,56,93,68,107,66,66,73,60,88,114,106,103,138,96,155,82,143,99,113,110,98,126,93,151,106,184,123,197,139,207,105,204,91,186,88,199,104,216,75,216,79,197,75,179,67,161,68,127,50,101,2,72);
 shape(plum,130,100,154,87,139,101,110,112,96,129,92,153,85,138,92,121,106,108);
 shape(plum,76,114,79,100,86,119,82,138,80,164,74,145);
 shape(plum,95,165,107,185,119,195,137,204,122,201,99,189,92,177);
 shape(plum,58,95,69,111,71,131,64,113);
 shape(wood,98,130,111,111,134,103,113,115,96,139);
 shape(wood,98,159,103,178,119,194,112,192,101,180,96,170);
 line(plum,151,92,166,89,180,89);
 line(wood,154,84,167,72,171,57);
 line(wood,97,146,97,151,100,160);line(wood,88,181,92,187,99,191);
 line(plum,60,181,63,176,63,156);line(plum,75,160,78,168,84,171);line(aubergine,53,135,56,148,53,158);
 // 树皮的暗槽、树结、绳结
 shape(ink,55,203,65,175,65,149,72,174,69,190);
 shape(ink,94,182,105,196,114,201,99,195);
 a.oval(79,155,5,9,ink);a.oval(80,154,3,5,plum);a.oval(81,155,2,3,ink);
 line(ink,73,139,77,144,83,145);line(plum,66,144,63,140,62,129);
 for(const [x,y,w] of [[100,123,6],[107,115,8],[118,109,10],[101,171,7],[105,177,4]]){
   a.oval(x,y,w,2,ink);a.oval(x,y-1,w-1,2,rust);rect(coral,x-w+4,y-3,w*2-6,2);rect(honey,x+1,y-2,w-3);
 }
 // 树枝挂灯
 shape(ink,132,101,153,107,172,106,184,95,177,108,158,112,143,111,128,106);
 line(ink,159,107,170,100,173,93);line(plum,143,106,155,109,169,107);line(ink,182,99,190,94);
 line(ink,145,110,145,161);line(wood,147,111,147,119);
 rect(ink,141,106,8,4);rect(wood,141,107,7);
 lantern(a,145,165);
 // 迎光的小叶与深色树丛
 for(const [x,y,rx,ry,k] of [[14,98,28,19,1],[48,80,29,14,2],[83,66,32,22,2],[121,57,41,19,3],[175,29,50,22,3],[38,38,64,41,1],[131,18,57,28,2],[205,51,21,11,4]])
   crown(a,x,y,rx,ry,leaves,k);
 for(const q of [[124,86,24,11],[147,74,18,10],[181,81,20,10],[205,74,17,8],[84,87,21,9]])crown(a,...q,fire,3);
 for(const q of [[97,87,21],[130,87,16],[161,79,16],[201,78,37],[207,78,18],[48,90,20]])vine(a,...q);
 // 裁出顶部的树荫
 shape(leaves[0],0,0,162,0,149,14,118,23,85,22,74,39,48,52,0,55);
 for(const q of [[19,46,40,31],[71,20,51,20],[109,8,45,14],[8,15,30,30]])crown(a,...q,leaves,1);
 for(const q of [[30,88,24,14,2],[60,68,27,16,2],[107,50,35,13,3],[146,34,28,10,3],[192,22,26,15,3],[6,28,43,17,1],[88,14,51,11,2]])crown(a,...q.slice(0,4),leaves,q[4]);
 for(const q of [[71,54,24,14],[49,42,22,10],[24,46,17,9]])crown(a,...q,fire,2);
 for(const q of [[55,61,42],[78,70,18],[80,66,12],[33,46,24],[112,39,17],[157,40,25]])vine(a,...q);
 line(plum,67,82,70,93,72,108);line(plum,69,130,72,150,72,159);
 line(wood,84,120,81,136);line(plum,58,168,60,181,57,190);
 line(aubergine,49,180,57,155,57,132);
 for(const q of [[20,201,42,19],[47,206,25,14],[120,208,27,9],[143,211,20,8]])crown(a,...q,leaves,3);
 for(const q of [[40,200],[29,201],[145,207],[155,203]])blossom(a,...q,coral);
 // 枝杈顶端的叶束
 for(const q of [[174,92,10,6],[191,90,12,7],[154,85,9,4],[105,94,12,6]])crown(a,...q,leaves,3);
 line(ink,183,97,190,90);line(ink,158,92,160,82);
 // 盘根与苔
 shape(ink,25,217,51,199,64,193,78,181,77,201,66,212,63,217);
 line(plum,42,212,53,204,66,199,74,189);line(wood,83,192,88,202,104,214);
 line(plum,84,197,82,209,85,214);line(moss[2],40,210,51,201,63,198);
 return a;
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
function sod(a,start,end,height,sun){
 const {line,rect}=pen(a);const top=typeof height==='function'?height:()=>height;
 for(let x=start;x<=end;x++){
   const y=top(x);
   rect(moss[1],x,y,1,7);rect(moss[3],x,y,1,4);rect(moss[4],x,y,1,2);
 }
 for(let x=start+4;x<end-4;){
   const y=top(x),n=Math.min(end-x-2,3+a.rand(10));
   const deep=a.rand(3);
   for(let i=0;i<n;i++){
    const fy=top(x+i);
    rect(moss[2],x+i,fy+3,1,3+(i===1?deep:0));
    rect(moss[3],x+i,fy+2,1,1+(i<3?1:0));
    if(deep!==0)rect(moss[sun?5:4],x+i,fy,1,1+(i<2));
   }
   if(a.rand(3)){
    line(moss[3],x,y,x-1,y-2);line(moss[4],x+1,y,x+3,y-3);rect(moss[5],x+2,y-1,2);
   }
   x+=n+1+a.rand(3);
 }
}
function mushroom(a,x,y,w,h){
 const {rect,shape}=pen(a);
 rect(stone[0],x-2,y-h,5,h+1);rect(honey,x-1,y-h,2,h-1);
 a.oval(x,y-h,w,2,ink);
 shape(rust,x-w,y-h,x-w+1,y-h-3,x-1,y-h-w+1,x+2,y-h-w+1,x+w,y-h);
 shape(coral,x-w+1,y-h-1,x-w+2,y-h-3,x,y-h-w,x+2,y-h-w+1,x+3,y-h-2);
 rect(milk,x-2,y-h-3,2,2);rect(amber,x+2,y-h-2,2);
}
function cave(){
 const a=new Art(216,89,195),{rect,shape,line}=pen(a);
 shape(ink,1,89,23,73,48,66,58,45,70,35,80,28,94,19,137,18,147,8,166,8,174,13,188,35,203,44,211,60,215,89);
 // 左坡巨石、右侧断墙
 for(const q of [[40,68,31,20,2],[57,53,27,15,1],[63,43,29,11,2],[71,34,25,11,2],[90,24,30,15,1],[122,21,36,20,2],
    [157,18,14,15,1],[155,28,23,19,2],[165,49,22,15,1],[179,44,18,19,2],[171,65,28,23,2],[196,59,15,26,1]])block(a,...q);
 // 暗廊透出的暮色，连续的三层洞内轮廓
 rect(ink,80,33,76,56);
 shape(stone[1],85,89,85,60,89,47,101,39,118,36,131,39,142,50,144,89);
 shape(stone[2],99,89,99,64,101,56,108,48,117,44,126,45,137,53,142,62,145,89);
 shape('766180',110,89,110,67,115,56,124,51,136,53,143,64,143,89);
 shape('b8777b',119,89,120,70,124,62,131,58,138,61,143,70,143,89);
 shape(ink,76,87,95,79,109,83,123,80,129,82,138,70,146,62,155,89);
 for(const q of [[80,68,11,19,1],[81,54,9,12,1],[92,80,9,7,1],[134,78,9,8,2]])block(a,...q);
 // 石拱内的山林暗影
 for(const [x,y] of [[119,62],[124,68],[113,60],[130,53]]){
   rect(stone[2],x,y,1,17);
   shape(stone[2],x,y-3,x-3,y+6,x-2,y+6,x-4,y+10,x+4,y+10,x+2,y+5,x+3,y+6);
 }
 // 远处的石阶与岩壁遮光
 shape(stone[3],106,85,106,67,112,61,111,67,116,70,118,81);
 shape(stone[2],121,76,128,72,131,73,134,67,141,62,144,78);
 shape(plum,121,76,124,74,129,74,133,71,137,68,141,69,144,77);
 for(const [x,y,w] of [[117,76,18],[114,79,20],[110,82,23],[103,85,26]]){
   rect(stone[1],x,y,w,3);rect(stone[3],x,y,w);rect('b8777b',x+w-8,y,8);
 }
 line(stone[1],101,55,99,71,102,76,102,83);
 shape(stone[1],137,41,146,43,146,83,129,83,132,78,139,74,142,64,140,55);
 // 向心排列的拱券和两侧承重石
 for(const [x,y,w,h,t] of [[59,76,23,13,2],[63,60,18,15,2],[62,49,20,10,2],[60,44,25,4,3],
 [145,72,26,17,2],[147,58,21,13,2],[147,50,20,7,2],[143,44,26,5,3]])block(a,x,y,w,h,t);
 const outer=[[62,43],[72,34],[84,26],[94,19],[109,18],[122,18],[139,19],[150,24],[161,32],[167,43]];
 const inner=[[82,45],[85,39],[92,35],[99,32],[109,31],[120,31],[130,32],[137,35],[143,40],[146,45]];
 for(let i=0;i<9;i++){
  const [x,y]=outer[i],[u,v]=outer[i+1],[x2,y2]=inner[i],[u2,v2]=inner[i+1];
  shape(stone[i%3===1?3:2],x,y,u,v,u2,v2,x2,y2);
  shape(stone[1],x2,y2,x2,y2-4,u2,v2-3,u2,v2);
  line(stone[4],x+1,y+1,u-1,v+1);line(ink,x,y,x2,y2);
 }
 shape(stone[3],107,19,123,19,120,34,109,34);

 // 连续的覆草屋顶贴合碰撞轮廓
 const ridges=[[68,37],[80,28],[94,19],[137,18],[147,8],[166,8],[174,13],[187,34]];
 function height(x){
  let i=1;while(i<ridges.length-1&&x>ridges[i][0])i++;
  const [u,y]=ridges[i-1],[v,z]=ridges[i];return y+Math.round((x-u)/(v-u)*(z-y));
 }
 sod(a,68,187,height,true);
 a.oval(115,28,4,4,stone[1]);a.oval(115,28,3,3,rust);a.oval(115,28,2,2,amber);rect(honey,114,27,2,2);
 for(const q of [[52,54,21,12],[35,76,26,12],[15,85,17,8],[193,48,15,7],[200,77,22,14],[45,86,25,9],[65,81,15,8],[170,85,22,9]])crown(a,...q,leaves,3,-1);
 for(const q of [[74,36,25],[79,34,18],[90,26,17],[135,23,14],[153,14,21],[158,12,32],[170,19,13],[190,49,21]])vine(a,...q,-1);
 for(const q of [[72,78],[48,78],[39,81],[26,71],[194,66],[204,71],[168,78]])blossom(a,...q,coral);
 mushroom(a,82,88,7,9);mushroom(a,90,88,4,5);
 for(const q of [[50,84,6,4],[140,86,5,4],[132,87,4,3],[54,80,4,3]])a.oval(q[0],q[1],q[2],q[3],stone[1]);
 return a;
}
function soil(name){
 const flat=name==='Loam',small=name==='Step',a=new Art(flat?240:small?72:156,flat?78:small?34:48,flat?853:small?162:87);
 const {rect,line,shape}=pen(a);
 if(flat){
   rect(ink,0,7,240,71);
   // 裂隙从草皮向下延展，越往深处越暗
   for(const [x,y,w,h] of [[-12,8,39,17],[29,8,30,21],[61,9,46,12],[109,9,16,12],[127,8,38,18],[167,9,29,15],[198,8,32,11],[232,9,30,16],
   [11,26,18,10],[62,23,25,14],[89,23,35,8],[138,28,29,12],[178,25,19,7],[199,21,23,13]]){
    shape(night,x,y,x+w,y,x+w-2,y+h-4,x+w*.53,y+h,x+6,y+h-2);
    shape(aubergine,x,y,x+w-1,y,x+w-8,y+h*.54,x+8,y+h*.54,x+3,y+h*.72);
   }
   for(const [x,y,n] of [[9,14,1],[43,14,-1],[84,13,1],[151,10,-1],[183,10,1],[221,11,-1]]){
     line(plum,x,y,x+n*4,y+6,x+n*15,y+10,x+n*19,y+16);
     line(aubergine,x-1,y,x-1+n*4,y+7,x-1+n*10,y+10,x-1+n*10,y+14);
   }
   sod(a,0,239,6,true);
   // 接口处填入无缝的暗岩，断开两侧的根须
   shape(night,212,19,228,21,239,20,239,29,222,33);
   shape(night,0,20,12,23,17,27,11,34,0,29);
   for(const [x,y,w] of [[3,24,6],[116,30,13],[78,37,6],[189,30,7],[131,24,5],[205,38,10],[53,31,9]]){
     rect(night,x,y,w,3);rect(aubergine,x+1,y,w-3);
   }
   for(let y=0;y<a.h;y++)a.p(239,y,a.get(0,y));
 }else{
   const w=a.w;
   shape(ink,2,6,w-3,6,w-2,13,w-9,19,w*.65,24,w*.57,a.h-7,w*.50,a.h-7,w*.45,a.h-4,w*.38,a.h-6,w*.35,24,12,21,3,15);
   if(small){
    for(const q of [[8,10,22,9],[31,11,20,13],[53,9,12,8],[23,20,11,6]])block(a,...q);
    vine(a,17,12,14);vine(a,50,13,12);
   }else{
    for(const q of [[6,9,24,9],[31,9,16,13],[48,9,35,12],[85,9,23,13],[109,10,25,10],[135,9,15,7],[51,23,19,9,1],[72,22,25,15,2],[99,24,9,5,1]])block(a,...q);
    for(const q of [[15,11,14],[19,11,9],[43,11,22],[119,11,19],[126,14,22]])vine(a,...q);
   }
   sod(a,2,w-3,6,true);
   if(small)line(moss[2],40,24,46,22,47,17);
   else{
    line(stone[3],66,25,74,23,88,23);line(stone[2],80,34,85,36,91,35);
    line(stone[1],63,32,66,39,75,40);
    vine(a,98,10,11,-1);
   }
 }
 return a;
}
// 夹岸的剪影形成连续纵深，在角色附近压低对比
function shore(){
 const a=new Art(480,216,306),{rect,shape,line}=pen(a);
 const far=['393350','484062','534662','6b5271'];
 function fir(x,y,h,w,c){
  rect(c,x-1,y,2,h);
  for(let k=0;k<8;k++){
   const half=Math.round(w*(k+2)/10),t=y+Math.round(h*.1*k);
   shape(c,x,t-3,x-half,t+Math.round(h*.21),x-2,t+Math.round(h*.18),x+half,t+Math.round(h*.22));
   if(k>1)line(c,x-half,t+h*.2,x-half-2,t+h*.23);
  }
 }
 for(let x=0;x<480;){
  const t=x<190?(190-x)/190:Math.max(0,(x-235)/245);
  const h=Math.floor(t*t*48)+a.rand(10)+5;
  if(x>268||x<170)fir(x,207-h*2,h+26,Math.floor(h*.39)+3,far[1]);
  x+=7+a.rand(11);
 }
 shape(far[0],0,215,0,142,60,160,124,183,154,192,187,202,220,201,254,194,311,177,408,161,480,136,480,216);
 for(let x=0;x<480;){
  const t=x<190?(190-x)/190:Math.max(0,(x-235)/245);
  const h=10+Math.floor(t*t*40)+a.rand(8),w=10+a.rand(17);
  crown(a,x,216-h,w,Math.round(w*.5),far,1);
  x+=w;
 }
 // 右侧前伸的枝叶。最远的枝留一处暖色反光
 shape(far[0],480,0,477,0,456,36,453,78,451,94,445,146,439,188,480,205);
 shape(far[1],476,6,463,39,459,108,468,67);
 shape(far[0],432,16,445,42,466,63,464,76,444,49);
 for(const q of [[458,51,25,19],[443,38,34,13],[429,16,32,19],[395,7,26,14],[470,12,40,32]])crown(a,...q,leaves,2,-1);
 for(const q of [[410,16,25],[418,21,18],[449,39,32],[463,51,39],[469,56,22]])vine(a,...q,-1);
 for(const q of [[405,21,16,8],[431,29,16,7],[475,69,23,14]])crown(a,...q,fire,3,-1);
 for(let x=20;x<480;){
   const y=208+a.rand(5);crown(a,x,y,10+a.rand(10),5+a.rand(4),leaves,2);x+=17+a.rand(10);
 }
 rect(leaves[0],0,211,480,5);
 // 溪边木栏
 for(const [x,y] of [[208,196],[234,195],[260,193]]){
   rect(ink,x,y,6,19);rect(plum,x+1,y+2,4,13);rect(wood,x+4,y+1,1,13);rect(rust,x+1,y,4);
   rect(ink,x,y+4,6,3);rect(stone[3],x+1,y+5,4);
 }
 line(ink,213,200,223,203,232,201,235,199);line(wood,213,199,223,202,232,200,235,198);
 line(ink,240,199,249,201,259,197);line(wood,240,198,249,200,259,196);
 // 树荫下的几片落叶
 for(const [x,y,dir] of [[152,129,1],[177,113,-1],[52,115,1],[189,90,1],[164,165,-1],[211,54,1],[378,40,-1],[416,68,1]]){
   line(rust,x,y,x+dir*3,y+2);rect(coral,x,y,2);rect(amber,x+dir,y+1,2);
 }
 for(const x of [149,151,211,230,238,253,267]){
   const h=6+a.rand(11);line(leaves[0],x,214,x-2,214-h);
   spray(a,x-1,210,-1,leaves[2]);spray(a,x-2,212-h/2,1,leaves[2]);
   if(h>11)blossom(a,x-2,214-h,coral);
 }
 return a;
}
module.exports={alder,cave,soil,shore,palette,pen,crown,spray,vine,blossom,lantern,block,sod,mushroom,leaves,fire,stone,moss,ink,night,aubergine,plum,wood,rust,coral,amber,honey,milk};

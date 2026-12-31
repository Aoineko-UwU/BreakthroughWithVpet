// 林灯湖岸量产。通用笔触、控制色与样板共享，地形在世界坐标中先算轮廓，再排岩层和根须。
const {Art,folder,read,slices,R,mix}=require('./pixel.cjs');
const {pen,crown,vine,blossom,lantern,block,sod,mushroom,leaves,fire,stone,moss,ink,night,aubergine:violet,plum,wood,rust,coral,amber,honey,milk}=require('./grove.cjs');
const {paint,grade}=require('./finish-grove.cjs');
const {profiles}=require('./terrain.cjs');
const fs=require('node:fs'), assert=require('node:assert/strict'),fx=require('fast-pixelizer');
const dir=folder(0), file=dir+'EnvAtlas_Forest.png', src=read(file);
const ui=k=>read('Assets/Textures/UI/Camp/'+k+'.png');
const save=(a,p)=>a.save(dir+p+'.png');
function fern(a,x,y,n=1){
 const {line,shape}=pen(a);
 for(let i=-2;i<3;i++){
  const s=i<0?-1:1,h=R((14-3*Math.abs(i)+a.rand(4))*n),w=R((i*6+a.rand(4))*n);
  const u=x+w,v=y-h,t=x+R(w*.46),b=y-R(h*.8);
  shape(leaves[1],x-1,y,t-2,b+1,u,v,t+2,b,x+2,y);
  line(leaves[3],x,y,t,b,u,v);line(leaves[4],t,b,u,v);
  for(let j=1;j<6;j++){
   const k=j/6, dx=R(x+w*k),dy=R(y-h*k*(1.65-.65*k)),z=R((6-4*k)*n);
   shape(leaves[j>3?4:2],dx,dy+1,dx+s,dy-z,dx+2*s,dy-1,dx+z*s,dy,dx+s,dy+2);
  }
 }
}
function shrub(a,x,y,n){
 const p=n>1;
 crown(a,x+6,y-9,p?18:11,9,leaves,3);
 crown(a,x-8,y-5,p?15:9,6,leaves,3,-1);
 crown(a,x+3,y-3,10,5,leaves,2);
 for(const [u,v] of [[-8,-9],[5,-11],[11,-7]])blossom(a,x+u,y+v,coral);
}
function tree(a,k,x,y){
 const {shape,line,rect}=pen(a);
 const oak=k===16,willow=k===14,birch=k===13||k===23;
 const s=k===5?.63:k===24?.86:oak?1.2:1;
 const canopy=k===5?fire:leaves;
 function branch(x,y,h,w,t,pale){
  const b=pale?stone[3]:violet,d=pale?stone[4]:plum,l=pale?'c29079':wood;
  const X=x+t,Y=y-h,q=R(w*.59);
  shape(ink,x-3*w,y+1,x-w,y-9,x-w+2,y-h*.5,X-w,Y,X+q,Y,x+w-2,y-h*.54,x+w,y-10,x+3*w,y+1);
  shape(b,x-2*w,y,x-q,y-13,x-q+2,y-h*.54,X-q,Y,X+q-1,Y,x+w-3,y-h*.52,x+w-1,y-9,x+2*w,y);
  shape(d,x+q,y-16,x+2,y-h*.52,X+q-2,Y,X+q,Y,x+w-2,y-h*.51,x+w,y-9,x+2*w,y-2);
  line(l,x+w*2,y-2,x+w-2,y-9,x+q,y-h*.36);line(plum,x-w*2,y-2,x-q-1,y-10,x-q,y-18);
  for(const side of [-1,1]){
    if(k===15)continue;
    const u=x+side*w*2,v=Y+R(h*(side>0?.23:.42)),dx=x+side*w*3.4;
    const tip=Y+(side>0?-5:2);
    shape(ink,x,v+10,u,v-2,dx,tip,dx-side,tip+7,u,v+6,x,v+19);
    line(d,x,v+12,u,v,dx,tip);
    line(b,u,v+1,u+side*4,v-16);
    if(side<0&&k!==14)crown(a,R(dx),tip+3,R(12*s),7,canopy,2,-1);
  }
  if(pale){
   for(let i=8;i<h-7;i+=7+a.rand(9)){
    const u=R(x+t*i/h)-q;
    rect(violet,u,y-i,q,2);rect(night,u+q+1,y-i-5,q);
    rect('c29079',u+2,y-i+2,q+1);
   }
  }else{
   line(plum,x-1,y-6,x+1,y-20,x-1,y-30);
   a.oval(x,y-h*.37,q-1,2*q,ink);
   line(wood,x-q,y-h*.37,x-2,y-h*.37-q*2,x+2,y-h*.37-q*2);
   if(w>=10)for(let i=0;i<3;i++){
    const r=x+w-1+3*i,b=y-22+4*i;
    a.oval(r,b,5-i,2,rust);rect(coral,r-4+i,b-2,7-i);rect(honey,r,b-2,3-i);
   }
  }
 }
 if(k===15){
  branch(x,y,128,7,3,false);
  for(let i=6;i>=0;i--){
   const h=y-128+i*15,w=8+5*i;
   for(let t of [-1,1]){
    shape(leaves[0],x,h-22,x+t*w*.6,h,x+t*w,h+7,x+t*w*.55,h+7,x+t*w*.6,h+11,x,h+6);
    shape(leaves[1],x,h-22,x+t*w*.7,h,x+t*w,h+6,x+t*w*.45,h+2,x,h+4);
    line(leaves[t>0?3:2],x,h-20,x+t*w*.7,h,x+t*w,h+6);
    for(let j=5;j<w-2;j+=6)crown(a,x+t*j,h+j*.21,6,4,leaves,t>0?3:2,t);
   }
  }
 }else{
  if(k===23)branch(x-14,y,92,5,-9,true);
  branch(x+(k===23?8:0),y,R((birch?104:87)*s),birch?6:willow?9:R(12*s),k===13?6:-5,birch);
  const top=y-R((k===13?112:k===23?100:willow?94:k===24?86:k===5?94:96)*s);
  const w=birch?.78:1;
  const knots=k===24?[[7,-14,25,13],[-19,-4,21,13],[25,4,16,9],[-8,11,20,9],[11,17,16,7]]:
    k===23?[[-29,13,16,11],[-13,0,22,10],[6,17,18,11],[16,-9,24,14],[29,9,16,9]]:
    [[-34,13,21,13],[27,12,27,13],[-8,15,23,10],[-20,-2,26,14],[4,-15,28,13],[25,-3,19,12],[-1,2,24,13]];
  for(const [u,v,r,h] of knots){
   const dx=x+R(u*w*s),dy=top+R(v*s);
   if(willow)for(let i=-r+3;i<r;i+=5)vine(a,dx+i,dy,12+a.rand(42),i>0?1:-1);
   crown(a,dx,dy,R(r*w*s),R(h*s),canopy,v>8?2:3,u<0?-1:1);
  }
  if(!willow&&k!==5)for(const [u,v] of [[-34,15],[-17,19],[25,8]])crown(a,x+R(u*w*s),top+R(v*s),R(12*s),6,k===13?leaves:fire,3);
  if(k===1||oak){
   const dx=x+R(35*s);shape(ink,x+6,y-51,dx+6,y-73,dx+1,y-64,x+7,y-46);line(plum,x+9,y-51,dx,y-67);line(ink,dx,y-68,dx,y-43);rect(wood,dx-3,y-66,7,2);lantern(a,dx,y-37);
   if(oak){a.oval(x-4,y-18,10,18,plum);a.oval(x-4,y-18,8,16,ink);rect(ink,x-12,y-17,16,17);line(wood,x-12,y-26,x-8,y-34,x-3,y-36);rect(honey,x-7,y-16,2,2);rect(honey,x-2,y-16,2,2);vine(a,x-25,top+20,31)}
  }
 }
 fern(a,x-14,y,.92); if(k!==5)shrub(a,x+18,y,1);
}
function pennant(a,x,y){
 const {line,rect,shape}=pen(a);
 block(a,x-11,y-7,23,8);block(a,x-7,y-13,15,6,3);
 rect(ink,x-2,y-97,5,84);rect(wood,x-1,y-96,3,83);rect(amber,x+1,y-96,1,82);
 a.oval(x,y-100,5,5,ink);a.oval(x,y-101,4,4,amber);a.oval(x-1,y-102,2,2,milk);
 for(let i of [0,25,69]){rect(plum,x-3,y-94+i,7,4);rect(honey,x-2,y-94+i,5)}
 shape(ink,x+2,y-94,x+18,y-94,x+29,y-90,x+45,y-90,x+20,y-76,x+2,y-66);
 shape('a74346',x+3,y-93,x+16,y-93,x+28,y-89,x+40,y-89,x+3,y-68);
 shape(coral,x+3,y-92,x+17,y-92,x+27,y-88,x+21,y-82,x+3,y-74);
 line(honey,x+3,y-93,x+17,y-93,x+28,y-89,x+41,y-89,x+3,y-68);
 // 旗面以四角星和猫耳剪影呼应营地
 shape(milk,x+7,y-88,x+10,y-86,x+14,y-86,x+17,y-88,x+17,y-82,x+15,y-80,x+9,y-80,x+7,y-82);
 rect(wood,x+10,y-84,1,2);rect(wood,x+14,y-84,1,2);blossom(a,x+22,y-87,honey);
 fern(a,x-11,y,.68);blossom(a,x-8,y-4,coral);
}

function prop(k){
 const a=new Art(200,192,k*11+51),x=94,y=186,{line,rect,shape}=pen(a);
 if([1,5,13,14,15,16,23,24].includes(k))tree(a,k,x,y);
 if(k===2)pennant(a,x,y);
 if([3,22,28].includes(k)){
  const stones=k===3?[[-21,-17,30,19],[3,-24,16,25],[16,-10,9,11]]:k===22?[[-10,-6,11,7],[1,-4,8,5],[10,-3,5,4]]:[[-18,-9,13,10],[-5,-14,19,15]];
  for(let [u,v,w,h] of stones){
   block(a,x+u,y+v,w,h);
   if(k!==22){
    shape(moss[2],x+u,y+v+6,x+u+3,y+v,x+u+w-4,y+v-1,x+u+w,y+v+4,x+u+w*.4,y+v+4,x+u+3,y+v+7);
    line(moss[4],x+u+1,y+v+4,x+u+4,y+v,x+u+w-4,y+v-1);
    rect(moss[3],x+u+5,y+v,w-10,2);
   }
  }
 }
 if([4,20,25].includes(k)){
  if(k===25){fern(a,x-13,y,.85);fern(a,x+13,y,.68)}
  fern(a,x,y,k===20?.58:1.1);
 }
 if([6,8,21].includes(k)){
  const h=k===6?18:12,w=k===21?8:11;
  if(k===8){
   shape(ink,x-15,y,x-15,y-19,x+17,y-21,x+21,y-16,x+19,y,x-15,y);
   rect(violet,x-14,y-17,33,16);rect(plum,x-14,y-16,33,6);rect(wood,x-14,y-18,31,3);
   line(ink,x-1,y-17,x-5,y-27,x-1,y-25,x+1,y-20,x+6,y-26,x+2,y-17);
   rect(wood,x-4,y-9,16,2);rect(plum,x+6,y-5,13,1);
   for(const [r,c] of [[10,ink],[9,rust],[7,plum],[6,ink]])a.oval(x-13,y-10,r*.8,r,c);
   crown(a,x+12,y-19,9,4,leaves,3);
  }else{
   shape(ink,x-w-5,y+1,x-w,y-8,x-w,y-h,x+w,y-h,x+w,y-5,x+w+4,y+1);
   for(let i=-w+1;i<w;i+=4){rect(i<0?violet:plum,x+i,y-h,3,h-1);rect(wood,x+i+2,y-h+3,1,h-7)}
   for(const [r,c] of [[w,ink],[w-1,amber],[w-3,rust],[w-5,k===6?ink:honey]])a.oval(x,y-h,r,r*.47,c);
   if(k===6)a.oval(x,y-h,6,3,ink);
   fern(a,x-w,y,.48);
  }
 }
 if([7,17,18,27].includes(k)){
  if(k!==17)mushroom(a,x-7,y,4,6);
  mushroom(a,x+1,y,k===17?8:6,k===18?10:8);
  if(k===18||k===27)mushroom(a,x+8,y,4,4);
  if(k===27)for(let j=0;j<a.h;j++)for(let i=0;i<a.w;i++){
   let c=a.get(i,j);if(c===0xeb795bff)a.p(i,j,amber);
  }
 }
 if(k===9)shrub(a,x,y,2);
 if(k===10||k===19){
  rect(ink,x-12,y-23,25,24);rect(wood,x-11,y-22,23,22);
  for(let i=-10;i<=10;i+=5)rect(plum,x+i,y-21,4,20);
  for(let d of [-1,1]){
   for(let t=0;t<4;t++)line([ink,wood,rust,coral][t],x-10*d,y-20+t,x+9*d,y-2+t);
   if(k===10)break;
  }
  for(let u of [-11,9])rect(rust,x+u,y-20,3,19);
  for(let v of [-22,-3]){
   rect(rust,x-11,y+v,23,3);rect(amber,x-11,y+v,23);rect(ink,x-10,y+v+1,2);rect(ink,x+9,y+v+1,2);
  }
 }
 if(k===11||k===26){
  const t=k===11;
  for(let s of [-1,1]){
   shape(ink,x-19*s,y,x+8*s,y-7,x+21*s,y-17,x+16*s,y-8,x+6*s,y-2,x+21*s,y+1);
   line(wood,x-12*s,y-1,x+7*s,y-6,x+20*s,y-15);
   line(plum,x+10*s,y-8,x+8*s,y-16,x+13*s,y-8);
   if(!t)fern(a,x+12*s,y,.55);
  }
  if(t)for(let u of [-16,-5,6,16]){
   shape(plum,x+u-5,y,x+u+2,y-17,x+u+4,y);
   line(coral,x+u-4,y-3,x+u+2,y-17,x+u+2,y-10);
  }
 }
 if(k===12){
  for(let u of [-18,-13,-7,3,6,14,19]){
   let v=y-43,h=9+a.rand(34);
   shape(violet,x+u-5,v,x+u+4,v,x+u-1,v+9,x+u+1,v+h,x+u-3,v+10);
   line(plum,x+u+2,v,x+u-2,v+9,x+u+1,v+h);
   if(u%2)vine(a,x+u,v,h);
  }
 }
 // 收紧透明边，保证点击框和构图相符。悬根用上边缘作锚点
 let l=200,r=0,t=192,b=0;
 for(let j=0;j<a.h;j++)for(let i=0;i<a.w;i++)if(a.get(i,j)){l=Math.min(l,i);r=Math.max(i,r);t=Math.min(t,j);b=Math.max(b,j)}
 assert(t>0&&l>0&&b<191&&r<199&&b>t,k+' clipped');
 const out=new Art(r-l+3,b-t+3);
 out.paste(a,1-l,1-t);
 return {a:paint(out,grade),px:(x-l+1)/out.w,py:k===12?1-1/out.h:(b-y+2)/out.h};
}
function atlas(){
 const meta=file+'.meta', rects=slices(file,src.h);let m=fs.readFileSync(meta,'utf8').replaceAll('\r','');
 let map={},sheet=new Art(512,512),x=4,y=4,rh=0;
 const parts=rects.map((v,i)=>({...prop(i+1),i,id:v.id})).sort((p,q)=>q.a.h-p.a.h);
 for(const {a,px,py,i,id} of parts){
  if(x+a.w+4>512){x=4;y+=rh+6;rh=0}
  assert(y+a.h+4<=512);sheet.paste(a,x,y);rh=Math.max(rh,a.h);map[i+1]=[x,y,a.w,a.h];
  const start=m.indexOf('      name: '+id+'\n'),end=m.indexOf('      border:',start);assert(start>=0&&end>start);
  m=m.slice(0,start)+m.slice(start,end).replace(/ x: \d+/, ' x: '+x).replace(/ y: \d+/, ' y: '+(512-y-a.h))
   .replace(/width: \d+/,'width: '+a.w).replace(/height: \d+/,'height: '+a.h).replace(/pivot: .*/,'pivot: {x: '+px.toFixed(8)+', y: '+py.toFixed(8)+'}')+m.slice(end);
  x+=a.w+6;
 }
 fs.writeFileSync(meta,m);
 sheet.save(file);
 const stats=fx.analyzePixelArt({width:512,height:512,data:new Uint8ClampedArray(sheet.b)});
 console.log('Atlas',parts.length,'sprites',stats.colors,'colors',stats.orphanPixels,'single pixels');
 fs.writeFileSync('.Work/美术/森林小样/切片.js','// forest.cjs 按 Unity 切片 ID 同步，原点在图片左上角\nconst forestRects='+JSON.stringify(rects.map((r,i)=>[r.id,...map[i+1]]))+';\n');
 const ids={oak:1,flag:2,stone:3,stump:6,caps:7,log:8,bush:9,pine:15,willow:14,birch:13,fern:25,alder:24,moss:28};
 const coords=JSON.stringify(Object.fromEntries(Object.entries(ids).map(([n,i])=>[n,map[i]])));
 for(const board of ['.Work/关卡/新手教学/画面.js','.Work/关卡/森林1-1路线图.html']){
  const html=fs.readFileSync(board,'utf8');
  assert(/const parts=[\s\S]+?;/.test(html),'找不到分镜切片表');
  fs.writeFileSync(board,html.replace(/const parts=[\s\S]+?;/,'const parts='+coords+';'));
 }
 const bush=new Art(37,24,141);shrub(bush,18,20,1);save(paint(bush,grade),'Forest_09_Shrub_37x24');
}

// 用手配折线同时约束绘制和验收，斜坡的岩石本身不做剪切变形
function ground(line,seed){
 const w=line.at(-1)[0]*24,top=Math.max(...line.map(q=>q[1])),bottom=Math.min(...line.map(q=>q[1]));
 const a=new Art(w,(top-bottom+10)*24,seed),{line:stroke,shape,rect}=pen(a);
 const height=x=>{
  const i=line.findIndex(p=>p[0]*24>x);
  const [u,v]=line[i-1],[p,q]=line[i];
  return R(24*(top-v)-(x+.5-u*24)*(q-v)/(p-u));
 };
 for(let x=0;x<w;x++)rect(ink,x,height(x),1,240);
 for(let x=-8;x<w;){
  const y=height(Math.max(0,x))+6,dx=15+a.rand(30),h=9+a.rand(11);
  shape(night,x,y-8,x+dx,y-7,x+dx-4,y+h-4,x+dx*.64,y+h,x+4,y+h-1);
  shape(violet,x,y-9,x+dx-1,y-6,x+dx-7,y+h*.52,x+9,y+h*.44,x+6,y+h*.7);
  if(x>6&&x<w-22&&a.rand(4)>0){
   const n=a.rand(2)?-1:1,u=x+8;
   stroke(plum,u,y-1,u+n*4,y+7,u+n*15,y+11,u+n*19,y+17);
   stroke(violet,u-1,y,u-1+n*4,y+7,u-1+n*10,y+11,u-1+n*10,y+15);
  }
  x+=dx+1;
 }
 for(let x=4;x<w-16;x+=8+a.rand(24)){
   let y=height(x)+22+a.rand(16),dx=8+a.rand(16);
   shape(night,x,y,x+dx,y,x+dx-5,y+5,x+3,y+6);
   rect(violet,x+2,y,dx-6,2);
 }
 sod(a,0,w-1,height,true);
 // 岩层在端面统一落入阴影，拼接不出现亮线
 for(let x=0;x<w;x++){
  let h=height(x);for(let y=0;y<h;y++)a.p(x,y,0);
  if(x===0||x===w-1)for(let y=7;y<=50;y++)a.p(x,h+y,y<12?violet:y<18?night:ink);
 }
 const out=paint(a,grade);
 for(let x=0;x<w;x++){
  const h=height(x);for(let y=0;y<240;y++){
   if(x===0||x===w-1)out.p(x,h+y,y<2?moss[4]:y<4?moss[3]:y<7?moss[1]:y<12?'392b49':y<18?'25223e':'19182e');
   assert(out.get(x,h+y)&255);
  }
 }
 return out;
}
function scenery(){
 const bg=new Art(480,300,702);
 // 留出上部透明区域，以便共用菜单天空。仅转换湖岸，不把太阳烘焙进贴图
 for(let t of ['Headlands','Lake','Pines'])bg.paste(ui(t),0,6);
 const bank=new Art(480,300,429);bank.wrap=true;
 const {shape,rect,line}=pen(bank);
 for(let x=-40;x<480;x++) {
  let y=210+R(10*Math.cos(x/48)+6*Math.sin(x/23));
  rect(leaves[0],x,y,1,300-y);
 }
 for(let i=0;i<145;i++){
  const x=bank.rand(480),b=208+R(10*Math.cos(x/48)+6*Math.sin(x/23));
  crown(bank,x,b,8+bank.rand(12),6+bank.rand(5),leaves,1);
 }
 for(let [x,y,w,h] of [[0,150,41,41],[40,182,28,24],[455,179,27,25],[78,194,24,16],[372,197,19,13]]){
  shape(leaves[0],x-w,y+12,x,y,x+w,y+8,x+w,225,x-w,225);
  crown(bank,x,y,w,h,leaves,2);crown(bank,x-4,y+16,w,12,leaves,2);
 }
 // 末层压低饱和度，画面中心保留水面
 for(let x=0;x<480;x++)for(let y=0;y<300;y++){
  let c=bank.get(x,y);if(c)bg.p(x,y,mix(c,'534662',.45));
 }
 for(let y=0;y<300;y++)bg.p(479,y,bg.get(0,y));
 save(bg,'BG_Forest');
}
atlas();
scenery();
for(let [i,[name,profile]] of Object.entries({...profiles,Meadow:[[0,0],[10,0]],Bank:[[0,0],[9,0]]}).entries()){
 save(ground(profile,i*2047+84),'Surfaces/Forest_'+name);
}

// 梯子、树梢长台和玩家放置的木板按教学中的实际长度单独画，木纹与扣件保持同一像素密度。
function rigging(){
 const ladder=new Art(28,121),{rect,line}=pen(ladder);
 for(const x of [1,21]){
  rect(ink,x,0,6,121);rect(wood,x+1,1,4,119);rect(rust,x+3,2,2,117);
  for(let y=0;y<115;y+=24){line(plum,x+2,y+3,x+2,y+9,x+4,y+13);rect(amber,x+4,y+5,1,7)}
 }
 for(let y=3;y<121;y+=12){
  rect(ink,1,y,26,6);rect(wood,1,y+1,26,4);rect(coral,1,y+1,26);
  for(const x of [3,23]){rect(plum,x-1,y,4,6);rect(honey,x,y+1,2,2)}
 }
 save(paint(ladder,grade),'Forest_Ladder');
 for(let w of [152,276]){
  const platform=w===276,a=new Art(w,platform?40:14),{rect,line}=pen(a),t=platform?4:0;
  rect(ink,0,t,w,14);rect(plum,1,t+1,w-2,11);rect(wood,1,t+1,w-2,7);rect(rust,1,t+1,w-2,3);rect(amber,2,t+1,w-4);
  for(let x=4;x<w-6;x+=11+a.rand(18)){
   const l=Math.min(w-x-3,7+a.rand(28)),y=t+4+a.rand(4);
   line(plum,x,y,x+3,y+1,x+l,y+1);rect(rust,x+3,y-1,l/2);rect(wood,x+4,t+10,l-3);
  }
  for(let x of (platform?[6,44,95,143,196,241,266]:[6,13,135,143])){
   rect(ink,x,t,6,14);rect(violet,x+1,t,4,12);rect(wood,x+2,t+1,2,11);
   for(let j=2;j<=9;j+=7)rect(honey,x+2,t+j,2,2);
   if(platform&&x>40&&x<260){
     a.poly([x-15,17,x,27,x+20,17],ink);line(wood,x-9,18,x,24,x+13,18);
     vine(a,x+6,14,10+a.rand(12));
   }
  }
  if(platform){
    for(const [x,len] of [[3,10],[39,26],[130,34],[209,29],[253,21]])sod(a,x,x+len,4,false);
    for(const [x,y,l] of [[53,12,18],[56,12,12],[156,11,24],[164,12,13],[218,12,9],[266,10,16]])vine(a,x,y,l);
  }
  save(paint(a,grade),platform?'Forest_Canopy':'Forest_Plank');
 }
}
rigging();

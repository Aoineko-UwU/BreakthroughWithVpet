// 林灯湖岸量产。通用笔触、控制色与样板共享，地形在世界坐标中先算轮廓，再排岩层和根须。
const {Art,folder,read,slices,R,mix}=require('./pixel.cjs');
const {pen,crown,vine,blossom,block,sod,leaves,moss,ink,night,aubergine:violet,plum,wood,rust,coral,amber,honey,milk}=require('./grove.cjs');
const {paint,grade}=require('./finish-grove.cjs');
const {profiles}=require('./terrain.cjs');
const assert=require('node:assert/strict'),fx=require('fast-pixelizer');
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

// 在原有切片内重画。禁止因单张轮廓变化重新打包，避免影响预制体和分镜。
const {draw}=require('./woodland.cjs');
function atlas(destination){
 const rects=slices(file,src.h),sheet=new Art(src.w,src.h);
 assert.equal(rects.length,28);
 for(const r of rects){
   const k=Number(r.id.split('_')[1]);
   let icon;
   if(k===2){
     const a=new Art(200,192,k*11+51);
     pennant(a,94,186);
     const out=new Art(r.w,r.h);
     out.paste(a,R(r.px*r.w)-94,R((1-r.py)*r.h)-186);
     icon=paint(out,grade);
   }else icon=draw(k,r);
   assert.equal(icon.w,r.w);assert.equal(icon.h,r.h);
   sheet.paste(icon,r.x,r.y);
 }
 const stats=fx.analyzePixelArt({width:sheet.w,height:sheet.h,data:new Uint8ClampedArray(sheet.b)});
 console.log('Atlas',rects.length,'sprites',stats.colors,'colors',stats.orphanPixels,'single pixels');
 sheet.save(destination);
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
assert([undefined,'--preview','--atlas-only'].includes(process.argv[2]),'未知导出选项');
if(process.argv[2]==='--preview'){
 const output=process.argv[3];
 assert(output&&output.startsWith('.codex-work/')&&!output.includes('..')&&output.endsWith('.png'));
 atlas(output);
 process.exit(0);
}
atlas(file);
save(draw(9,{w:37,h:24}),'Forest_09_Shrub_37x24');
if(process.argv[2]==='--atlas-only')process.exit(0);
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

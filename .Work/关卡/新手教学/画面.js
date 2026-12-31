'use strict';
const c=canvas.getContext('2d'),images={},assets=[];
const gold='#ffdc90',rose='#ffadba',ivory='#fff2d9',ink='#241b32',slate='#2c253de8';
const image=(id,path)=>{
 const im=new Image();images[id]=im;im.src=window.inlineArt?.[path]||'../../../Assets/'+path;
 assets.push(im.decode().catch(()=>{throw Error(path)}));
};
const forest='Textures/Map/01 Forest/',camp='Textures/UI/Camp/',sky=forest+'Environment/',loading='Textures/UI/Loading/';
image('land',sky+'BG_Forest.png');image('lake',sky+'Lake.png');image('trees',forest+'EnvAtlas_Forest.png');image('soil',forest+'Surfaces/Forest_Glade.png');
image('avatar','Textures/UI/Gaming/VpetAvatarState/Heahthy.png');
const expressions={normal:'平常',joy:'开心',shock:'惊讶',wry:'无奈',sleep:'困倦'};
for(const key of Object.keys(expressions)){
 const suffix=key==='normal'?'':key[0].toUpperCase()+key.slice(1);
 image('cat-'+key,camp+'TutorCat'+suffix+'.png');
}
image('book',camp+'Book.png');image('tent',sky+'Tent.png');
for(let i=0;i<12;i++)image('fire'+i,sky+'Flame'+String(i).padStart(2,'0')+'.png');
for(const name of pool)image(name,'Resources/UI/Guide/ico_'+name+'.png');
for(let i=1;i<=4;i++){
 image('frog'+i,'ExtraPackages/SunnyLand Artwork/Sprites/Enemies/frog/idle/frog-idle-'+i+'.png');
 image('climb'+i,'Textures/Vpet_Image/climb/B_Happy/从右边爬上000'+(i*2)+'.png_00'+(i-1)+'_250.png');
}
const sheets={idle:['idle01',13,9],walk:['01_walking',10,8],fall:['02_falling',7,8],eat:['eat',19,8],sleep:['03_sleeping',6,6]};
for(const [id,[file]] of Object.entries(sheets))image(id,loading+file+'.png');
function box(x,y,w,h,color){c.fillStyle=color;c.fillRect(x,y,w,h)}
function draw(id,x,y,w,h=w){c.drawImage(images[id],Math.round(x),Math.round(y),w,h)}
function frame(x,y,w,h,fill=slate,edge='#9a7994',r=7){
 c.beginPath();c.moveTo(x+r,y);c.lineTo(x+w-r,y);c.lineTo(x+w,y+r);c.lineTo(x+w,y+h-r);
 c.lineTo(x+w-r,y+h);c.lineTo(x+r,y+h);c.lineTo(x,y+h-r);c.lineTo(x,y+r);c.closePath();
 c.fillStyle=fill;c.fill();if(edge){c.strokeStyle=edge;c.lineWidth=1.5;c.stroke()}
}
function text(s,x,y,size,color=ivory,align='center',weight=600){
 c.font=weight+' '+size+'px "Microsoft YaHei UI","PingFang SC",sans-serif';c.fillStyle=color;
 c.textAlign=align;c.textBaseline='middle';c.fillText(s,x,y);
}
function paragraph(str,x,y,n){
 let row='',k=0;const chars=Array.from(str);
 for(const ch of chars){
  if(Array.from(row).length>=n){text(row,x,y+29*k,22,ivory,'left');row='';k++}
  row+=ch;
 }
 if(row)text(row,x,y+29*k,22,ivory,'left');
}
function halo(x,y,r,color){
 const gr=c.createRadialGradient(x,y,0,x,y,r);gr.addColorStop(0,color);gr.addColorStop(1,'transparent');
 box(x-r,y-r,r*2,r*2,gr);
}
const X=x=>480+(x-m.cam)*m.scale;
const Y=y=>362+(m.base-y)*m.scale;
const world=(x,y)=>[(x-480)/m.scale+m.cam,(362-y)/m.scale+m.base];
const parts={"oak":[347,4,116,130],"flag":[222,166,66,110],"stone":[113,301,49,29],"stump":[236,301,33,26],"caps":[186,349,21,17],"log":[61,301,46,30],"bush":[275,301,56,25],"pine":[149,4,92,154],"willow":[99,166,117,127],"birch":[247,4,94,147],"fern":[371,301,48,22],"alder":[294,166,90,104],"moss":[145,349,35,18]};
const plants=[[-8,'pine',4],[-6,'oak',7.7],[-3,'caps',1.5],[-1.7,'fern',1.4],[2.9,'stump',2],[4,'caps',.95],
 [7.7,'birch',4.6],[10,'bush',3],[13,'moss',1.2],[18,'fern',1.4],[22.9,'pine',4.8],[24,'bush',2],[27,'log',3],
 [29,'caps',1.45],[35,'willow',6.3],[39,'fern',1.4],[44,'oak',6.1],[47,'caps',1.1],[50,'alder',4],[54,'fern',1.6],
 [57,'moss',1.8],[61,'birch',3.3],[66,'stump',2],[69,'caps',1.3],[75,'willow',6.3],[78,'bush',2.6],
 [85,'oak',6],[89,'moss',2.4],[94,'pine',4.3],[98,'log',2.2],[101,'bush',2],[108,'flag',2.6],[114,'birch',5],[116,'caps',1.3]];
function scenery(){
 const sky=c.createLinearGradient(0,0,0,370);
 sky.addColorStop(0,'#554877');sky.addColorStop(.48,'#b86775');sky.addColorStop(.9,'#ffbb78');
 box(0,0,960,540,sky);
 for(let i=0;i<35;i++)box((i*331+3400-m.cam*1.4)%960,10+(i*73)%122,2,2,'#ffefcd99');
 const sun=730-m.cam*.85;
 halo(sun,191,145,'#ffb760c9');
 for(let j=-10;j<=10;j++){const dx=Math.floor(Math.sqrt(108-j*j))*4;box(sun-dx,181+j*4,dx*2,4,'#fff2c1')}
 const bx=Math.round(-m.cam*5)%1024;
 draw('lake',bx,-72+m.base*4,1024,576);draw('lake',bx+1024,-72+m.base*4,1024,576);
 draw('land',bx,-85+m.base*4,1024,640);draw('land',bx+1024,-85+m.base*4,1024,640);
 for(const [x,id,w] of plants){
  let xx=X(x),ww=w*m.scale;if(xx< -ww||xx>960+ww)continue;
  const part=parts[id],hh=ww*part[3]/part[2];
  c.drawImage(images.trees,...part,Math.round(xx-ww/2),Math.round(Y(ground(x))-hh+5),Math.round(ww),Math.round(hh));
 }
 const s=m.scale;
 if(m.cam<15){
  draw('tent',X(-5.1),Y(0)-s*2.35,s*3.8,s*2.35);
  halo(X(1.88),Y(.45),s*2.4,'#ff8d4080');
  draw('fire'+Math.floor(clock*9)%12,X(1.24),Y(1.22),s*1.3,s*1.3);
 }
 // 按美术原图逐列采样路面，壁面和高台保留完整侧边。
 const rim=(images.soil.height-240)/2;
 for(let dx=0;dx<960;dx+=2){
  const x=m.cam+(dx-480)/s,y=Math.round(Y(ground(x)));
  const u=(Math.floor(x*24)%288+288)%288;
  c.drawImage(images.soil,u,0,1,240+rim,dx,y-s*rim/24,2,s*(240+rim)/24);
 }
 if(m.cam>69&&m.cam<106){
  const xx=X(81),top=Y(3.6),w=s*.66;
  for(let y=top;y<Y(-1.4);y+=s*.43){
   box(xx-w/2,y,w,8,'#6c4040');box(xx-w/2,y,w,4,'#ffbe71');
  }
  for(const x of [xx-w/2,xx+w/2]){box(x-4,top-4,8,5*s+4,'#45283a');box(x-2,top-4,3,5*s+4,'#ef955a')}
  box(xx+4,top,11*s,s*.42,'#643746');box(xx+4,top,11*s,6,'#ffc481');
  for(let p=1;p<11;p++)box(xx+s*p,top,3,18,'#412642');
 }
 if(m.cam<32&&m.cam>5){
  if(!m.ramp){
   c.save();c.translate(X(19.22),Y(.72));c.rotate(-Math.PI/2);
   const compression=m.bounce?1-.25*Math.max(0,1-m.bounce%2.4*7):1;
   draw('spring',-s*.79,-s*1.03*compression,s*1.58,s*2.06*compression);c.restore();
  }else plank(X(17),Y(.8),15);
 }
 for(let i=0;i<2;i++){
  const x=i===0?63:72;
  if(m.frogs[i]&&Math.abs(m.cam-x)<16){
   const hop=Math.max(0,Math.sin(m.motion*3+i))*s*.25;
   draw('frog'+(1+Math.floor(m.motion*6)%4),X(x)-s*.75,Y(ground(x))-s*1.45-hop,s*1.5);
  }
 }
 if(m.loot)draw(m.loot.id,X(m.loot.x)-19,Y(ground(m.loot.x))-42-3*Math.sin(clock*5),38);
 for(const p of m.items){
  const xx=X(p.x),yy=Y(ground(p.x))-Math.max(0,(1-p.age/.35)*(p.h-ground(p.x))*s);
  if(p.fired)halo(xx,yy-25,125,'#ffac53');
  else if(p.id==='log')plank(xx,yy-8,p.angle);
  else draw(p.id,xx-24,yy-46,48);
 }
}
function plank(x,y,a){
 const w=m.scale*6.3,h=w*.082;
 c.save();c.translate(x,y);c.rotate(-a*Math.PI/180);
 frame(-w/2,-h/2,w,h,'#9c4e36','#311e30',5);
 box(-w/2+4,-h/2+1,w-8,4,'#ffcb7e');
 for(let i=1;i<=4;i++)box(-w/2+i*w/6,(i%3-1)*h*.19,w*.12,2,'#73323d');
 box(w/2-10,-h/2+4,6,h-8,'#ffc673');c.restore();
}
function actor(){
 const x=X(m.x),y=Y(m.y),pose=m.pose,sz=m.scale*2.8;
 c.save();
 if(pose!=='fall'&&pose!=='climb'){
  c.fillStyle='#26193375';c.beginPath();c.ellipse(x,y,m.scale*.75,5,0,0,Math.PI*2);c.fill();
 }
 if((m.mode==='strike'&&m.t>.28&&m.t<.65)||m.hurt>0)c.globalAlpha=.5+.5*Math.cos(clock*34);
 c.imageSmoothingEnabled=true;
 const foot=pose==='walk'?.92:pose==='sleep'?.97:.955;
 if(pose==='climb')draw('climb'+(Math.floor(m.motion*5)%4+1),x-sz/2,y-sz*.9,sz);
 else{
  const im=images[pose],spec=sheets[pose];
  const k=Math.floor((pose==='eat'?Math.max(0,m.t-.42):m.motion)*spec[2])%spec[1];
  const cols=im.width/256;
  c.drawImage(im,k%cols*256,im.height-256*(1+Math.floor(k/cols)),256,256,x-sz*.5,y-sz*foot,sz,sz);
 }
 c.restore();
 if(m.mode==='eat'&&m.t<1.9){
  const f=clip(m.t/.42),a=39-20*clip(m.t-1);
  draw('Golden_Apple',x-a/2,mix(Y(coords.apple[1]),y-sz*.56,f),a);
 }
 if(m.mode==='strike'&&m.t>.24&&m.t<.84){
  c.save();c.globalAlpha=clip(1-(m.t-.35)/.5);box(0,0,960,540,'#fff3bd55');
  c.shadowBlur=16;c.shadowColor='#fffcca';c.lineJoin='miter';
  for(const [w,color] of [[13,'#ffd34c'],[6,'#fffed6']]){
   c.beginPath();c.moveTo(x+36,-2);c.lineTo(x-16,95);c.lineTo(x+26,88);c.lineTo(x-21,166);c.lineTo(x+11,157);c.lineTo(x,y-sz*.75);
   c.strokeStyle=color;c.lineWidth=w;c.stroke();
  }c.restore();
 }
 if(m.mode==='strike'&&m.t>.3)text('−15',x+60,y-sz-m.t*32,31,rose);
 if(m.mode==='eat'&&m.t>1.22)text('+10',x+56,y-sz-18*(m.t-1.22),30,'#cbff93');
}

// 控件尺寸与指针命中共用这一套画布坐标。
const slots=[458,524,590,700],slotY=57,rotBtn=[724,424,94,58],cancelBtn=[830,424,94,58];
const focusRects={toolbar:[349,16,285,82],catalog:[17,125,64,62],zoom:[114,21,214,65]};
function holes(areas,opacity=.57){
 c.save();c.beginPath();c.rect(0,0,960,540);
 for(const rect of areas)c.roundRect(...rect,9);
 c.fillStyle='rgba(14,12,33,'+opacity+')';c.fill('evenodd');c.restore();
 for(const p of areas){
  c.beginPath();c.roundRect(...p,9);c.strokeStyle=gold;c.lineWidth=2+.8*Math.sin(clock*5);c.stroke();
  const x=p[0]+p[2]/2,y=p[1]+p[3]+12+3*Math.sin(clock*4);
  if(y<155)for(let i=0;i<5;i++)box(x-10+i*2,y+i*2,20-i*4,2,gold);
 }
}
function pixel(rows,colors,x,y,k){
 for(let i=0;i<rows.length;i++)for(let j=0;j<rows[i].length;j++){
  const color=colors[rows[i][j]];
  if(color)box(x+j*k,y+i*k,k+.15,k+.15,color);
 }
}
function cat(x,y,k,expression='normal'){
 const side=40*Math.max(1,Math.round(16*k/40));
 draw('cat-'+expression,x+(16*k-side)/2,y+(16*k-side)/2,side);
}
function backpack(x,y,k){
 pixel(['.....#######.....','....#ggggggg#....','....#t#####t#....','..#############..',
 '.#hhhhhhhhhhhhh#.','.#hccccccccccct#.','.#hcggcccccggct#.','.#hccccccccccct#.',
 '.#ttccgggggcctt#.','##ttttgg#ggtttt##','#c#tttgggggttt#c#','#g#ttttttttttt#g#',
 '#c#t#########t#c#','#t#thhhhhhhhct#t#','###tccccccccct###','..#ttttttttttt#..','...###########...'],
 {'#':'#21172e',g:'#ffcf68',t:'#9c4751',c:'#df7759',h:'#ffbd88'},x,y,k);
}
function hud(){
 frame(20,22,77,87);draw('avatar',36,27,45);
 text(m.hp+' / 30',58,82,15,ivory);
 box(29,94,59,7,'#120f1c');box(29,94,59*m.hp/30,7,m.hp<16?'#ff8977':rose);
 frame(21,129,56,54);draw('book',33,141,32);
 frame(118,25,206,57);text('缩放',151,54,17);
 const z=m.mode==='free'?m.zoom:42;
 box(184,51,121,6,'#67546b');box(184,51,(z-32)*5.5,6,rose);
 frame(178+(z-32)*5.5,42,13,24,gold,ink,3);
 frame(353,20,277,74);text('道具',390,56,18);
 if(m.bag){frame(647,20,98,74);backpack(651,44,1.6)}
 for(let i=0;i<(m.bag?4:3);i++){
  const x=slots[i],on=i===m.selected,id=m.slots[i];
  frame(x-28,29,56,56,on?'#694456':'#1d1928',on?gold:'#5a4961',5);
  if(id&&!(drag?.moved&&drag.from===i)){
   const r=(m.index===5&&m.t<.35&&i===0)?44+7*Math.sin(m.t*9):44;
   draw(id,x-r/2,slotY-r/2,r);
  }
 }
 if(m.mode==='free'){
  box(358,92,267*clip(1-m.stock/4.5),3,gold);
  frame(259,508,442,9,'#241b32dc','#a6888e',4);
  box(263,511,434*clip(m.x/108),3,rose);
  box(260+434*clip(m.x/108),507,9,10,gold);
 }
}
function dialogue(){
 const data=line();
 const rect=focusRects[data.focus];
 if(rect)holes([rect],.56*clip(.35+m.t*4));
 c.save();c.translate(0,6*(1-ease(m.t/.14)));
 frame(92,400,776,116,'#211c31ef','#947686',10);
 frame(117,416,80,81,'#4d394f','#836071');
 halo(157,450,40,'#fbbe7785');cat(125,424,4,data.expression);
 frame(208,383,119,33,'#fdaab6','#ffd1b1',5);
 text(book.speaker,268,400,Math.min(19,98/Array.from(book.speaker).length),ink);
 const visible=Array.from(data.text).slice(0,Math.floor(m.t*book.charactersPerSecond)).join('');
 const big=Array.from(data.text).length<=28;
 paragraph(visible,219,big?450:437,28);
 if(data.holdSeconds===0){
  text(hint('continue'),816,492,15,'#deccd1','right',400);
  const by=488+3*Math.sin(clock*4);for(let i=0;i<4;i++)box(830+i*2,by+i*2,14-4*i,2,gold);
 }
 c.restore();
}
function drawHint(s,center=480,y=452,w=570){
 const size=Math.min(21,(w-36)/Math.max(s.length,1));
 frame(center-w/2,y-30,w,60,'#261e35f7','#ba8f80',9);text(s,center,y,size,gold);
}
function button(rect,label){frame(...rect,'#ffd292','#fff4dc');text(label,rect[0]+rect[2]/2,rect[1]+rect[3]/2,18,ink)}
function guide(){
 const a=m.mode,isLog=a==='log',isBag=a==='bag',selected=m.selected>=0;
 const waiting=isLog&&selected&&m.rotation!==15;
 const rects=[];
 if(!selected||isBag)rects.push([425,24,66,66]);
 if(isBag)rects.push([645,17,104,80]);
 if(waiting)rects.push(rotBtn);
 const [x,y]=coords[a]||[0,0];
 if(selected&&!waiting&&!isBag){
  if(isLog)rects.push([X(x)-177,Y(y)-61,354,122]);
  else rects.push([X(x)-50,Y(y)-48,100,96]);
 }
 holes(rects,.48);
 if(selected&&!waiting&&!isBag){
  c.save();c.translate(X(x),Y(y));
  c.setLineDash([10,7]);c.strokeStyle=gold;c.lineWidth=3;c.lineDashOffset=-clock*22;
  c.beginPath();
  if(isLog){c.rotate(-Math.PI/12);c.roundRect(-157,-16,314,32,6)}
  else c.arc(0,0,34,0,Math.PI*2);
  c.stroke();c.restore();
 }
 if(isBag){
  for(let j=0;j<7;j++)box(501+j*20+clock*42%20,53,9,6,gold);
  for(let j=0;j<5;j++)box(622+2*j,47+2*j,3,19-4*j,gold);
 }
 const key=isBag?'storeBomb':!selected?isLog?'selectLog':'selectApple':waiting?'rotateLog':isLog?'placeLog':'placeApple';
 drawHint(hint(key),selected&&!isBag?375:480,453,selected&&!isBag?646:600);
}
function preview(){
 const id=m.slots[m.selected];if(!id)return;
 if(m.cursor&&(drag?.moved||m.mode!=='bag'&&m.cursor[1]>100)){
  const [x,y]=m.cursor;
  c.save();c.globalAlpha=.78;
  if(id==='log'&&y>110)plank(x,y,m.rotation);
  else if(id==='spring'){c.translate(x,y);c.rotate(-m.rotation*Math.PI/180);draw(id,-25,-25,50)}
  else draw(id,x-25,y-25,50);c.restore();
 }
 if(m.mode==='bag')return;
 if(id==='log'||id==='spring')button(rotBtn,hint('rotate'));
 button(cancelBtn,hint('cancel'));
}
function panel(){
 const end=m.mode==='end',award=m.mode==='reward',ask=m.mode==='confirm',home=m.mode==='menu';
 box(0,0,960,540,'#150f27ac');
 const p=ease(m.t/.34);
 c.save();c.translate(480,270+17*(1-p));c.scale(.94+.06*p,.94+.06*p);c.translate(-480,-270);
 frame(221,110,518,320,'#2c233bfa','#c1938e',12);
 if(award){
  text(hint('reward'),480,149,24,gold);halo(480,235,102,'#e99454a8');
  for(let i=0;i<13;i++){
   const a=i*2.4+clock*.7,r=62+17*Math.sin(2*clock+i),x=480+r*Math.sin(a),y=234+r*Math.cos(a);
   box(x-4,y,10,2,gold);box(x,y-4,2,10,gold);
  }
  const k=5.25*p;backpack(480-8.5*k,234-8.5*k+4*Math.sin(clock*4),k);
  text(hint('bag'),480,311,29);text(hint('bagHint'),480,353,18,rose);
  text(hint('continue'),480,397,16,'#e1cfdd');
 }else if(end){
  cat(448,142,4,'joy');text(hint('finish'),480,254,35,gold);
  text('搭好斜坡　　喂食成功　　学会收纳',480,304,19);
  button([360,350,240,52],hint('back'));
 }else if(ask){
  cat(448,149,4);text(hint('ask'),480,269,26);
  button([265,329,192,54],hint('start'));button([498,329,192,54],hint('skip'));
 }else if(home){
  text('暮色营地',480,192,35,gold);text('教学已结束，临时背包已归还',480,260,19);
  button([265,320,192,54],'开始游戏');button([498,320,192,54],'重玩教学');
 }else{
  text('选择难度',480,192,32,gold);text('正式冒险从这里开始',480,259,19);
  button([360,320,240,54],'回到分镜');
 }
 c.restore();
}
function render(){
 c.setTransform(2,0,0,2,0,0);c.imageSmoothingEnabled=false;
 scenery();actor();
 if(!['end','confirm','menu','difficulty'].includes(m.mode)){
  hud();
  if(task())guide();
  if(m.selected>=0)preview();
  if(speaking())dialogue();
 }
 if(m.mode==='intro')box(0,0,960,540,'rgba(24,14,32,'+(1-clip(m.t/.5))+')');
 if(['end','reward','menu','confirm','difficulty'].includes(m.mode))panel();
 if(m.noteTime>0)drawHint(hint(m.note),480,m.mode==='apple'?393:165,410);
}

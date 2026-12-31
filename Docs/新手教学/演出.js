'use strict';
// 分镜只模拟节奏和交互。坐标以世界单位计，输入统一换算到 960 × 540。
const $=id=>document.getElementById(id), canvas=$('scene');
const clip=(x,min=0,max=1)=>Math.min(max,Math.max(min,x));
const mix=(a,b,t)=>a+(b-a)*clip(t);
const ease=t=>clip(t)**2*(3-2*clip(t));
const smooth=(a,b,t)=>mix(a,b,ease(t));
const names=['开场','道具栏','追赶','木头斜坡','雷击投喂','小背包','自由练习','结算'];
const pool=['log','Golden_Apple','SleepingRedtea','bomb','sprite','spring'];
const itemNames=['木头','金苹果','昏睡红茶','炸弹','雷碧','弹簧'];
const ground=x=>x<20?0:x<49?1.6:x<58?1.6-(x-49)/3:-1.4;
const coords={log:[17,0.8],apple:[32,5.55]};
let book=structuredClone(tutorialScript),mobile=matchMedia('(pointer:coarse)').matches;
let paused=false,ready=false,clock=0,m,drag=null;
const line=()=>book.lines[m.index];
const hint=id=>book.hints.find(h=>h.id===id)[mobile?'mobile':'desktop'];
const typing=l=>Array.from(l.text).length/book.charactersPerSecond;
const speaking=()=>m.mode==='talk';
const task=()=>['log','apple','bag'].includes(m.mode);
const note=(key)=>{m.note=key;m.noteTime=1.55};
function enter(mode){
 m.mode=mode;m.t=0;m.noteTime=0;drag=null;
 m.selected=-1;m.rotation=0;m.cursor=null;
}
function say(index){
 enter('talk');m.index=index;
 if(index===5)m.slots[0]='log';
 if(index===10)m.pose='walk';
 if(index===14){m.ramp=true;m.x=12.9}
 if(index===17){m.hp=15;m.x=32}
 if(index===20)m.hp=25;
 if(index===22){m.bag=true;m.slots=[null,null,null,'bomb']}
}
function chapter(){
 if(['end','menu','confirm','difficulty'].includes(m.mode))return 7;
 if(m.mode==='free')return 6;
 if(['reward','bag'].includes(m.mode)||m.index>=21)return 5;
 if(['strike','apple','eat'].includes(m.mode)||m.index>=17)return 4;
 if(m.index>=12)return 3;
 if(m.index>=10||m.mode==='run')return 2;
 return m.index>=4?1:0;
}
function jump(i){
 m={mode:'intro',index:0,x:0,y:0,cam:0,base:0,scale:69,t:0,motion:0,pose:'idle',
    slots:[null,null,null,null],hp:30,bag:false,ramp:false,rotation:0,selected:-1,bounce:0,
    noteTime:0,freeTime:0,zoom:42,items:[],frogs:[true,true],loot:null,wait:0,boost:0};
 drag=null;
 if(i===0)return;
 m.scale=43;m.cam=2;
 if(i>=2)m.slots[0]='log';
 if(i===1)say(4);
 if(i===2)enter('run');
 if(i>=3){m.x=18.55;m.cam=16.5;m.scale=50;say(12)}
 if(i>=4){m.slots[0]=null;m.x=32;m.y=m.base=1.6;m.cam=34;m.scale=43;m.ramp=true;enter('strike')}
 if(i===5){m.hp=25;say(21);m.x=37;m.cam=39}
 if(i===6){m.x=47;m.cam=49;say(22);beginFree()}
 if(i===7){m.x=108;m.base=m.y=-1.4;m.cam=108;finish()}
}
function chapterOf(i){return i<4?0:i<10?1:i<12?2:i<17?3:i<21?4:5}
// 点击编辑器行号即可从该句试播，重建其前置事件，避免复用另一个章节的道具。
function previewLine(i){
 jump(chapterOf(i));say(i);
 if(i>=5&&i<=9)m.slots[0]='log';
 if(i===11||i===10)m.x=15;
 if(i===13)m.bounce=2;
 if(i>=14){m.ramp=true;m.slots[0]=null}
 if(i===15||i===16){m.x=i===15?19:25;m.cam=m.x+2;m.base=m.y=1.6*clip((m.x-14)/6)}
 if(i>=17&&i<=19)m.hp=15;
 if(i===20){m.x=32;m.cam=34;m.hp=25}
 if(i===22){m.x=43;m.cam=45}
}
function nextSentence(){
 switch(m.index){
 case 9:enter('run');break;
 case 11:enter('follow');m.fromCam=m.cam;m.bounce=0;break;
 case 13:enter('rebound');break;
 case 16:enter('approach');break;
 case 19:enter('apple');m.slots[0]='Golden_Apple';break;
 case 21:enter('reward');m.bag=true;break;
 case 22:beginFree();break;
 default:say(m.index+1);
 }
}
function finish(){
 enter('end');m.items=[];m.loot=null;m.bag=false;m.slots.fill(null);m.pose='idle';
}
function beginFree(){
 enter('free');m.y=m.base=1.6;m.pose='walk';
 m.stock=0;m.bag=true;m.slots=[null,null,null,'bomb'];
}
function nextEmpty(){return m.slots.slice(0,3).indexOf(null)}
function pickup(item){
 const k=m.bag&&!m.slots[3]?3:nextEmpty();
 if(k<0)return false;
 m.slots[k]=item;return true;
}
function useBag(from,to){
 if(!m.bag||!m.slots[from]||from===to||m.slots[to])return false;
 if(m.mode==='bag'&&(to!==3||from!==0))return false;
 if(m.mode!=='bag'&&m.mode!=='free')return false;
 m.slots[to]=m.slots[from];m.slots[from]=null;m.selected=-1;m.cursor=null;
 if(m.mode==='bag')say(22);
 else if(to===3)note('stored');
 return true;
}
function stepFree(dt){
 m.freeTime+=dt;m.stock-=dt;m.boost-=dt;m.wait-=dt;
 if(m.stock<=0){
  const k=nextEmpty();if(k>=0)m.slots[k]=pool[Math.floor(Math.random()*pool.length)];
  m.stock=4.5;
 }
 m.pose='walk';
 for(const p of m.items){
  p.age+=dt;
  if(p.id==='bomb'&&p.age>=5&&!p.fired){
   p.fired=true;
   [63,72].forEach((x,i)=>{if(Math.abs(x-p.x)<2.5)m.frogs[i]=false});
  }
  if(p.age<.35||p.used||Math.abs(m.x-p.x)>.72||m.x>=80&&m.x<=97)continue;
  if(p.id==='Golden_Apple'||p.id==='SleepingRedtea'||p.id==='sprite'){
   m.wait=p.id==='SleepingRedtea'?7.5:2.4;m.rest=p.id==='SleepingRedtea'?'sleep':'eat';
   if(p.id==='sprite')m.boost=12;else if(p.id==='Golden_Apple')m.hp=Math.min(30,m.hp+10);
   else m.heal=0;
   p.used=true;
  }else if(p.id==='spring'){m.leap=1;p.used=true}
 }
 m.items=m.items.filter(p=>!p.used&&p.age<(p.id==='bomb'?5.5:10));
 for(const [i,x] of [63,72].entries()){
  if(m.frogs[i]&&m.x>=x-.9){
   m.frogs[i]=false;m.hp-=3;m.wait=.8;m.rest='idle';m.hurt=.45;
   if(i===0)m.loot={x:x+1.4,id:'Golden_Apple',age:0};
  }
 }
 if(m.loot){
  m.loot.age+=dt;
  if(Math.abs(m.x-m.loot.x)<.7){
   if(pickup(m.loot.id))m.loot=null;
   else if(!m.loot.warned){m.loot.warned=true;note('full')}
  }
  if(m.loot?.age>7.5)m.loot=null;
 }
 m.hurt=Math.max(0,(m.hurt||0)-dt);
 if(m.wait>0){m.pose=m.rest;
  if(m.rest==='sleep'&&(m.heal-=dt)<=0){m.heal=1;m.hp=Math.min(30,m.hp+1)}
  return;
 }
 if(m.x>=81&&m.x<81.01&&m.y<3.55){
  m.y=Math.min(3.6,m.y+dt*3);m.pose='climb';
 }else{
  const next=m.x+dt*(m.boost>0?3.15:2.25);
  m.x=m.x<81&&next>=81?81:next;
  m.y=m.x<=81?ground(m.x):m.x<=92?3.6:m.x<97?3.6-5*((m.x-92)/5)**1.45:ground(m.x);
  if(m.x>92&&m.x<97)m.pose='fall';
  if(m.leap>0&&m.x<80){m.leap-=dt;m.y+=2.5*Math.sin(Math.PI*clip(m.leap))}
  if(m.x>=108){m.x=108;finish()}
 }
}
function tick(dt){
 if(!ready||paused)return;
 clock+=dt;m.t+=dt;m.noteTime-=dt;
 const state=m.mode,t=m.t,i=m.index;
 const snap=(key,to,speed=4)=>m[key]=mix(m[key],to,1-Math.exp(-dt*speed));
 if(state==='intro'){
  m.scale=smooth(72,43,(t-.55)/1.45);m.cam=smooth(0,2,(t-.55)/1.45);
  if(t>2.55)say(0);
 }else if(state==='talk'&&i<10){
  snap('scale',i>=4&&i<=8?47:43);
 }else if(state==='run'||state==='talk'&&i>=10&&i<12){
  m.pose='walk';m.x=Math.min(18.55,m.x+dt*2.65);
  if(state==='run'&&m.x>m.cam+540/m.scale)say(10);
  if(m.x>=18.55)m.pose='idle';
 }else if(state==='follow'||state==='talk'&&i>=12&&i<=13||state==='rebound'){
  m.bounce+=dt;
  const phase=(m.bounce%2.4)/2.4;
  m.x=18.55-5.65*(phase<.22?1-(1-phase/.22)**2:1-(phase-.22)/.78);
  m.pose='walk';
  if(state==='follow'){
   m.cam=smooth(m.fromCam,16.5,t/3);m.scale=smooth(43,50,t/3);
   if(t>=3)say(12);
  }
  if(state==='rebound'&&phase>=.21&&phase<.25){
   m.x=12.9;m.pose='idle';enter('log');
  }
 }else if(state==='talk'&&i>=14&&i<=16||state==='approach'){
  m.x=Math.min(32,m.x+dt*2.65);m.pose=m.x<32?'walk':'idle';
  m.y=1.6*clip((m.x-14)/6);snap('cam',Math.max(16.5,m.x+2));snap('base',m.y);snap('scale',43);
  if(state==='approach'&&m.x===32)enter('strike');
 }else if(state==='strike'){
  m.pose='idle';if(t>.3)m.hp=15;if(t>1.12)say(17);
 }else if(state==='eat'){
  m.pose=t<.42?'idle':'eat';
  if(t>1.22)m.hp=25;
  if(t>2.82){m.pose='walk';say(20)}
 }else if(state==='talk'&&(i===20||i===21||i===22)){
  const stop=i===22?47:43;m.x=Math.min(stop,m.x+dt*1.9);m.pose=m.x>=stop?'idle':'walk';snap('cam',m.x+2);
 }else if(state==='free'){
  stepFree(dt);snap('cam',m.x<103?m.x+2:105);snap('base',m.y,2.8);snap('scale',m.zoom);
 }else if(state==='end')snap('scale',54);
 if(!task()&&state!=='reward')m.motion+=dt;
 if(speaking()&&line().holdSeconds>0&&m.t>=typing(line())+line().holdSeconds)nextSentence();
}

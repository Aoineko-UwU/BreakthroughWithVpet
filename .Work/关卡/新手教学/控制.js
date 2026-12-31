'use strict';
const inside=([x,y],[u,v,w,h])=>x>=u&&x<u+w&&y>=v&&y<v+h;
const hitSlot=p=>slots.findIndex((x,i)=>inside(p,[x-31,23,62,68])&&(i!==3||m.bag));
const pos=e=>{const r=canvas.getBoundingClientRect();return [(e.clientX-r.left)*960/r.width,(e.clientY-r.top)*540/r.height]};
function resetPick(){m.selected=-1;m.rotation=0;m.cursor=null;drag=null}
function turn(n=1){
 if(!['log','spring'].includes(m.slots[m.selected]))return;
 m.rotation=m.mode==='log'?clip(m.rotation+15*n,0,15):(m.rotation+15*n+360)%360;
 m.noteTime=0;
}
function select(k){
 if(k===m.selected){resetPick();return}
 m.selected=k;m.rotation=0;m.cursor=null;
}
function place(p){
 const id=m.slots[m.selected];
 if(!id||!inside(p,[0,0,960,540]))return;
 if(m.mode==='log'||m.mode==='apple'){
  const log=m.mode==='log',[x,y]=coords[m.mode];
  const dx=p[0]-X(x),dy=p[1]-Y(y);
  if(log&&m.rotation!==15){note('rotateLog');return}
  if(log?Math.abs(dx)>167||Math.abs(dy+dx*.268)>31:Math.hypot(dx,dy)>50){note('invalid');return}
  m.slots[m.selected]=null;
  if(log)say(14);else enter('eat');
 }else if(m.mode==='free'){
  const [x,h]=world(...p);
  if(h<ground(x)-.2||p[1]<105||p[1]>495)return;
  m.items.push({id,x,h,age:0,angle:m.rotation});
  m.slots[m.selected]=null;resetPick();
 }
}
function tap(p){
 if(speaking()){
  if(line().holdSeconds===0&&m.t>.09)nextSentence();
  return;
 }
 switch(m.mode){
 case 'end':
  if(m.t>.3){enter('menu');m.cam=0;m.x=0;m.base=m.y=0;m.ramp=false;m.scale=45;m.pose='sleep'}
  return;
 case 'menu':
  if(inside(p,[265,320,192,54]))enter('difficulty');
  else if(inside(p,[498,320,192,54]))jump(0);
  return;
 case 'confirm':
  if(inside(p,[265,329,192,54]))jump(0);
  else if(inside(p,[498,329,192,54]))enter('difficulty');
  return;
 case 'difficulty':if(inside(p,[360,320,240,54]))enter('menu');return;
 case 'reward':
  if(m.t>.28){enter('bag');m.slots[0]='bomb'}
  return;
 }
 if(!task()&&m.mode!=='free')return;
 if(m.mode==='free'&&inside(p,focusRects.catalog)){showGuide();return}
 if(m.selected>=0){
  if(inside(p,rotBtn)&&['log','spring'].includes(m.slots[m.selected])){turn();return}
  if(inside(p,cancelBtn)){resetPick();return}
 }
 const k=hitSlot(p);
 if(k>=0){
  if(m.slots[k])select(k);
  else if(m.selected>=0&&m.mode==='free')useBag(m.selected,k);
  return;
 }
 if(m.mode!=='bag'&&p[1]>108)place(p);
}
function zoomAt(p){m.zoom=clip(32+(p[0]-184)/5.5,32,54)}
canvas.onpointerdown=e=>{
 if(!ready||paused||drag||!e.isPrimary||e.button!==0)return;
 canvas.setPointerCapture(e.pointerId);const p=pos(e);
 const active=task()||m.mode==='free';
 const k=active?hitSlot(p):-1;
 const from=k>=0&&m.slots[k]?k:-1;
 const zoom=m.mode==='free'&&inside(p,focusRects.zoom);
 drag={id:e.pointerId,start:p,from,moved:false,zoom,mode:m.mode,index:m.index};
 if(zoom)zoomAt(p);
};
canvas.onpointermove=e=>{
 if(!ready||paused||!e.isPrimary)return;
 const p=pos(e);
 if(drag&&drag.id===e.pointerId){
  if(drag.zoom){zoomAt(p);return}
  if(!drag.moved&&Math.hypot(p[0]-drag.start[0],p[1]-drag.start[1])>7){
   drag.moved=true;
   if(drag.from>=0&&m.selected!==drag.from)select(drag.from);
  }
 }
 if(m.selected>=0)m.cursor=p;
};
canvas.onpointerup=e=>{
 if(!drag||drag.id!==e.pointerId||paused)return;
 const p=pos(e),d=drag;drag=null;
 if(d.zoom||d.mode!==m.mode||d.index!==m.index)return;
 if(d.moved&&d.from>=0){
  const to=hitSlot(p);
  if(to>=0){
   if(to!==d.from&&!useBag(d.from,to)&&m.slots[to])note('noRoom');
   m.cursor=null;return;
  }
  if(m.mode==='bag'){m.cursor=null;return}
  if(p[1]>108)place(p);
 }else tap(p);
};
canvas.onlostpointercapture=e=>{if(drag?.id===e.pointerId){drag=null;m.cursor=null}};
canvas.oncontextmenu=e=>{e.preventDefault();if(ready&&!paused)resetPick()};
canvas.onwheel=e=>{
 if(!ready||paused||m.selected<0)return;
 e.preventDefault();turn(e.deltaY<0?1:-1);
};
function setMobile(b){mobile=b;$('input').textContent=b?'触屏版':'键鼠版'}
setMobile(mobile);$('input').onclick=()=>setMobile(!mobile);
function pause(value){paused=value;$('play').textContent=paused?'继续':'暂停';drag=null}
$('play').onclick=()=>pause(!paused);
$('ask').onclick=()=>{jump(0);enter('confirm');m.pose='sleep';m.scale=43;pause(false)};
$('start').onclick=()=>{jump(0);pause(false)};
for(const [i,name] of names.entries()){
 const b=document.createElement('button');b.textContent=name;b.onclick=()=>{jump(i);pause(false)};
 $('chapters').append(b);
}
$('full').onclick=async()=>{
 try{await $('viewer').requestFullscreen()}catch{$('viewer').classList.add('expanded')}
};
function shrink(){
 if(document.fullscreenElement)document.exitFullscreen();
 $('viewer').classList.remove('expanded');
}
$('leave').onclick=shrink;
window.onkeydown=e=>{
 if(!ready||document.querySelector('dialog[open]'))return;
 if(e.key==='Escape'){shrink();resetPick()}
 if(paused||e.target.matches('button,select,input,textarea'))return;
 if(e.key===' '&&!e.repeat){e.preventDefault();tap([480,270])}
 if((e.key==='r'||e.key==='R')&&!e.repeat)turn();
 if(m.mode==='free'&&['a','d'].includes(e.key.toLowerCase()))
  m.zoom=clip(m.zoom+(e.key.toLowerCase()==='d'?1:-1),32,54);
};
const details=['横放能搭桥，斜放能上坡','让萝莉丝立刻回血','停下来睡一会儿，慢慢恢复生命','放到地面后引爆，能伤到敌人','短时间内加快脚步','沿弹簧朝向弹起'];
function showGuide(){
 const d=$('guide');pause(true);d.showModal();
}
$('guide').onclose=()=>pause(false);
for(const [i,name] of itemNames.entries()){
 const p=document.createElement('p');p.textContent=name+'　'+details[i];$('entries').append(p);
}
$('dismiss').onclick=()=>$('guide').close();

let resume=false;
const control=(tag,value,attrs={})=>Object.assign(document.createElement(tag),attrs,{value});
function formFrom(data){
 $('speaker').value=data.speaker;$('speed').value=data.charactersPerSecond;
 $('lines').replaceChildren();$('hints').replaceChildren();
 data.lines.forEach((l,i)=>{
  const row=document.createElement('div');row.className='line';
  const go=control('button','',{type:'button',textContent:String(i+1).padStart(2,'0'),title:'从这里试播'});
  go.onclick=()=>{if(save()){resume=true;$('editor').close();previewLine(i)}};
  row.append(go,control('input',l.text,{maxLength:56,required:true,title:l.id}));
  const field=document.createElement('span');
  if(i<10)field.textContent='点击继续';
  else field.append(control('input',l.holdSeconds,{type:'number',min:'0.1',max:'30',step:'0.1',required:true}),' 秒');
  const face=document.createElement('select');
  face.setAttribute('aria-label','第'+(i+1)+'句表情');
  for(const [key,label] of Object.entries(expressions))face.add(new Option(label,key));
  face.value=l.expression||'normal';
  row.append(face,field);$('lines').append(row);
 });
 for(const h of data.hints){
  const row=document.createElement('div');row.className='hints';
  for(const key of ['desktop','mobile'])row.append(control('textarea',h[key],{maxLength:44,required:true,title:h.id,rows:2}));
  $('hints').append(row);
 }
}
function readForm(){
 const data=structuredClone(book);
 data.speaker=$('speaker').value.trim();data.charactersPerSecond=Number($('speed').value);
 for(const [i,l] of data.lines.entries()){
  const inputs=$('lines').children[i].querySelectorAll('input');
  l.expression=$('lines').children[i].querySelector('select').value;
  l.text=inputs[0].value.trim();l.holdSeconds=i<10?0:Number(inputs[1].value);
 }
 for(const [i,h] of data.hints.entries()){
  const inputs=$('hints').children[i].children;
  h.desktop=inputs[0].value.trim();h.mobile=inputs[1].value.trim();
 }
 return data;
}
function valid(data){
 const str=(v,n)=>typeof v==='string'&&v.trim().length>0&&v.length<=n;
 return str(data?.speaker,16)&&Number.isInteger(data.charactersPerSecond)&&data.charactersPerSecond>=4&&data.charactersPerSecond<=60
  &&data.lines?.length===book.lines.length&&data.hints?.length===book.hints.length
  &&data.lines.every((v,i)=>v.id===book.lines[i].id&&v.focus===book.lines[i].focus&&str(v.text,56)
      &&(v.expression===undefined||Object.hasOwn(expressions,v.expression))
      &&(i<10?v.holdSeconds===0:Number.isFinite(v.holdSeconds)&&v.holdSeconds>=.1&&v.holdSeconds<=30))
  &&data.hints.every((v,i)=>v.id===book.hints[i].id&&str(v.desktop,44)&&str(v.mobile,44));
}
function save(){
 if(!$('form').reportValidity())return false;
 const data=readForm();
 if(!valid(data)){$('message').textContent='请检查台词、时长和操作提示';return false}
 book=data;return true;
}
$('edit').onclick=()=>{
 if(!ready)return;resume=!paused;pause(true);
 formFrom(book);$('message').textContent='';$('editor').showModal();
};
$('editor').onclose=()=>pause(!resume);
$('close').onclick=()=>$('editor').close();
$('form').onsubmit=e=>{e.preventDefault();if(save())$('editor').close()};
$('export').onclick=()=>{
 if(!save())return;
 const link=document.createElement('a');
 link.href=URL.createObjectURL(new Blob([JSON.stringify(book,null,2)],{type:'application/json'}));
 link.download='神秘猫教学对白.json';link.click();setTimeout(()=>URL.revokeObjectURL(link.href),1000);
 $('message').textContent='已应用本页修改并导出 JSON';
};
$('import').onclick=()=>$('upload').click();
$('upload').onchange=async e=>{
 const f=e.target.files[0];if(!f)return;
 try{
  if(f.size>120000)throw Error();
  const data=JSON.parse(await f.text());
  // Unity 通过模式卡进入教学，导入正式剧本时沿用本页的首次询问
  const previewOnly=book.hints.filter(h=>['ask','start','skip'].includes(h.id));
  if(Array.isArray(data.hints)&&data.hints.length===book.hints.length-previewOnly.length)
   data.hints.push(...previewOnly);
  if(!valid(data))throw Error();
  formFrom(data);$('message').textContent='已读入，点击「应用修改」试播';
 }catch{$('message').textContent='格式不符，请检查对白 ID、顺序、字数和停留时间'}
 e.target.value='';
};
let prev=0;
function loop(time){
 const delta=Math.min(.08,(time-prev)/1000);prev=time;
 let seconds=delta*Number($('rate').value);
 while(seconds>0){const dt=Math.min(1/60,seconds);tick(dt);seconds-=dt}
 render();
 const label=paused?'已暂停':speaking()?'神秘猫　'+String(m.index+1).padStart(2,'0')+' / 23　'+(line().holdSeconds?'自动':'点击继续'):
  task()?'场景冻结　等待操作':m.mode==='reward'?'场景冻结　点击收下':m.mode==='free'?'自由练习　'+Math.round(m.x/108*100)+'%':names[chapter()];
 if($('status').textContent!==label)$('status').textContent=label;
 for(const [i,b] of [...$('chapters').children].entries()){
  if(b.getAttribute('aria-current')!==String(chapter()===i))b.setAttribute('aria-current',chapter()===i);
 }
 requestAnimationFrame(loop);
}
jump(0);
Promise.all(assets).then(()=>{
 ready=true;$('load').hidden=true;prev=performance.now();requestAnimationFrame(loop);
}).catch(e=>{$('load').textContent='素材读取失败，请在项目 .Work/关卡/新手教学 内打开本页。'+e.message});

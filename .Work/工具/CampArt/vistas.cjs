// 复用其他三套现有主题的原生远景，裁出菜单画幅。共用的天空、帐篷、火和桌宠由营地控制。
const fs=require('node:fs'),landscape=require('./landscape.cjs');
const {Art,read,themes,mix}=require('./pixel.cjs');
const root='Assets/Textures/UI/Camp/';
const edge=read('Assets/Textures/Map/01 Forest/Environment/Pines.png');
for(let i=1;i<themes.length;i++){
 const source=landscape(i),art=new Art(480,270);
 for(let y=0;y<270;y++)for(let x=0;x<480;x++){
  const c=source.get(x+16,y+32),silhouette=edge.get(x,y);
  if((c&255)===255)art.p(x,y,c);
  if(y>=202+Math.round(4*Math.sin(x/24)+3*Math.sin(x/6)) && silhouette && (silhouette&255)===255)
   art.p(x,y,mix(silhouette,['','622f3a','444364','595b94'][i],.27));
 }
 art.save(root+themes[i]+'Vista.png');
}

// 湖岸和松林分层。所有坐标是 480 像素画幅的原生像素，留空处由昼夜系统着色。
const {Art,R,rgba,mix}=require('./pixel.cjs');
const {pathY,tendril,palette}=require('./strata.cjs');
const {pen,ink,plum,wood,rust,coral,amber,stone,leaves,blossom}=require('./grove.cjs');
const {studio}=require('./woodland.cjs');
const {paint}=require('./finish-grove.cjs');
const vista=['ffc69f','f4b495','e19d8c','cf8e89','b77f88','9c7489','846b86','706388','5b577c','454870','3a3c61','303457','282b4a','22243e','1c1c32','282236','412d40','634051','885565'];
const water=['ffce9e','f8b69b','e9a091','ce8c91','ae7e90','957591','806c8d','696089','575482','464972'];
const hues=[...palette,...vista,...water];
function seal(a,shade=[]){
 const sprite=paint(a,[...hues,...shade]);
 for(let y=0;y<sprite.h;y++)sprite.p(479,y,sprite.get(0,y));
 return sprite;
}
// 不同深度只改变可读的树形，不往远山填入高反差的单片松针。
function fir(a,x,foot,h,shade){
 const tip=foot-h,lean=R((a.rand(9)-4)*h/98),c=vista[shade],w=h*(.105+a.rand(11)*.007);
 const side=()=>a.rand(3)-1, axis=y=>x+R(lean*(foot-y)/h);
 a.l(x,foot,x+lean,tip,c);
 for(let sign of [-1,1]){
   let y=tip+1;
   while(y<foot){
     const t=(y-tip)/h,r=R(w*(.15+.88*t)*(.66+a.rand(56)*.01)),u=axis(y),b=u+sign*r;
     const d=Math.max(1,R(r*.52)),dy=R(.6*d);
     a.poly([u,y-1,b,y+d,u+sign*R(.63*r),y+d,u,y+d+dy+1],c);
     a.l(u,y,b,y+d,c);
     if(r>4){
       a.l(b,y+d,b+sign,y+d-1,c);
       a.l(u+sign*R(.71*r),y+d-1,b-sign,y+d+1+side(),c);
       if(sign>0&&shade>=10&&a.rand(3)===0)a.l(b-3,y+d-2,b,y+d,vista[shade-1]);
     }
     y+=1+a.rand(2)+R(d*(.25+a.rand(9)*.1));
   }
 }
}
function slope(a,knots,bottom,shade,height){
 const edge=x=>pathY(knots,x)+R(.68*Math.sin(x*.59)+.62*Math.sin(x*.166));
 const start=knots[0][0],end=knots.at(-1)[0];
 for(let x=start;x<=end;x++)a.box(x,edge(x),1,bottom-edge(x)+1,vista[shade]);
 if(!height)return;
 for(let x=start;x<end;){
   const y=edge(x),h=R((.43+.25*Math.sin(.121*x)+a.rand(85)*.01)*height);
   if(y<bottom-1)fir(a,x,y+1,Math.max(2,Math.min(h,(bottom-y)*2+1)),shade);
   x+=1+a.rand(2)+R(h*.07);
 }
}
function lake(){
 const a=new Art(480,270,1405),{shape,line}=pen(a),v=vista;
 a.wrap=true;
 slope(a,[[0,126],[37,122],[62,129],[80,125],[120,135],[156,119],[173,128],[181,126],[208,143],[230,150],[261,142],[281,133],[307,135],[343,110],[370,126],[399,123],[427,129],[457,123],[479,126]],165,2);
 slope(a,[[0,131],[49,137],[95,121],[107,115],[128,103],[135,112],[147,116],[162,131],[179,134],[196,148],[218,148],[239,157],[274,147],[295,138],[306,139],[333,129],[355,121],[366,123],[377,116],[387,117],[396,111],[411,114],[427,128],[479,131]],165,4);
 // 斜切的山肩与背阳的沟壑，中部山谷留给水面和独立日光倒影。
 shape(v[3],128,104,135,113,145,116,162,132,178,134,195,148,156,138,141,124,130,119);
 shape(v[1],128,104,135,112,146,117,140,118,134,114,132,115);
 shape(v[5],129,112,125,126,110,137,116,127,106,129);
 shape(v[5],136,119,147,132,159,138,136,132,125,144,134,126);
 shape(v[3],377,117,386,118,396,112,411,115,424,128,404,127,407,120,394,117,387,122,376,121);
 shape(v[1],396,112,410,115,416,121,407,117,404,118);
 shape(v[5],376,120,364,133,347,139,359,132,356,130,338,139,355,123,366,125);
 line(v[3],334,135,343,132,354,124);
 slope(a,[[0,126],[46,129],[77,118],[106,137],[124,139],[135,144],[162,145],[195,156],[223,158],[257,162],[285,159],[325,144],[352,140],[363,144],[394,132],[431,112],[465,122],[479,126]],165,5,3);
 for(let j=0;j<23;j++){
   const x=72+a.rand(330),y=148+a.rand(16);
   if(a.get(x,y)&&a.get(x+20,y)&&x>165&&x<310)a.box(x,y,a.rand(12)+3,1,v[4]);
 }
 slope(a,[[0,128],[28,122],[58,136],[90,138],[124,154],[157,153],[199,164],[205,168]],165,6,5);
 slope(a,[[252,168],[276,163],[283,159],[302,158],[359,145],[377,143],[407,130],[430,134],[479,128]],165,6,5);
 // 每片波光沿倒影断开。横向扰动随水深增大，近岸压暗。
 for(let y=166;y<220;y++){
   const d=y-166;
   for(let x=0;x<480;){
     const u=Math.max(0,Math.min(479,x+R((a.rand(19)-9)*(.3+d*.056))));
     const src=a.get(u,165-R(d*.86))>>>24;
     const value=src===0?1:src>190?2:src>151?4:5;
     const span=3+a.rand(8)+R(d*.061);
     const depth=Math.min(9,value+R(d*.086)+a.rand(2));
     a.box(x,y,span,1,water[depth]);
     x+=span;
   }
 }
 a.box(0,220,480,50,water[9]);
 for(let i=0;i<78;i++){
   const x=119+a.rand(242),y=166+a.rand(36);
   const n=(x<189||x>277?3:1)+R((y-166)*.066);
   a.box(x,y,2+a.rand(8),1,water[n]);if(a.rand(3)===0)a.box(x+10,y,2,1,water[n+1]);
 }
 return seal(a);
}
function headlands(){
 const a=new Art(480,270,1158);a.wrap=true;
 function spit(p,b,shade,h){
   slope(a,p,b,shade,h);
   const start=p[0][0],end=p.at(-1)[0];
   for(let d=1;d<12;d++){
     for(let x=start;x<=end;){
       const n=1+a.rand(7);
       if(a.rand(14)>d){
         const u=x+a.rand(7)-3;
         if(a.get(u,b-d*2))a.box(x,b+d,n,1,vista[shade-a.rand(2)]);
       }
       x+=n;
     }
   }
 }
 spit([[0,132],[37,132],[73,146],[92,150],[116,157],[147,159],[174,170],[184,172]],172,7,9);
 spit([[320,173],[330,169],[350,163],[374,161],[383,155],[412,146],[458,142],[479,132]],172,7,9);
 spit([[0,141],[32,135],[49,149],[74,161],[112,171],[123,179],[137,181]],181,8,19);
 spit([[361,178],[372,172],[394,168],[413,160],[442,154],[479,141]],178,8,15);
 spit([[282,171],[286,168],[297,167],[305,170],[309,172]],171,7,5);
 fir(a,293,169,13,7);
 slope(a,[[0,164],[34,175],[62,185],[96,188],[126,197],[163,194],[196,204],[232,207],[272,203],[311,200],[338,191],[375,183],[407,181],[432,168],[459,171],[479,164]],269,9,4);
 return seal(a);
}
function pines(){
 const a=new Art(480,270,508),{line}=pen(a);a.wrap=true;
 slope(a,[[0,167],[38,179],[61,193],[98,200],[135,203],[158,211],[248,218],[330,210],[367,200],[401,198],[423,185],[466,174],[479,167]],269,11,5);
 for(const row of [[25,189,69],[39,198,52],[58,202,38],[85,204,33],[107,206,22],[114,207,25],[371,208,30],[378,207,21],[407,203,36],[419,201,53],[461,193,91],[450,191,56]])fir(a,...row,11);
 for(const row of [[3,208,119],[16,206,82],[36,208,46],[51,207,61],[74,207,31],[88,207,17],[398,206,22],[430,204,41],[442,205,77],[467,203,63],[476,206,94]])fir(a,...row,12);
 // 火堆与帐篷下保留平静的暗地，边缘草叶受火光，下部留给菜单。
 for(let x=0;x<480;x++){
   const y=Math.min(210,197+R(19*Math.sin(Math.PI*x/480))+a.rand(4));
   a.box(x,y,1,270-y,vista[14]);
   if(x<140||x>390){
     const h=a.rand(8);
     line(vista[13],x,y+1,x-1,y-h);
     if(a.rand(3)===0)line(vista[16],x,y-1,x+2,y-h+1);
   }
 }
 for(let i=0;i<580;i++){
   const x=a.rand(480),y=210+a.rand(19),n=1+a.rand(5);
   const light=R(3*Math.exp(-(((x-310)/90)**2+((y-210)/9)**2)));
   a.box(x,y,n,1,vista[14+light+a.rand(2)]);
 }
 return seal(a);
}
function backdrop({Headlands,Pines}){
 const a=new Art(480,300,548);a.wrap=true;
 for(const layer of [Headlands,Pines])a.paste(layer,0,6);
 const shade=['282841','30314c','353b58','364460','454e64','5c586f','886776'];
 const {crown}=studio(a);
 for(let x=0;x<480;x++){
   const y=211+R(5*Math.cos(x*.061)+8*Math.sin(x*.02618));
   a.box(x,y,1,300-y,shade[0]);
 }
 for(let i=0;i<2;i++){
   const groups=[];
   for(let x=0;x<480;){
     const y=209+R(5*Math.cos(x*.061)+8*Math.sin(x*.02618));
     groups.push([x,y+i*11,10+a.rand(17),5+a.rand(9),-.25-i*.26]);x+=9+a.rand(15);
   }
   crown(shade,groups);
 }
 return seal(a,shade);
}
// 白天使用同一剪影的日照色稿，避免给晚霞简单乘蓝。远山吃雾，近处树冠逐渐转绿。
function daylight(src){
 const shade=['282841','30314c','353b58','364460','454e64','5c586f','886776'];
 const leafSun=['25423d','305b4c','3f7457','52885a','7ba555','a5bf62','ded578'];
 const peakSun=['fff3bd','fff0b2','e5df9e','c3d996','96c8a2','83b9a0','75ad93','5c9981','498972',
   '3b755e','34614d','2c5745','264c40','213e37','283934','415039','687443','97a14c','d5bb5c'];
 const lakeSun=['fff7c5','e0f8d9','bfeacf','a5dfc7','88d5c1','74c7be','63b9af','50a6a6','438d90','386f7d'];
 const lut=new Map([...vista,...water,...shade].map((c,i)=>[rgba(c),[...peakSun,...lakeSun,...leafSun][i]]));
 const a=new Art(src.w,src.h);
 for(let y=0;y<a.h;y++)for(let x=0;x<a.w;x++){
   const c=src.get(x,y);
   if(!c)continue;
   if(!lut.has(c))throw Error('缺日照色 '+c.toString(16));
   a.p(x,y,lut.get(c));
 }
 return seal(a,[...peakSun,...lakeSun,...leafSun]);
}
function noon(){
 const a=new Art(4,270),colors=[];
 for(let y=0;y<a.h;y++){
   const c=y<108?mix('52bdd3','bcead8',y/108):mix('bcead8','fff2bb',(y-108)/62);
   a.box(0,y,4,1,c);colors.push((c>>>8).toString(16).padStart(6,'0'));
 }
 return paint(a,[...new Set(colors)]);
}
// 局部灯芯的横向散光。单独用小幅低色阶光斑，避免关卡包反向依赖常驻天空的光晕。
function lamp(){
 const a=new Art(41,41),ramp=['fffbd9','ffedb6','ffd388','ffae63','f98149'];
 const mask=new Uint8Array(a.w*a.h);
 for(let y=0;y<a.h;y++)for(let x=0;x<a.w;x++){
   const d=Math.hypot(x-20,(y-20)*1.11)/20;
   if(d>=1)continue;
   a.p(x,y,ramp[Math.min(4,Math.floor(5*d))]);
   mask[y*a.w+x]=R(31*(1-d*d)**3)*8;
 }
 const out=paint(a,ramp);
 for(let i=0;i<mask.length;i++)out.b[i*4+3]=mask[i];
 return out;
}
function landscape(){
 const layers={Lake:lake(),Headlands:headlands(),Pines:pines()};
 layers.BG_Forest=backdrop(layers);
 const result={...layers,Noon:noon()};
 for(const [id,tex] of Object.entries(layers))result[id+'Day']=daylight(tex);
 return {...result,LampGlow:lamp()};
}

function shore(){
 const a=new Art(480,216,117),{line,shape,rect}=pen(a),{crown}=studio(a);
 slope(a,[[0,140],[43,151],[81,162],[109,179],[144,186],[169,195],[203,201],[274,207],[303,197],[325,189],[380,170],[428,160],[479,140]],215,10,9);
 for(const row of [[19,176,71],[52,167,36],[77,170,32],[103,190,26],[134,196,20],[286,209,23],[308,204,32],[410,184,44],[422,170,64],[444,174,34]])fir(a,...row,10);
 slope(a,[[0,152],[85,180],[112,192],[148,194],[195,207],[251,212],[306,206],[343,195],[380,190],[432,168],[479,165]],215,11,5);
 shape(vista[12],480,0,477,0,456,36,453,78,451,94,445,146,439,188,480,205);
 shape(vista[11],476,6,463,39,459,108,468,67);
 shape(vista[12],432,16,445,42,466,63,464,76,444,49);
 const green=leaves.slice(0,7);
 crown(green,[[465,54,27,20,-.42],[437,38,31,13,-.23],[431,15,34,19,-.11],[395,6,26,14,.08],[469,11,43,34,-.28]]);
 for(const q of [[410,16,25],[418,21,18],[449,39,32],[463,51,39],[469,56,22]])tendril(a,...q,1,-4);
 crown(green,[[454,28,22,12,-.15],[477,62,21,14,-.28],[414,20,20,10,-.11],[435,5,30,19,-.1]]);
 const under=[];
 for(let x=4;x<480;){
   const deep=x>163&&x<271;
   under.push([x,deep?213:208+a.rand(6),11+a.rand(13),deep?5:6+a.rand(8),-.36]);x+=13+a.rand(15);
 }
 crown(green,under);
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
   line(leaves[2],x-1,211,x-4,208,x-5,205);
   if(h>11)blossom(a,x-2,214-h,coral);
 }
 return paint(a,hues);
}
module.exports={landscape,shore};

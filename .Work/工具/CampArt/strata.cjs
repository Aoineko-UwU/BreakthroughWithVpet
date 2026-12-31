// 24 PPU。每段先定露岩与盘根的位置，表面线只从真实碰撞折线取样。
const {Art,R}=require('./pixel.cjs');
const {pen,ink,leaves}=require('./grove.cjs');
const {paint,grade}=require('./finish-grove.cjs');
const {profiles,forestPadding:pad}=require('./terrain.cjs');
const {studio}=require('./woodland.cjs');

const shale=['19182e','201e36','29243e','382e4a','4a3a54','624a60','866269','ba8171'];
const soil=['1c1a31','2a2036','3b2940','513346','684052','875362'];
const turf=['192339','223844','254946','3c6450','597a4c','829847','acb75a','ddd073','ffdc85'];
const pathY=(points,x)=>{
 let i=1;while(i<points.length-1&&x>=points[i][0])i++;
 const [u,v]=points[i-1],[p,q]=points[i];
 return R(v+(q-v)*Math.max(0,Math.min(1,(x-u)/(p-u))));
};
// 岩块的切面按断口和倾角变化。最深的岩层只保留几个低对比的色面。
function facet(a,x,y,w,h,angle,light=3,colors=shale){
 const {shape,line}=pen(a);
 const tint=d=>colors[Math.min(colors.length-1,Math.max(0,light+d))];
 const at=(u,v)=>[x+R(w*u/12),y+R(h*v/10+angle*(u-6)/12)];
 const corner=2+a.rand(4),base=6+a.rand(4),dip=2+a.rand(3),chip=5+a.rand(3);
 const ridge=7+a.rand(4),lip=2+a.rand(4),split=a.rand(3);
 const A=at(0,dip),B=at(corner,0),C=at(ridge,a.rand(3)),D=at(12,lip),E=at(10+a.rand(3),6+a.rand(3)),F=at(base,10),G=at(a.rand(4),6+a.rand(4));
 shape(tint(-2),...A,...B,...C,...D,...E,...F,...G);
 shape(tint(-1),...A,...B,...C,...D,...at(10,6),...at(chip,6),...at(chip-1,8),...at(1,6));
 shape(tint(0),...B,...C,...D,...at(8,3),...at(chip-1,4),...at(2,4),...A);
 if(w>12){
   if(split===0)shape(tint(0),...at(ridge,2),...D,...E,...at(base,9),...at(ridge,5));
   if(split===1)shape(tint(-2),...at(0,4),...at(5,7),...at(10,6),...F,...G);
   if(split===2)shape(tint(0),...at(2,3),...at(chip+1,2),...at(chip,5),...at(4,6),...at(2,8));
   if(w>20){
     const u=2+a.rand(6);
     line(tint(0),...at(u,5),...at(u+2,5),...at(u+3,4));
     if(split!==1)shape(tint(1),...B,...at(corner+2,1),...at(corner+1,2),...at(1,dip));
   }
   if(a.rand(3))line(tint(1),...at(chip,1),...C,...at(11,lip-1));
   if(w>23&&a.rand(3)){
     line(tint(-2),...at(corner+2,2),...at(corner+1,4),...at(corner+2,5),...at(corner,8));
     line(tint(-1),...at(corner+3,2),...at(corner+2,4));
   }
 }
}
// 画布上下对称留白，碰撞原点、根节点和居中轴点均不动。草冠与草尖借用上侧空间。
const moss=['1b2639','203840','2b4a45','355b49','47724e','658447','889c53','a3b85a','c2ca68','e0d878'];
const humus=['261f34','33283c','42303f','533a43','684749','835a50','a47254'];
const palette=[...new Set([...grade,...shale,...soil,...turf,...moss,...humus])];
const finish=a=>paint(a,palette);
const clamp=(x,lo,hi)=>Math.min(hi,Math.max(lo,x));
// 连片苔垫以不对称的两段弧度交叠，受光面积跟坡向、朝向和遮挡变化。
function grass(a,left,right,top,mode,ledge=false){
 const damp=mode==='damp',dry=mode==='stone',span=right-left+1;
 const lift=new Float32Array(span),depth=new Float32Array(span),sun=new Float32Array(span);
 const shelves=[];
 for(let at=-5+a.rand(12);at<span;){
   const l=6+a.rand(12),r=5+a.rand(10),amplitude=a.rand(10)<(dry?4:3)?0:.7+a.rand(14)*.1;
   const shade=a.rand(14)*.1-.71,drop=1+a.rand(damp?7:dry?3:5);
   for(let i=Math.max(0,at-l);i<Math.min(span,at+r);i++){
     const u=(i-at)/(i<at?l:r),p=(1-u*u)**2;
     lift[i]=Math.max(lift[i],amplitude*p);
     depth[i]+=drop*p;
     sun[i]+=p*(shade+u*.67);
   }
   if(at>6&&at<span-7)shelves.push(at);
   at+=r+2+a.rand(15);
 }
 const surface=x=>top(x)-R(lift[x-left]*Math.min(1,(x-left)/6,(right-x)/6));
 const phase=a.rand(45),clip=n=>clamp(n,0,span-1);
 for(let n=0;n<span;n++){
   const x=left+n,t=surface(x),u=clip(n-4),v=clip(n+4);
   const tilt=(surface(left+v)-surface(left+u))/(v-u);
   const light=clamp(.54+tilt*.42+sun[n]*.53+.19*Math.sin((n+phase)*.106),.05,.98);
   const lip=1.1+light+.46*Math.sin((phase+n)*.48);
   const drop=R((dry?4.4:damp?6:5.3)+depth[n]+.6*Math.sin((n+phase)*.52));
   for(let j=0;j<drop+2;j++){
     const d=(j-lip)/(drop-lip);
     const flicker=.19*Math.sin(n*1.41+j*.83)+.17*Math.sin(n*.78-j*1.8);
     const gloss=light*2.25+flicker;
     const k=d<0?R(5.1+gloss-Math.abs(j-.7)*.7):
       R(3.55+gloss*.78-d*3.94+flicker);
     a.p(x,t+j,moss[clamp(k,0,8)]);
   }
 }
 // 顶上只给朝阳的小叶片提亮。草丛保留间隔，阴影边垂下短碎叶。
 for(const n of shelves){
   const x=left+n,t=surface(x),warm=sun[n]>-.34,shade=warm?6:4;
   const b=t+R(depth[n])+(dry?1:3);
   if(a.rand(4)!==0){
     const count=1+a.rand(3);
     for(let i=0;i<count;i++){
       const p=x-3+a.rand(7),d=a.rand(3),h=2+a.rand(3);
       a.l(p,b-1,p-1,b+h,moss[1]);a.l(p,b-2,p+1,b+d,moss[3]);
       if(d===1)a.p(p+1,b,moss[4]);
     }
   }
   if(a.rand(10)<(dry?4:2))continue;
   const count=2+a.rand(4);
   for(let i=0;i<count;i++){
     const p=x-4+a.rand(8),y=surface(p);
     const h=Math.min(1+a.rand(3),pad-(top(p)-y)),lean=a.rand(5)-1;
     const end=Math.max(top(p+lean)-pad,y-h);
     a.l(p,y+1,p+lean,end,moss[shade+i%2]);
     if(warm&&lean>0)a.p(p+lean,end,moss[8]);
   }
   if(warm){
     const q=x+1+a.rand(2);a.l(x,t+1,q,surface(q),moss[7]);
     if(a.rand(2))a.box(q,surface(q),2,1,moss[8]);
   }
 }
 // 让表土从草垫间露出，保留草根下的暖色过渡，深处回到冷色暗面。
 if(!ledge){
   for(let x=left+6+a.rand(14);x<right-14;){
     const r=4+a.rand(8),h=2+a.rand(4);
     for(let j=-r;j<=r;j++){
       const p=x+j;
       if(p<=left)continue;
       const y=top(p),t=R(6+depth[p-left]+Math.abs(j)*.1),m=R((1-(j/r)**2)*h);
       for(let k=0;k<m;k++)a.p(p,y+t+k,humus[clamp(R(2+j/r+.81*Math.sin(.46*j)-k*.25),1,4)]);
       if(m>2&&j>0&&a.rand(4)===0)a.p(p,y+t+1,humus[4]);
     }
     x+=r+15+a.rand(24);
   }
 }
}
function tendril(a,x,y,len,light=2,tilt=0){
 const {line,shape}=pen(a),phase=a.rand(10);
 let u=x,v=y;
 for(let j=1;j<len;){
   const t=Math.min(len,j+1+a.rand(4)),p=x+R(tilt*t/len+1.6*Math.sin(t*.3+phase)),q=y+t;
   line(leaves[0],u,v,p,q);
   const s=a.rand(2)?1:-1,h=t>len-6?2:3+a.rand(3),c=light+(s>0?1:0);
   shape(leaves[c-1],u,v,u+3*s,v+1,u+s*(h-1),v+h,u+s,v+3);
   line(leaves[c],u+s,v+1,u+s*(h-1),v+h-1);
   u=p;v=q;j=t;
 }
}
// 每组指定岩袋中心与尺寸、主根走势及落石密度。不同地貌独立构图。
const designs={
 Glade:['sun',[[39,11,58,28,-7],[139,9,34,18,6],[194,18,64,31,-10]],[[90,-33,33],[160,24,18],[256,-19,28]]],
 GladeRoots:['damp',[[102,10,36,32,10],[203,7,45,18,2]],[[51,52,39],[65,-25,29],[150,-29,37],[218,41,33],[242,-7,19]]],
 GladeShale:['stone',[[34,10,30,23,9],[80,13,59,37,8],[131,7,40,25,-11],[169,15,46,29,-14],[250,13,52,23,4]],[[185,34,25]]],
 GladeBank:['damp',[[62,16,56,26,-2],[181,8,38,17,6],[232,18,62,35,11]],[[19,21,24],[132,-32,35],[255,16,28]]],
 GladeTor:['stone',[[64,8,70,40,14],[94,28,31,23,-4],[164,10,28,20,-9],[211,15,41,21,-7]],[[30,20,19],[143,-17,24],[246,-29,42]]],
 Rise:['stone',[[44,12,41,18,2],[108,14,35,30,-3],[155,14,46,28,-6],[237,10,43,27,7]],[[79,-25,30],[189,25,22],[267,-22,23]]],
 Descent:['sun',[[31,8,36,25,-9],[84,12,29,22,8],[128,11,53,35,15],[196,10,37,20,-4],[260,18,32,22,-8]],[[57,24,23],[161,26,24],[231,-23,31]]],
 Hollow:['damp',[[64,14,47,21,14],[116,8,28,26,3],[181,18,52,22,1],[256,15,41,29,-6],[303,9,26,18,-3]],[[33,-16,19],[124,30,32],[239,-40,23],[295,21,23]]],
 Meadow:['sun',[[60,9,59,25,-10],[162,15,27,22,6],[192,10,32,19,-3]],[[99,-30,32],[129,11,23],[213,-13,29]]],
 MeadowMoss:['damp',[[103,15,55,30,-6],[162,10,36,20,0]],[[32,42,37],[143,-16,31],[210,-35,18]]],
 Bank:['stone',[[34,12,51,32,-7],[122,15,44,27,-11],[158,9,29,21,8]],[[68,26,33],[184,-19,24]]]
};
const flats={Meadow:[[0,0],[10,0]],Bank:[[0,0],[9,0]]};
function profile(name){return profiles[name]||flats[name]||(name.startsWith('Glade')?profiles.Glade:flats.Meadow)}
function ground(name){
 const points=profile(name),w=points.at(-1)[0]*24,peak=Math.max(...points.map(q=>q[1])),low=Math.min(...points.map(q=>q[1]));
 const ridge=points.map(([x,y])=>[24*x,pad+24*(peak-y)]);
 const a=new Art(w,(peak-low+10)*24+pad*2,87+Object.keys(designs).indexOf(name)*5119);
 const [mode,beds,roots]=designs[name],top=x=>pathY(ridge,x+.5);
 const {line}=pen(a),{limb}=studio(a);
 for(let x=0;x<w;x++){
   const y=top(x);
   a.box(x,y,1,240,ink);
   a.box(x,y,1,R(37+7*Math.cos(x*.08)+5*Math.sin(x*.23)),shale[1]);
   a.box(x,y,1,R(20+3*Math.sin(x*.31)+6*Math.cos(x*.13)),soil[2]);
 }
 for(let i=0;i<w/4;i++){
   const x=3+a.rand(w-10),y=top(x)+10+a.rand(36),h=3+a.rand(8);
   facet(a,x,y,4+a.rand(16),h,a.rand(9)-4,y>top(x)+24?1:2,a.rand(3)?shale:soil);
 }
 for(const [x,d,width,h,angle] of beds){
   const y=top(x)+d;
   facet(a,x-R(width*.43),y+R(h*.3),R(width*.83),R(h*.85),-R(angle*.56),2);
   facet(a,x-R(width*.52),y,width,h,angle,3);
   facet(a,x-R(width*.15),y-4,R(width*.47),R(h*.45),R(angle*.47),4);
   for(let j=0;j<4;j++){
     const n=x-R(width*.44)+a.rand(width);
     facet(a,n,top(n)+R(d+h*.85)+a.rand(10),5+a.rand(10),3+a.rand(4),a.rand(5)-2,2);
   }
 }
 const rootSeed=a.seed;
 // 草底下改用小块暖灰腐殖层，岩块的锐利棱角只在露岩处出现。
 const layer=mode==='stone'?6:mode==='sun'?11:14;
 const phase=a.rand(80);
 for(let x=0;x<w;x++){
   const y=top(x),thick=R(layer+Math.sin((x+phase)*.17)*2.8+Math.sin(x*.31)*1.3);
   a.box(x,0,1,y,0);
   a.box(x,y,1,thick,humus[2]);
   for(let d=0;d<5;d++){
     if(d<2||a.rand(5)>d)a.p(x,y+thick+d,humus[1]);
   }
 }
 for(let i=0;i<w/9;i++){
   const x=6+a.rand(w-12),y=top(x)+layer+a.rand(10)-3;
   a.oval(x,y,1+a.rand(4),1+a.rand(2),humus[1+a.rand(3)]);
   if(a.rand(4)===1)a.box(x+1,y,1+a.rand(3),1,humus[4]);
 }
 // 将原有根系叠在土层上，草垫最后盖住根部。土壤的随机细节不改变根系分叉。
 const bladeSeed=a.seed;
 a.seed=rootSeed;
 for(const [x,reach,h] of roots){
   const y=top(x)+3,s=Math.sign(reach),u=x+R(reach*.19),v=y+R(h*.43);
   const tip=x+reach,end=y+h,b=R(reach*.54)+x,drop=R(h*(.51+a.rand(26)*.01))+y;
   const twist=1+a.rand(6);
   limb(soil,4,x,y,7,u-s*twist,v-6,5,u,v,4,b,drop,4,b+twist*s,drop+5,2,tip-s*3,end-2,1,tip,end,1);
   if(a.rand(2))limb(soil,3,u,v-2,3,u-s*twist,v+4,2,u-s*twist,v+9,1,u-9*s,end,1);
   else limb(soil,3,b,drop,2,b+7*s,drop+1,2,b+14*s,drop-3,1);
   line(soil[4],u-s*twist,v-4,u,v,b,drop);
 }
 a.seed=bladeSeed;
 grass(a,0,w-1,top,mode);
 // 两端只约束交界像素。岩层沿接口接入相邻稀疏阴影，走面逐列落在碰撞折线上。
 const edge=j=>j<2?moss[6]:j<4?moss[4]:j<6?moss[2]:j<8?moss[1]:j<13?humus[2]:j<24?shale[2]:j<37?shale[1]:ink;
 for(let x=0;x<w;x++){
   const y=top(x),u=Math.min(x,w-1-x);
   a.box(x,y+240,1,a.h-y-240,0);
   if(u<12){
     const shift=R((x<12?1:-1)*u*.29);
     for(let j=0;j<63;j++){
       if(u===0||j>6&&u<11-Math.abs(18-j)*.24)
         a.p(x,y+j,edge(j+(j>9?shift:0)));
     }
   }
 }
 const out=finish(a);
 for(let j=0;j<240;j++)for(const x of [0,w-1])out.p(x,top(x)+j,edge(j));
 return out;
}
module.exports={pad,ground,designs,profile,facet,grass,tendril,finish,pathY,shale,turf,soil,palette};

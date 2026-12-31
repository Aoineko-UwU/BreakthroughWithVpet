// 24 PPU。每段先定露岩与盘根的位置，表面线只从真实碰撞折线取样。
const {Art,R}=require('./pixel.cjs');
const {pen,ink,night,plum,wood,rust,coral,amber,leaves,honey}=require('./grove.cjs');
const {paint,grade}=require('./finish-grove.cjs');
const {profiles}=require('./terrain.cjs');
const {studio}=require('./woodland.cjs');

const shale=['19182e','201e36','29243e','382e4a','4a3a54','624a60','866269','ba8171'];
const soil=['1c1a31','2a2036','3b2940','513346','684052','875362'];
const turf=['192339','223844','254946','3c6450','597a4c','829847','acb75a','ddd073','ffdc85'];
const palette=[...new Set([...grade,...shale,...soil,...turf])];
const finish=a=>paint(a,palette);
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
// 苔从潮湿处下探。弧形的苔垫沿下缘搭住土层，草尖只长在有净空的地方。
function grass(a,left,right,top,mode,tufts=false){
 const {line,shape}=pen(a);
 const n=a.rand(31);
 for(let x=left;x<=right;x++){
   const t=top(x),w=x-left,z=w+n;
   const shade=Math.sin(z*.08)+.52*Math.sin(z*.31)+.2*Math.cos(z*1.7);
   const depth=R(7+1.6*Math.sin(z*.15)+Math.cos(z*.35)+a.rand(2));
   const glow=shade>.38?1:0;
   for(let j=depth+1;j>=0;j--){
     const k=j>depth?0:j>depth-2?1:j>depth-4?2:j>2?3:j>0?4+glow:5+glow;
     a.p(x,t+j,turf[shade<-.86&&j<3?k-1:k]);
   }
 }
 for(let x=left+3;x<right-4;){
   const len=3+a.rand(11),sun=a.rand(4),high=Math.min(right-1,x+len);
   const low=2+a.rand(4);
   for(let i=x;i<=high;i++){
     const v=top(i),h=R(Math.sin(Math.PI*(i-x)/len)*low);
     if(sun){
       a.box(i,v,1,1+R(h*.4),turf[sun===1?5:sun===2?6:7]);
       if(sun>1&&i%5===1)a.box(i,v+1,2,2,turf[5]);
       a.p(i,v+3+h,turf[2]);
     }else a.box(i,v+1,1,h+1,turf[3]);
   }
   if(tufts&&sun>0){
     const y=top(x);
     line(turf[4],x-2,y,x-3,y-2);line(turf[6],x,y,x+1,y-3);
     if(sun>1)line(turf[7],x+1,y-1,x+3,y-2);
   }
   x=high+1+a.rand(9);
 }
 const patches=mode==='damp'?14:mode==='stone'?37:24;
 for(let x=left+6+a.rand(9);x<right-6;){
   const size=3+a.rand(5),h=2+a.rand(5),t=top(x)+5;
   shape(turf[1],x-size,t-1,x+size,t-2,x+size-1,t+3,x+2,t+h,x,t+h+4,x-2,t+4,x-size+1,t+3);
   shape(turf[2],x-size,t-1,x+size-1,t-2,x+3,t+2,x+1,t+h,x-2,t+2);
   line(turf[3],x-3,t,x,t+1,x+2,t,x+3,t-2);
   if(mode==='damp'||a.rand(2))line(turf[4],x-2,t-1,x,t+1,x+2,t-2);
   x+=size+5+a.rand(patches);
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
 const ridge=points.map(([x,y])=>[24*x,24*(peak-y)]);
 const a=new Art(w,(peak-low+10)*24,87+Object.keys(designs).indexOf(name)*5119);
 const [mode,beds,roots]=designs[name],top=x=>pathY(ridge,x+.5);
 const {shape,line}=pen(a),{limb}=studio(a);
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
 for(const [x,reach,h] of roots){
   const y=top(x)+3,s=Math.sign(reach),u=x+R(reach*.19),v=y+R(h*.43);
   const tip=x+reach,end=y+h,b=R(reach*.54)+x,drop=R(h*(.51+a.rand(26)*.01))+y;
   const twist=1+a.rand(6);
   limb(soil,4,x,y,7,u-s*twist,v-6,5,u,v,4,b,drop,4,b+twist*s,drop+5,2,tip-s*3,end-2,1,tip,end,1);
   if(a.rand(2))limb(soil,3,u,v-2,3,u-s*twist,v+4,2,u-s*twist,v+9,1,u-9*s,end,1);
   else limb(soil,3,b,drop,2,b+7*s,drop+1,2,b+14*s,drop-3,1);
   line(soil[4],u-s*twist,v-4,u,v,b,drop);
 }
 grass(a,0,w-1,top,mode);
 // 两端只约束交界像素。岩层沿接口接入相邻稀疏阴影，走面逐列落在碰撞折线上。
 const edge=j=>j<1?turf[6]:j<3?turf[4]:j<5?turf[3]:j<8?turf[1]:j<13?soil[2]:j<24?shale[2]:j<37?shale[1]:ink;
 for(let x=0;x<w;x++){
   const y=top(x),u=Math.min(x,w-1-x);
   if(y)a.box(x,0,1,y,0);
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
module.exports={ground,designs,profile,facet,grass,tendril,finish,pathY,shale,turf,soil,palette};

const {Art,R,mix}=require('./pixel.cjs');
const leaves=['31314a 394457 43616a 558173 86aa73 c2c779 ffe096','523848 73515a a66063 cb7764 e19b69 fdc577 ffe6a7','292b49 3b4264 51627e 6e8493 89a6a6 afc9ae f3d5a6','28284b 39446c 48618c 7d9abb adcbdf e4e3ee fff3dd'].map(s=>s.split(' '));
const stones=['30283f 46384e 655067 926c76 b48b80 d7af91','442c42 724054 964e56 c2695a e69767 ffcd82','29263e 41405b 5b5878 807489 a398a0 d3b5a1','282544 3b4063 545d88 767fa4 acacce cddaf1'].map(s=>s.split(' '));
const bark='302138 493043 6e414b 985658 bf7760 e1a16b f9cc85'.split(' ');
// Draw props at their native logical grid. Scale only when copying into existing sprite rectangles.
function prop(name,w,h,i=0,seed=187){
 let a=new Art(w,h,seed*743+7),X=w-1,Y=h-1,C=R(X/2),r=n=>a.rand(n),l=leaves[i],s=stones[i],b=bark;
 const snow=i===3,desert=i===1,ink='2d243e',cream='fff3cf',lamp='ffce70',pink='ff8c89';
 const p=(...q)=>a.p(...q),box=(...q)=>a.box(...q),line=(...q)=>a.l(...q),poly=(...q)=>a.poly(...q),oval=(...q)=>a.oval(...q);
 const blade=(x,y,u,v,c)=>{line(x,y,u,v,c);line(x+1,y,u,v,c)};
 function tuft(x,y,sz,count=8,flower=false){
  for(let j=0;j<count;j++){let u=x+R((r(100)-50)*sz*.022),v=y-1-r(sz);blade(x,y,u,v,l[1+r(3)]);line(x,y-1,u,v,l[3+r(2)]);if(flower&&j%2===0){box(u-1,v,3,1,pink);box(u,v-1,1,3,r(2)?'f9b3b0':cream);p(u,v,lamp)}}
 }
 function branch(x,y,u,v,tone,width){
  for(let j=0;j<width;j++)line(x+j,y,u+R(j*.4),v,j<width/3?tone[4]:tone[1]);
  line(x,y,u,v,tone[3]);
 }
 function clump(x,y,rx,ry,j=0){
  let L=snow?['323858','4c638d','718bb0','9db7d4','dae3ef','fff0e1','fff9eb']:l;
  let d=j<0?0:1;
  oval(x,y,rx,ry,L[0]);oval(x-1,y-1,rx-1,ry-1,L[d+1]);
  for(let k=0;k<10;k++){let t=k*.628,xx=x+R(Math.cos(t)*rx*.78),yy=y+R(Math.sin(t)*ry*.8),q=Math.max(1,R(rx*.22)+r(3));
   oval(xx,yy,q,Math.max(1,R(q*.68)),L[(k<5?0:1)+d]);}
  oval(x-1,y-R(ry*.3),rx*.92,ry*.67,L[2+d]);
  for(let k=0;k<rx*1.7;k++){let u=r(rx*2)-rx,v=R((u*.16-ry*.46)+r(ry*.88)-ry*.4);
   if(Math.abs(v)>ry||Math.abs(u)>rx*.95)continue;let color=v<-ry*.46?L[4+d]:L[3+d];
   box(x+u,y+v,2+r(4),1+r(2),color);p(x+u-1,y+v+1,L[3+d]);if(r(6)==0)p(x+u,y+v-1,L[6]);}
  for(let k=0;k<rx;k++){let u=x+r(rx*2)-rx,v=y+r(ry);box(u,v,1+r(3),1,L[1+d]);if(r(6)==1)p(u,v+1,L[4])}
 }
 function conifer(x,y,hh,wide,lean=0){
  let top=x+lean;branch(x-2,y,top,y-hh+2,b,4);
  for(let j=6;j>=0;j--){
   let tt=j/8,z=y-hh+R(tt*hh),v=R(hh*(.19+j*.004)),u=R(wide*(.21+j*.128)),xx=x+R(lean*(1-tt))+(j?1-r(3):0);
   for(let side of [-1,1]){
    let end=xx+side*(u-r(3)),ey=z+v-1-r(3),lo=snow?l[2]:l[1];
    poly([xx,z-3,end,ey,end-side*R(u*.4),ey-2,end+side,ey+1,xx,ey+2],l[0]);
    poly([xx,z-3,end,ey,xx,ey-1],lo);
    for(let q=0;q<u;q+=2){let gy=R(z-1+q*v/u),gx=xx+side*q;line(gx,gy,gx+side*3,gy+3+r(4),l[1+r(2)])}
    let lit=snow?l[5]:l[side<0?4:3];
    poly([xx,z-3,end,ey-1,xx+R((end-xx)*.5),ey-4,xx,ey-6],lit);
    if(snow||side<0)line(xx,z-3,end,ey-1,snow?l[6]:l[4]);
    for(let q=0;q<u;q+=4){let gy=R(z-2+q*v/u);box(xx+side*q,gy,1+r(3),2+r(3),r(4)?lit:l[4])}
   }
  }
  line(top,y-hh,top-1,y-hh+6,l[4]);tuft(x,y,4)
 }
 function deciduous(x,y,hh,wide,type){
  const birch=/Birch|Rowan/.test(type),bare=/Bare|Dead|Twig|ForkedDry/.test(type),willow=type=='Willow',wood=birch?['36314b','73566a','b79487','ffe2b0','fff2ca']:b;
  let trunk=Math.max(2,R(wide*(birch?.18:.43))),kink=x-R(wide*.12),ty=y-R(hh*.43);
  for(let j=0;j<5;j++)branch(x-R(trunk*.55)+r(trunk),ty+R(hh*.18),x+R((j-2)*wide*.31),y,wood,Math.max(1,R(trunk*.51)));
  poly([x-trunk,y,kink-trunk/2,ty,x,ty-hh*.38,x+trunk,ty,x+trunk*.6,y-5,x+trunk,y],wood[1]);
  branch(x-R(trunk*.5),y,kink,ty,wood,trunk);
  for(let j=0;j<12;j++){let yy=ty+r(y-ty);box(x-r(trunk*.55),yy,1+r(trunk*.55),1,birch?b[1]:b[2])}
  for(let j=0;j<8;j++){
   let side=j%2?-1:1,dx=side*wide*(.36+r(40)*.01),xx=x+R(dx),yy=y-R(hh*(.78-j*.045+r(10)*.01)),elbow=x+R(dx*.52);
   branch(kink,ty+4,elbow,yy+5,wood,3);branch(elbow,yy+5,xx,yy,wood,2);branch(elbow,yy+6,elbow+side,yy-6,wood,1);
   line(xx,yy,xx+side*3,yy-5,wood[2]);
   if(bare&&/Rowan/.test(type)){box(xx,yy,2,2,'eb616b');p(xx+3,yy+2,pink)}
  }
  if(!bare){
   for(let j=0;j<8;j++){let q=(j-3.5)/3.5,v=y-R(hh*(.62+.18*(1-Math.abs(q))))+r(6),u=x+R(q*wide*.65);
    if(willow)for(let k=-4;k<5;k++)line(u+k,v,u+k-1,v+r(hh*.49)+6,l[r(4)+1]);
    clump(u,v,Math.max(4,R(wide*.35)),R(hh*.13),j%3?-1:0)}
   for(let j=0;j<4;j++)clump(x+R((j-1.5)*wide*.3),y-R(hh*.84)+r(4),R(wide*.42),R(hh*.14));
  }
  if(/Hollow|Root/.test(type)){oval(x+1,y-7,R(trunk*.34),5,b[0]);line(x+4,y-8,x+3,y-2,b[4]);}
  tuft(x-5,y,6);tuft(x+5,y,4)
 }
 function stone(x,y,W,H,shade=0){
  let u=R(W/2),v=y-H,t=x-u+R(u*(.24+r(32)*.01)),z=x+R(u*(.16+r(43)*.01));
  poly([x-u,y-1,x-u+1,v+H*.5,t,v+1,z,v,x+u,v+H*.44,x+u-1,y],s[0]);
  poly([x-u+1,y-2,x-u+2,v+H*.5,t,v+1,z,v+1,x+u-1,v+H*.44,x+u-2,y-1],s[2]);
  poly([x-u+2,y-3,x-u+2,v+H*.48,t,v+1,z,v+2,x+1,v+H*.6,x-4,y-3],s[3]);
  poly([x-u+1,v+H*.52,t,v+1,z,v+1,x+u-2,v+H*.4,x,v+H*.32],snow?l[5]:s[4]);
  line(t,v+1,z,v+1,snow?cream:s[5]);
  for(let k=0;k<W/3;k++){let dx=x-u+2+r(W-4),dy=y-r(H*.55)-2;box(dx,dy,r(3)+1,1,s[1+r(3)])}
  if(desert||i===2)for(let k=0;k<3;k++){let dy=R(y-H*(.33+.13*k));box(x-u+2,dy,R(W*.49),1,s[2]);box(x-u+4,dy-1,R(W*.35),1,s[4]);box(x+4,dy+1,R(u*.45),1,s[1])}
  if(i===0||snow)for(let k=0;k<W/2;k++){let dx=r(u*1.3)-u*.7;box(x+dx,v+1+r(3),2+r(4),r(2)+1,snow?l[5+r(2)]:l[3+r(3)])}
 }
 function cabin(){
  let e=R(h*(name==="StoneShelter"?.36:name==="wooden-house"?.39:.47)),u=R(w*.13),v=X-u,door=R(w*.42),dw=R(w*.18);
  box(u,e,v-u,Y-e,b[0]);box(u+2,e+3,v-u-4,Y-e-4,i===2?s[3]:b[3]);
  for(let y=e+5;y<Y-2;y+=4){box(u+2,y,v-u-4,1,i===2?s[2]:b[2]);box(u+2+r(5),y-1,r(w*.35)+1,1,b[4])}
  for(let x of [u,u+4,v-4,v-1]){box(x,e,2,Y-e,b[1]);box(x,e+4,1,Y-e-6,b[4])}
  box(v-11,4,7,e,b[1]);box(v-10,4,4,e,s[3]);box(v-13,2,11,4,s[1]);box(v-12,2,9,1,snow?cream:s[5]);
  if(desert){
   box(u,e,v-u,h-e,s[3]);box(v-5,e,6,h-e,s[2]);box(u,e,3,h-e,s[5]);
   box(u+3,e-5,v-u-6,12,s[2]);box(u+4,Y-3,v-u-6,3,s[4]);
   for(let x=u+4;x<v-4;x+=5){box(x,e+11+r(6),3,1,s[4]);box(x,Y-r(6),3,1,s[2])}
   box(u,e-8,v-u,12,s[3]);box(u+4,e-14,v-u-13,10,s[4]);box(u+2,e-16,v-u-9,3,s[5]);
   for(let x=u;x<v;x+=6)box(x,e-2,3,3,s[1]);box(u-3,e+3,v-u+6,4,b[1]);for(let x=u-3;x<v;x+=5)box(x,e+2,5,4,(x-u+3)%10?cream:'e26654')
  }else{
   if(i===2||snow){
    for(let j=e+8;j<Y;j+=4)for(let k=u+2;k<v-3;k+=7){box(k,j,6,3,s[2+r(2)]);box(k,j,5,1,s[4])}
   }
   let roof=snow?l:i===2?s:name==='tree-house'?['402237','713449','984657','b35971','d47677','f9bb8f']:name==='plant-house'?l:['3e2843','68394e','984858','c16053','ee865d','ffc275'];
   poly([0,e+5,C,0,X,e+5,X-3,e+7,2,e+7],b[0]);
   for(let y=3;y<=e+2;y++){let d=R((y-2)*(C-2)/e);box(C-d,y,d*2+1,1,roof[(y%5===1)?2:3]);if(y%5>1)for(let j=0;j<d;j+=6)box(C-d+r(2*d),y,3,1,roof[r(2)+3])}
   for(let side of [-1,1])for(let j=0;j<4;j++)line(C,1+j,side<0?1:X-1,e+2+j,roof[j==3?1:5]);
   if(snow||name=='RootCottage'||name=='plant-house'){
    for(let x=2;x<X-2;x+=2){let y=R(Math.abs(C-x)*e/C);box(x,y+1,3,2+r(5),snow?l[5]:l[3+r(2)]);box(x,y,3,2,snow?cream:l[5])}}
   if(name==='wooden-house'||name==='StoneShelter'){box(u,e+3,v-u,2,s[0]);box(C-6,e,12,2,b[4]);}
   let ay=R(e*.61);oval(C,ay,5,5,b[1]);oval(C,ay,3,3,lamp);box(C,ay-3,1,7,b[2]);box(C-3,ay,7,1,b[2])
  }
  let dy=R(h*.66);
  oval(C,dy,R(dw/2)+2,R(dw/2)+2,b[0]);box(door-2,dy,dw+4,h-dy,b[0]);
  oval(C,dy,R(dw/2),R(dw/2),b[2]);box(door,dy,dw,Y-dy,b[2]);for(let j=door+2;j<door+dw;j+=3)box(j,dy,1,Y-dy,b[3]);
  box(door+dw-3,dy+4,2,2,lamp);box(door-4,Y-2,dw+8,3,s[2]);box(door-4,Y-2,dw+8,1,s[5]);
  for(let x of [R(w*.27),R(w*.73)]){let y=dy+1,d=R(w*.067);box(x-d-1,y-2,d*2+3,10,b[1]);box(x-d,y-1,d*2+1,7,lamp);box(x-d,y-1,d*2+1,2,cream);box(x-d,y+2,d*2+1,1,b[3]);box(x,y-1,1,7,b[3]);box(x-d-2,y+6,d*2+5,2,b[4])}
  tuft(u,Y,6);tuft(v,Y,5);if(snow)box(u+3,Y-2,10,2,l[5])
 }

 function cactus(x,y,hh,wid,lean){
  let u=x+lean;
  function stalk(x1,y1,x2,y2,d){
   for(let j=-d;j<=d;j++){let k=j+d,c=['343144','365453','48806a','76a86c','b9bb66'][j===-d||j===d?0:j===1-d?4:j<=0?3:j%3?2:1];
    line(x1+j,y1,x2+j,y2,c);if(k%3===0)for(let z=y1-3;z>y2;z-=6)p(x1+j+(y1-z)*lean/hh,z,'f8cf84')}
   oval(x2,y2,d,d,'395755');oval(x2-1,y2-1,d-1,d-1,'81b66d')
  }
  stalk(x,y,u,y-hh+wid+3,wid);
  for(let d of [-1,1]){let yy=y-R(hh*(d>0?.56:.32)),end=x+lean/2+d*R(w*.32);
   stalk(x+lean/2,yy,end,yy-3,2);stalk(end,yy-3,end,yy-R(hh*.24),R(wid*.63))}
  box(u-2,y-hh+1,5,3,'f6746b');p(u,y-hh,cream)
 }
 function mushrooms(x,y,ww,hh){
  let rr=R(ww*.5),cy=y-R(hh*.55);box(x-2,cy,5,y-cy+1,b[1]);box(x-1,cy,2,y-cy,b[6]);
  oval(x,cy,rr,R(hh*.21),b[1]);oval(x,cy-1,rr-1,R(hh*.25),'bf4a56');oval(x-1,cy-2,rr-2,R(hh*.18),'f37955');
  box(x-rr+2,cy-1,2,1,cream);box(x-2,cy-R(hh*.19),3,2,cream);p(x+rr-2,cy,lamp)
 }
 function crate(x,y,d,brace){
  box(x,y,d,d,b[0]);box(x+1,y+1,d-2,d-2,b[4]);box(x+2,y+2,d-4,d-4,b[2]);for(let j=3;j<d-2;j+=4)box(x+j,y+2,2,d-4,b[3]);
  line(x+1,y+d-2,x+d-2,y+1,b[5]);if(brace)line(x+1,y+1,x+d-2,y+d-2,b[4]);box(x+1,y+1,d-2,1,b[6])
 }
 if(name==='FirewoodShelter'){
  for(let x of [3,X-5]){box(x,7,4,Y-6,b[1]);box(x,8,2,Y-7,b[4])}
  for(let n=0;n<4;n++)for(let x=10+n%2*4;x<X-7;x+=9){let y=Y-4-n*8;oval(x,y,5,5,b[0]);oval(x,y,4,4,b[4]);oval(x,y,2,2,b[2]);box(x-2,y-3,4,1,l[5])}
  poly([0,11,5,2,X-6,0,X,10,X,14,0,15],b[0]);poly([0,9,5,1,X-6,0,X,10,0,11],l[5]);box(3,8,X-6,2,l[4])
 }else if(/Cottage|Shelter|Cabin|house/.test(name))cabin();
 else if(/Pine$|Fir$|Spruce$|Larch|^pine$/.test(name))conifer(C,Y,h-4,C-2,/Wind|Leeward/.test(name)?-5:2);
 else if(name==='FirSaplings'){conifer(R(w*.29),Y,h-4,R(w*.26));conifer(R(w*.7),Y,h*.74,R(w*.24))}
 else if(name==='ForkedBirches'||name==='BareBirch'){deciduous(w*.32,Y,h*.92,w*.29,name);deciduous(w*.7,Y,h*.76,w*.28,name)}
 else if(name==='RootTree'||name==='tree-2'||name==='BrookAlder'){
  deciduous(C,Y,h*.98,C-2,name);clump(w*.31,h*.28,w*.24,h*.18);clump(w*.72,h*.52,w*.22,h*.11,-1);
  branch(C-3,Y-13,C-9,Y,b,3);tuft(C-4,Y,5,7,true)
 }
 else if(/Tree|Birch|Oak|Alder|Rowan|Willow|Sapling|Twig|^tree|^palm|ForkedDry/.test(name))deciduous(C,Y,h-3,C-2,name);
 else if(/Stump/.test(name)){
  let d=R(w*.28),k=R(h*.3);for(let n=0;n<5;n++)branch(C-d+r(d*2),k+3,2+r(w-4),Y,b,4);
  box(C-d,k,d*2,Y-k-2,b[2]);for(let x=C-d;x<C+d;x+=3)box(x,k+2,2,Y-k-r(4),b[1+r(4)]);
  oval(C,k,d+1,k-1,b[1]);oval(C,k,d,k-2,snow?l[5]:b[5]);oval(C,k,d-3,R(k*.46),name=='CutStump'?b[3]:b[0]);tuft(C+d,Y,5)
 }else if(/Log|Deadfall|Wood|Drift|Limb/.test(name)){
  let d=R(h*.31);branch(C,Y-5,C+6,2,b,3);branch(C+3,8,C-3,1,b,2);
  box(3,Y-d*2,w-7,d*2,b[0]);box(3,Y-d*2+1,w-7,d*2-3,b[2]);
  for(let j=0;j<w/2;j++)box(3+r(w-8),Y-r(2*d-4)-3,r(7)+1,1,b[1+r(4)]);
  oval(d,Y-d,d,d,b[1]);oval(d,Y-d,d-1,d-1,b[5]);oval(d,Y-d,d-3,d-3,name=='HollowLog'?b[0]:b[3]);if(snow)box(3,Y-2*d-1,w-7,3,l[5])
 }else if(/Mushroom|Caps|shrooms/.test(name)){
  if(/Three|Caps|Mushrooms/.test(name)){mushrooms(w*.65,Y,w*.59,h);mushrooms(w*.23,Y,w*.46,h*.8);mushrooms(C,Y,w*.32,h*.55)}
  else mushrooms(C,Y,w,h);
 }else if(/Shrub|Bush|Juniper|Cushion|Heather|bush/.test(name)){
  for(let j=0;j<4;j++)clump(R(w*(.2+j*.203)),Y-R(h*(j==1||j==2?.5:.32)),R(w*.2),R(h*.31),j%2?-1:0);
  for(let j=0;j<4;j++)tuft(3+r(w-6),Y,5,6,/Heather|Flower|Berry/.test(name));
  if(/Berry/.test(name))for(let k=0;k<12;k++)box(r(w-6)+3,r(h*.54)+4,2,2,'ea6469')
 }else if(/Crate/.test(name))crate(R((w-h)/2),0,h,name=='BracedCrate');
 else if(/Cactus/.test(name)&&!/Barrier/.test(name))cactus(C,Y,h-2,R(Math.min(w*.12,6)),name=='LeaningCactus'?R(w*.14):0);
 else if(/Cacti|Barrier/.test(name)){for(let j=0;j<3;j++){let x=R(w*(.18+j*.31)),d=R(w*.17),hh=R((j===1?.84:.51)*h);
   oval(x,Y-hh/2,d,hh/2,'385047');for(let t=-d+1;t<d;t+=2){let sy=R(hh*.5*Math.sqrt(1-(t/d)**2));box(x+t,Y-hh/2-sy,2,sy*2,t<0?'8fbd76':'609d6b');for(let k=0;k<sy;k+=4)p(x+t,Y-hh/2-sy+2*k,cream)}box(x-1,Y-hh-1,4,3,pink)}}
 else if(/Marker|sign|arrow/.test(name)){box(C-2,2,4,h-2,b[1]);box(C-1,3,1,h-4,b[5]);box(0,2,X,Math.max(7,R(h*.35)),b[0]);box(1,3,X-2,Math.max(5,R(h*.35)-2),b[4]);box(2,3,X-4,1,b[6]);if(name!=='sign-noPaint'){let y=R(h*.17+2);box(C-4,y,8,2,cream);line(C+2,y-2,C+5,y,cream);line(C+2,y+3,C+5,y+1,cream)}tuft(C-3,Y,3)}
 else if(/Hanging|Overhang/.test(name)){
  box(0,0,w,3,s[1]);for(let j=0;j<w;j+=5){let y=h*.27+r(h*.7);poly([j,2,j+6,1,j+1,y],snow?l[3]:s[2]);line(j,1,j+1,y,snow?l[5]:s[4]);if(i===0)line(j,2,j+3,y*.69,b[4])}
 }else if(/Cairn/.test(name)){for(let j=0;j<4;j++)stone(C+(j%2?2:0),Y-j*R(h*.214),R(w*(.82-j*.15)),R(h*.31))}
 else if(/Arch/.test(name)){stone(C,Math.ceil(h*.42),w*.92,h*.43);stone(w*.19,Y,w*.36,h*.81);stone(w*.81,Y,w*.36,h*.75)}
 else if(/Island/.test(name)){poly([1,6,X-1,5,C,Y],s[1]);poly([1,5,X-1,5,C,h*.7],s[3]);box(1,3,w-2,5,s[4]);box(3,2,w-6,3,s[5])}
 else if(name==='TwinSlateNeedles'){
  for(let [x,t,d] of [[w*.68,h*.24,w*.23],[w*.31,1,w*.27]]){
   poly([x-d,Y,x-d*.7,t+h*.22,x,t,x+d*.6,t+h*.04,x+d,Y],s[1]);
   poly([x-d,Y,x-d*.65,t+h*.23,x,t,x+d*.26,t+3,x-d*.15,Y],s[3]);
   poly([x-d*.65,t+h*.23,x,t,x+d*.5,t+h*.04,x,t+h*.11],s[5]);
   for(let j=0;j<5;j++){let y=t+h*(.25+.12*j);line(x-d*.44,y,x+d*.54,y-2,s[2])}
  }
  stone(C,Y,w*.75,h*.18);tuft(C+5,Y,5)
 }
 else if(/Spikes|Thorn|Bramble|spikes/.test(name)){for(let j=0;j<4;j++){let x=R(j*w*.25),hi=r(h*.4);poly([x,h,x+w*.14,hi,x+w*.255,h],s[2]);poly([x,h,x+w*.14,hi,x+w*.13,Y-3],desert?s[5]:'ffe2c0');box(x,Y-1,w*.25,2,b[1])}}
 else if(/Skull|skulls/.test(name)){oval(C,h*.43,C-2,h*.42,s[4]);oval(C-1,h*.43,C-3,h*.39,cream);box(C-3,Y-3,7,4,s[5]);for(let d of [-1,1])oval(C+R(w*.19)*d,R(h*.45),R(w*.1),R(h*.11),ink);p(C,Y-3,ink)}
 else if(/Fence/.test(name)){for(let j of [4,C,X-4]){box(j-2,4,5,Y-3,b[1]);box(j-1,4,2,Y-4,b[4]);box(j-3,2,7,4,l[5])}for(let j of [h*.38,h*.73]){box(0,j,w,5,b[2]);box(0,j,w,2,b[4]);box(0,j-2,w,2,l[5])}}
 else if(name=='WaterJars'){for(let x of [R(w*.3),R(w*.68)]){let y=R(x<C?h*.52:h*.62),d=h-y-1;oval(x,y,R(w*.25),d,b[2]);oval(x-1,y,R(w*.2),d-1,s[4]);box(x-5,y-d,11,3,s[2]);box(x-6,y-1,12,3,'579b99');box(x-4,y-4,2,3,cream)}}
 else if(name=='Tumbleweed'){for(let j=0;j<54;j++){let t=r(100)*.0628;line(C+R((C-3)*Math.cos(t)),C+R((C-3)*Math.sin(t)),C+r(C)-C/2,C+r(C)-C/2,l[2+r(4)])}}
 else if(/Rock|Stone|rock|Boulder|Pebble|Monolith|Shelf|Butte|Outcrop|Scree|Ridge|Pillar|Sandstone/.test(name)){
  if(/Stones|Pebbles|Boulders|Monolith|Scree/.test(name)){stone(w*.32,Y,w*.6,h-1);stone(w*.75,Y,w*.47,h*.69)}
  else stone(C,Y,w-2,h-1);
 }else{
  for(let j=0;j<5;j++){let x=R(w*(.16+.17*j));tuft(x,Y,R(h*(j==2?.91:.62)),7,/flower|Flower/.test(name))}
  for(let j=0;j<7;j++){let x=r(w*.8)+w*.1,y=1+r(h*.6);blade(C,Y,x,y,l[3]);if(/Fern/.test(name)){for(let d=1;d<6;d++){let xx=x+(C-x)*d/7,yy=y+(Y-y)*d/7;line(xx-2,yy-2,xx+2,yy,l[4])}}}
 }
 return a;
}
module.exports=prop;

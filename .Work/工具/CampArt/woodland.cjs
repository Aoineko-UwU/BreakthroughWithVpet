// Forest 单张原生稿。坐标均为旧切片内的像素，保留透明留边和树脚位置。
// 手配每株的骨架、受光分区、遮挡次序和留空，绘画笔触不依赖 Atlas 排列。
const {Art, R} = require('./pixel.cjs');
const {pen, lantern, ink,night,aubergine,plum,wood,rust,coral,amber,honey} = require('./grove.cjs');
const {paint, grade} = require('./finish-grove.cjs');

const green = ['19213b','20334b','26505a','367064','609060','9bab60','d2bd67'];
const pine = ['191e38','1b2f44','214556','285e5e','42816a','7ba264','b9bf72'];
const reed = ['1c213c','1f364b','264f57','316661','498568','82a85a','c4bd65'];
const gold = ['3e2541','68304a','a34549','cf5845','ef804b','ffae59','ffda79'];
const bark = [ink,night,aubergine,plum,wood,rust];
const paper = [night,'494361','766180','aa8582','e2b58f','ffdb9d'];
const palette = [...new Set([...grade,...pine,...reed,...gold,...paper])];

function studio(a){
 const {line,shape,rect} = pen(a);
 const roll = n=>a.rand(n);
 // 木质沿枝轴收尖。截面亮面只向右上，手绘转折决定分叉和树皮的走向。
 function limb(colors,light,...v){
   const points=[];
   for(let i=3;i<v.length;i+=3){
     const [x,y,w,X,Y,W] = v.slice(i-3,i+3);
     const n=Math.max(1,Math.abs(X-x),Math.abs(Y-y));
     for(let j=0;j<n;j++){
       const t=j/n;points.push([x+(X-x)*t,y+(Y-y)*t,w+(W-w)*t]);
     }
   }
   const pix=new Map();
   for(const [x,y,w] of points){
     const radius=Math.max(.68,w/2);
     for(let py=R(y-radius);py<=y+radius;py++)for(let px=R(x-radius);px<=x+radius;px++){
       const dx=(px-x)/radius,dy=(py-y)/radius,d=dx*dx+dy*dy;
       if(d>1.05)continue;
       const idx=py*a.w+px,old=pix.get(idx);
       if(!old||old[0]>d)pix.set(idx,[d,px,py,dx*.92-dy*.46]);
     }
   }
   for(const [d,x,y,f] of pix.values()){
     const l=f+.075*Math.sin(.33*x+.2*y)+.06*Math.cos(.4*y);
     let k=l<-.64?0:l<-.25?1:l<.38?2:l<.72?3:4;
     if(d>.87&&k<=2)k=0;
     a.p(x,y,colors[Math.min(light,k)]);
   }
 }
 const branch=(...v)=>limb(bark,3,...v);
 // 叶团由前后错开的冠面组成，光随局部朝向改变，暗部留成整块。
 function tuft(c,x,y,w,h,exposure,lean=0){
   const cells=new Map();
   const phase=roll(200)*.07;
   function lobe(cx,cy,rx,ry,z){
     for(let j=Math.floor(cy-ry);j<=cy+ry;j++)for(let i=Math.floor(cx-rx);i<=cx+rx;i++){
       const u=(i-cx)/rx,v=(j-cy)/ry,dist=u*u+v*v;
       if(dist>1)continue;
       const depth=z+Math.sqrt(1-dist)*ry*.73;
       const k=j*a.w+i,prev=cells.get(k);
       if(!prev||depth>prev[0])cells.set(k,[depth,i,j,u,v]);
     }
   }
   lobe(x,y,w*.88,h*.84,0);
   const lobes=Math.round((w+h)*.36)+2;
   for(let i=0;i<lobes;i++){
     const t=phase+6.28*i/lobes,co=Math.cos(t),si=Math.sin(t);
     const u=co*(.56+roll(19)*.01),v=si*(.52+roll(22)*.01);
     const r=2+roll(3)+w*.09;
     lobe(x+w*u,y+h*v-u*lean,r,Math.min(h*.57,r*(.72+roll(38)*.01)),1+roll(3));
   }
   const sprigs=[];
   for(const [,i,j,u,v] of cells.values()){
     const X=(i-x)/w,Y=(j-y+lean*X)/h;
     const n=.23*u-.31*v+.09*Math.sin(i*1.18+j*.47+phase)+.07*Math.sin(j*1.85-i*.63);
     const dapple=.14*Math.sin(.77*i+.32*j+phase)*Math.cos(.46*j)+.21*Math.sin(i*.44-.22*j+phase);
     const light=(.35+.14*Math.cos(phase))*X-(.67+.18*Math.sin(phase))*Y+n+dapple+exposure+.015;
     const k=light<-.57?0:light<-.02?1:light<.48?2:light<.93?3:light<1.28?4:light<1.57?5:6;
     a.p(i,j,c[k]);
     if(k>=1&&k<=5&&roll(12)===0) sprigs.push([i,j,k,X]);
   }
   for(const [i,j,k,X] of sprigs){
     const s=X<-.16?-1:1;
     const l=roll(4)+1;
     line(c[k],i,j,i+s*l,j-1-roll(2));
     if(l>=2)a.p(i+s,j,c[k]);
     if(l>=3){
       a.p(i+2*s,j-1,c[k]);
       if(roll(2))line(c[k],i+2*s,j-1,i+2*s,j-3);
     }
   }
 }
 function crown(c,groups){for(const g of groups)tuft(c,...g)}
 function foot(x,y,list,c=green){
   for(const [dx,dy,n] of list){
     for(let t=0;t<n;t++){
       const X=x+dx+roll(6)-3,Y=y+dy-roll(3),d=roll(13)-6,h=2+roll(7);
       const k=d>1?2+roll(2):1+roll(2);
       shape(c[k],X-1,Y,X+R(d*.33)-1,Y-h*.67,X+d,Y-h,X+1,Y-h*.38,X+2,Y+1);
       if(h>=5&&d>0)line(c[k+1],X+d,Y-h,X+R(d*.33),Y-h*.62);
     }
   }
 }
 function caps(x,y,len){
   for(const [dx,dy,r] of len){
     line(plum,x+dx,y+dy,x+dx-1,y);line(rust,x+dx+1,y+dy,x+dx,y-1);
     a.oval(x+dx,y+dy,r,Math.ceil(r*.65),wood);
     shape(coral,x+dx-r,y+dy,x+dx-1,y+dy-R(r*.7),x+dx+1,y+dy-R(r*.7),x+dx+r,y+dy+1,x+dx-1,y+dy);
     rect(amber,x+dx,y+dy-R(r*.7),2);
   }
 }
 return {a,line,shape,rect,roll,limb,branch,crown,foot,caps,tuft};
}

// 桦树有自然横向皮孔。只在树节附近画短的翻皮和浅痕，避免贯穿两侧。
function birches(s,pair){
 const {crown,limb,line,shape,branch,foot,caps}=s;
 const white=(...p)=>limb(paper,4,...p);
 if(pair){
   branch(30,95,5,29,72,5,15,57,2,13,38,1);
   branch(55,82,6,60,62,4,72,48,2,74,30,1);
   branch(53,74,4,43,58,3,40,39,1,30,30,1);
   white(19,125,2,31,120,9,33,106,9,30,83,8,24,65,6,27,47,4,22,26,1);
   white(33,118,5,36,123,4,40,125,1);
   white(26,61,4,31,52,3,35,39,1);
   white(66,125,1,54,120,11,52,102,10,55,84,9,55,67,6,52,53,5,58,32,3,56,20,1);
   white(56,71,5,59,63,4,67,55,3,71,49,2,73,37,1);
   white(53,114,6,49,121,5,43,125,1);
   line(night,29,108,31,106,31,102,34,100);
   shape(night,28,90,29,83,32,86,31,89,34,90,29,92);
   line(plum,49,104,53,105,54,104);line(paper[5],55,108,56,106,56,101);
   shape(night,50,93,53,88,55,88,54,90,53,95,51,97);
   line(paper[1],50,80,54,79,55,78);line(wood,26,69,24,64,28,65);
   line(night,56,70,58,64,61,62);line(paper[5],35,110,36,116,38,120);
   crown(green,[[38,30,14,14,-.52],[25,19,11,10,.05,2],[12,34,10,11,-.18,3],
     [25,42,17,11,-.34,-1],[16,48,9,7,-.29],[34,33,9,10,.12,2],
     [48,19,10,12,-.17],[61,14,15,11,.32,2],[71,24,12,12,.05,-3],
     [54,30,16,12,-.05,3],[63,40,10,8,-.34],[76,38,9,7,.06,2],[48,44,9,6,-.41]]);
   foot(31,126,[[-9,0,7],[1,-1,4],[12,-1,5],[31,0,6]]);
   caps(52,125,[[9,-7,3],[4,-4,2]]);
 }else{
   branch(41,99,5,28,88,4,15,67,3,14,43,1);
   branch(24,81,2,26,69,2,34,56,1);branch(62,68,2,74,65,1,78,56,1);
   white(42,98,4,27,86,3,17,71,2,16,50,1);
   branch(53,76,4,70,62,3,77,43,1);
   branch(46,66,5,30,46,3,32,22,1);
   white(28,143,1,44,137,12,43,119,12,45,99,10,51,79,9,48,58,6,55,38,4,52,18,1);
   white(46,129,7,54,139,5,64,143,1);white(50,80,5,55,72,4,69,62,2,72,53,1);
   shape(paper[1],39,126,42,115,45,117,44,122,46,121,45,125);
   line(wood,47,132,49,129,49,126);line(paper[5],49,117,49,111,50,109);
   line(night,40,103,45,101,46,100);line(plum,46,91,49,93,51,92);
   shape(night,42,92,46,93,46,97,44,96,41,97);
   line(paper[1],47,79,51,81,52,80);line(wood,52,76,55,72,58,71);
   crown(green,[[45,24,17,14,-.28],[22,36,16,15,-.3,-3],[18,52,14,11,-.39,3],
     [28,51,12,11,-.11],[51,15,15,11,.21,2],[65,25,14,12,.14,-3],
     [42,40,19,17,-.01,3],[71,45,19,12,.08,-2],[56,54,12,10,-.18],
     [36,61,12,7,-.48],[78,55,9,6,-.22]]);
   foot(44,143,[[-16,0,6],[-5,-1,3],[11,0,4],[17,0,4]]);
 }
}
// 弯曲倒木，洞口偏心，内壁下缘接少量天光。裂隙沿木纤维绕过旧枝节。
function log(s){
 const {shape,line,rect,a,foot}=s;
 shape(ink,6,11,15,10,22,11,20,6,15,3,20,3,26,7,29,5,28,9,37,7,43,9,44,17,42,24,33,25,24,27,9,28);
 shape(aubergine,9,13,21,12,26,10,39,8,43,11,42,21,32,23,25,26,9,26);
 shape(plum,11,12,21,12,24,10,20,5,25,8,26,11,38,9,41,11,41,16,35,17,32,15,26,15,20,20,10,19);
 shape(wood,12,12,19,12,24,13,26,12,28,9,39,9,40,12,30,13,25,15,21,14,16,16);
 line(rust,11,11,19,12,22,13);line(wood,20,20,25,18,30,17,34,19,38,18);
 line(night,16,22,22,22,28,20,31,21,34,20);line(aubergine,18,18,22,17,24,15);
 shape(ink,31,16,35,14,38,15,36,18,32,18);line(rust,34,14,37,14,38,15);
 shape(ink,1,21,2,16,5,11,12,10,17,14,18,21,15,26,10,29,5,28);
 shape(rust,2,20,3,16,6,12,12,11,16,15,17,21,13,26,8,27,4,25);
 shape(amber,5,13,11,11,14,13,16,16,11,14,7,14,5,16);
 shape(wood,4,24,5,16,8,14,13,15,15,19,13,24,8,26);
 shape(ink,5,21,6,17,9,15,12,16,14,19,13,23,9,25,6,24);
 line(night,7,23,10,23,13,21);line(plum,3,17,6,18);line(ink,11,24,12,27);
 shape(green[1],26,12,29,8,32,8,35,6,40,7,43,10,39,12,35,11,31,14);
 shape(green[3],27,11,31,7,34,8,37,6,41,7,42,9,36,9,34,11,32,10);
 line(green[5],33,8,36,6,40,7);rect(green[4],29,9,3);
 line(green[2],38,10,38,13,36,14);
 foot(23,28,[[0,0,3],[15,-2,3]]);
}

// 垂柳。柳帘从枝梢弯落，左右厚薄有别。后排枝蔓受树冠遮挡，前排末梢留出透光处。
function willow(s){
 const {a,limb,branch,shape,line,roll,crown,foot}=s;
 function veil(x,y,reach,length,width,lit){
   const shade=reed;
   for(let n=0;n<width;++n){
     const dx=n-width*.5;
     const len=R(length*(.52+.48*Math.cos(dx/width*2.7)))-roll(10);
     const sway=roll(8)-4,shift=roll(40);
     let u=x+dx,v=y;
     for(let j=1;j<len;j++){
       const t=j/len;
       const h=R(x+dx+reach*Math.sin(t*1.88)+t*sway+1.4*Math.sin(.14*j+.4*dx+shift*.03));
       const light=lit+.45*Math.sin(dx*.79+.1*j)+.5*(dx/width)+.38*Math.cos(t*6+shift*.09);
       const base=light<.25?0:light<1?1:light<1.84?2:3;
       line(shade[base],u,v,h,y+j);
       if(j>=5&&roll(6)<2){
         const dir=roll(2)?1:-1;
         const d=1+roll(3);
         const k=Math.min(lit>1.5?5:lit>1?4:2,base+(roll(4)?1:0)+((lit>1.5&&t>.32&&roll(3)===0)?1:0));
         line(shade[k],h,y+j,h+dir*d,y+j+2,h+dir*d,y+j+3+roll(3));
         if(d>1)line(shade[k],h,y+j+1,h+dir*(d-1),y+j+3);
       }
       u=h;v=y+j;
     }
   }
 }
 veil(38,34,-11,49,13,.23);veil(59,24,2,44,16,.05);veil(88,31,10,54,9,.41);
 branch(50,94,8,36,75,7,34,61,5,29,49,3,19,43,1);
 branch(54,83,9,70,68,8,75,48,4,93,36,1);
 branch(72,64,4,85,54,3,91,41,1);
 limb(bark,4,26,124,1,44,118,8,51,107,16,50,92,15,56,76,12,51,61,9,59,43,7,47,29,1);
 limb(bark,3,51,108,12,58,119,8,76,124,2);
 shape(night,44,116,50,108,47,96,48,87,50,96,54,104,51,116,47,121);
 line(plum,37,122,48,117,53,109,52,103);line(wood,63,121,57,117,56,113);
 line(aubergine,52,98,55,93,54,89,57,84);
 line(plum,45,105,46,99,44,96);line(wood,57,98,56,93,58,85);
 branch(51,73,5,42,58,4,44,40,1);
 crown(reed,[[22,46,15,12,-.51],[52,42,22,14,-.5],[85,39,21,16,-.34],[54,21,29,17,.09,3]]);
 veil(20,40,-8,38,12,.62);veil(75,37,6,48,10,.28);
 veil(34,42,6,54,7,.13);veil(97,43,6,34,10,1.56);
 veil(20,51,-3,43,6,.55);veil(52,43,1,23,7,.25);
 veil(76,37,-6,39,6,1.05);veil(89,49,-3,46,7,1.38);
 veil(27,40,0,32,5,1.25);veil(41,33,4,30,7,1.04);
 crown(reed,[[24,31,14,13,-.14,5],[14,45,11,10,-.31],[33,48,13,12,-.19],
    [39,28,16,15,.07,2],[66,19,17,13,.38,-3],[86,28,15,11,.12,-2],
    [59,36,16,15,.01,4],[76,44,11,11,-.16],[96,41,15,12,.16,-4]]);
 veil(37,36,-4,42,4,.85);veil(92,29,5,30,4,1.93);
 foot(53,125,[[-19,0,10],[-8,-1,4],[13,0,5],[25,0,7]],reed);
}
// 冷杉有连续的尖顶。依次安排远侧露枝、树干、左右主枝和遮在树干前面的短枝。
function fir(s){
 const {a,roll,shape,branch,line,limb,foot}=s;
 function frond(x,y,X,Y,depth,light,tilt){
   const dx=X-x,dy=Y-y,sg=Math.sign(dx),n=Math.abs(dx);
   const drift=roll(60);
   const points=[];
   for(let i=0;i<=n;i++){
     const t=i/n, bow=Math.sin(Math.PI*t);
     const j=R(y+dy*t+bow*tilt+1.2*Math.sin(.25*i+drift)*bow);
     const h=R(depth*(1-t*.74)+bow*1.6);
     const u=x+i*sg;
     const low=j+roll(3)+R(h*.4),hi=j-h-roll(2);
     const b=light>=2?1:0;
     line(pine[0],u,low,u,hi);
     line(pine[b],u,low-2,u,hi);
     points.push([u,j,hi,low]);
   }
   for(let i=0;i<=n;i++){
     const [u,j,hi,low]=points[i],t=i/n;
     const sun=Math.sin(i*.51+drift)+.55*Math.cos(i*1.1+drift);
     const r=2+roll(4),k=light>=3?2:light>=1?1:0;
     const rise=R((dy+tilt*Math.PI*Math.cos(Math.PI*t))*2/n);
     // 针叶沿侧枝向外探出。背光叶尖下垂，受光的末端才挑起。
     const b=R(j-(j-hi)*(.17+.14*sun));
     shape(pine[k],u,b+1,u-r*sg,hi-1,u+sg,hi,u+(r+1)*sg,hi+rise+1,u+2*sg,b-1);
     if(roll(3)===0)line(pine[0],u,low-1,u+r*sg,low+roll(3));
     if(i<2||t<.14||sun<-.91)continue;
     const c=pine[Math.min(5,light+((sun>.45||t>.67)?1:0))];
     const dx=u+sg*r,dy0=hi+Math.min(1,rise)-roll(4);
     shape(c,u-sg,hi+roll(4)+1,u+sg,hi-1,dx,dy0,dx-sg,dy0+2,u+2*sg,hi+2);
     if(roll(4)===0)line(c,u,hi+1,u+sg,hi-3);
     if(i%3===1&&t>.29){
       const q=b+roll(3);
       line(pine[Math.max(1,k)],u,q,u+4*sg,q+3);
       if(sun>.1)line(pine[k+1],u,hi+2,u+3*sg,hi+2+rise);
       if(roll(3)===0)line(pine[1],u,b-1,u+4*sg,b-3);
     }
     if(light>=2&&sun>.7&&t>.35)line(pine[Math.min(5,light+2)],u,hi+1,dx,dy0);
   }
 }
 limb(bark,3,31,150,1,44,144,11,45,100,9,43,72,6,46,8,1);
 limb(bark,4,46,134,8,50,146,5,60,150,1);
 shape(pine[0],45,8,50,41,59,61,66,76,73,109,57,121,42,124,37,118,22,111,33,72,38,61);
 for(const f of [[40,102,9,129,11,0,7],[49,97,82,117,10,1,9],[39,83,16,98,14,0,6],
    [45,68,76,89,12,1,8],[43,62,20,82,9,0,4],[43,40,62,58,7,2,6],
    [43,35,28,56,7,1,6],[41,23,52,46,6,2,4]])frond(...f);
 for(const f of [[44,108,7,124,9,2,6],[48,111,70,133,11,2,5],[38,107,28,130,11,1,6],[46,114,39,130,9,1,2],
    [45,96,82,111,12,3,5],[45,99,21,111,13,2,4],[46,87,8,89,10,2,10],
    [42,88,59,109,11,2,4],[50,110,60,123,9,3,2],[44,78,70,86,9,2,5],[45,74,31,90,10,2,2],[43,78,55,94,6,2,4],
    [47,66,79,80,9,3,3],[45,59,18,65,7,2,6],[44,59,54,78,9,2,4],
    [46,47,68,55,9,3,6],[44,45,30,61,8,2,2],[46,37,27,39,6,1,6],
    [45,31,60,39,6,3,3],[44,23,36,30,5,2,3],[46,16,55,22,4,3,4],
    [46,10,41,19,4,2,3],[46,10,49,15,3,3,2]])frond(...f);
 line(pine[3],46,13,46,3,47,1);line(pine[2],45,16,45,6);
 branch(42,132,3,35,128,1,28,126,1);
 foot(45,151,[[-16,0,5],[11,0,3],[17,0,5]],pine);
}

// 同一林地中的四种阔叶树。老树洞、灯笼与溪边弯根各有自己的负形。
function broadleaf(s,k){
 const {a,branch,limb,crown,line,shape,foot,caps,rect}=s;
 const trunk=(...v)=>limb(bark,4,...v);
 if(k===5){
   branch(49,78,1,41,75,7,35,64,5,37,49,4,28,37,2,23,24,1);
   trunk(26,79,1,38,75,7,36,64,6,39,58,5,53,49,4,61,33,2,55,23,1);
   branch(42,56,3,46,43,2,43,31,1);branch(35,62,3,21,54,2,15,42,1);
   crown(gold,[[25,33,16,10,-.44],[47,19,19,12,-.11],[58,17,11,11,.23,-1],
     [64,30,11,8,-.02,2],[32,24,14,11,.05,4],[50,36,15,9,-.02,-2],
     [14,44,11,8,.1],[26,47,8,6,-.25]]);
   foot(38,79,[[-11,0,6],[1,0,4],[14,0,6]]);
 }else if(k===24){
   branch(45,82,6,39,63,6,25,52,4,21,29,1);
   branch(43,70,5,55,48,4,68,34,1);
   trunk(25,100,1,46,94,13,42,79,14,44,68,11,59,58,7,71,40,3,74,20,1);
   trunk(45,86,10,57,97,6,74,100,1);
   branch(42,76,5,30,66,4,21,64,2,10,49,1);
   line(wood,29,98,41,92,42,88);line(plum,51,85,48,77,50,69,56,65);
   crown(green,[[26,31,14,12,-.22,4],[45,21,17,10,-.35,-5],[64,14,15,11,.29,3],
     [69,29,17,10,.04,-2],[43,39,18,10,-.03,3],[14,47,11,8,-.16,2],[26,48,9,7,-.36],
     [61,41,10,6,-.22]]);
   foot(46,101,[[-18,0,6],[-7,-2,4],[18,-2,7]]);
   line(plum,40,74,42,80,44,88,40,92);
   shape(aubergine,51,100,54,95,60,94,65,99,61,101);line(green[3],53,95,58,93,62,95);
 }else if(k===1){
   // 右侧空出灯链，左侧压低冠面，树干向湖面倾斜。
   branch(50,82,8,41,65,7,25,58,5,20,42,2,30,26,1);
   branch(46,70,5,49,48,4,66,30,1);branch(30,60,3,16,60,2,9,48,1);
   trunk(30,127,1,48,119,12,55,101,19,54,89,17,45,70,11,45,52,8,37,34,2);
   trunk(54,104,14,65,121,9,86,127,1);
   trunk(53,93,11,64,76,9,83,68,6,96,55,3,99,36,1);
   branch(76,71,5,74,57,4,83,39,1);
   shape(night,51,91,56,102,54,110,51,109,48,114,50,105);
   line(plum,48,119,56,109,58,101);line(wood,62,96,60,102,65,111);
   line(plum,53,93,57,87,62,83,64,80);
   line(aubergine,64,93,65,89,70,84);
   line(wood,78,73,82,70,85,69);
   line(ink,88,65,88,90);lantern(a,88,100);line(wood,85,63,89,63,91,65);
   shape(wood,63,112,60,106,62,101,65,99,65,104,68,111);
   line(rust,64,102,64,105,66,108);
   crown(green,[[29,43,22,15,-.38],[76,34,25,15,-.46],[61,21,22,17,.09,4],
     [84,21,17,11,.27,-4],[94,38,17,13,.09,2],[77,47,14,9,-.07],
     [34,28,22,13,-.03,4],[18,41,14,11,-.16],[47,42,17,14,-.05,1],
     [35,53,12,9,-.22,2],[61,34,12,9,.19,-1]]);
   foot(55,127,[[-24,0,5],[-16,-1,4],[3,0,3],[29,0,5]]);
   line(plum,58,118,59,111,57,106);line(wood,42,125,50,117,51,112);
   line(rust,73,125,66,119,65,115);line(plum,43,77,38,69,36,64);
 }else{
   branch(65,104,17,50,82,14,30,72,9,18,56,4,28,35,1);
   branch(48,81,7,42,63,6,48,40,1);branch(31,73,5,16,71,3,11,60,1);
   branch(77,99,14,90,77,10,91,54,7,112,36,1);
   trunk(18,152,1,46,145,10,61,129,25,65,108,31,72,85,23,62,61,14,69,37,6,87,18,1);
   trunk(68,115,20,84,137,17,91,146,11,120,152,1);
   branch(62,130,15,54,149,9,37,152,1);
   trunk(73,104,14,93,86,10,112,82,7,125,60,3,122,46,1);
   branch(105,83,5,113,69,3,108,53,1);
   shape(plum,47,145,57,120,65,114,71,116,80,129,84,150,65,145);
   shape(ink,47,151,56,133,57,125,65,117,71,121,76,132,78,144,85,151);
   line(wood,52,136,56,121,62,117,67,116);
   line(wood,71,118,78,129,80,140,86,144);
   line(plum,65,115,72,101,71,90,65,77);line(aubergine,54,114,60,105,62,96,60,87);
   // 木理在断枝处绕行，内凹处收暗，外缘只留窄小的反光。
   shape(night,64,102,67,94,72,93,72,97,68,102,66,107);
   line(plum,65,98,67,93,70,91,73,93);
   line(aubergine,67,104,69,99,71,97);
   line(plum,60,93,63,87,62,83);line(wood,76,82,74,78,74,73);
   line(wood,85,124,79,109,85,104,88,99);line(plum,24,151,52,144,56,133);
   rect(honey,62,135,2,2);rect(honey,68,135,2,2);
   // 老橡木挂一盏带提环的圆灯，挂灯树保留营地的方灯。
   line(ink,109,82,109,99,106,102,106,105,112,105,112,102,109,99);
   a.oval(109,113,9,9,ink);a.oval(109,113,7,8,rust);
   a.oval(109,112,6,7,amber);a.oval(109,112,4,6,honey);
   a.oval(109,112,3,4,'fff1b0');
   line(wood,106,106,104,111,105,117,107,120);line(wood,112,106,114,112,113,117,111,120);
   rect(plum,103,104,13,3);rect(coral,105,105,8);
   rect(plum,104,120,11,3);rect(wood,106,120,6);
   line(rust,109,123,109,128);rect(coral,108,126,3,2);
   line(rust,87,123,90,133,96,137);line(wood,85,111,84,119,86,121);
   crown(green,[[57,47,33,20,-.52],[33,56,26,14,-.57],[89,58,27,16,-.38],
     [23,41,17,16,-.05,3],[41,28,21,14,-.15,5],[69,22,22,18,.26,3],
     [96,31,19,16,.08,-5],[116,44,18,12,.28,-2],
     [92,49,21,14,-.09,3],[60,44,25,16,-.04,4],[42,52,16,10,-.26,-1],
     [14,57,11,9,-.09,3],[57,62,14,9,-.37],[83,34,12,9,.17]]);
   line(wood,101,146,91,141,88,134);line(plum,74,111,76,102,84,95);
   caps(99,151,[[0,-8,3],[7,-5,2]]);
   foot(69,152,[[-45,0,7],[-25,-2,6],[22,0,6],[43,0,5]]);
 }
}

// 每个切片保留原来的图集矩形、落脚点及 1 像素透明边。
function draw(k,r){
 const a=new Art(r.w,r.h,2137*k+93),s=studio(a);
 if(k===13||k===23)birches(s,k===23);
 else if(k===8)log(s);
 else if(k===14)willow(s);
 else if(k===15)fir(s);
 else if([1,5,16,24].includes(k))broadleaf(s,k);
 else require('./understory.cjs')(s,k);
 for(let j=0;j<a.h;j++)for(let i=0;i<a.w;i++){
   if(!i||!j||i===a.w-1||j===a.h-1)a.p(i,j,0);
 }
 const out=paint(a,palette);
 // 去掉悬在透明底上的单点，保留与轮廓斜接的叶尖和树洞里的眼睛。
 for(let y=1;y<a.h-1;y++)for(let x=1;x<a.w-1;x++){
   if(!out.get(x,y))continue;
   let n=0;
   for(let j=-1;j<=1;j++)for(let i=-1;i<=1;i++)if(out.get(x+i,y+j))n++;
   if(n===1)out.p(x,y,0);
 }
 return out;
}
module.exports={draw,studio};

const {Art,R}=require('./pixel.cjs');
const keys='bomb brick CD cola Earth Gacha Golden_Apple log Pearl Shenbao SleepingRedtea spring sprite'.split(' ');
function draw(name){
 let a=new Art(32,32);
 const l=(...q)=>a.l(...q),box=(...q)=>a.box(...q),o=(...q)=>a.oval(...q),p=(...q)=>a.p(...q),poly=(...q)=>a.poly(...q);
 const ink='2c203d',paper='fff2d5',gold='ffc260',dark='4c354f',mid='875064',rose='ef727b',silver='afc6d2',light='f9d69a';
 function sparkle(x,y){box(x-2,y,5,1,paper);box(x,y-2,1,5,paper)}
 function sphere(colors,y=16,r=13){o(16,y,r,r,ink);o(16,y,r-1,r-1,colors[0]);o(15,y-1,r-2,r-2,colors[1]);o(14,y-3,r-5,r-5,colors[2]);box(9,y-7,3,2,paper);p(8,y-5,paper)}
 function portrait(x,y,pet){
  o(x,y,6,6,pet?'7a7083':'231c32');o(x,y+1,5,4,pet?'ffebda':'da906d');
  box(x-5,y-3,11,3,pet?'b8a4a4':ink);
  if(pet){box(x-3,y-4,4,2,'ebe3d9');box(x-3,y-1,2,3,'a595a2');p(x+4,y-2,paper);box(x-4,y+1,3,1,ink);box(x+1,y+1,3,1,ink)}
  else{box(x-5,y,11,2,ink);p(x-3,y,silver);p(x+2,y,silver)}
  box(x-1,y+3,3,1,'9b484f');box(x-3,y+5,7,2,'cf3b52')
 }
 if(name==='bomb'){
  sphere(['393251','514b6c','736581'],19,11);box(12,6,8,4,ink);box(13,7,6,2,'a87663');l(16,6,19,3,ink);box(19,2,5,2,gold);l(23,3,26,6,rose);sparkle(23,3);box(19,21,3,2,'807394')
 }else if(name==='brick'){
  box(2,4,28,24,ink);
  for(let j=0;j<3;j++)for(let x=3-7*(j%2);x<29;x+=14){let u=Math.max(x,3),w=Math.min(x+13,29)-u,y=5+j*7;box(u,y,w,6,'a7444e');box(u,y,w,4,j==1?'d86855':'e5795d');box(u,y,w,1,'ffb378');p(u+1,y+1,paper);box(u+2,y+3,2,1,'c15751')}
 }else if(name==='CD'){
  o(16,16,14,14,ink);o(16,16,13,13,'454362');o(16,16,12,12,ink);
  for(let n of [8,10,11,12,13])for(let j=-3;j<=3;j++){p(16-n+j,16-j,'6a5975');p(16+n-j,16+j,'695470')}
  o(16,16,8,8,'e8a4a1');portrait(16,15,true);box(23,6,2,6,gold);box(24,6,3,2,gold);box(21,10,3,3,paper)
 }else if(name==='Golden_Apple'){
  o(12,18,9,11,ink);o(20,18,9,11,ink);
  for(let x of [12,20]){o(x,18,8,10,'db722f');o(x-1,16,7,8,'ffbe36');o(x-1,14,6,5,'ffe45e')}
  box(15,3,2,8,dark);l(16,6,21,2,'407266');box(19,3,6,3,'7ab45b');box(20,2,5,1,'cce06e');sparkle(10,13);p(8,17,paper)
 }else if(name==='log'){
  box(3,9,26,15,ink);box(4,10,22,13,'7b4150');box(4,11,20,5,'cc744d');box(5,11,17,2,gold);box(6,18,9,2,'a25645');box(10,14,8,1,'9e4d4b');box(9,6,4,4,dark);box(9,6,4,1,gold);o(24,16,6,7,ink);o(24,16,5,6,'eca764');o(24,16,3,4,'a65449');o(24,16,2,3,gold);p(24,16,dark)
 }else if(name==='Pearl'){
  sphere(['304067','286872','3ba39b']);o(16,16,7,7,'195065');o(17,17,6,6,'293452');box(9,8,7,2,'75ebc3');box(7,10,3,5,'91ffda');box(20,22,4,1,'81ebc9');sparkle(11,10)
 }else if(name==='Earth'){
  sphere(['33679b','4a9ec1','6ed1d5']);poly([6,9,10,6,15,8,14,13,10,14,9,17,6,15],'7ca653');poly([10,16,17,17,16,21,12,25],'aed568');poly([18,9,23,7,26,12,24,16,21,14,20,19,17,14],'94bc5a');box(9,7,5,2,'cee776');box(6,12,6,1,paper);box(17,23,7,1,paper);box(22,22,3,1,paper)
 }else if(name==='Gacha'){
  sphere([mid,rose,gold]);for(let y=6;y<28;y++){let d=R(Math.sqrt(144-(y-16)**2));box(16-d,y,d*2+1,1,['8ec974','ffe075','f38a65','6dcad3','5699ca','976db4','c94f88'][Math.floor((y-6)/3.3)])}
  box(12,9,8,3,ink);box(11,11,3,3,ink);box(18,10,4,6,ink);box(15,15,5,3,ink);box(14,17,4,3,ink);box(14,22,4,4,ink);box(12,10,7,1,paper);box(19,11,2,4,paper);box(16,15,4,2,paper);box(15,17,2,2,paper);box(15,23,2,2,paper);p(8,8,paper)
 }else if(name==='spring'){
  for(let j=0;j<3;j++){let y=8+j*5;l(8,y,23,y+4,ink);l(8,y-1,23,y+3,'87bbcf');l(23,y+3,8,y+5,'776a9c')}
  for(let y of [4,22]){box(3,y,26,6,ink);box(5,y+1,22,3,y===4?'d75c76':'6c7ca7');box(6,y+1,18,1,y===4?'ffb495':'c8dfe2');box(3,y+3,2,2,mid)}
 }else if(name==='Shenbao'){
  box(5,2,22,28,ink);box(6,3,20,25,'d47956');box(7,4,18,18,'f5c380');portrait(16,12,false);box(8,19,16,7,'cd344d');box(7,23,18,2,paper);box(12,22,8,1,paper);box(6,16,4,7,paper);box(7,14,2,3,rose)
 }else{
  let tea=name==='SleepingRedtea',green=name==='sprite';
  let col=green?['25615f','3aaf87','88dc91','ccee72']:tea?['6f3742','c57544','de9d4c','ffe279']:['69293e','9f374a','e34a4c','ff8472'];
  let d=tea?9:7;
  poly([12,2,20,2,20,7,16+d,11,16+d,28,19,30,12,30,16-d,28,16-d,11,12,7],ink);
  box(13,4,6,5,col[1]);box(11,9,10,3,col[2]);box(17-d,11,d*2-1,17,col[0]);box(18-d,11,d*2-5,16,col[1]);box(19-d,11,2,14,col[2]);
  box(11,2,10,4,ink);box(12,2,8,3,tea||green?gold:col[2]);box(13,2,3,1,paper);box(17-d,14,d*2-1,9,col[2]);box(18-d,14,d*2-3,1,col[3]);box(19-d,11,2,3,paper);
  if(tea)portrait(16,17,false);else if(green){o(16,17,4,3,'ffe063');l(11,21,21,16,'286da1');l(11,22,21,17,paper)}
  else{for(let k=10;k<=21;k++){let y=R(Math.sin(k*.51)*1.4)+19;box(k,y,1,2,paper)}box(12,16,6,1,paper)}
 }
 return a
}
module.exports={keys,draw};

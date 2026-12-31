// Small portrait icons use a 50px canvas so facial details survive the 100px import.
const {Art,R}=require('./pixel.cjs');
const ink='251c35', hair='191829', edge='564057', cream='fff1cd', red='ce384e', gold='ffc65b';
function draw(name){
 const a=new Art(50,50);
 const box=(...q)=>a.box(...q),line=(...q)=>a.l(...q),dot=(...q)=>a.p(...q),
       oval=(...q)=>a.oval(...q),poly=(...q)=>a.poly(...q);
 if(name==='CD'){
  for(let y=1;y<49;y++)for(let x=1;x<49;x++){
   let dx=x-24.5,dy=y-24.5,r=Math.hypot(dx,dy);
   if(r>23.7)continue;
   let v=Math.abs(Math.sin(Math.atan2(dy,dx)+.61));
   let index=v<.14?3:v<.38?2:v<.62?1:0;
   if(R(r)%3===0)index=Math.max(0,index-1);
   dot(x,y,r>22.5?ink:r>21.5?'70657b':r<13.7?hair:['201e32','2a293e','39394f','585974'][index]);
  }
  oval(25,25,12,12,'b58378');oval(25,25,11,11,cream);
  // Side locks, uneven silver fringe, dark shades and red sailor bow.
  oval(25,24,10,10,'554958');oval(25,24,9,9,'afa5ab');
  box(17,24,3,8,'d9cccb');box(31,22,3,10,'d9cccb');
  oval(25,26,7,6,'ffdec9');box(20,27,10,3,'fff1de');
  poly([17,23,19,18,26,15,32,19,34,24,30,20,29,23,27,19,25,24,23,22,21,24,20,21],'948895');
  line(19,20,22,17,'efebde');line(24,17,25,21,'d9d2ce');line(27,16,30,20,'e3d7d0');
  line(18,24,32,22,ink);box(19,24,6,3,hair);box(27,23,5,3,hair);
  box(20,27,4,1,edge);box(28,26,3,1,edge);line(20,25,21,24,cream);line(28,24,29,23,cream);
  box(20,28,2,1,'ec8c89');box(30,27,2,1,'ec8c89');
  box(24,29,4,1,'a44452');dot(28,28,ink);
  line(17,32,21,29,cream);line(21,30,20,33,ink);
  poly([19,33,23,31,28,31,32,33,29,35,23,36],ink);
  box(22,32,3,3,red);box(27,32,3,3,red);box(25,33,2,2,'fc8175');
  line(35,6,39,9,'a4919a');box(38,9,2,1,cream);
 }else if(name==='Shenbao'){
  // Raised bottle beside a tilted head, split hairline and single raised eyebrow.
  poly([3,46,3,32,8,26,18,23,21,20,21,10,25,5,33,2,39,4,43,11,42,21,38,28,46,32,48,46,45,48,6,48],ink);
  poly([5,45,7,29,21,23,34,27,44,32,46,45,43,46,6,46],red);
  poly([5,43,8,29,18,25,21,29,28,33,35,33,39,30,45,35,38,38,36,46,18,46,16,38,11,39],'ec4a4c');
  poly([22,20,21,26,27,31,32,32,37,27,30,20],'a95749');
  line(18,25,27,33,cream);line(28,33,34,34,cream);line(35,34,39,30,'f99573');
  line(41,32,44,38,gold);line(39,32,42,37,gold);box(15,41,2,5,'aa2947');
  poly([21,11,25,7,38,9,42,16,39,25,34,30,29,29,23,25,21,21,19,20,19,17,21,16],'bb6c56');
  poly([23,13,30,9,40,14,39,23,35,27,30,27,24,23],'f1ae7b');
  poly([24,15,31,12,35,14,31,19,28,23,25,21],'ffd8a2');
  poly([20,16,19,10,23,5,22,3,29,4,33,1,39,4,43,10,42,19,39,16,37,11,36,16,34,11,31,10,27,14,28,11,23,15,22,19],hair);
  line(22,10,27,6,'383148');line(28,8,33,5,'45435b');line(33,5,37,7,'39394f');
  line(24,16,27,15,ink);line(27,15,30,16,ink);line(34,16,39,17,ink);
  box(25,18,5,1,edge);box(27,18,2,2,ink);box(34,18,4,1,edge);dot(35,19,ink);
  line(32,18,31,21,'b96151');box(31,21,3,1,'c47758');dot(33,20,cream);
  line(28,24,34,23,'793944');box(31,25,3,1,'d98265');
  oval(10,36,6,7,'943f48');oval(11,35,6,6,'efaa70');
  box(9,19,6,6,ink);box(7,24,10,14,ink);box(8,25,8,12,'d4d6c5');
  box(10,20,4,3,cream);box(8,26,7,8,cream);box(10,28,5,5,ink);box(11,29,3,3,red);
  for(let j=0;j<3;j++){box(5,29+j*3,6,3,'aa5143');box(6,29+j*3,5,2,'ffc78a')}
  box(16,30,2,5,'ffce91');box(10,40,3,1,'ffbe83');
 }else if(name==='SleepingRedtea'){
  // Match the original three-quarter portrait on the tea label. Keep the far cheek narrow.
  const glass='75313b',amber='b2522c',tea='d77b2d',lemon='ffe16a';
  poly([20,1,29,1,30,2,30,6,29,7,29,8,36,14,38,18,38,44,36,48,14,48,12,45,11,43,11,17,13,14,20,8],ink);
  poly([21,6,28,6,28,8,36,16,37,18,37,44,35,47,15,47,12,43,12,18,14,15,21,8],glass);
  poly([21,8,28,8,33,14,28,13,22,13,14,18,16,13],amber);
  poly([23,7,27,7,31,13,25,12,26,11],'b59088');
  poly([25,7,27,7,30,13,28,13],cream);
  line(15,15,20,10,'f3b565');line(17,13,18,12,cream);
  box(21,2,8,4,lemon);box(20,3,10,2,gold);box(21,2,5,2,lemon);
  box(22,2,3,1,cream);box(28,2,1,4,'ef9035');box(21,5,7,1,tea);
  box(13,18,24,23,amber);box(35,18,2,20,glass);
  oval(25,22,12,10,'fca835');oval(25,22,11,10,lemon);
  line(24,12,30,13,cream);line(31,13,35,16,cream);
  box(12,19,1,16,tea);box(13,17,1,7,lemon);
  // Short hair, left temple and a visible ear. The jaw steps inward to the right of centre.
  const dark='63353b',shade='91493f',skin='c47458',light='e89c71',lit='ffbd8b';
  poly([19,34,30,37,31,43,17,43],dark);
  poly([20,36,29,40,30,43,19,43],shade);line(21,39,26,42,skin);
  poly([14,25,14,20,16,17,20,15,24,14,29,14,33,16,35,19,36,23,35,27,34,32,20,33,16,30],hair);
  poly([15,21,19,17,24,15,29,15,33,17,34,21,30,19,27,18,20,21,18,25,18,27,16,26],'322536');
  line(18,18,22,16,'453344');box(23,16,3,1,'453344');
  poly([15,27,16,26,18,27,20,25,20,22,23,20,27,19,31,20,35,23,35,33,34,35,31,38,27,41,24,40,19,36,18,33,16,32],dark);
  poly([16,27,19,28,21,23,21,21,26,20,28,19,33,22,35,24,34,34,31,37,28,39,25,39,20,35,19,31,17,31],shade);
  poly([21,27,22,22,28,20,32,22,35,25,34,32,33,35,29,38,26,38,21,34],skin);
  box(16,27,2,2,skin);line(17,29,18,30,dark);
  poly([23,23,28,20,32,22,33,25,30,26,27,24],light);
  line(26,22,29,22,lit);box(29,24,2,2,lit);
  line(22,24,25,24,dark);line(25,24,28,25,dark);line(31,25,34,24,dark);
  poly([22,28,28,28,27,31,25,35,23,33],light);
  box(24,29,3,1,lit);box(32,29,2,3,light);
  line(29,28,27,31,shade);box(28,31,4,2,shade);box(29,30,2,1,lit);
  box(28,31,1,1,dark);dot(31,31,dark);
  // The narrow black strip only covers the eyes, leaving brows, cheek and nose legible.
  box(21,26,14,3,'17121f');
  line(25,34,30,33,dark);line(30,33,32,34,dark);box(27,34,4,1,'a04c4a');
  box(28,35,3,1,'df876a');box(27,37,3,1,light);
  poly([12,37,16,41,20,42,30,42,37,36,37,44,34,47,15,47,12,43],'b6303d');
  poly([12,38,17,42,29,42,37,37,36,41,29,45,18,45,13,43],'f06430');
  line(15,40,18,37,lemon);line(16,40,18,39,gold);line(12,39,15,42,tea);
  line(31,41,36,38,lemon);line(30,43,35,40,gold);box(35,41,2,2,tea);
  line(17,43,22,43,gold);line(20,44,23,43,lemon);line(24,44,28,42,tea);
  box(16,46,5,1,'ec8648');box(31,46,3,1,glass);
 }else throw Error(name);
 return a;
}
module.exports=draw;

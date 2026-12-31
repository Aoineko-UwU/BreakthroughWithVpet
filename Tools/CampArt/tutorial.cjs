// 与分镜共用神秘猫与小背包的像素稿，生成 Unity 单精灵。
const {Art}=require('./pixel.cjs');
const fs=require('fs');
const draft=fs.readFileSync('Docs/新手教学/画面.js','utf8');
function save(a,name){a.save('Assets/Textures/UI/Camp/'+name+'.png')}
function grid(id,name,palette) {
 const s=draft.split('function '+id+'(')[1].split('pixel([')[1].split('],')[0].replace("blink?'#################':",'');
 const rows=s.match(/[.#a-z]{17}/g),a=new Art(17,rows.length);
 rows.forEach((row,y)=>[...row].forEach((v,x)=>{if(v!=='.')a.p(x,y,palette[v])}));
 save(a,name);
}
grid('cat','TutorCat',{'#':'171326',p:'ec8899',r:'b73d61',g:'ffda84'});
grid('backpack','TutorBag',{'#':'21172e',g:'ffcf68',t:'9c4751',c:'df7759',h:'ffbd88'});
let a=new Art(100,10);
a.box(1,0,98,10,'412339');a.box(0,1,100,8,'412339');
a.box(1,1,98,7,'9a5250');a.box(1,1,98,2,'e99663');a.box(2,1,96,1,'ffd486');
for(let i=0;i<30;i++)a.box(3+(i*31)%87,2+i%6,3+i%7,1,['c3724e','744052','85414a'][i%3]);
for(let x of [5,91]){a.box(x-1,0,6,10,'583345');a.box(x,1,4,7,'cd8656');a.box(x,1,4,2,'ffe5a4');a.box(x+1,1,1,7,'773849')}
save(a,'TutorBridge');
a=new Art(100,10);for(let i=0;i<100;i+=8){a.box(i,0,5,1,'ffdf84');a.box(i,9,5,1,'ffdf84')}
a.box(0,0,1,10,'ffdf84');a.box(99,0,1,10,'ffdf84');a.box(1,1,98,8,'ffdf8444');save(a,'TutorTarget');
a=new Art(32,32);a.oval(16,16,15,15,'ffdc7e');a.oval(16,16,14,14,'ffd58033');
for(let x of [0,27]){a.box(x,15,5,3,'fff2c9');a.box(15,x,3,5,'fff2c9')}
save(a,'TutorRing');
a=new Art(34,100);for(let i=0;i<2;i++){const c=i?'fff9da':'ffd164';for(let j=-4+i*2;j<=4-i*2;j++){a.l(25+j,0,7+j,53,c);a.l(7+j,53,23+j,45,c);a.l(23+j,45,10,99,c)}}save(a,'TutorBolt');
a=new Art(26,26);a.box(1,4,24,18,'20172f');a.box(4,1,18,24,'20172f');a.box(2,4,22,17,'99546b');a.box(4,2,18,20,'99546b');a.box(2,4,22,14,'f68b94');a.box(4,2,18,18,'ffad99');a.box(5,3,16,2,'ffe5a3');
for(const [x,y] of [[7,7],[7,15],[15,7],[15,15],[11,11]])a.box(x,y,3,3,'442539');save(a,'TutorDice');

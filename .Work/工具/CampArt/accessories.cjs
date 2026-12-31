// 营地饰品原生像素稿。运行 node .Work/工具/CampArt/accessories.cjs <输出目录>
const path=require('node:path'),fs=require('node:fs');
const {Art}=require('./pixel.cjs');
const fx=require('fast-pixelizer'),px=require('@xprite/pixelate');
const output=process.argv[2];
if(!output)throw Error('请提供输出目录');
fs.mkdirSync(output,{recursive:true});
const inks={K:'2d1732',B:'593751',S:'936074',D:'bd6348',O:'f7944f',Y:'ffd373',L:'fff9c1',W:'fff3df',P:'ffacc1',R:'e15983',M:'a12a54',C:'a0f5c2',A:'489b89',G:'256264',H:'7a4749'}
const badge=[
'........KKKKK........',
'.......KYLLODK.......',
'.......KYKKODK.......',
'.....KKKYDDHDKKK.....',
'....KLLLYYYYYOODK....',
'...KLYYOKKKKKDYODK...',
'..KLYOKKCCCCCKKODHK..',
'..KLYKCCWCCCAACKYHK..',
'.KYYKCKKCCCCCKKAKODK.',
'.KYOKCKKKCCCKKKAKODK.',
'.KLOKCKKKAACKKKGKODK.',
'.KYOKCCCAKKKAAAGKODK.',
'.KYOKCCCAKKKAAAGKODK.',
'.KODKCCCCAAACCCGKDDK.',
'.KODKACCCKKKCCCGKDDK.',
'..KODKAAKKKKKAGKODK..',
'..KYODKKGGGGGKKODHK..',
'...KYOODKKKKKDODHK...',
'....KHDOOOOOODDHK....',
'.....KKKHHHHHKKK.....',
'........KKKKK........'
]
const ice=[
'.............KK......',
'............KAK......',
'..........KKGK.......',
'.........KWPRK.......',
'......KKKPRRMKK......',
'.....KWPPRMMMPPK.....',
'....KWWPPPKKPPPRK....',
'...KWPPWWPPPPPRRRK...',
'...KWPPPPPPPRRRMRK...',
'..KWPPRPPPRRRMMMRRK..',
'..KRRKMMRMMKKMRRMRK..',
'...KKLKKMMKLLKMMKK...',
'....KYYLKKYYLLKKK....',
'....KODYLOYOLYODK....',
'.....KYOOYOYYODK.....',
'.....KYOYOOYODHK.....',
'......KYYOYOODK......',
'......KOYYOHDHK......',
'.......KYOOHDK.......',
'.......KYODHK........',
'........KODHK........',
'........KYDK.........',
'.........KK..........'
]

const palette=Object.values(inks).map(c=>[...Buffer.from(c+'ff','hex')]);
for (const [id,grid] of [['Reactor',badge],['IceCream',ice]]) {
  const art=new Art(24,24);
  // 24 格画布保留挂环、果梗与蛋筒底部。左上光，金属边缘比冰淇淋亮。
  grid.forEach((row,y)=>[...row].forEach((ink,x)=>{
    if(inks[ink])art.p(x+1,y+(grid===badge?1:0),inks[ink]);
  }));
  const src={width:24,height:24,data:new Uint8ClampedArray(art.b)};
  const edges=fx.cleanSprite(src,{background:false,thickness:1,corners:'diagonal'});
  // 保留中心标志、单格高光以及甜筒斜纹，只采用清理后的透明边缘。
  for(let i=0;i<art.b.length;i+=4)if(art.b[i+3])edges.data.set(art.b.subarray(i,i+4),i);
  const mapped=px.snapPalette(edges,{palette});
  art.b.set(mapped.data);
  art.save(path.join(output,id+'.png'));
}

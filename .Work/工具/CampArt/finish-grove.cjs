// 在原生尺寸完成线条清理与调色，运行方式见 .Work/美术/森林小样/说明.md
const assert=require('node:assert/strict');
const path=require('node:path');
const fs=require('node:fs');
const fx=require('fast-pixelizer');
const px=require('@xprite/pixelate');
const {Art}=require('./pixel.cjs');
const {tutor,colors}=require('./cat.cjs');
const output=process.argv[2];
const grove=require('./grove.cjs');
const grade=grove.palette.map(c=>({'1a1830':'19182e','24203e':'25223e','352647':'392b49','284550':'29484f','20334b':'20374a','367064':'347468','609060':'659361','563351':'593551','d15c43':'cf5845','47405d':'46405e','426656':'446a58','a29d4c':'a6a454'}[c]||c)).concat(['766180','b8777b','393350','484062','534662','6b5271']);
module.exports={paint,grade};
if(require.main===module&&!output)throw Error('请指定预览目录');
if(require.main===module)fs.mkdirSync(output,{recursive:true});

const pixels=a=>({width:a.w,height:a.h,data:new Uint8ClampedArray(a.b)});
function paint(a,palette,cat){
 const src=pixels(a);
 const cleaned=cat ? fx.cleanSprite(src,{background:false,thickness:1,corners:'diagonal'}):
   px.removeOrphanPixels(src,{absorbInterior:true});
 const result=new Art(a.w,a.h);
 result.b.set(cleaned.data);
 // 保护眉眼、花饰、下颌和方形高光。场景里的细枝及花蕊由绘制者明确保留
 for(let y=0;y<a.h;y++)for(let x=0;x<a.w;x++){
   const c=a.get(x,y);
   if(cat ? (y>=15 && y<=36 && x>=3 && x<=35) || (x>=26 && y<=5)
          : !c || !result.get(x,y) || (c>>>24)>=210 || (y<10 && x<3) || x===a.w-1)result.p(x,y,c);
 }
 const mapped=px.snapPalette(pixels(result),{palette:palette.map(c=>[...Buffer.from(c+'ff','hex')])});
 result.b.set(mapped.data);
 return result;
}
function save(name,a){
 const report=fx.analyzePixelArt(pixels(a));
 console.log(name,a.w,a.h,report.colors+' colors',report.orphanPixels+' single pixels');
 for(let i=3;i<a.b.length;i+=4)assert.ok([0,255].includes(a.b[i]));
 a.save(path.join(output,name+'.png'));
}
if(require.main===module){
const poses=['','Joy','Shock','Wry','Sleep'];
const faces=new Art(200,40);
const palette=colors.map(c=>({'402033':'3a2036','fa9557':'f89762','ffbb77':'ffbc80','df6846':'e97353','ff977d':'ff9f8a','86364a':'8a404b','fff0d7':'fff2dd','ffdd99':'ffdfa1','fffcf1':'fffcf3'}[c]||c));
poses.forEach((m,i)=>{
 const icon=paint(tutor(m),palette,true);
 save('TutorCat'+m,icon);
 faces.paste(icon,i*40,0);
});
for(let i=1;i<poses.length;i++)for(let y=33;y<=39;y++)
 for(let x=0;x<40;x++)assert.equal(faces.get(x,y),faces.get(x+40*i,y),'下颌或衣领发生变化');
faces.scaled(1000,200).save(path.join(output,'神秘猫表情.png'));

for(const [name,draft] of Object.entries({Alder:grove.alder(),Shore:grove.shore(),Hollow:grove.cave(),Step:grove.soil('Step'),Ledge:grove.soil('Ledge'),Loam:grove.soil('Loam')})){
 const sprite=paint(draft,grade,false);
 if(name==='Loam')for(let y=0;y<sprite.h;y++)assert.equal(sprite.get(0,y),sprite.get(sprite.w-1,y));
 save(name,sprite);
}
}

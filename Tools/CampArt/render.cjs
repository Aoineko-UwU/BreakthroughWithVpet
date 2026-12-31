// Run from repository root with Node 22+. Existing import IDs, sprite rectangles and pivots stay intact.
const fs=require('node:fs'),crypto=require('node:crypto');
const {Art,read,themes,folder}=require('./pixel.cjs');
const prop=require('./props.cjs'),atlas=require('./atlas.cjs'),sky=require('./landscape.cjs'),modules=require('./terrain.cjs'),items=require('./items.cjs');
const ui='Assets/Textures/UI/Camp/';
function write(a,path,template,margin){
 a.save(path);
 let m=path+'.meta',exists=fs.existsSync(m);
 let meta=fs.readFileSync(exists?m:template+'.meta','utf8');
 if(!exists)meta=meta.replace(/guid: \w+/, 'guid: '+crypto.randomBytes(16).toString('hex'));
 let result=meta.replace(/filterMode: \d/,'filterMode: 0').replaceAll(/textureCompression: \d/g,'textureCompression: 0').replace('enableMipMap: 1','enableMipMap: 0');
 if(margin)result=result.replace(/spriteBorder: .*/,'spriteBorder: {x: 7, y: 7, z: 7, w: 7}');
 if(!exists||result!==meta)fs.writeFileSync(m,result)
}
for(let [i,t] of themes.entries()){
 modules(i,write);
 write(sky(i).scaled(2048,1280),folder(i)+'BG_'+t+'.png');
 write(atlas(i),folder(i)+'EnvAtlas_'+t+'.png');
}
write(prop('Shrub',37,23).scaled(37,24),folder(0)+'Forest_09_Shrub_37x24.png');
for(let key of items.keys)for(let f of ['Assets/Textures/Item/Icon/','Assets/Resources/UI/Guide/']){
 let path=f+'ico_'+key+'.png',m=read(path);write(items.draw(key).scaled(m.w,m.h),path);
}

let panel=new Art(32,32);
const tint='1d1b2cce';
panel.box(0,3,32,26,tint);panel.box(1,1,30,30,tint);panel.box(3,0,26,32,tint);
write(panel,ui+'SpeechPaper.png',ui+'RosePanel.png',true);
let tail=new Art(16,12);
tail.poly([0,0,16,0,0,12],tint);
write(tail,ui+'SpeechTail.png',ui+'Ribbon.png');

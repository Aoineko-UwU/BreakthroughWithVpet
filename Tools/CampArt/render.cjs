// Run from repository root with Node 22+. Existing import IDs, sprite rectangles and pivots stay intact.
const fs=require('node:fs'),crypto=require('node:crypto');
const {Art,read,slices,themes,folder,R}=require('./pixel.cjs');
const prop=require('./props.cjs'),atlas=require('./atlas.cjs'),sky=require('./landscape.cjs'),modules=require('./terrain.cjs'),items=require('./items.cjs');
const root='Assets/Textures/Map/Trail/', vendor='Assets/ExtraPackages/SunnyLand Artwork/Environment/', ui='Assets/Textures/UI/Camp/';
function write(a,path,template,margin){
 a.save(path);
 let m=path+'.meta',exists=fs.existsSync(m);
 let meta=fs.readFileSync(exists?m:template+'.meta','utf8');
 if(!exists)meta=meta.replace(/guid: \w+/, 'guid: '+crypto.randomBytes(16).toString('hex'));
 let result=meta.replace(/filterMode: \d/,'filterMode: 0').replaceAll(/textureCompression: \d/g,'textureCompression: 0').replace('enableMipMap: 1','enableMipMap: 0');
 if(margin)result=result.replace(/spriteBorder: .*/,'spriteBorder: {x: 7, y: 7, z: 7, w: 7}');
 if(!exists||result!==meta)fs.writeFileSync(m,result)
}
fs.mkdirSync(root,{recursive:true});
for(let [i,t] of themes.entries()){
 modules(i,write);
 write(sky(i).scaled(2048,1280),folder(i)+'BG_'+t+'.png');
 write(atlas(i),folder(i)+'EnvAtlas_'+t+'.png');
}
write(prop('Shrub',37,23).scaled(37,24),folder(0)+'Forest_09_Shrub_37x24.png');
for(let key of items.keys)for(let f of ['Assets/Textures/Item/Icon/','Assets/Resources/UI/Guide/']){
 let path=f+'ico_'+key+'.png',m=read(path);write(items.draw(key).scaled(m.w,m.h),path);
}

for(let name of 'plant-house tree-house wooden-house spikes sign sign-noPaint arrow skulls tree tree-2 palm pine bush shrooms rock-1 rock-2 rock'.split(' ')){
 let f=vendor+'props/'+name+'.png',buf=fs.readFileSync(f),w=buf.readUInt32BE(16),h=buf.readUInt32BE(20);
 let d=1;
 let a=prop(name,R(w/d),R(h/d),0,h);
 if(name==='arrow'){a=new Art(w,h);a.box(2,8,10,4,'fff4d6');a.poly([9,4,16,10,9,16],'fff4d6')}
 if(name==='spikes'){a=new Art(w,h);a.poly([0,h,7,0,14,h],'42203c');a.poly([2,h,7,1,12,h],'cd4d57');a.poly([2,h-1,7,1,6,h-2],'ffa468');a.l(7,1,5,4,'fff0b5');a.box(0,h-2,w,2,'56273c')}
 write(a.scaled(w,h),root+name+'.png',f)
}
let panel=new Art(32,32);
for(let [j,c] of ['38263f','38263f','ef93a1','ffe3cc','fff1df'].entries()){
 panel.box(j,j+2,32-2*j,28-2*j,c);panel.box(j+1,j+1,30-2*j,30-2*j,c);panel.box(j+2,j,28-2*j,32-2*j,c)
}
write(panel,ui+'SpeechPaper.png',ui+'RosePanel.png',true);
let tail=new Art(16,12);
tail.poly([0,0,15,0,0,12],'38263f');tail.poly([2,0,13,0,2,9],'ef93a1');tail.poly([3,0,12,0,3,7],'fff1df');
write(tail,ui+'SpeechTail.png',ui+'Ribbon.png');

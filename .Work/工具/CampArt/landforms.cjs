// 从仓库根目录运行。预览与正式导出共用相同的像素稿、调色和路径。
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const fx=require('fast-pixelizer');
const {folder,read}=require('./pixel.cjs');
const {ground,designs,profile,pad}=require('./strata.cjs');
const {cavern,ledge,loam,hill}=require('./outcrops.cjs');
const {beam,ladder}=require('./joinery.cjs');
const {landscape,shore}=require('./lake.cjs');
const {alder}=require('./alder.cjs');
function sample(){
 return {Alder:alder(),Shore:shore(),Hollow:cavern(),MossHill:hill(),Step:ledge(false),Ledge:ledge(true),Loam:loam(false),LoamMoss:loam(true)};
}
function build(output){
 const images={},dir=folder(0);
 for(const key of Object.keys(designs))images[dir+'Surfaces/Forest_'+key]=ground(key);
 for(const [name,sprite] of Object.entries({Canopy:beam(true),Ladder:ladder(),Plank:beam(false)}))images[dir+'Forest_'+name]=sprite;
 for(const [name,sprite] of Object.entries(landscape()))images[dir+'Environment/'+name]=sprite;
 for(const [key,sprite] of Object.entries(sample()))images['Assets/Prefabs/Map/Modules/Forest/'+key]=sprite;
 for(const [name,a] of Object.entries(images)){
   const file=name+'.png';
   if(fs.existsSync(file)){
     const src=read(file);
     if(name.startsWith(dir+'Surfaces/')){
       const line=profile(path.basename(name).slice('Forest_'.length));
       const ys=line.map(q=>q[1]),body=(Math.max(...ys)-Math.min(...ys)+10)*24;
       // 允许未更新的工作区从旧净尺寸导出一次，禁止累加留白。
       assert(src.h===body||src.h===body+pad*2,name+' 原稿高度');
       assert.deepEqual([a.w,a.h],[src.w,body+pad*2],name);
     }else assert.deepEqual([a.w,a.h],[src.w,src.h],name);
   }
   const glow=name.endsWith('/LampGlow');
   for(let i=3;i<a.b.length;i+=4)assert(glow?a.b[i]%8===0:a.b[i]===0||a.b[i]===255,name+' alpha');
   const report=fx.analyzePixelArt({width:a.w,height:a.h,data:new Uint8ClampedArray(a.b)});
   console.log(path.basename(name),a.w,a.h,report.colors+' colors',report.orphanPixels+' single pixels');
 }
 for(const [name,a] of Object.entries(images)){
   const file=path.join(output,name+'.png');
   fs.mkdirSync(path.dirname(file),{recursive:true});
   a.save(file);
 }
}
module.exports={build,sample};
if(require.main===module){
 const [mode,out]=process.argv.slice(2);
 if(mode==='--write'&&!out)build('.');
 else{
   assert(mode==='--preview'&&/^\.codex-work\/[\w/-]+$/.test(out),'指定 --preview .codex-work/预览目录 或 --write');
   build(out);
 }
}

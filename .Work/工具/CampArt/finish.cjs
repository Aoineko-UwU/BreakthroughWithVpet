// 用法见 .Work/美术/森林小样/说明.md。输入已在逻辑网格校正过的 RGBA 底稿，输出到单独目录。
const {Art, read} = require('./pixel.cjs');
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');
const iq = require('image-q');
const [, , src, dst] = process.argv;
if (!src || !dst || path.resolve(src) === path.resolve(dst)) throw Error('请指定不同的输入和输出目录');
fs.mkdirSync(dst, {recursive:true});

// 暮色里偏冷的底色。将暖色集中在树冠受光面、近灯树皮与地表
const grove = [
  '18162e 241c35 1e2242 26314c 304258 3d5460 506b65 737f5e 968c54 c49a52 ebb760 fdd385 fff1ba',
  '36213e 4b2b47 67374c 8d4752 b85d53 e78659 ffaf76 513b54 715363 997161 594b3c',
  '302340 3a2949 493654 604668 7a5770 4b3447 4a503a 656238 8d813f b69c4b d9af56',
].join(' ');
const portrait = [
  '411932 7e3543 ffbd84 f99064 e77553 b84f49 fff0d6 fffffc d0a8b4 ffdccc fda798 ea5c62',
  '914021 b86011 f7a629 ffd451 fff093'
].join(' ');

async function finish(name, isCat) {
  const art = read(path.join(src, name+'.png'));
  const raw = {width:art.w, height:art.h, channels:4};
  const rgba = await sharp(art.b, {raw}).modulate({saturation:isCat ? 1.04 : .90}).raw().toBuffer();
  let fixes = 0;
  if (!isCat) {
    const median = await sharp(rgba,{raw}).median(3).raw().toBuffer();
    // 只清除不连通且对比低的杂点，保留枝条、发光像素、草尖和接缝
    for (let y=1; y<art.h-1; y++) for (let x=1; x<art.w-1; x++) {
      const offset = 4*(x+art.w*y), center = art.get(x,y);
      if (!center) continue;
      let keep = false;
      for (let j=-1; j<=1; j++) for (let i=-1; i<=1; i++) {
        const color = art.get(x+i,y+j);
        if (!color || ((i||j) && color===center)) keep = true;
      }
      if (keep || [0,1,2].some(i=>Math.abs(rgba[offset+i]-median[offset+i])>44)) continue;
      median.copy(rgba, offset, offset, offset+3);
      fixes++;
    }
  }
  const palette = new iq.utils.Palette();
  for (const hex of (isCat ? portrait : grove).split(' ')) {
    palette.add(iq.utils.Point.createByRGBA(...Buffer.from(hex,'hex'),255));
  }
  const points = iq.utils.PointContainer.fromUint8Array(rgba,art.w,art.h);
  const image = iq.applyPaletteSync(points, palette, {colorDistanceFormula:'ciede2000',imageQuantization:'nearest'});
  const result = new Art(art.w,art.h);
  result.b.set(image.toUint8Array());
  const colors = new Set();
  for (let y=0; y<art.h; y++) for (let x=0; x<art.w; x++) {
    if (!(art.get(x,y)&255)) result.p(x,y,0);
    else colors.add(result.get(x,y));
  }
  if (name==='Loam') for(let y=0;y<art.h;y++) {
    if(result.get(0,y)!==result.get(art.w-1,y)) throw Error('地表接缝不一致');
  }
  result.save(path.join(dst, (isCat ? name.replace('face','TutorCat') : name)+'.png'));
  console.log(name, art.w, art.h, colors.size+' 色', fixes+' 个低对比孤点');
}
(async()=>{
  for(const name of ['Alder','Hollow','Step','Ledge','Loam']) await finish(name,false);
  for(const name of ['face','faceJoy','faceShock','faceWry','faceSleep']) await finish(name,true);
})();

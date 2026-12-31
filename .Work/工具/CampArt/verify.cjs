// Run from the project root with Node 22+. Checks the starter kit, independent of Unity.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const { read, themes, folder, slices } = require('./pixel.cjs');
const { profiles, forestPadding } = require('./terrain.cjs');
const text = path => fs.readFileSync(path, 'utf8').replaceAll('\r', '');
const point = s => s.match(/-?\d+(?:\.\d+)?/g).map(Number);

function inspect(i, profile, line, base = profile) {
  const id = themes[i] + '_' + profile;
  const file = folder(i) + 'Surfaces/' + id + '.png';
  const art = read(file);
  const meta = text(file + '.meta');
  const path = 'Assets/Prefabs/Map/Modules/';
  const parent = path + themes[i] + '_' + base + '.prefab';
  const prefab = text(parent);
  const parts = prefab.split(/^--- /m);
  const part = (type, key) => parts.find(p => p.includes('\n' + type + ':\n') && p.includes(key));
  const check = (actual, expected, what) => assert.deepEqual(actual, expected, id + ' ' + what);
  const vector = (p, key) => point(p.split('  ' + key + ': ')[1].split('\n')[0]);
  const local = name => {
    const go = part('GameObject', '  m_Name: ' + name + '\n');
    const transform = part('Transform', 'm_GameObject: {fileID: ' + go.match(/&(\d+)/)[1] + '}');
    check(vector(transform, 'm_LocalScale'), [1, 1, 1], name + ' scale');
    return vector(transform, 'm_LocalPosition');
  };
  const ppu=i===0?24:16;
  const pad=i===0?forestPadding:0;
  const [width, end] = line.at(-1);
  const highest = Math.max(...line.map(p => p[1]));
  check(local('Entry'), [0, 0, 0], 'entry');
  check(local('Exit'), [width, end, 0], 'exit');
  check(local('Surface'), [width / 2, highest - (art.h-2*pad) / (ppu*2), 0], 'visual pivot');
  check(art.w, width * ppu, 'width');
  if(i===0){
    check(art.h,ppu*(10+highest-Math.min(...line.map(p=>p[1])))+2*pad,'对称留白');
    assert(meta.includes('alignment: 0\n')&&meta.includes('spriteMode: 1\n'),id+' 居中轴点');
  }
  const spriteID = meta.match(/^guid: (\w+)/m)[1];
  if(profile===base){
    check(part('SpriteRenderer', 'm_Sprite:').match(/m_Sprite: .*guid: (\w+)/)[1], spriteID, 'texture reference');
  }else{
    const variant=text(path+'Forest/'+id+'.prefab');
    check(variant.match(/m_SourcePrefab: .*guid: (\w+)/)[1],text(parent+'.meta').match(/^guid: (\w+)/m)[1],'parent');
    check(variant.match(/objectReference: \{fileID: 21300000, guid: (\w+)/)[1],spriteID,'variant sprite');
    assert(!variant.includes('propertyPath: m_Paths')&&!variant.includes('propertyPath: m_Size'),id);
  }
  for (const key of ['filterMode: 0','enableMipMap: 0','spritePixelsToUnits: '+ppu,'spriteGenerateFallbackPhysicsShape: 0']) {
    assert(meta.includes(key + '\n'), id + ' ' + key);
  }
  if (line.length === 2) {
    const box = part('BoxCollider2D', 'm_Size:');
    check(vector(box, 'm_Size'), [width, 10], 'box');
    check(vector(box, 'm_Offset'), [width / 2, -5], 'box center');
  } else {
    const paths = part('PolygonCollider2D', 'm_Paths:').split('m_Paths:')[1];
    const vertices = [...paths.matchAll(/\{x: [^}]+\}/g)].map(m => point(m[0]));
    check(vertices, line.concat(line.toReversed().map(([x,y]) => [x, y-10])), 'manual collider');
  }
  // 草尖允许高于路面，不能以草尖代替实体支撑。坡面仍在每列中心取样。
  let lifted=0;
  for (let j = 1; j < line.length; j++) {
    const [x,y] = line[j-1], [u,v] = line[j];
    for (let k = x*ppu; k < u*ppu; k++) {
      const edge = ppu*(highest-y) - (k+.5-x*ppu)*(v-y)/(u-x);
      let first = 0;
      while (first < art.h && !(art.get(k, first) & 255)) first++;
      if(i!==0){
        assert(Math.abs(first-edge)<=.5,id+' column '+k);
        continue;
      }
      const floor=pad+Math.round(edge);
      assert(first<=floor&&floor-first<=pad,id+' 草尖越界 '+k);
      if(first<floor)lifted++;
      if(k===0||k===art.w-1)check(first,floor,'端点露草');
      for(let y=floor;y<floor+ppu*10;y++)assert.equal(art.get(k,y)&255,255,id+' 实体缺口 '+k+','+y);
      for(let y=floor+ppu*10;y<art.h;y++)assert.equal(art.get(k,y)&255,0,id+' 底边越界 '+k+','+y);
    }
  }
  if(i===0)assert(lifted>0&&lifted<art.w-2,id+' 缺少自然起伏或平缓落脚区');
  const side = (x, y) => Array.from({ length: ppu*10+2*pad }, (_, j) => art.get(x, j + ppu*(highest-y)));
  return { id, entry: side(0,0), exit: side(art.w-1,end) };
}

// 仅在含多个颜色且结构充分的区域中找重复片段。报告用于定位，不能替代美术复核。
function inspectForest(atlas, rects) {
  const table = JSON.parse(text('.Work/美术/森林小样/切片.js').match(/const forestRects=(\[.*\]);/)[1]);
  assert.deepEqual(table, rects.map(r => [r.id,r.x,r.y,r.w,r.h]), '浏览器切片表与 Unity 不一致');
  for (const file of ['.Work/关卡/新手教学/画面.js','.Work/关卡/森林1-1路线图.html']) {
    const parts = JSON.parse(text(file).match(/const parts=(\{.+?\});/)[1]);
    for (const rect of Object.values(parts)) {
      assert(table.some(([, ...values]) => values.every((n,i) => n===rect[i])), file+' 有失效的切片坐标');
    }
  }
  const stamps = new Map(), findings = new Set();
  for (const r of rects) {
    const at = (x,y) => atlas.get(r.x+x,r.y+y);
    for (let j=0;j<r.h;j++) for (let i=0;i<r.w;i++) {
      if (!at(i,j)) continue;
      assert(i>0 && j>0 && i<r.w-1 && j<r.h-1,r.id+' 缺少透明留边');
      let adjacent=0;
      for (let dy=-1;dy<=1;dy++) for (let dx=-1;dx<=1;dx++) if (at(i+dx,j+dy)) adjacent++;
      assert(adjacent>1, r.id+' 悬空单点 '+i+','+j);
    }
    // 只查 8 种树木。排除稀疏负形、整块阴影，相同的灯笼等人造物可人工确认。
    if (![1,5,13,14,15,16,23,24].includes(Number(r.id.split('_')[1]))) continue;
    const size=12;
    for(let j=0;j<=r.h-size;j++) for(let i=0;i<=r.w-size;i++){
      if (!at(i+6,j+6)) continue;
      const colors=new Set();
      let solid=0;
      for (let y=0;y<size;y+=2) for (let x=0;x<size;x+=2) {
        const p=at(i+x,j+y);
        if (p){solid++;colors.add(p);}
      }
      if (solid<20 || colors.size<4) continue;
      const rows=[];
      for(let y=0;y<size;y++){
        const offset=((r.y+j+y)*atlas.w+r.x+i)*4;
        rows.push(atlas.b.subarray(offset,offset+size*4));
      }
      const key=Buffer.concat(rows).toString('base64');
      const old=stamps.get(key);
      if(!old){stamps.set(key,{name:r.id,x:i,y:j});continue;}
      if(old.name===r.id && Math.abs(i-old.x)<size && Math.abs(j-old.y)<size) continue;
      const pair=old.name+' / '+r.id;
      if(findings.has(pair)) continue;
      findings.add(pair);
      console.warn('复查相同笔触',pair,[old.x,old.y],[i,j]);
    }
  }
  console.log('Forest',rects.length,'切片，8 种树木，待复核的重复区域组合',findings.size);
}

let joins = 0;
for (let i = 0; i < themes.length; i++) {
  const sheet = folder(i) + 'EnvAtlas_' + themes[i] + '.png';
  const atlas = read(sheet);
  const rects = slices(sheet, atlas.h);
  assert.equal(rects.length, 28);
  for (const rect of rects) {
    let pixels = 0;
    for (let y = rect.y; y < rect.y+rect.h; y++)
      for (let x = rect.x; x < rect.x+rect.w; x++) if (atlas.get(x,y) & 255) pixels++;
    assert(pixels, rect.id + ' is empty');
  }
  const lines = i === 0 ? {...profiles, Meadow:[[0,0],[10,0]], Bank:[[0,0],[9,0]]} : profiles;
  if(i===0){
    assert.equal(atlas.w,512);
    inspectForest(atlas,rects);
    const used = new Set();
    for(const r of rects){
      assert(r.x>=0 && r.y>=0 && r.x+r.w<=atlas.w && r.y+r.h<=atlas.h,r.id);
      for(let y=r.y;y<r.y+r.h;y++)for(let x=r.x;x<r.x+r.w;x++){
        const index=y*atlas.w+x;
        assert(!used.has(index),'切片重叠 '+r.id);used.add(index);
        assert([0,255].includes(atlas.get(x,y)&255),'半透明 '+r.id);
      }
      const path='Assets/Prefabs/Map/EnvAtlas/Forest/Env_'+r.id;
      for(const suffix of ['','_Flipped'])assert(fs.existsSync(path+suffix+'.prefab'),r.id);
    }
  }
  const units = Object.entries(lines).map(([name, line]) => inspect(i, name, line));
  if(i===0){
    const variants={GladeRoots:'Glade',GladeBank:'Glade',GladeShale:'Glade',GladeTor:'Glade',MeadowMoss:'Meadow'};
    const art=folder(0), modules='Assets/Prefabs/Map/Modules/Forest/';
    const tutorial=text('Assets/Prefabs/Map/TutorialGrove.prefab');
    const guid=file=>text(file+'.meta').match(/^guid: (\w+)/m)[1];
    const groups=['Camp Forest','Forest Shared'].map(group=>text('Assets/AddressableAssetsData/AssetGroups/'+group+'.asset')).join('\n');
    for(const [name,base] of Object.entries(variants)){
      units.push(inspect(0,name,lines[base],base));
      const id=guid(art+'Surfaces/Forest_'+name+'.png');
      assert(tutorial.includes('21300000, guid: '+id),'教学未引用 '+name);
      assert(groups.includes('m_GUID: '+id+'\n    m_Address: Theme/Forest/Ground/'+name),name);
    }
    // 逐像素比较两套稿的遮罩，包含所有深度层，避免过渡时岸线或树尖闪现。
    for(const [name,key] of Object.entries({BG_Forest:'Theme/Forest/Shore',Lake:'Camp/Forest/Lake',
      Headlands:'Camp/Forest/Vista',Pines:'Camp/Forest/Pines'})){
      const pair=['','Day'].map(tag=>{
        const file=art+'Environment/'+name+tag+'.png';
        assert(groups.includes('m_GUID: '+guid(file)+'\n    m_Address: '+key+tag+'\n'),file);
        const image=read(file);
        for(let y=0;y<image.h;y++)assert.equal(image.get(0,y),image.get(image.w-1,y),file+' 接缝');
        return image;
      });
      assert.deepEqual([pair[0].w,pair[0].h],[pair[1].w,pair[1].h]);
      for(let k=3;k<pair[0].b.length;k+=4)assert.equal(pair[0].b[k],pair[1].b[k],name+' 轮廓 '+k);
    }
    const loams=['Loam','LoamMoss'].map(k=>read(modules+k+'.png'));
    for(const a of loams)for(const b of loams)
      for(let y=0;y<a.h;y++)assert.equal(a.get(a.w-1,y),b.get(0,y),'湖岸地表接缝');
    for(const name of ['Step','Ledge','Canopy','Plank']){
      const rock=name==='Step'||name==='Ledge';
      const image=read((rock?modules:art+'Forest_')+name+'.png');
      const inset=rock?3:0,top=rock?6:name==='Canopy'?4:0;
      for(let x=inset;x<image.w-inset;x++)assert(image.get(x,top)&255,name+' 脚下漏空 '+x);
    }
    const collision=text(modules+'Forest_Arch.prefab').split('  m_Paths:')[1];
    const top=[...collision.matchAll(/\{x: [^}]+\}/g)].slice(0,8).map(m=>point(m[0]).map(n=>Math.round(n*24)));
    assert.deepEqual(top,[[70,54],[80,61],[94,70],[137,71],[147,81],[166,81],[174,76],[188,54]]);
    const arch=read(modules+'Hollow.png');
    for(let i=1;i<top.length;i++){
      const [x,y]=top[i-1],[u,v]=top[i];
      for(let j=x;j<u;j++)assert(arch.get(j,Math.round(arch.h-y-(v-y)*(j-x)/(u-x)))&255,'桥顶 '+j);
    }
    // 仅石拱顶部有实体。桥下可见真实远景，不能再画一条向纵深的道路。
    for(let y=42;y<arch.h;y++)for(let x=96;x<133;x++)assert.equal(arch.get(x,y)&255,0,'石拱透景 '+x+','+y);
    const hill=text(modules+'Forest_MossHill.prefab');
    assert(hill.includes('21300000, guid: '+guid(modules+'MossHill.png')),'苔山精灵');
    assert(!/Collider2D:|Rigidbody2D:/.test(hill),'布景山不应阻挡角色');
    const bend=text(modules+'Sections/Forest_LanternBend.prefab');
    assert(bend.includes(guid(modules+'Forest_MossHill.prefab')),'灯树小径未放置苔山');
    console.log('Forest 草尖、实心地面、4 组昼夜轮廓、4 种样板拼接、桥拱透景、苔山和平台通过');
  }
  for (const left of units) for (const right of units) {
    assert.deepEqual(left.exit, right.entry, left.id + ' -> ' + right.id);
    joins++;
  }
}
console.log(themes.length + ' themes, ' + joins + ' matching joins');

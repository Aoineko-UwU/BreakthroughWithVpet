// 用法见 .Work/技术/桌宠动作与图集.md。可单独重建工程原动作或 vup 拓展动作。
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const sharp = require('sharp');

const project = path.resolve(__dirname, '../..');
const target = path.join(project, 'Assets/Textures/Vpet_Image/ActionAtlases');
const preset = path.join(project, 'Assets/Textures/UI/Loading/eat_hands.png.meta');
const roots = {
  CrawlRight: 'MOVE/crawl.right',
  PlayWater: 'WORK/PlayWater',
  Gift: 'Gift',
  RaisedDynamic: 'Raise/Raised_Dynamic'
};
const size = 512, center = size / 2, gap = 8, ppu = size / 10;
const hash = data => crypto.createHash('sha256').update(data).digest('hex');
const guid = name => hash('Vpet.ActionAtlases/' + name).slice(0, 32);
const compare = (a, b) => a < b ? -1 : a > b ? 1 : 0;

// 保留原目录名用于追溯。原版 Normal 拼作 Nomal，Gift 同时存在 back 和 back_lay。
function sequence(action, folder) {
  const [first, second] = folder.split('/');
  let mood = first, part = second || 'main';
  if (action === 'CrawlRight') [part, mood] = first.split('_');
  if (action === 'Gift') part = part.replace('_lay', '');
  if (mood === 'Nomal') mood = 'Normal';
  if (mood === 'ill') mood = 'Ill';
  if (part === 'B4') part = 'B_4';
  assert(['Happy', 'Normal', 'PoorCondition', 'Ill'].includes(mood), folder);
  return { mood, part, folder, durationMs: 0, frames: [] };
}

function readTracks(root, action) {
  const groups = new Map();
  for (const relative of fs.readdirSync(root, { recursive: true })) {
    if (!/\.png$/i.test(relative)) continue;
    const dir = path.dirname(relative).split(path.sep).join('/');
    if (!groups.has(dir)) groups.set(dir, sequence(action, dir));
    const file = path.basename(relative);
    const match = /(\d+)_(\d+)\.png$/i.exec(file);
    assert(match && +match[2] > 0, relative);
    const track = groups.get(dir);
    const frame = { file, index: +match[1], ms: +match[2] };
    if (file.includes('向右')) frame.facing = 'right';
    if (file.includes('向左')) frame.facing = 'left';
    track.frames.push(frame);
    track.durationMs += frame.ms;
  }
  const tracks = [...groups.values()].sort((a, b) =>
    compare(a.mood, b.mood) || compare(a.part, b.part));
  assert(tracks.length > 0, root);
  for (const track of tracks) {
    track.frames.sort((a, b) => a.index - b.index);
    track.frames.forEach((f, i) => assert.equal(f.index, track.frames[0].index + i, track.folder));
  }
  return tracks;
}

// 原动作的播放顺序、时长和清空手势由 .anim 定义，这里只建立原文件到切片的映射。
const baseActions = {
  Climb: 'climb', Dance: 'dance', Die: 'die', Eat: 'eat', Fall: 'fall',
  Idle: 'Idle', Sleep: 'sleep', Walk: 'walk', WinCheer: 'winCheer'
};

function originalTracks(root) {
  const tracks = new Map();
  for (const rel of fs.readdirSync(root, { recursive: true }).sort(compare)) {
    if (!/\.png$/i.test(rel) || rel === 'shineLight.png') continue;
    const folder = path.dirname(rel).split(path.sep).join('/');
    const part = folder === '.' ? 'main' : folder.replace(/_Happy$|_lay$/, '').replace(/\W/g, '_');
    if (!tracks.has(folder)) tracks.set(folder, { folder, part, frames: [] });
    const { frames } = tracks.get(folder);
    frames.push({ file: path.basename(rel), index: frames.length });
  }
  assert(tracks.size && new Set([...tracks.values()].map(t => t.part)).size === tracks.size, root);
  return [...tracks.values()];
}

// 先在完整画布上等比缩小，再裁透明边。中心和可见像素都要落在切片内。
async function crop(file, name) {
  const source = sharp(file, { failOn: 'error' });
  const meta = await source.metadata();
  assert(meta.width === 1000 && meta.height === 1000, file);
  const rgba = await source.resize(size, size, { kernel: 'lanczos3' })
    .toColourspace('srgb').ensureAlpha().raw().toBuffer();
  assert.equal(rgba.length, size * size * 4);
  let left = size, right = 0, top = size, bottom = 0;
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      if (!rgba[(y * size + x) * 4 + 3]) continue;
      left = Math.min(left, x); right = Math.max(right, x + 1);
      top = Math.min(top, y); bottom = Math.max(bottom, y + 1);
    }
  }
  if (!right) return null;
  const low = v => Math.max(0, Math.floor((Math.min(v, center) - 3) / 4) * 4);
  const high = v => Math.min(size, Math.ceil((Math.max(v, center) + 3) / 4) * 4);
  left = low(left); right = high(right); top = low(top); bottom = high(bottom);
  const w = right - left, h = bottom - top;
  const buf = Buffer.alloc(w * h * 4);
  for (let i = 0; i < h; i++) {
    const off = ((top + i) * size + left) * 4;
    rgba.copy(buf, i * w * 4, off, off + w * 4);
  }
  return { name, w, h, px: center - left, py: bottom - center, buf };
}

// MaxRects 短边优先，不旋转精灵。每边单独留空，避免多级纹理串色。
function place(tiles, width, height) {
  let free = [{ x: 0, y: 0, w: width, h: height }];
  const slots = [];
  for (const tile of tiles) {
    const w = tile.w + gap * 2, h = tile.h + gap * 2;
    let best, score = Infinity;
    for (const rect of free) {
      const dx = rect.w - w, dy = rect.h - h;
      if (dx < 0 || dy < 0) continue;
      const fit = Math.min(dx, dy) * 4096 + Math.max(dx, dy);
      if (fit < score) { score = fit; best = rect; }
    }
    if (!best) continue;
    const { x, y } = best, next = [];
    slots.push({ tile, x: x + gap, y: y + gap });
    for (const r of free) {
      const right = r.x + r.w, bottom = r.y + r.h;
      if (x >= right || y >= bottom || x + w <= r.x || y + h <= r.y) {
        next.push(r);
        continue;
      }
      if (x > r.x) next.push({ ...r, w: x - r.x });
      if (y > r.y) next.push({ ...r, h: y - r.y });
      if (x + w < right) next.push({ ...r, x: x + w, w: right - x - w });
      if (y + h < bottom) next.push({ ...r, y: y + h, h: bottom - y - h });
    }
    free = next.filter((r, i) => !next.some((s, j) => i !== j &&
      r.x >= s.x && r.y >= s.y && r.x + r.w <= s.x + s.w && r.y + r.h <= s.y + s.h &&
      (i > j || r.w !== s.w || r.h !== s.h)));
  }
  return { width, height, slots };
}

function pack(tiles) {
  const sides = [256, 512, 1024, 2048];
  const sizes = sides.flatMap(w => sides.map(h => [w, h])).sort(([a,b],[c,d]) => a*b - c*d);
  let best, maxArea = 0;
  const required = tiles.reduce((s,t) => s + (t.w + gap * 2) * (t.h + gap * 2), 0);
  for (const [w, h] of sizes) {
    if (w * h < required && w * h < 2048 * 2048) continue;
    for (const rank of [t => t.w * t.h, t => t.h, t => t.w]) {
      const page = place([...tiles].sort((a,b) => rank(b) - rank(a)), w, h);
      if (page.slots.length === tiles.length) return page;
      const area = page.slots.reduce((s, f) => s + f.tile.w * f.tile.h, 0);
      if (area > maxArea) { best = page; maxArea = area; }
    }
  }
  assert(best && best.slots.length);
  return best;
}

// 沿用已验证的 Unity 2022.3 加载图集导入预设，仅重建本页的切片和名字表。
function importer(file, page) {
  let text = fs.readFileSync(preset, 'utf8').replaceAll('\r\n', '\n');
  const start = text.indexOf('    sprites:\n');
  const end = text.indexOf('    outline: []\n    physicsShape:', start);
  assert(start > 0 && end > start && text.includes('  spriteMode: 2\n'));
  const header = text.slice(0, start).replace(/^guid: .*$/m, 'guid: ' + guid(file))
    .replace(/spritePixelsToUnits: .*/, 'spritePixelsToUnits: ' + ppu)
    .replace('spriteMeshType: 1', 'spriteMeshType: 0')
    .replace('spriteGenerateFallbackPhysicsShape: 1', 'spriteGenerateFallbackPhysicsShape: 0')
    .replace(/mipBias: .*/, 'mipBias: -0.55');
  const names = [];
  const rows = page.slots.map(({ tile: t, x, y }) => {
    const id = guid(t.name).slice(0, 16);
    const local = BigInt.asIntN(64, BigInt('0x' + id)).toString();
    names.push('      ' + t.name + ': ' + local);
    return [
      '    - serializedVersion: 2',
      '      name: ' + t.name, '      rect:', '        serializedVersion: 2',
      '        x: ' + x, '        y: ' + (page.height - y - t.h),
      '        width: ' + t.w, '        height: ' + t.h,
      '      alignment: 9',
      '      pivot: {x: ' + t.px / t.w + ', y: ' + t.py / t.h + '}',
      '      border: {x: 0, y: 0, z: 0, w: 0}',
      '      outline: []', '      physicsShape: []', '      tessellationDetail: -1', '      bones: []',
      '      spriteID: ' + id.split('').reverse().join('') + '0000000000000000',
      '      internalID: ' + local,
      '      vertices: []', '      indices:', '      edges: []', '      weights: []'
    ].join('\n');
  });
  const footer = text.slice(end).replace(/    nameFileIdTable:[\s\S]*?  mipmapLimitGroupName:/,
    '    nameFileIdTable:\n' + names.join('\n') + '\n  mipmapLimitGroupName:');
  return (header + '    sprites:\n' + rows.join('\n') + '\n' + footer).replace(/ +$/gm, '');
}

const output = new Map(), slices = new Map();
async function drawPage(page, file) {
  const { width, height, slots } = page;
  const canvas = Buffer.alloc(width * height * 4);
  for (const { tile, x, y } of slots) {
    assert(x >= gap && y >= gap && x + tile.w + gap <= width && y + tile.h + gap <= height);
    for (let row = 0; row < tile.h; row++) {
      const src = row * tile.w * 4;
      tile.buf.copy(canvas, ((row+y) * width + x) * 4, src, src + tile.w * 4);
    }
    tile.page = file;
    if (tile.name.includes('_Base_')) {
      slices.set(tile.name, { file, rect: [x, y, tile.w, tile.h, center - tile.px, center + tile.py - tile.h] });
    }
  }
  const png = await sharp(canvas, {raw: {width, height, channels: 4}}).png({compressionLevel: 9}).toBuffer();
  const check = await sharp(png).raw().toBuffer();
  for (const { tile, x, y } of slots) {
    for (let row = 0; row < tile.h; row++) {
      const src = ((row+y) * width + x) * 4;
      assert(check.subarray(src, src + tile.w * 4).equals(tile.buf.subarray(row*tile.w*4, (row+1)*tile.w*4)), tile.name);
    }
  }
  output.set(file + '.meta', importer(file, page));
  output.set(file, png);
}

async function buildVariant(root, action, mood, tracks) {
  const tiles = new Map(), lookup = new Map();
  if (action === 'Gift') {
    const back = tracks.find(t => t.part === 'back');
    const front = tracks.find(t => t.part === 'front');
    assert(back && front && back.durationMs === front.durationMs, mood);
  }
  for (const track of tracks) {
    for (const f of track.frames) {
      const file = path.join(root, track.folder, f.file);
      const key = hash(fs.readFileSync(file));
      if (!lookup.has(key)) {
        const name = [action, mood, track.part, String(f.index).padStart(3, '0')].join('_');
        const tile = await crop(file, name);
        if (tile) {
          const visual = [tile.w, tile.h, tile.px, tile.py, hash(tile.buf)].join('/');
          if (!tiles.has(visual)) tiles.set(visual, tile);
          lookup.set(key, tiles.get(visual));
        } else {
          assert((action === 'Gift' || action === 'Eat') && track.part === 'front', file);
          lookup.set(key, null);
        }
      }
      f.tile = lookup.get(key);
    }
  }
  let rest = [...tiles.values()];
  const pages = [];
  while (rest.length) {
    const file = action + '/' + action + '_' + mood + '_' + (pages.length + 1) + '.png';
    const page = pack(rest);
    await drawPage(page, file);
    pages.push({ file, width: page.width, height: page.height, count: page.slots.length });
    rest = rest.filter(t => !t.page);
  }
  for (const track of tracks) {
    for (const f of track.frames) {
      // 空白手帧必须清除上一张手势，仍然保留原始持续时间。
      f.page = f.tile ? pages.findIndex(p => p.file === f.tile.page) : -1;
      f.sprite = f.tile ? f.tile.name : '';
      delete f.tile;
    }
  }
  console.log(action, mood, tracks.reduce((n,t) => n+t.frames.length,0), 'frames =>',
    tiles.size, 'sprites', pages.map(p => p.width+'x'+p.height).join(' '));
  return { action, mood, source: roots[action] || baseActions[action], pages, tracks: tracks.map(({mood, ...t}) => t) };
}

// 本地分镜也使用相同的原画布，不依赖 Unity 加载图集去重后的格号。
const storyboard = path.join(project, '.Work/关卡/新手教学/角色帧.js');
function storyboardIndex(base) {
  const files = [], frames = {};
  for (const [key, action, part] of [
    ['idle', 'Idle', 'main'], ['walk', 'Walk', 'B'], ['fall', 'Fall', 'B'],
    ['eat', 'Eat', 'back'], ['sleep', 'Sleep', 'B'], ['climb', 'Climb', 'B']
  ]) {
    const track = base.find(t => t.action === action).tracks.find(t => t.part === part);
    frames[key] = track.frames.map(({sprite}) => {
      const {file, rect} = slices.get(sprite);
      if (!files.includes(file)) files.push(file);
      return [files.indexOf(file), ...rect];
    });
  }
  const fields = Object.entries(frames).map(([key, list]) => '  ' + key + ': ' + JSON.stringify(list));
  return '// 由 .Work/工具/VpetAtlas.cjs 生成。页号、裁切框与原画布左上偏移\n' +
    'const actorPages = ' + JSON.stringify(files) + ';\nconst actorFrames = {\n' + fields.join(',\n') + '\n};\n';
}

async function main() {
  const args = process.argv.slice(2);
  const at = args.indexOf('--base');
  const base = at < 0 ? null : args.splice(at, 2)[1];
  const source = args.find(a => !a.startsWith('--'));
  assert(source || base, '需要 vup 或 --base 指定的旧 Vpet_Image 目录');
  if (at >= 0) assert(base && fs.statSync(base).isDirectory(), '缺少原动作目录');
  const index = path.join(target, 'catalog.json');
  const previous = fs.existsSync(index) ? JSON.parse(fs.readFileSync(index, 'utf8')) : {};
  const catalog = { version: 1, canvas: size, pixelsPerUnit: ppu, variants: previous.variants || [], base: previous.base || [] };
  if (source) {
    catalog.variants = [];
    for (const [action, rel] of Object.entries(roots)) {
      const root = path.join(source, rel);
      const tracks = readTracks(root, action);
      for (const mood of new Set(tracks.map(t => t.mood))) {
        catalog.variants.push(await buildVariant(root, action, mood, tracks.filter(t => t.mood === mood)));
      }
    }
  }
  if (base) {
    catalog.base = [];
    for (const [action, rel] of Object.entries(baseActions)) {
      const root = path.join(base, rel);
      catalog.base.push(await buildVariant(root, action, 'Base', originalTracks(root)));
    }
  }
  const story = base ? storyboardIndex(catalog.base) : null;
  const pages = new Set([...catalog.variants, ...catalog.base].flatMap(group => group.pages.map(p => p.file)));
  const json = JSON.stringify(catalog, null, 2).replace(/\{\n\s+"file": "[^"]+\.png",\n\s+"index":[^{}]*?\}/g,
    fields => JSON.stringify(JSON.parse(fields)));
  output.set('catalog.json', json + '\n');
  const check = process.argv.includes('--check');
  // 所有帧校验完成后才写入。已有不同 GUID 的页面不允许覆盖。
  for (const name of output.keys()) {
    const file = path.join(target, name);
    if (name.endsWith('.png.meta') && fs.existsSync(file))
      assert(fs.readFileSync(file,'utf8').includes('guid: ' + guid(name.slice(0,-5))), file);
    if (name.endsWith('.png') && fs.existsSync(file)) assert(fs.existsSync(file+'.meta'), file);
  }
  for (const [name, data] of output) {
    const file = path.join(target, name);
    if (check) {
      const actual = typeof data === 'string' ? fs.readFileSync(file, 'utf8').replaceAll('\r\n', '\n')
        : fs.readFileSync(file);
      assert.deepEqual(actual, data, '与重建结果不符 ' + name);
      continue;
    }
    fs.mkdirSync(path.dirname(file), {recursive: true});
    if (!fs.existsSync(file) || !fs.readFileSync(file).equals(Buffer.from(data))) fs.writeFileSync(file, data);
  }
  if (story) {
    const old = fs.existsSync(storyboard) ? fs.readFileSync(storyboard,'utf8').replaceAll('\r\n', '\n') : null;
    if (check) assert.equal(old, story, '教学分镜索引与切片不符');
    else if (story !== old) fs.writeFileSync(storyboard, story);
  }
  for (const name of fs.readdirSync(target, {recursive:true})) {
    if (name.endsWith('.png') && !pages.has(name.split(path.sep).join('/'))) {
      if (check) throw Error('未被索引的旧页 ' + name);
      console.warn('请核对旧页', name);
    }
  }
}
main().catch(error => { console.error(error); process.exitCode = 1; });

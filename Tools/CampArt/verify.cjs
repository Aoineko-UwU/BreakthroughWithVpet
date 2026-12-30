// Run from the project root with Node 22+. Checks the starter kit, independent of Unity.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const { read, themes, folder, slices } = require('./pixel.cjs');
const { profiles } = require('./terrain.cjs');
const text = path => fs.readFileSync(path, 'utf8').replaceAll('\r', '');
const point = s => s.match(/-?\d+(?:\.\d+)?/g).map(Number);

function inspect(i, profile, line) {
  const id = themes[i] + '_' + profile;
  const file = folder(i) + 'Surfaces/' + id + '.png';
  const art = read(file);
  const meta = text(file + '.meta');
  const prefab = text('Assets/Prefabs/Map/Modules/' + id + '.prefab');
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
  const [width, end] = line.at(-1);
  const highest = Math.max(...line.map(p => p[1]));
  check(local('Entry'), [0, 0, 0], 'entry');
  check(local('Exit'), [width, end, 0], 'exit');
  check(local('Surface'), [width / 2, highest - art.h / 32, 0], 'visual pivot');
  check(art.w, width * 16, 'width');
  check(part('SpriteRenderer', 'm_Sprite:').match(/m_Sprite: .*guid: (\w+)/)[1],
    meta.match(/^guid: (\w+)/m)[1], 'texture reference');
  for (const key of ['filterMode: 0','enableMipMap: 0','spritePixelsToUnits: 16','spriteGenerateFallbackPhysicsShape: 0']) {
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
  // Sample the top row of the filled contour in every column, including fractional slopes.
  for (let j = 1; j < line.length; j++) {
    const [x,y] = line[j-1], [u,v] = line[j];
    for (let k = x*16; k < u*16; k++) {
      const edge = 16*(highest-y) - (k+.5-x*16)*(v-y)/(u-x);
      let first = 0;
      while (first < art.h && !(art.get(k, first) & 255)) first++;
      assert(Math.abs(first-edge) <= .5, id + ' column ' + k);
    }
  }
  const side = (x, y) => Array.from({ length: 160 }, (_, j) => art.get(x, j + 16*(highest-y)));
  return { id, entry: side(0,0), exit: side(art.w-1,end) };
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
  const units = Object.entries(profiles).map(([name, line]) => inspect(i, name, line));
  for (const left of units) for (const right of units) {
    assert.deepEqual(left.exit, right.entry, left.id + ' -> ' + right.id);
    joins++;
  }
}
console.log(themes.length + ' themes, ' + joins + ' matching joins');

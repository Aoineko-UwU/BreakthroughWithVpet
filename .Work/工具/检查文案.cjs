// 从任意工作目录执行，只读检查。无需 Unity、网络或 npm 安装。
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '../..');
const read = file => fs.readFileSync(path.join(root, file), 'utf8').replace(/^\uFEFF/, '');
const json = file => JSON.parse(read('Assets/Resources/UI/' + file + '.json'));
const errors = [], review = [];
const check = (ok, at, issue) => { if (!ok) errors.push(at + '  ' + issue); };

function inspect(value, {voice = false, mobile = false} = {}) {
  const problems = [], notes = [];
  if (typeof value !== 'string' || !value.trim()) return [['缺少文本'], notes];
  if (/[·。]/u.test(value)) (voice ? notes : problems).push('复核间隔号或句号');
  if (mobile && /鼠标|滚轮|左键|右键|键盘|\b(?:Esc|Space|Enter|WASD)\b|A\s*(?:或|\/)\s*D/i.test(value))
    problems.push('触屏提示含键鼠操作');
  if (!voice && /温馨提示|值得注意的是|在这里[，,]?[您你]可以|为您提供|轻松实现|沉浸式体验|开启一段|助力[您你]/u.test(value))
    notes.push('尝试直接写动作或结果');
  return [problems, notes];
}

if (process.argv.includes('--self-test')) {
  assert.equal(inspect('设置·音量。')[0].length, 1);
  assert.equal(inspect('温馨提示，在这里你可以选择模式')[1].length, 1);
  assert.equal(inspect('按 Esc 返回', {mobile: true})[0].length, 1);
  assert.deepEqual(inspect('点齿轮暂停', {mobile: true}), [[], []]);
  assert.deepEqual(inspect('Zzz.....', {voice: true}), [[], []]);
  assert.deepEqual(inspect('生命 {0}　攻击 {1}\n{2:0%}'), [[], []]);
  assert.equal(inspect('干嘛。', {voice: true})[0].length, 0);
  console.log('文案规则自测通过');
}

let count = 0, bindings = 0;
function scan(at, value, options) {
  count++;
  const [problems, notes] = inspect(value, options);
  for (const msg of problems) errors.push(at + '  ' + msg + '  ' + value);
  for (const msg of notes) review.push(at + '  ' + msg + '  ' + value);
}
function unique(rows, key, at) {
  const found = new Set();
  for (const row of rows) {
    const id = row[key];
    check(!!id && !found.has(id), at, '空键或重复键 ' + id);
    found.add(id);
  }
  return found;
}

const words = json('words').entries;
const keys = unique(words, 'key', 'words.json');
const need = (at, key) => check(keys.has(key), at, '缺少词条 ' + key);
for (const {key, value} of words) scan('words.json/' + key, value, {mobile: key.endsWith('Mobile')});
const tips = [...keys].filter(k => /^tip\d+$/.test(k));
for (let i = 0; i < Math.max(1, tips.length); i++) need('加载提示编号不连续', 'tip' + i);
const template = words.find(w => w.key === 'difficultyStats')?.value || '';
check([...template.matchAll(/\{(\d+)(?::0%)?\}/g)].map(m => m[1]).sort().join(',') === '0,1,2,3,4'
  && !/[{}]/.test(template.replace(/\{\d+(?::0%)?\}/g, '')), 'difficultyStats', '请核对五个数值占位符');

for (const page of json('Guide/catalog').pages) {
  const group = 'Guide/catalog.json/' + page.title;
  scan(group, page.title);
  for (const row of page.entries) {
    const at = group + '/' + row.icon;
    scan(at, row.title);
    for (const [field, alternate] of [['summary','mobileSummary'], ['body','mobileBody']]) {
      if (field === 'summary' || row[field]) scan(at + '/' + field, row[field]);
      // 和 GuideRow 一样，对未提供移动版的条目检查实际回退文案。
      const value = row[alternate] || row[field];
      if (value) scan(at + '/' + alternate, value, {mobile: true});
    }
    for (const stat of row.stats || []) {
      scan(at + '/属性', stat.label);
      scan(at + '/' + stat.label, stat.value);
    }
  }
}
const tutorial = json('tutorial');
unique(tutorial.lines, 'id', 'tutorial.json/lines');
unique(tutorial.hints, 'id', 'tutorial.json/hints');
scan('tutorial.json/speaker', tutorial.speaker);
for (const line of tutorial.lines) scan('tutorial.json/lines/' + line.id, line.text, {voice: true});
for (const hint of tutorial.hints) {
  scan('tutorial.json/hints/' + hint.id + '/desktop', hint.desktop);
  scan('tutorial.json/hints/' + hint.id + '/mobile', hint.mobile, {mobile: true});
}
const camp = json('camp-lines');
camp.lines.forEach((line, i) => scan('camp-lines.json/' + i, line, {voice: true}));
scan('camp-lines.json/tenth', camp.tenth, {voice: true});

function* files(dir, suffix) {
  for (const item of fs.readdirSync(path.join(root, dir), {withFileTypes: true})) {
    const file = dir + '/' + item.name;
    if (item.isDirectory()) yield* files(file, suffix);
    else if (item.isFile() && file.endsWith(suffix)) yield file;
  }
}
const guid = read('Assets/Script/UI/Common/UiCaption.cs.meta').match(/^guid: (\w+)/m)[1];
for (const dir of ['Assets/Prefabs/UI', 'Assets/Resources/UI']) {
  for (const file of files(dir, '.prefab')) {
    for (const block of read(file).split(/^--- !u!/m)) {
      if (!block.includes('guid: ' + guid + ',')) continue;
      bindings++;
      need(file, block.match(/^  key:[ \t]*(\w+)/m)?.[1]);
    }
  }
}
check(bindings > 0, 'UiCaption', '未找到预制体绑定，检查脚本 GUID 和序列化格式');
for (const file of files('Assets/Script', '.cs')) {
  for (const match of read(file).matchAll(/\bGameWords\.Get\(\s*(?:[^()"'\n]+?\?\s*"(\w+)"\s*:\s*)?"(\w+)"\s*\)/g)) {
    if (match[1]) need(file, match[1]);
    need(file, match[2]);
  }
}
for (const note of new Set(review)) console.warn('复核  ' + note);
for (const error of new Set(errors)) console.error('错误  ' + error);
console.log('检查 %d 处文案、%d 个预制体绑定，%d 项错误，%d 项待复核', count, bindings, errors.length, review.length);
if (errors.length) process.exitCode = 1;

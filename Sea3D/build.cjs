const fs = require('node:fs');
const path = require('node:path');
const read = f => fs.readFileSync(path.join(__dirname, f), 'utf8');
const js = ['../T01/src/rules.js', 'src/village.js','src/station.js','src/actors.js',
  'src/water.js','src/harbor.js','src/world.js','src/play.js'];
const engine = read('vendor/build/three.min.js');
const license = read('vendor/LICENSE');
const code = `'use strict';\nconst level = ${read('../T01/src/level01.json')};\n` + js.map(read).join('\n');
new Function(code);
const html = read('src/index.html').replace('/*CSS*/',()=>read('src/style.css'))
  .replace('/*THREE*/', () => '/*\n'+license+'*/\n'+engine)
  .replace('/*GAME*/', () => code);
fs.writeFileSync(path.join(__dirname,'一立方海3D.html'),html);
console.log('一立方海3D.html',Buffer.byteLength(html),'bytes');

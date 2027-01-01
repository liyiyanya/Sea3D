// 离线打开已打包的单文件。Playwright 始终使用临时浏览器上下文，不读取玩家的记录。
const assert = require('node:assert/strict');
const { join } = require('node:path');
const { pathToFileURL } = require('node:url');
const { chromium } = require('playwright');
const level = require('../../T01/src/level01.json');
const url = pathToFileURL(join(__dirname, '../一立方海3D.html')).href;

async function verify(browser) {
  const context = await browser.newContext({
    offline: true, reducedMotion: 'reduce', viewport: { width: 1280, height: 800 }
  });
  const page = await context.newPage();
  page.setDefaultTimeout(10000);
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', msg => { if (msg.type() === 'error') errors.push(msg.text()); });
  page.on('request', req => { if (/^https?:/.test(req.url())) errors.push(req.url()); });
  const click = id => page.locator('#' + id).click();
  const key = name => page.keyboard.press(name);
  const text = id => page.locator('#' + id).innerText();
  const state = () => page.evaluate(() => voyage.state);
  const pose = () => page.evaluate(() => world.pose);
  const saved = () => page.evaluate(() => JSON.parse(localStorage.getItem(storeKey)));
  const idle = () => page.waitForFunction(() => motion === null);
  const facing = q => page.waitForFunction(
    pose => Math.abs(Math.sin((world.pose.angle + pose * Math.PI / 2) / 2)) < 1e-8, q);
  const ready = async () => {
    await page.waitForFunction(() => document.querySelector('#loading').hidden);
    assert.ok(await page.evaluate(() => {
      const gl = canvas.getContext('webgl2') || canvas.getContext('webgl');
      return gl && !gl.isContextLost() && gl.drawingBufferWidth > 0 && gl.drawingBufferHeight > 0;
    }));
  };
  // 独立验收最终状态、界面剩余步数、历史及方块真实转角。
  async function check(moves) {
    const sample = level.examples.find(e => e.moves === moves);
    const { node, left, outcome, whale } = sample;
    const route = moves === 'L' ? '' : moves;
    const orientation = [...route].reduce((q, m) => (q + level.actions[m] + 4) % 4, 0);
    assert.deepEqual(await state(), {
      node, pose: orientation, left, passenger: !!route, gate: whale, whale, outcome
    }, moves);
    assert.equal(await text('left'), String(left));
    assert.equal(await page.evaluate(() => voyage.route.map(e => e.move).join('')), route);
    // 撤销和重来先更新逻辑，真正的方块姿态会在下一帧同步。
    await facing(orientation);
    if (outcome === 'playing') assert.equal(await text('place'), level.nodes[node]);
    else assert.equal(await text('confirm'), outcome === 'won' ? '确认回港' : '退回一步');
  }
  async function play(moves) {
    for (const m of moves) {
      const before = await state();
      await click(m);
      await facing((before.pose + level.actions[m] + 4) % 4);
      assert.deepEqual(await state(), before);
      assert.equal(await text('left'), String(before.left));
      assert.equal(await text('after'), '→ ' + (before.left - 1));
      assert.equal(await page.evaluate(() => choice?.edge.move), m);
      await click('go');
      await idle();
      assert.equal((await state()).left, before.left - 1);
    }
  }

  try {
    await page.goto(url);
    await ready();
    assert.equal(await saved(), null);
    await click('L');
    assert.match(await text('message'), /不通/);
    await check('L');
    await click('R');
    await page.waitForFunction(() => !document.querySelector('#nextPin').hidden);
    await facing(1);
    assert.equal(await page.locator('#compare').isVisible(), false);
    assert.equal(await text('nextName'), level.nodes.STATION);
    await key('ArrowLeft');
    assert.equal(await page.evaluate(() => choice), null);
    await key('Enter');
    await check('L');
    await key('ArrowRight');
    await click('cancel');
    await check('L');

    const area = await page.locator('#stage').boundingBox();
    const x = Math.round(area.x + area.width / 2);
    const y = Math.round(area.y + area.height / 2);
    const drag = async (distance, button = 'left', dy = 0) => {
      await page.mouse.move(x, y);
      await page.mouse.down({ button });
      await page.mouse.move(x + distance, y + dy, { steps: 3 });
    };
    const base = await pose();
    await drag(83, 'right', 37);
    await page.mouse.up({ button: 'right' });
    assert.notEqual((await pose()).yaw, base.yaw);
    assert.notEqual((await pose()).tilt, base.tilt);
    await page.mouse.wheel(0, -130);
    await page.waitForFunction(z => world.pose.zoom > z, base.zoom);
    await check('L');
    await click('center');
    assert.deepEqual(await pose(), base);
    await drag(23);
    await page.mouse.up();
    await check('L');
    await drag(70);
    assert.equal(await page.evaluate(() => choice?.edge.move), 'R');
    await page.mouse.move(x, y);
    await page.mouse.up();
    await check('L');
    await drag(70);
    await key('Escape');
    await page.mouse.up();
    await check('L');
    await drag(24);
    await page.mouse.up();
    await idle();
    assert.equal((await state()).node, 'STATION');
    assert.equal(await text('Lto'), '断桥');
    assert.equal(await text('Rto'), '鲸湾');
    const station = await state();
    await click('L');
    await facing(0);
    assert.equal(await text('otherName'), '看鲸湾');
    await click('compare');
    await facing(2);
    assert.equal(await text('nextName'), '鲸湾');
    assert.equal(await text('otherName'), '看断桥');
    assert.equal(await text('left'), '4');
    assert.equal(await text('after'), '→ 3');
    assert.deepEqual(await state(), station);
    assert.equal(await page.evaluate(() => voyage.route.length), 1);
    assert.equal(await saved(), null);
    for (const [width,height] of [[320,568],[390,844],[910,700]]) {
      await page.setViewportSize({width,height});
      const fits = await page.evaluate(() => {
        const bar = document.querySelector('#decision').getBoundingClientRect();
        const tools = document.querySelector('#tools').getBoundingClientRect();
        const name = document.querySelector('#otherName');
        const row = name.getBoundingClientRect().height <= parseFloat(getComputedStyle(name).lineHeight) + 1;
        return row && bar.left >= 0 && bar.right <= innerWidth &&
          (bar.bottom <= tools.top || bar.right <= tools.left);
      });
      assert.ok(fits, '分岔预览按钮需在一行内显示且不挡住撤销，宽度 ' + width);
    }
    await page.setViewportSize({width:1280,height:800});
    await click('cancel');
    await facing(1);
    assert.deepEqual(await state(), station);
    assert.equal(await page.locator('#after').isVisible(), false);
    await key('z');
    await check('L');
    console.log('OK  WebGL、非法方向、预览取消、视角与缩放、短拖/回拖/Esc、24 像素确认');

    await key('ArrowRight');
    await key('Enter');
    await idle();
    await key('l');
    await key('Enter');
    await idle();
    await play('L');
    await check('RLL');
    assert.equal(await saved(), null);
    await click('undo');
    assert.equal((await state()).node, 'BRIDGE');
    assert.equal(await saved(), null);
    await play('L');
    await click('go');
    const ordinary = { version: 1, residentSaved: true, whaleSaved: false };
    assert.deepEqual(await saved(), ordinary);
    await key('z');
    assert.equal(await text('place'), '我的港湾');
    await click('go');
    await check('L');
    console.log('OK  键盘航行、RLL、胜利撤销、主动回港、回港关闭历史');

    await play('RRR');
    await check('RRR');
    await play('R');
    await check('RRRR');
    await click('undo');
    await check('RRR');
    await play('RL');
    await check('RRRRL');
    assert.deepEqual(await saved(), ordinary);
    await click('go');
    const rescued = { ...ordinary, whaleSaved: true };
    assert.deepEqual(await saved(), rescued);
    await page.reload();
    await ready();
    await check('L');
    await click('help');
    assert.match(await text('memory'), /白鲸 1 只/);
    await key('Escape');
    console.log('OK  RRR、RRRR、开闸后撤销、RRRRL、末步送达优先、回港刷新保留白鲸');

    await play('RLRLR');
    await check('RLRLR');
    await click('go');
    await play('L');
    await check('RLRLL');
    await click('go');
    assert.deepEqual(await saved(), rescued);
    await click('go');
    // 用空白临时存档检查放鲸后未能抵达灯塔的失败分支。
    await page.evaluate(() => localStorage.removeItem(storeKey));
    await page.reload();
    await ready();
    await play('RRRRR');
    assert.equal((await state()).outcome, 'lost');
    assert.equal((await state()).whale, true);
    assert.equal(await saved(), null);
    await click('reset');
    await check('L');
    console.log('OK  RLRLR、失败撤销改道 RLRLL、普通返航保留白鲸、RRRRR 无奖励');

    await page.emulateMedia({ reducedMotion: 'no-preference' });
    await page.evaluate(() => {
      document.querySelector('#R').click();
      document.querySelector('#go').click();
      document.querySelector('#go').click();
      document.querySelector('#reset').click();
      document.querySelector('#undo').click();
    });
    await page.waitForFunction(() => motion && motion.progress > 0 && motion.progress < 1);
    await idle();
    assert.equal((await state()).left, 4);
    assert.equal((await state()).node, 'STATION');
    assert.equal(await page.evaluate(() => voyage.route.length), 1);
    await click('R');
    await facing(2);
    await click('compare');
    await facing(0);
    assert.deepEqual(await state(), station);
    await click('go');
    assert.equal(await page.evaluate(() => motion.turnFraction), 0);
    await idle();
    await facing(0);
    assert.equal((await state()).node, 'BRIDGE');
    assert.equal((await state()).left, 3);
    console.log('OK  两种动效模式均预览目标朝向、分岔切换和取消不扣步、确认后不重复翻转');
    assert.deepEqual(errors, []);
    console.log('OK  标准动画期间防连点、无外部请求、无网页及控制台错误');
  } catch (error) {
    if (errors.length) console.error(errors);
    throw error;
  } finally {
    await context.close();
  }
}

(async () => {
  const channel = process.env.BROWSER_CHANNEL || 'msedge';
  const browser = await chromium.launch({ channel, headless: true });
  console.log(channel, browser.version());
  try { await verify(browser); } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });

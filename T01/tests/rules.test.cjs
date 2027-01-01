// 交接时新增。按首关设计逐项核对，不依赖浏览器或关卡自带的示例结果。
const test = require('node:test');
const assert = require('node:assert/strict');
const { createVoyage } = require('../src/rules.js');
const level = require('../src/level01.json');

function sail(moves) {
  const game = createVoyage(level);
  for (const direction of moves) {
    const preview = game.preview(direction);
    assert.ok(game.commit(preview), moves);
  }
  return game;
}

test('起点只有右转。预览不扣步，重复及过期确认无效', () => {
  const game = sail('');
  assert.equal(game.preview('L'), null);
  assert.equal(game.commit(null), false);
  const first = game.preview('R');
  assert.equal(first.next.node, 'STATION');
  assert.deepEqual(game.state, level.initial);
  assert.equal(game.route.length, 0);
  assert.ok(game.commit(first));
  assert.equal(game.commit(first), false);
  assert.equal(game.state.left, 4);
  assert.ok(game.undo());
  assert.equal(game.commit(first), false);
  assert.deepEqual(game.state, level.initial);
  assert.equal(game.undo(), false);
});

test('错误地点、朝向以及重复路线均指出出错航段', () => {
  for (const change of [{ to: 'UNKNOWN' }, { nextPose: 3 }]) {
    const copy = structuredClone(level);
    Object.assign(copy.edges.find(edge => edge.id === 'E01'), change);
    assert.throws(() => createVoyage(copy), /E01/);
  }
  const copy = structuredClone(level);
  copy.edges.push({ ...copy.edges[0], id: 'E99' });
  assert.throws(() => createVoyage(copy), /E99/);
});

test('靠闸和放鲸分两步。撤销、重开均还原所有字段', () => {
  const game = sail('RRR');
  const before = { node: 'GATE', pose: 3, left: 2, passenger: true,
    gate: false, whale: false, outcome: 'playing' };
  assert.deepEqual(game.state, before);
  assert.ok(game.commit(game.preview('R')));
  assert.deepEqual(game.state, { ...before, node: 'BRIDGE', pose: 0,
    left: 1, gate: true, whale: true });
  assert.equal(game.home(), null);
  assert.ok(game.undo());
  assert.deepEqual(game.state, before);
  game.reset();
  assert.deepEqual(game.state, level.initial);
  assert.equal(game.undo(), false);
});

test('遍历五步内所有合法路线，核对终点、余步、胜负和白鲸状态', () => {
  const endings = {};
  function visit(moves) {
    const game = sail(moves);
    const { node, left, outcome, whale } = game.state;
    assert.equal(left, 5 - moves.length);
    assert.equal(game.state.passenger, moves.length > 0);
    assert.equal(game.route.length, moves.length);
    const next = ['L', 'R'].filter(m => game.preview(m));
    if (outcome === 'playing') {
      assert.ok(left > 0 && next.length > 0, moves);
      for (const m of next) visit(moves + m);
    } else {
      assert.deepEqual(next, []);
      endings[moves] = [node, left, outcome, whale];
      if (outcome === 'lost') assert.equal(game.home(), null);
    }
  }
  visit('');
  assert.deepEqual(endings, {
    RLL:   ['LIGHT', 2, 'won', false],
    RLRLL: ['LIGHT', 0, 'won', false],
    RLRLR: ['STATION', 0, 'lost', false],
    RLRRR: ['GATE', 0, 'lost', false],
    RRRRL: ['LIGHT', 0, 'won', true],
    RRRRR: ['STATION', 0, 'lost', true]
  });
});

test('失败撤销改道可获胜，已救的白鲸不因再次回港而丢失或重复', () => {
  const game = sail('RLRLR');
  assert.ok(game.undo());
  assert.ok(game.commit(game.preview('L')));
  const ordinary = { version: 1, residentSaved: true, whaleSaved: false };
  const both = { ...ordinary, whaleSaved: true };
  assert.deepEqual(game.home(), ordinary);
  const rescue = sail('RRRRL');
  assert.deepEqual(rescue.home(ordinary), both);
  assert.deepEqual(rescue.home(both), both);
  assert.deepEqual(game.home(both), both);
});

function createVoyage(level) {
  const { nodes, initial, actions, edges } = level;
  const validPose = pose => Number.isInteger(pose) && pose >= 0 && pose < 4;
  const known = name => Object.prototype.hasOwnProperty.call(nodes, name);
  if (actions.L !== -1 || actions.R !== 1 || level.degrees !== 90 ||
      !known(initial.node) || !validPose(initial.pose) || initial.left !== level.moveBudget ||
      !Number.isInteger(initial.left) || initial.left <= 0) {
    throw new Error('请检查关卡的起点、步数和翻转设置');
  }

  const key = (node, pose, move) => [node, pose, move].join('/');
  const paths = new Map();
  const ids = new Set();
  for (const edge of edges) {
    const { id, from, pose, move, to, nextPose, event } = edge;
    const index = key(from, pose, move);
    if (!id || ids.has(id)) throw new Error('航段编号缺失或重复 ' + id);
    if (!known(from) || !known(to)) throw new Error(id + ' 地点不存在');
    if (!validPose(pose) || !['L', 'R'].includes(move) ||
        nextPose !== (pose + actions[move] + 4) % 4) {
      throw new Error(id + ' 翻转方向和朝向不符');
    }
    if (!['none', 'board', 'release', 'dock'].includes(event)) throw new Error(id + ' 事件未知');
    if (paths.has(index)) throw new Error(id + ' 航段与 ' + paths.get(index).id + ' 冲突');
    ids.add(id);
    paths.set(index, Object.freeze({ ...edge }));
  }

  const start = Object.freeze({ ...initial });
  const history = [];
  const choices = new Map();
  let state;

  // 每次停靠都生成新的预览。撤销回到相同船位时，旧预览也已失效。
  function arrive(snapshot) {
    state = snapshot;
    choices.clear();
    if (state.outcome !== 'playing') return;
    for (const move of ['L', 'R']) {
      const edge = paths.get(key(state.node, state.pose, move));
      if (!edge) continue;
      const next = { ...state, node: edge.to, pose: edge.nextPose, left: state.left - 1 };
      if (edge.event === 'board') next.passenger = true;
      if (edge.event === 'release') next.gate = next.whale = true;
      if (next.node === 'LIGHT' && next.passenger) next.outcome = 'won';
      else if (next.left === 0) next.outcome = 'lost';
      choices.set(move, Object.freeze({ edge, next: Object.freeze(next) }));
    }
  }

  arrive(start);
  return Object.freeze({
    get state() { return state; },
    get route() { return Object.freeze(history.map(step => step.edge)); },
    preview(move) { return choices.get(move) || null; },
    commit(preview) {
      if (!preview || choices.get(preview.edge?.move) !== preview) return false;
      history.push({ before: state, edge: preview.edge });
      arrive(preview.next);
      return true;
    },
    undo() {
      if (!history.length) return false;
      arrive(history.pop().before);
      return true;
    },
    reset() {
      history.length = 0;
      arrive(start);
    },
    home(previous) {
      if (state.outcome !== 'won') return null;
      return { version: 1, residentSaved: true, whaleSaved: state.whale || previous?.whaleSaved === true };
    }
  });
}

if (typeof module !== 'undefined') module.exports = { createVoyage };

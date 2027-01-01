const el = id => document.getElementById(id);
const canvas=el('sea'), voyage=createVoyage(level);
const storeKey='oneCubeOfSea.webgl.L01.v1';
const reduced=matchMedia('(prefers-reduced-motion: reduce)');
const names=level.nodes;
let choice=null,motion=null,home=false,world=null,memory=null;
let muted=true,ctx=null,toastTimer,gesture=null;
const pointers=new Map();

function toast(text,duration=2200) {
  clearTimeout(toastTimer);
  el('message').textContent=text;
  el('message').hidden=false;
  toastTimer=setTimeout(()=>el('message').hidden=true,duration);
}
function loadHarbor(){
  const data=localStorage.getItem(storeKey);
  if(data===null)return {version:1,residentSaved:false,whaleSaved:false};
  const value=JSON.parse(data);
  if(value?.version!==1||typeof value.residentSaved!=='boolean'||typeof value.whaleSaved!=='boolean')
    throw new Error('记录格式错误');
  return value;
}
try {memory=loadHarbor();} catch {}

function save(){
  if (home||motion||voyage.state.outcome!=='won') return;
  try {
    const merged=voyage.home(loadHarbor());
    localStorage.setItem(storeKey,JSON.stringify(merged));
    memory=merged;
  } catch {
    toast('港湾记录无法保存。请检查浏览器的本地存储后重试。',5500);
    return;
  }
  home=true;voyage.reset();world.center();refresh();
}

// Local synthesized effects only. No external media or network access.
function effect(kind){
  if(muted||!ctx)return;
  const t=ctx.currentTime, gain=ctx.createGain();
  gain.connect(ctx.destination);
  const envelope=(peak,length,attack)=>{
    gain.gain.setValueAtTime(.0001,t);
    gain.gain.exponentialRampToValueAtTime(peak,t+attack);
    gain.gain.exponentialRampToValueAtTime(.0001,t+length);
  };
  if(kind==='sea'){
    const noise=ctx.createBufferSource(),filter=ctx.createBiquadFilter();
    const b=ctx.createBuffer(1,Math.ceil(2.2*ctx.sampleRate),ctx.sampleRate);
    const samples=b.getChannelData(0);
    for(let i=0;i<samples.length;i++)samples[i]=Math.random()*2-1;
    noise.buffer=b;filter.type='lowpass';filter.frequency.setValueAtTime(280,t);
    filter.frequency.linearRampToValueAtTime(1950,t+.79);
    filter.frequency.linearRampToValueAtTime(320,t+2.2);
    envelope(.22,2.2,.72);noise.connect(filter).connect(gain);noise.start(t);
  }else{
    const osc=ctx.createOscillator(), whale=kind==='whale';
    const length=whale?2.9:.21;
    osc.frequency.setValueAtTime(whale?186:310,t);
    osc.frequency.exponentialRampToValueAtTime(whale?345:750,t+length*.34);
    osc.frequency.exponentialRampToValueAtTime(whale?119:470,t+length*.94);
    envelope(whale?.11:.055,length,whale?.72:.019);
    osc.connect(gain);osc.start(t);osc.stop(t+length);
  }
}
el('sound').onclick=async()=>{
  try{
    ctx??=new AudioContext();
    if(muted)await ctx.resume();else await ctx.suspend();
    muted=!muted;
    el('sound').setAttribute('aria-pressed',String(!muted));
    el('sound').setAttribute('aria-label',el('sound').title=muted?'开启音效':'关闭音效');
    el('sound').querySelector('use').setAttribute('href',muted?'#muteIcon':'#audioIcon');
    if(!muted)effect('click');
  }catch{toast('此浏览器暂时无法播放音效。');}
};

function showBudget(left){
  el('counter').hidden=home;
  el('left').textContent=left;
  el('stepLabel').textContent=choice?'预览余步':'剩余步数';
  el('after').hidden=!choice;
  el('after').textContent=choice?'→ '+choice.next.left:'';
  el('steps').innerHTML=Array.from({length:level.moveBudget},(_,i)=>'<i class="'+(i<left?(choice && i===left-1?'next':'on'):'')+'"></i>').join('');
}

function refresh(){
  const s=voyage.state, won=s.outcome==='won',lost=s.outcome==='lost',playing=!home&&!won&&!lost;
  const last=voyage.route.at(-1);
  let place=names[s.node];
  let story={
    PORT:'右转方块，接通车站的水道。',
    STATION:last?.id==='E07'?'又回到车站了。居民仍在船上。':'断桥下有条近路，另一边的水下闪过一道白影。',
    BRIDGE:s.whale?'水闸打开了！白鲸游出隧道，跟上了小船。':'航道穿过了断桥。灯塔就在前方。',
    BAY:'水下的隧道里困着一头白鲸。闸门还没有打开。',
    GATE:'蓄水槽已对齐。再转动一次，让海水灌进隧道。'
  }[s.node];
  let confirm='';
  if (home) {
    place='我的港湾';story=memory.whaleSaved?'居民已回家。那头白鲸还在码头等你。':'码头的灯亮了，居民已回家。';
    confirm='再次出航';
  } else if(won) {
    place=s.whale?'居民和白鲸都获救了':'居民平安上岸';
    story=(s.whale?'白鲸跟着船回来了。':memory?.whaleSaved?'港湾里的白鲸远远回应。':'断桥下传来一声鲸鸣。')+'确认回港后才会保存。';
    confirm='确认回港';
  } else if(lost) {
    place='潮水封住了航道';
    story=s.whale?'白鲸脱困了，居民却没到岸。这次无法带回救援成果。':'停在了'+names[s.node]+'，居民还没有到岸。试着撤销一步。';
    confirm='退回一步';
  } else if(choice) {
    place=(choice.edge.move==='R'?'右转':'左转')+' 90° · '+names[choice.edge.to];
    story=choice.edge.cue;confirm='前往'+names[choice.edge.to];
  }
  el('task').textContent=home?'已保存本次救援。':won?'救援成功，用了 '+(level.moveBudget-s.left)+' 步。':lost?'步数已用尽，未能抵达灯塔。':s.passenger?'把船上的居民送到灯塔。':'5 步内，把车站的居民送到灯塔。';
  el('place').textContent=place;
  el('story').textContent=story;
  showBudget(s.left);
  el('passengers').hidden=!playing||!s.passenger;
  el('onboard').textContent=s.whale?'居民在船上 · 白鲸已脱困':'居民已上船';
  for(const move of ['L','R']){
    const opt=voyage.preview(move);
    el(move+'to').textContent=opt?names[opt.edge.to]:'不通';
    el(move).classList.toggle('blocked',!opt);
  }
  el('directions').hidden=!!motion||!!choice||!playing;
  el('decision').hidden=!!motion||(!choice&&playing);
  el('cancel').hidden=!choice;
  const other=choice&&voyage.preview(choice.edge.move==='L'?'R':'L');
  el('compare').hidden=!other;
  if(other){
    el('compare').dataset.move=other.edge.move;
    el('otherName').textContent='看'+names[other.edge.to];
  }
  el('confirm').textContent=confirm;
  el('during').hidden=!motion;
  el('undo').disabled=!!motion||!last;
  el('undo').hidden=lost;
  el('tools').hidden=home;
  el('reset').disabled=!!motion;
  el('memory').textContent=!memory?'港湾记录暂时无法读取。':!memory.residentSaved?'港湾还在等待第一次救援。':'港湾记录 · 居民已回家'+(memory.whaleSaved?' · 白鲸 1 只':'');
}

function cancelPreview(){
  if(motion)return;
  choice=null;el('message').hidden=true;refresh();
}
function select(move){
  if(motion||home||voyage.state.outcome!=='playing')return;
  choice=voyage.preview(move);
  el('message').hidden=true;
  if(choice)effect('click');else toast('这里不通，步数没有变化。');
  refresh();
}
function confirmTravel(){
  if(motion||!world)return;
  if(home)return restart();
  if(voyage.state.outcome==='won')return save();
  if(voyage.state.outcome==='lost')return undo();
  const from=voyage.state;
  if(!choice||!voyage.commit(choice))return;
  // 预览已转完时直接开船。快速确认只补齐未转完的角度。
  const startTilt=world.tilt, target=level.actions[choice.edge.move]*Math.PI/2;
  const turnMs=850*Math.sqrt(Math.abs(target-startTilt)/(Math.PI/2));
  const duration=turnMs+1000;
  motion={from,edge:choice.edge,start:performance.now(),startTilt,progress:0,
    duration,turnFraction:turnMs/duration};
  choice=null;gesture=null;
  effect('sea');
  showBudget(voyage.state.left);
  el('directions').hidden=true;el('decision').hidden=true;el('during').hidden=false;
  el('during').querySelector('span').textContent='驶向'+names[motion.edge.to]+'…';
  el('undo').disabled=el('reset').disabled=true;
}
function undo(){
  if(motion||home)return;
  gesture=null;
  if(voyage.undo())cancelPreview();
}
function restart(){
  if(motion)return;
  home=false;gesture=null;voyage.reset();world?.center();cancelPreview();
}

el('L').onclick=()=>select('L');
el('R').onclick=()=>select('R');
el('compare').onclick=()=>{if(choice)select(el('compare').dataset.move);};
el('cancel').onclick=cancelPreview;
el('go').onclick=ev=>{if(ev.detail<2)confirmTravel();};
el('reset').onclick=restart;
el('undo').onclick=undo;
el('center').onclick=()=>world?.center();
el('help').onclick=()=>el('guide').showModal();
el('guide').onclick=event=>{
  if(event.target!==el('guide'))return;
  const b=el('guide').getBoundingClientRect();
  if(event.clientX<b.left||event.clientX>b.right||event.clientY<b.top||event.clientY>b.bottom)el('guide').close();
};
document.addEventListener('keydown',event=>{
  if(el('guide').open||event.metaKey||event.altKey||event.ctrlKey)return;
  const key=event.key.toLowerCase();
  if(event.repeat||motion){if(key==='enter')event.preventDefault();return;}
  if(key==='arrowleft'||key==='l')select('L');
  else if(key==='arrowright'||key==='r')select('R');
  else if(key==='z')undo();
  else if(key==='escape'){gesture=null;cancelPreview();}
  else if(key==='enter'&&choice)confirmTravel();
  else return;
  event.preventDefault();
});

canvas.oncontextmenu=event=>event.preventDefault();
canvas.addEventListener('wheel',event=>{
  event.preventDefault();world?.zoom(Math.exp(-Math.max(-180,Math.min(180,event.deltaY))*.0013));
},{passive:false});
function pair(){
  const [a,b]=pointers.values();
  return {x:(a.x+b.x)/2,y:(a.y+b.y)/2,gap:Math.max(1,Math.hypot(a.x-b.x,a.y-b.y))};
}
canvas.addEventListener('pointerdown',event=>{
  if(!world||motion||![0,2].includes(event.button))return;
  const x=event.clientX,y=event.clientY;
  canvas.setPointerCapture(event.pointerId);
  pointers.set(event.pointerId,{x,y});
  if(pointers.size>1){
    if(gesture?.move)cancelPreview();
    gesture={type:'pair',...pair()};return;
  }
  const inside=el('stage').getBoundingClientRect();
  const flip=event.button===0&&!home&&voyage.state.outcome==='playing'&&
    x>=inside.left&&x<=inside.right&&y>=inside.top&&y<=inside.bottom;
  gesture={type:flip?'flip':'orbit',x,y,id:event.pointerId};
});
canvas.addEventListener('pointermove',event=>{
  if(!gesture||!pointers.has(event.pointerId))return;
  const x=event.clientX,y=event.clientY;
  const dx=x-gesture.x,dy=y-gesture.y;
  pointers.set(event.pointerId,{x,y});
  if(gesture.type==='pair'&&pointers.size>=2){
    const after=pair();
    world.rotate(after.x-gesture.x,after.y-gesture.y);
    world.zoom(after.gap/gesture.gap);
    Object.assign(gesture,after);
  }else if(gesture.type==='orbit'){
    world.rotate(dx,dy);
    Object.assign(gesture,{x,y});
  }else if(gesture.type==='flip'){
    const move=Math.abs(dx)>=24&&Math.abs(dx)>Math.abs(dy)*.7?(dx>0?'R':'L'):null;
    if(move!==gesture.move){
      if(move)select(move);else if(gesture.move)cancelPreview();
      gesture.move=move;
    }
  }
});
function endGesture(event){
  if(!pointers.delete(event.pointerId))return;
  const previous=gesture;gesture=null;
  if(previous?.type!=='flip'||!previous.move)return;
  const dx=event.clientX-previous.x;
  if(event.type==='pointerup'&&choice?.edge.move===previous.move&&
    (previous.move==='R'?dx:-dx)>=24)confirmTravel();
  else if(choice)cancelPreview();
}
for(const type of ['pointerup','pointercancel','lostpointercapture'])canvas.addEventListener(type,endGesture);
window.addEventListener('blur',()=>{if(gesture?.move)cancelPreview();gesture=null;pointers.clear();});

let lastDraw=-Infinity;
function loop(ms){
  // No need to run a high refresh display at full speed while idling in the harbor.
  if(!motion&&!gesture&&ms-lastDraw<1000/48-1){requestAnimationFrame(loop);return;}
  lastDraw=ms;
  if(motion){
    motion.progress=Math.min(1,Math.max(0,(ms-motion.start)/(reduced.matches?125:motion.duration)));
    if(motion.progress===1){
      const edge=motion.edge;
      motion=null;
      refresh();
      if(edge.event==='release'||voyage.state.outcome==='won')effect('whale');
      else effect('click');
    }
  }
  world.draw(reduced.matches?0:ms*.001,{state:voyage.state,choice,motion,home,memory,reduced:reduced.matches});
  requestAnimationFrame(loop);
}
try {
  world=makeWorld(canvas);
  window.addEventListener('resize',world.resize);
  canvas.addEventListener('webglcontextlost',e=>{e.preventDefault();toast('3D 画面暂停，正在恢复。',5000);});
  canvas.addEventListener('webglcontextrestored',()=>world.resize());
  refresh();loop(performance.now());
  el('loading').hidden=true;
} catch(error){
  el('loading').textContent='无法启动 3D 画面。请用启用硬件加速的 Edge 或 Chrome 打开。';
  console.error(error);
}

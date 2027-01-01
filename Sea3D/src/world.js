function makeWorld(canvas) {
  const T=THREE, V=T.Vector3, quarter=Math.PI/2;
  const renderer=new T.WebGLRenderer({canvas,alpha:true,antialias:true,powerPreference:'high-performance'});
  renderer.shadowMap.enabled=true;
  renderer.shadowMap.type=T.PCFSoftShadowMap;
  renderer.shadowMap.autoUpdate=false;
  renderer.shadowMap.needsUpdate=true;
  const scene=new T.Scene(),camera=new T.PerspectiveCamera(25,1,.1,150);
  const shell=new T.Group();
  scene.add(shell);
  const sun=new T.DirectionalLight(0xffefd7,2.38);
  sun.position.set(-6,11,7);
  sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);
  Object.assign(sun.shadow.camera,{left:-9,right:9,top:9,bottom:-9,near:.1,far:35});
  sun.shadow.camera.updateProjectionMatrix();
  sun.shadow.normalBias=.016;sun.shadow.bias=-.00016;sun.shadow.radius=2;
  const sky=new T.HemisphereLight(0xe6f4ff,0xb2daed,1.76);
  const rim=new T.DirectionalLight(0xfffcf4,1.08);
  rim.position.set(4,4,-7);
  scene.add(sun,rim,sky);
  const harbor=makeHarbor(scene,shell);
  const boat=createBoat(), whale=createWhale();
  const clock={value:0},dusk={value:0},spindle={value:new T.Vector2(1,0)};
  scene.add(boat,whale);
  shadeObjects(scene,clock,dusk,spindle);
  const ocean=makeOcean(scene,shell,renderer);

  const ports={
    PORT:[-.55,2.68], STATION:[2.08,2.01], BRIDGE:[-.16,-1.08],
    BAY:[-1.79,2.5], GATE:[1.12,3.2], LIGHT:[.46,-2.88]
  };
  const bends={
    E01:[.9,3.13], E02:[.84,-.06], E03:[.25,-1.69], E04:[-.46,1.03],
    E05:[.29,3.53], E06:[.15,1.12], E07:[1.52,-1]
  };
  const vec=([x,z])=>new V(x,.033,z);
  const paths={};
  for(const edge of level.edges){
    paths[edge.id]=new T.QuadraticBezierCurve3(vec(ports[edge.from]),vec(bends[edge.id]),vec(ports[edge.to]));
  }
  const trail=new T.Group();
  const pearl=new T.MeshBasicMaterial({color:0xffffdc,transparent:true,opacity:.98,depthWrite:false});
  const amber=new T.MeshBasicMaterial({color:0xff9f43});
  const dot=new T.SphereGeometry(.047,9,7);
  for(let i=0;i<22;i++){
    const m=new T.Mesh(dot,pearl);m.renderOrder=5;trail.add(m);
  }
  const arrow=new T.Mesh(new T.ConeGeometry(.125,.32,5),amber);
  const marker=new T.Mesh(new T.RingGeometry(.39,.433,50),pearl);
  marker.rotation.x=-Math.PI/2;marker.renderOrder=5;
  trail.add(arrow,marker);scene.add(trail);
  const up=new V(0,1,0);
  function previewRoute(edge,t){
    trail.visible=!!edge;
    if (!edge) return;
    const path=paths[edge.id], length=path.getLength();
    const count=Math.max(4,Math.round(length*4.8));
    for (let i=0;i<22;i++) {
      const m=trail.children[i], u=(i+(t*1.7)%1)/count;
      m.visible=i<count && u<.96 && u*length>.38;
      if(m.visible){m.position.copy(path.getPointAt(u));m.position.y=.108;}
    }
    arrow.position.copy(path.getPointAt(.74));arrow.position.y=.14;
    arrow.quaternion.setFromUnitVectors(up,path.getTangentAt(.74));
    marker.position.copy(path.getPointAt(1));marker.position.y=.098;
    marker.scale.setScalar(1+.11*Math.sin(t*3.5));
  }

  const baseYaw=.425,baseTilt=.297;
  let yaw=baseYaw, tilt=baseTilt, zoom=1, width=1, height=1, dirty=true, unit=1;
  let framing=0;
  function resize(){
    width=canvas.clientWidth;height=canvas.clientHeight;
    renderer.setPixelRatio(Math.min(2,window.devicePixelRatio,Math.sqrt(3500000/(width*height))));
    renderer.setSize(width,height,false);
    camera.aspect=width/height;
    camera.updateProjectionMatrix();
    dirty=true;
  }
  resize();
  function frame() {
    const r=canvas.getBoundingClientRect();
    const area=document.getElementById('stage').getBoundingClientRect();
    const cx=area.left+area.width/2-r.left,cy=area.top+area.height/2-r.top;
    const size=Math.min(area.width,area.height)*zoom;
    unit=size;
    camera.clearViewOffset();
    const projected=14.53*(1+framing*.15);
    const d=projected/(2*Math.tan(camera.fov*Math.PI/360))*height/size;
    camera.position.set(Math.sin(yaw)*Math.cos(tilt)*d,Math.sin(tilt)*d,Math.cos(yaw)*Math.cos(tilt)*d);
    camera.lookAt(0,0,0);
    camera.setViewOffset(width,height,width/2-cx,height/2-cy+.027*size,width,height);
    camera.updateMatrixWorld();
  }
  const flat=new V();
  function pin(id,position,active) {
    const tag=document.getElementById(id);
    tag.hidden=!active;
    if(!active) return;
    flat.copy(position).project(camera);
    const px=(.5+flat.x*.5)*width,py=(.5-flat.y*.5)*height;
    tag.style.left=px+'px';tag.style.top=py+'px';
  }
  const clamp=(n,a=0,b=1)=>Math.min(b,Math.max(a,n));
  const ease=x=>x*x*(3-2*x);
  const mix=(a,b,p)=>a+(b-a)*p;
  const rotateTo=(a,b,t)=>a+Math.atan2(Math.sin(b-a),Math.cos(b-a))*t;
  let lastAngle=NaN, lastTime=0, previewTilt=0, lastNight=-1, lastMotion=false;
  let previewFrom=0, previewTarget=0, previewElapsed=0;
  let readyPose=null,whaleNear=0;
  // 只改变布景的相对角度。切换分支从当前画面继续，取消时回到本回合朝向。
  function showPreview(target,dt,instant) {
    if (instant) {
      previewTilt=previewFrom=previewTarget=target;
      previewElapsed=0;
      return;
    }
    if (target!==previewTarget) {
      previewFrom=previewTilt;
      previewTarget=target;
      previewElapsed=0;
    }
    if (previewTilt===target) return;
    previewElapsed+=dt;
    const duration=.48*Math.sqrt(Math.abs(target-previewFrom)/quarter);
    previewTilt=previewElapsed>=duration?target:mix(previewFrom,target,ease(previewElapsed/duration));
  }
  function draw(t,frameData) {
    const {state,choice,motion,home,memory,reduced}=frameData;
    const dt=Math.min(.1,Math.max(0,t-lastTime));
    lastTime=t;clock.value=t;
    const now=motion?motion.from:state;
    const p=motion?.progress||0;
    const split=motion?.turnFraction||0;
    const travel=ease(clamp((p-split)/(1-split))),turn=split?ease(clamp(p/split)):1;
    const targetTilt=choice?level.actions[choice.edge.move]*quarter:0;
    showPreview(targetTilt,dt,reduced||!!motion||readyPose!==state);
    const angle=motion ? -now.pose*quarter-mix(motion.startTilt,level.actions[motion.edge.move]*quarter,turn):
      -now.pose*quarter-previewTilt;
    shell.rotation.z=angle;
    spindle.value.set(Math.cos(angle),Math.sin(angle));
    const surge=motion?Math.sin(p*Math.PI):0;
    const night=home ? .89 : state.outcome==='won'&&!motion ? .58 : 0;
    dusk.value=reduced?night:mix(dusk.value,night,1-Math.exp(-dt*3.5));
    const e=dusk.value;
    if(Math.abs(e-lastNight)>.002){
      document.documentElement.style.setProperty('--night',e.toFixed(3));
      lastNight=e;
    }
    sun.intensity=2.42-e*2.12;
    sky.intensity=1.72-e*1.4;
    rim.intensity=1.03-e*.68;
    const refresh=dirty || lastAngle!==angle || Math.abs(e-night)>.01 || lastMotion!==!!motion || readyPose!==state;
    if(refresh){
      framing=Math.abs(Math.sin(2*angle));
      frame();dirty=false;
    }
    const point=motion ? paths[motion.edge.id].getPointAt(travel) : vec(ports[now.node]);
    boat.position.copy(point);
    boat.position.y=.048+Math.sin(t*2.1)*.019;
    const resting={PORT:.22,STATION:1.04,BRIDGE:2.92,GATE:-.16,BAY:-2.87,LIGHT:.6};
    let course=resting[now.node];
    if (motion) {
      const tangent=paths[motion.edge.id].getTangentAt(travel);
      course=rotateTo(course,Math.atan2(-tangent.z,tangent.x),ease(clamp((p-.27)*4.5)));
      course=rotateTo(course,resting[state.node],ease(clamp((p-.88)/.12)));
    }
    boat.rotation.set(.025*Math.cos(t*2.5)+surge*.055,course,.025*Math.cos(t*1.65),'YXZ');
    boat.userData.animate(t);
    const taken=home || (motion && p<.91?now.passenger:state.passenger);
    boat.userData.passengers.visible=!home && taken && (state.outcome!=='won' || !!motion);
    const gate=now.gate?1:(state.gate?ease(clamp((p-.1)*2.2)):0);
    harbor.update(t,angle,taken,gate,e,surge);

    const released=home?Number(memory.whaleSaved):(now.whale?1:gate*ease(clamp((p-.24)*2.8)));
    const near=now.node==='BAY' || now.node==='GATE' || choice?.edge.to==='BAY';
    whaleNear=reduced?Number(near):mix(whaleNear,Number(near),1-Math.exp(-dt*4));
    const w=whale.position;
    const followZ=home?3.65:Math.min(3.05,point.z+1.39);
    const followX=home?1.12:clamp(point.x-1.24,-1.62,.64);
    w.x=mix(mix(1.22,-.25,whaleNear)+.48*Math.sin(t*.29),followX,released);
    w.z=mix(mix(2.84,3.37,whaleNear)+.09*Math.sin(t*.41),followZ,released);
    w.y=mix(mix(-1.79,-1.11,whaleNear)+.16*Math.sin(t*.92),.17+.077*Math.sin(t*1.84),released);
    whale.visible=!home || !!memory.whaleSaved;
    whale.rotation.y=Math.PI+.14+.18*Math.sin(t*.4);
    whale.rotation.z=mix(.05*Math.cos(t),.24+.16*Math.sin(t*1.84),released);
    whale.scale.setScalar(1+released*.12);
    whale.userData.animate(t);
    previewRoute(choice?.edge,t);
    const preview=choice?.edge;
    const initial=!preview&&!home&&!motion&&state.node==='PORT';
    const normalZoom=zoom<1.4 && Math.abs(Math.sin((yaw-baseYaw)/2))<.48;
    pin('stationPin',new V(4.12,2.09,1.26),initial&&normalZoom);
    pin('lightPin',new V(1.25,4.12,-4.28),initial&&normalZoom);
    pin('nextPin',marker.position,!!preview);
    if(preview)document.getElementById('nextName').textContent=level.nodes[preview.to];
    if(refresh||motion){
      renderer.shadowMap.needsUpdate=true;
      lastAngle=angle;lastMotion=!!motion;readyPose=state;
    }
    const echo=!home&&!motion&&!state.whale&&(
      preview?.to==='BAY'||(!preview&&state.node==='BAY')||
      (state.outcome==='won'&&!memory?.whaleSaved));
    ocean.update(camera,angle,boat,t,Math.sin(travel*Math.PI),surge,e,refresh,echo?w:null);
    renderer.render(scene,camera);
  }
  return {
    draw,resize, get tilt(){return previewTilt;},get size(){return unit;},
    rotate(dx,dy){yaw-=dx*.008;tilt=clamp(tilt+dy*.0065,.078,1.29);dirty=true;},
    zoom(n){zoom=clamp(zoom*n,.7,2.15);dirty=true;},
    center(){yaw=baseYaw;tilt=baseTilt;zoom=1;dirty=true;},
    get pose(){return {yaw,tilt,zoom,angle:shell.rotation.z};}
  };
}

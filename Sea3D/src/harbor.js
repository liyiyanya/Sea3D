// Static scenery is batched so the hundreds of stones and windows don't each need a draw call.
function bakeDistrict(group) {
  const T=THREE, pos=[],nor=[],col=[], lamps=[];
  const p=new T.Vector3(), n=new T.Vector3(), nm=new T.Matrix3();
  group.updateMatrixWorld(true);
  const geometries=new Set(),materials=new Set();
  group.traverse(obj=>{
    if (!obj.isMesh) return;
    const g=obj.geometry,m=obj.material;
    geometries.add(g); materials.add(m);
    nm.getNormalMatrix(obj.matrixWorld);
    const {position,normal}=g.attributes;
    const c=m.color;
    for(let i=0; i<(g.index?g.index.count:position.count);i++){
      const k=g.index?g.index.getX(i):i;
      p.fromBufferAttribute(position,k).applyMatrix4(obj.matrixWorld);
      n.fromBufferAttribute(normal,k).applyNormalMatrix(nm);
      pos.push(p.x,p.y,p.z);nor.push(n.x,n.y,n.z);
      const ao=.83+.17*Math.min(1,Math.max(0,p.y+.4))-.085*Math.max(-n.y,0);
      col.push(c.r*ao,c.g*ao,c.b*ao);
      lamps.push(m.emissive?.r*m.emissiveIntensity||0);
    }
  });
  for (const g of geometries) g.dispose();
  for (const m of materials) m.dispose();
  const mesh=new T.BufferGeometry();
  mesh.setAttribute('position',new T.Float32BufferAttribute(pos,3));
  mesh.setAttribute('normal',new T.Float32BufferAttribute(nor,3));
  mesh.setAttribute('color',new T.Float32BufferAttribute(col,3));
  mesh.setAttribute('lamp',new T.Float32BufferAttribute(lamps,1));
  const obj=new T.Mesh(mesh,new T.MeshStandardMaterial({vertexColors:true,roughness:.86}));
  obj.castShadow=obj.receiveShadow=true;
  return obj;
}

// Shorter red wavelengths fade first underwater. All distances are measured in world coordinates.
function shadeObjects(root, clock, evening, spindle) {
  const applied=new Set();
  root.traverse(o=>{
    if (!o.isMesh || !o.material.isMeshStandardMaterial || applied.has(o.material)) return;
    const mat=o.material;
    applied.add(mat);
    const lamps=!!o.geometry.attributes.lamp;
    mat.customProgramCacheKey=()=>lamps?'facades':'actors';
    mat.onBeforeCompile=s=>{
      s.uniforms.spindle=spindle;
      s.uniforms.oceanTime=clock;
      s.uniforms.evening=evening;
      s.vertexShader='varying vec3 harborW;\n'+(lamps?'attribute float lamp; varying float vLit;\n':'')+
        s.vertexShader.replace('#include <project_vertex>',`#include <project_vertex>
        harborW=(modelMatrix*vec4(transformed,1.)).xyz;
        ${lamps?'vLit=lamp;':''}`);
      s.fragmentShader='varying vec3 harborW; uniform float oceanTime,evening; uniform vec2 spindle;\n'+(lamps?'varying float vLit;\n':'')+
        s.fragmentShader.replace('#include <opaque_fragment>',`
        vec3 w=harborW;
        vec2 q=abs(mat2(spindle.x,-spindle.y,spindle.y,spindle.x)*w.xy);
        if(max(q.x,q.y)>4.99)discard;
        ${lamps?'outgoingLight+=vLit*vec3(1.,.53,.17)*(1.+evening*3.);':''}
        float depth=-w.y;
        if(depth>0.) {
          vec2 p=w.xz*3.+w.y*vec2(.69,1.28);
          float t=oceanTime;
          float cs=sin(p.x*2.6+t+sin(p.y*1.3+t))+cos(p.y*2.2+t*.7+cos(p.x*1.5-t*.82));
          float ray=pow(1.-abs(cs)*.5,12.)*.37;
          float shade=exp(-depth*.43);
          vec3 submerged=(outgoingLight+.17)*vec3(.048,.53,.52)*(.54+ray)*shade;
          outgoingLight=mix(outgoingLight,submerged+vec3(.008,.089,.102),smoothstep(0.,.2,depth)*.97);
        }
        #include <opaque_fragment>`);
    };
  });
}

function makeHarbor(scene, shell) {
  const T=THREE, tau=Math.PI*2;
  const town=bakeDistrict(createVillage()),station=bakeDistrict(createStation());
  town.scale.z=.60;
  town.position.z=-.84;
  station.scale.z=.67;
  station.position.z=2.25;
  const chalk=0xfff5dc, grey=0xb5bfba, stone=0xeeeada, iron=0x284852, moss=0x426765, coral=0xd45c33;
  let group;
  function start(){group=new T.Group();}
  function shape(geo,x,y,z,color,light=0){
    const m=new T.Mesh(geo,new T.MeshStandardMaterial({color,emissive:light}));
    m.position.set(x,y,z);group.add(m);return m;
  }
  function box(x,y,z,w,h,d,color=stone,light=0){
    return shape(new T.BoxGeometry(w,h,d),x,y,z,color,light);
  }
  function drum(x,y,z,top,bottom,h,color,light=0){
    return shape(new T.CylinderGeometry(top,bottom,h,32),x,y,z,color,light);
  }
  function stoneArch(cx,z,bottom,base,radius,width,deep,tint=stone) {
    const s=new T.Shape();
    s.moveTo(-width,bottom);s.lineTo(-radius,bottom);s.lineTo(-radius,base);
    s.absarc(0,base,radius,Math.PI,0,true);s.lineTo(radius,bottom);
    s.lineTo(width,bottom);s.lineTo(width,base+radius+.22);
    s.lineTo(-width,base+radius+.22);s.closePath();
    const geo=new T.ExtrudeGeometry(s,{depth:deep,bevelEnabled:false,curveSegments:16});
    shape(geo,cx,0,z-deep/2,tint);
    for(let j=0;j<15;j++){
      const arc=new T.RingGeometry(radius,radius+.105,5,1,j*Math.PI/15+.006,Math.PI/15-.012);
      shape(arc,cx,base,z+deep/2+.005,j%2===0?chalk:stone);
    }
    for(const dir of [-1,1]){
      const x=cx+dir*(radius+width)/2;
      box(x,base,z,width-radius+.08,.09,deep+.064,chalk);
      box(x,bottom+.12,z,width-radius+.12,.24,deep+.13,grey);
    }
  }

  // A fractured aqueduct and its submerged arcade rotate on the same shaft as the glass.
  start();
  for (const side of [-1,1]){
    const x=side*1.94, z=-2.04;
    stoneArch(x,z,-2.3,.19,.73,.98,.66);
    box(x,1.16,z,2.02,.12,.74,chalk);
    box(x,1.29,z-.32,1.93,.16,.075,stone);
    box(x,1.28,z+.32,1.93,.13,.075,stone);
    box(side*.82,1.09,z,.34,.21,.60,stone);
    box(side*.66,1.04,z-.1,.23,.18,.36,chalk).rotation.z=.12*side;
    box(side*.93,.88,z,.32,.26,.60,grey).rotation.z=-side*.27;
    stoneArch(x,z,-4.77,-3.4,.78,.98,.75);
    box(x,-2.39,z,2.08,.2,.84,chalk);
  }
  for (let i=0;i<8;i++) box(2.92-i*.16,-2.22+i*.16,-2,.21,.17,1,stone);
  box(3.05,-1.79,-2.04,.47,5.84,.83,stone);
  box(3.05,1.19,-2.04,.63,.19,.97,chalk);
  box(3.05,1.59,-2.04,.066,.78,.066,iron);
  box(3.05,1.97,-2.04,.24,.31,.24,0xffdc88,0xffaf44);
  box(3.05,2.15,-2.04,.31,.08,.31,iron);
  for (let x of [-2.89,-1.06,1.06,2.99]){
    box(x,-4.82,-2.04,.6,.31,1.02,stone);
    box(x,-4.66,-2.04,.48,.11,.91,grey);
  }
  const bridge=bakeDistrict(group);
  shell.add(bridge,town);
  // The lift gate is mounted across the submerged front of the wheel.
  start();
  for (const dir of [-1,1]){
    const x=dir*1.08;
    box(x,-.48,0,.43,3.68,.65,grey);
    box(x,1.33,0,.58,.22,.78,chalk);
    box(x,.21,0,.55,.23,.74,stone);
    box(x,1.62,0,.29,.55,.38,iron);
    drum(x,1.95,0,.05,.23,.16,moss);
    box(x,1.64,.206,.2,.33,.03,0xffe19a,0xffb137);
  }
  box(0,1.12,0,2.02,.21,.4,iron);
  for(let i=-4;i<=4;i++) box(i*.2,1.31,0,.034,.26,.062,iron);
  box(0,1.44,0,2.2,.058,.14,0xdda652);
  box(0,-2.29,0,2.65,.22,.79,stone);
  for (const x of [-1.08,1.08]) {
    box(x,-2.22,.58,.37,.31,.69,grey);
    box(x,.2,.58,.37,.22,.69,grey);
    box(x,-1,.89,.18,2.92,.066,moss);
    for(const y of [-2.21,.18]) box(x,y,.91,.27,.27,.05,0xc79256);
  }
  for(const x of [-1.08,1.08])box(x,-.3,-.47,.21,3.95,.24,iron);
  const gate=new T.Group(),pillars=bakeDistrict(group);
  gate.add(pillars);
  start();
  for(let i=0;i<9;i++) box(-.8+.2*i,0,0,.19,1.93,.14,moss);
  for (const y of [-.82,0,.82])box(0,y,.09,1.82,.09,.15,0xc08849);
  const sluice=bakeDistrict(group);
  gate.add(sluice);
  gate.position.set(0,-3.51,4.05);
  gate.rotation.z=-Math.PI/2;
  shell.add(gate);

  // An arcade beneath the floating platform forms the whale tunnel.
  start();
  stoneArch(-.23,1.53,-4.93,-2.76,1.36,1.61,.8,stone);
  stoneArch(-2.92,1.53,-4.93,-2.49,.87,1.11,.8,grey);
  stoneArch(2.32,1.53,-4.93,-2.4,.73,.94,.8,stone);
  box(-.37,-1.18,1.53,7.25,.17,.98,chalk);
  box(-.37,-1.04,1.53,7.19,.12,.88,grey);
  for (let i=0;i<14;i++){
    box(-3.71,-1.13-i*.231,2.04+i*.154,.88,.24,.185,stone);
  }
  for(let j=0;j<30;j++){
    const x=4.5*Math.sin(j*4.905);
    const b=shape(new T.DodecahedronGeometry(.13+.15*(1+Math.sin(j*4.31))),x,-4.76,2+1.88*Math.cos(j*4.63),j%3?grey:moss);
    b.rotation.x=j*.5;
  }
  scene.add(bakeDistrict(group));

  // The station's floating platform stays upright as the water level changes.
  scene.add(station);
  start();
  const lx=1.25,lz=-4.28;
  drum(lx,-2.12,lz,1.02,1.12,4.7,grey);
  drum(lx,.23,lz,1.05,1.08,.19,stone);
  drum(lx,.39,lz,.81,.84,.2,chalk);
  drum(lx,.6,lz,.57,.64,.37,grey);
  drum(lx,1.87,lz,.305,.505,2.32,chalk);
  drum(lx,2.63,lz,.35,.365,.22,coral);
  for(const [y,r] of [[.83,.53],[2.93,.37],[3.03,.45],[3.12,.48]]){
    drum(lx,y,lz,r,r-.02,.085,y===3.12?iron:stone);
  }
  for (const a of [0,Math.PI/2,Math.PI,Math.PI*1.5]){
    for (const y of [1.22,1.97]){
      const r=.506-.089*(y-.72);
      const b=box(lx+Math.sin(a)*r,y,lz+Math.cos(a)*r,.107,.225,.041,iron);
      b.rotation.y=a;
    }
  }
  drum(lx,3.44,lz,.248,.248,.55,0xffd276,0xffaf41);
  for (let i=0;i<12;i++){
    const a=i*tau/12;
    drum(lx+Math.cos(a)*.455,3.246,lz+Math.sin(a)*.455,.013,.013,.21,iron);
    if(i%2===0) drum(lx+Math.cos(a)*.266,3.44,lz+Math.sin(a)*.266,.022,.022,.6,iron);
  }
  drum(lx,3.76,lz,.34,.36,.07,iron);
  drum(lx,3.91,lz,.04,.36,.26,iron);
  drum(lx,4.09,lz,.016,.032,.28,iron);
  for(let i=0;i<13;i++){
    const a=i*2.4;
    const r=.17+.078*Math.sin(i*23);
    const rock=shape(new T.DodecahedronGeometry(r),lx+Math.cos(a)*1.02,.035,lz+Math.sin(a)*1.04,i%2===0?grey:stone);
    rock.rotation.set(1.5*i,.24*i,.2);
  }
  const lightHouse=bakeDistrict(group);
  lightHouse.scale.z=.53; lightHouse.position.z=lz*.47;
  scene.add(lightHouse);
  const lamp=new T.PointLight(0xffac41,3,3);
  lamp.position.set(lx,3.5,lz);scene.add(lamp);
  const lens=document.createElement('canvas');lens.height=lens.width=128;
  const ctx=lens.getContext('2d'), grad=ctx.createRadialGradient(64,64,0,64,64,64);
  grad.addColorStop(0,'#fffce9');grad.addColorStop(.14,'#ffdb83de');
  grad.addColorStop(.33,'#ffb64d70');grad.addColorStop(1,'#ffac2000');
  ctx.fillStyle=grad;ctx.fillRect(0,0,128,128);
  const beacon=new T.Sprite(new T.SpriteMaterial({map:new T.CanvasTexture(lens),transparent:true,depthWrite:false,blending:T.AdditiveBlending}));
  beacon.position.copy(lamp.position);beacon.renderOrder=4;scene.add(beacon);
  const beamGeo=new T.ConeGeometry(.58,4.8,30,1,true);
  beamGeo.translate(0,-2.4,0);beamGeo.rotateX(-Math.PI/2);
  const beam=new T.Mesh(beamGeo,new T.ShaderMaterial({
    transparent:true,depthWrite:false,blending:T.AdditiveBlending,side:T.DoubleSide,uniforms:{power:{value:.14}},
    vertexShader:'varying float k;void main(){k=1.-position.z/4.8;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
    fragmentShader:'varying float k;uniform float power;void main(){gl_FragColor=vec4(1.,.74,.34,k*k*power);}'
  }));
  beam.position.copy(lamp.position);beam.renderOrder=3;scene.add(beam);

  start();
  for(const [z,c] of [[.58,coral],[.88,0xf5bd45]]){
    drum(3.16,.56,z,.055,.082,.23,c);
    shape(new T.SphereGeometry(.068,10,8),3.16,.74,z,0xffce93);
    drum(3.16,.78,z,.056,.08,.05,iron);
    for (let i of [-1,1]) drum(3.16,.402,z+i*.04,.023,.023,.16,iron);
    box(3.14,.658,z+.099,.04,.216,.04,c).rotation.x=.68;
  }
  const people=bakeDistrict(group);
  people.position.z=2.14;
  scene.add(people);
  return {
    update(t,angle,boarding,gateOpen,night,swell) {
      people.visible=!boarding;
      sluice.position.y=-.03-1.87*gateOpen;
      const lift=.13*(Math.cos(angle)-1)*.5;
      station.position.y=lift+.025*Math.sin(t)*swell;
      people.position.y=station.position.y;
      lamp.intensity=1.2+night*5;
      beam.rotation.y=-.32+.55*Math.cos(t*.51);
      beam.material.uniforms.power.value=.115+night*.32;
      beacon.scale.setScalar(1.65+.23*Math.sin(t*2)+night*.9);
    }
  };
}

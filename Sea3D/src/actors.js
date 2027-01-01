// 船和鲸的本地坐标均为 +X 向前，Y=0 为水线。独立分组只用于需要活动的部位。
function actorParts() {
  const vertices = [], normals = [], colors = [], indices = [];
  const up = new THREE.Vector3(0,1,0);
  function add(geo, color, x=0, y=0, z=0) {
    const tint = new THREE.Color(color);
    const start = vertices.length / 3;
    geo.translate(x,y,z);
    const pos = geo.attributes.position;
    vertices.push(...pos.array);
    normals.push(...geo.attributes.normal.array);
    for(let i=0; i<pos.count; i++) colors.push(tint.r,tint.g,tint.b);
    const source = geo.index?.array;
    for(let i=0; i<(source?.length ?? pos.count); i++) indices.push(start + (source ? source[i] : i));
    geo.dispose();
  }
  function box(x,y,z,w,h,d,c) {
    add(new THREE.BoxGeometry(w,h,d),c,x,y,z);
  }
  function ball(x,y,z,w,h,d,c) {
    add(new THREE.SphereGeometry(1,12,8).scale(w,h,d),c,x,y,z);
  }
  function rod(a,b,r,c,rTop=r,sides=10) {
    const start = new THREE.Vector3(...a);
    const dir = new THREE.Vector3(...b).sub(start);
    const center = start.addScaledVector(dir,.5);
    const cylinder = new THREE.CylinderGeometry(rTop,r,dir.length(),sides);
    cylinder.applyQuaternion(new THREE.Quaternion().setFromUnitVectors(up,dir.normalize()));
    add(cylinder,c,center.x,center.y,center.z);
  }
  function ring(x,y,z,r,width,c) {
    add(new THREE.TorusGeometry(r,width,7,20),c,x,y,z);
  }
  function bake(parent, material={}) {
    const geo = new THREE.BufferGeometry();
    for (const [name,array] of Object.entries({position:vertices,normal:normals,color:colors})) {
      geo.setAttribute(name,new THREE.Float32BufferAttribute(array,3));
    }
    geo.setIndex(indices);
    const mesh = new THREE.Mesh(geo,new THREE.MeshStandardMaterial({
      vertexColors:true,roughness:.66,...material
    }));
    mesh.castShadow = mesh.receiveShadow = true;
    parent.add(mesh);
    return mesh;
  }
  return {add,box,ball,rod,ring,bake};
}

// 依截面生成平滑曲面，船壳沿 Y 轴叠放，鲸身沿 X 轴延伸。
function actorLoft(rows,segments,point,reverse=false) {
  const positions=[], indices=[];
  for(let row=0;row<rows;row++) {
    for(let i=0;i<segments;i++) {
      positions.push(...point(row,2*Math.PI*i/segments));
      if(row===rows-1) continue;
      const a=row*segments+i, b=row*segments+(i+1)%segments;
      indices.push(a,b,a+segments,b,b+segments,a+segments);
    }
  }
  if(reverse) indices.reverse();
  const geo=new THREE.BufferGeometry();
  geo.setAttribute('position',new THREE.Float32BufferAttribute(positions,3));
  geo.setIndex(indices);
  geo.computeVertexNormals();
  return geo;
}

function createBoat() {
  const boat=new THREE.Group();
  boat.name='橙色救援船';
  const orange=0xff5e12, edge=0xff912d, white=0xfff7df, iron=0x263840,
    rubber=0x222a30, gold=0xc89149, glass=0x235064;
  const p=actorParts();
  function contour(t,s,h) {
    const bow=Math.cos(t), beam=Math.sin(t)*(1+.40*bow*bow-.12*bow);
    return [.68*s*bow,h+.04*Math.max(0,bow)**3+.01*bow*bow,.282*s*beam];
  }
  function skin(color,...profiles) {
    p.add(actorLoft(profiles.length,56,(row,t)=>contour(t,...profiles[row]),true),color);
  }
  skin(iron,[.0001,-.135],[.63,-.135],[.85,-.068],[.952,.01]);
  skin(orange,[.95,.008],[1,.116],[.986,.198],[.904,.198],[.875,.155]);
  skin(rubber,[.99,.081],[1.012,.091],[1.012,.113],[.997,.122]);
  skin(edge,[.985,.193],[.989,.209],[.898,.209],[.898,.193]);
  skin(0xb97940,[.95,.154],[.95,.16],[.0001,.16]);

  // 舷边的细栏杆、缆绳和轮胎护舷。
  for (const side of [-1,1]) {
    let prev=null;
    for (let i=0;i<=18;i++) {
      const t=side*i*Math.PI/18, top=contour(t,.944,.263);
      if(prev) p.rod(prev,top,.0065,edge,.0065,6);
      if(i%2===1) p.rod(contour(t,.944,.203),top,.0055,orange,.0055,6);
      prev=top;
    }
    for(const x of [-.404,-.156,.105,.365]) {
      const z=side*(.306-.22*x*x-.038*x);
      p.rod([x,.21,z*.87],[x,.134,z],.006,gold);
      p.ring(x,.095,z,.048,.019,rubber);
      p.ring(x,.095,z+.017*side,.048,.004,iron);
    }
  }
  // 驾驶舱、舷窗与暖白色遮雨檐。
  p.box(.008,.257,0,.598,.19,.365,white);
  p.box(.008,.351,0,.619,.022,.385,0xe3d7bf);
  p.box(.04,.435,0,.406,.155,.302,white);
  p.box(.04,.52,0,.451,.029,.35,white);
  p.box(.04,.542,0,.408,.016,.31,orange);
  for (const s of [-1,1]) {
    for (const x of [-.09,.04,.17]) p.box(x,.439,.152*s,.1,.098,.01,glass);
    for (const z of [-.066,.066]) p.box(.04+s*.204,.439,z,.012,.097,.105,glass);
    for (const x of [-.21,.097,.219]) {
      p.rod([x,.281,.182*s],[x,.281,.191*s],.029,iron);
      p.ring(x,.281,.19*s,.028,.005,gold);
    }
    p.ring(-.06,.282,.197*s,.047,.012,orange);
    for (let i=0;i<4;i++) {
      const t=i*Math.PI/2;
      p.box(-.06+.047*Math.cos(t),.282+.047*Math.sin(t),.198*s,.022,.022,.026,white);
    }
    p.rod([-.224,.353,.087*s],[-.224,.474,.087*s],.029,iron);
    p.rod([-.224,.429,.087*s],[-.224,.452,.087*s],.03,orange);
    p.rod([.385,.176,.117*s],[.385,.267,.117*s],.018,iron);
    p.rod([.385,.256,.117*s],[.385,.274,.117*s],.027,gold);
  }
  p.rod([.458,.249,-.078],[.458,.249,.078],.05,0xe0c49c);
  for (const z of [-.076,.076]) {
    p.box(.458,.219,z,.092,.103,.016,iron);
    p.rod([.458,.249,z],[.458,.249,z+.012],.051,iron);
  }
  p.rod([.03,.54,0],[.03,.893,0],.025,orange,.013);
  p.rod([.03,.784,-.12],[.03,.784,.12],.01,orange);
  p.rod([-.054,.667,0],[.136,.667,0],.011,orange);
  p.rod([.03,.878,0],[.03,.90,0],.03,iron);
  p.rod([-.072,.546,0],[-.072,.619,0],.032,white);
  p.rod([-.072,.61,0],[-.072,.624,0],.038,gold);
  p.bake(boat);

  const lantern=new THREE.Mesh(new THREE.SphereGeometry(.032,12,8),
    new THREE.MeshStandardMaterial({color:0xffdf76,emissive:0xff6600}));
  lantern.position.set(.03,.91,0);
  boat.add(lantern);
  const passengers=new THREE.Group();
  const people=actorParts();
  for (const s of [-1,1]) {
    const z=s*.073, h=s>0?.345:.311;
    people.rod([-.421,.20,z],[-.421,h-.022,z],.049,s>0?0xeaa431:0x55acaa,.035);
    people.ball(-.421,h,z,.037,.04,.037,0xf0ba8a);
    people.ball(-.422,h+.023,z,.041,.024,.039,s>0?iron:0xb13d2c);
  }
  people.bake(passengers);
  boat.add(passengers);
  passengers.visible=false;
  boat.userData.passengers=passengers;
  boat.userData.animate=t=>{lantern.material.emissiveIntensity=.35+1.4*Math.max(0,Math.cos(t*3))**6;};
  return boat;
}

function createWhale() {
  const whale=new THREE.Group();
  whale.name='白鲸';
  const pearl=0xe5faf7;
  const material=new THREE.MeshStandardMaterial({color:pearl,roughness:.4});
  const addSkin=(geo,parent,mat=material)=>{
    const m=new THREE.Mesh(geo,mat);
    m.castShadow=m.receiveShadow=true;
    parent.add(m);
    return m;
  };
  // 从尾柄到吻部的半径，截面法线在背部和腹部连续。
  const profile=new THREE.CatmullRomCurve3([
    [-1.03,.004,.004],[-.96,.066,.031],[-.72,.1,.066],[-.55,.139,.104],
    [-.32,.186,.176],[0,.229,.224],[.35,.236,.232],[.61,.202,.224],
    [.89,.153,.188],[1.06,.111,.134],[1.143,.06,.073],[1.172,.002,.002]
  ].map(a=>new THREE.Vector3(...a)));
  const frames=profile.getPoints(54);
  function center(x) {return -.167 + .072*x*x-.019*x;}
  const body=actorLoft(frames.length,36,(r,t)=>{
    const {x,y,z}=frames[r];
    return [x,center(x)+y*Math.cos(t),z*Math.sin(t)];
  });
  addSkin(body,whale);
  const face=actorParts();
  const fins=[];
  for (const sign of [-1,1]) {
    const fin=new THREE.Group();
    fin.position.set(.285,-.196,.172*sign);
    fin.scale.z=sign;
    const blade=actorLoft(22,16,(r,t)=>{
      const u=r/21, radius=Math.sqrt(Math.max(.0001,1-u*u));
      return [-.46*u+.10*radius*Math.cos(t),-.19*u+.035*radius*Math.sin(t),.425*u];
    });
    addSkin(blade,fin);
    fins.push(fin);
    whale.add(fin);
    const eyeZ=.222*sign;
    face.ball(.555,-.176,eyeZ,.039,.027,.012,0x739ea2);
    face.ball(.56,-.175,eyeZ*1.025,.025,.021,.013,0x153640);
    face.ball(.572,-.167,eyeZ*1.076,.006,.006,.005,0xffffff);
    const lip=[];
    for(const {x,y,z} of frames) {
      if(x<.64) continue;
      const a=.18-.19*(x-.64)/.54;
      lip.push(new THREE.Vector3(x,center(x)-y*a,sign*z*Math.sqrt(1-a*a)));
    }
    face.add(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(lip),18,.004,6,false),0x6b9899);
  }
  face.bake(whale,{roughness:.42});
  const flukes=new THREE.Group();
  whale.add(flukes);
  flukes.position.set(-.934,center(-.934),0);
  for (const sign of [-1,1]) {
    const lobe=actorLoft(20,14,(r,t)=>{
      const u=r/19;
      const width=(.081+.14*Math.sin(Math.PI*u))*(1-u**1.2)+.001;
      return [-.03-.27*u*u+width*Math.cos(t),.07*u*u+.032*(1-u)*Math.sin(t),u*.385];
    });
    addSkin(lobe,flukes).scale.z=sign;
  }
  const dorsal=actorLoft(8,12,(r,t)=>{
    const u=r/7;
    return [-.37-.081*u+.107*(1-u)*Math.cos(t),-.018+.114*u,.037*(1-u)*Math.sin(t)];
  },true);
  const ridge=addSkin(dorsal,whale);
  const pos=body.attributes.position, base=pos.array.slice();
  pos.setUsage(THREE.DynamicDrawUsage);
  body.computeBoundingSphere();
  body.boundingSphere.radius+=.18;
  whale.userData.animate=t=>{
    const phase=2.25*t;
    const wave=x=>.135*Math.max(0,-x)**2*Math.sin(phase+1.2*x);
    for(let i=0;i<frames.length && frames[i].x<0;i++) {
      const dy=wave(frames[i].x);
      for(let j=i*36;j<(i+1)*36;j++) pos.setY(j,base[3*j+1]+dy);
    }
    pos.needsUpdate=true;
    ridge.position.y=wave(-.37);
    flukes.position.y=center(-.934)+wave(-.934);
    flukes.rotation.z=-.24*Math.sin(phase-1.1)-.12*Math.cos(phase-1.1);
    for (const fin of fins) fin.rotation.x=-fin.scale.z*.22*Math.sin(phase*.7);
  };
  return whale;
}

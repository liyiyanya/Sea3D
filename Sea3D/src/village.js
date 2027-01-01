// 西岸白城。所有坐标均为方块的局部坐标，y=0 是初始海面。
function createVillage() {
  const town = new THREE.Group();
  town.name = '白城与沉没的拱廊';
  const materials = new Map();
  const white = 0xf2eee0, roof = 0xfff9e9, wall = 0xe3e1d6, limestone = 0xd6d7cf;
  const shadow = 0x374e56, timber = 0x6e5039, brass = 0x91663c, lamp = 0xffcd75;
  const pi = Math.PI;
  const unit = new THREE.BoxGeometry(1, 1, 1);
  const leaves = new THREE.IcosahedronGeometry(1, 1);
  const round = new THREE.SphereGeometry(1, 10, 8);
  function mesh(geometry, color, x, y, z) {
    if (!materials.has(color)) {
      const m = new THREE.MeshStandardMaterial({ color, roughness: .91 });
      if (color === lamp) { m.emissive.set(0xffa641); m.emissiveIntensity = 1.4; }
      materials.set(color, m);
    }
    const object = new THREE.Mesh(geometry, materials.get(color));
    object.position.set(x, y, z);
    object.castShadow = object.receiveShadow = true;
    town.add(object);
    return object;
  }
  // 以相对的两个角定位石块，便于精确对齐楼梯和拱肩。
  function block(x0, x1, y0, y1, z0, z1, color = wall) {
    const object = mesh(unit, color, (x0+x1)/2, (y0+y1)/2, (z0+z1)/2);
    object.scale.set(x1-x0, y1-y0, z1-z0);
    return object;
  }
  function prism(shape, depth, color, x, y, z, side = false) {
    const geometry = new THREE.ExtrudeGeometry(shape, {
      depth, bevelEnabled: false, curveSegments: 9
    });
    const object = mesh(geometry, color, x, y, z);
    if (side) object.rotation.y = pi/2;
    return object;
  }
  function pillar(x, y, z, height, bottom, top, color) {
    return mesh(new THREE.CylinderGeometry(top, bottom, height, 10), color, x, y+height/2, z);
  }
  function branch(x, y, z, dx, dy, dz, radius) {
    const axis = new THREE.Vector3(dx,dy,dz);
    const twig = mesh(new THREE.CylinderGeometry(.60*radius, radius, axis.length(), 6),
      timber, x+dx/2, y+dy/2, z+dz/2);
    twig.quaternion.setFromUnitVectors(new THREE.Vector3(0,1,0),axis.normalize());
  }
  function olive(x,y,z,s) {
    branch(x,y,z,.018*s,.43*s,-.035*s,.052*s);
    for (let i=0; i<4; i++) {
      const a = i*2.4, u = Math.cos(a)*.205*s, v = Math.sin(a)*.205*s;
      branch(x,y+.25*s,z,u,(.19+.055*i)*s,v,.029*s);
      const cluster = mesh(leaves, [0x648262,0x749054,0x567663,0x849964][i],
        x+u, y+(.52+.065*i)*s, z+v);
      cluster.scale.set(.227*s,.235*s,.245*s);
      cluster.rotation.set(.3*i,.76*i,.4);
    }
    mesh(leaves, 0x99a660, x,y+.82*s,z).scale.set(.25*s,.23*s,.245*s);
  }
  function cypress(x,y,z,s) {
    pillar(x,y,z,.24*s,.036*s,.024*s,timber);
    mesh(leaves,0x356057,x,y+.535*s,z).scale.set(.145*s,.45*s,.15*s);
    mesh(leaves,0x4c755b,x-.008*s,y+.78*s,z).scale.set(.119*s,.41*s,.107*s);
  }
  // 以 x,z 为拱廊左端。侧向拱廊沿 -z 延伸，正向沿 +x 延伸。
  function arcade(x,z,base,top,length,depth,count,side=false,trim=true) {
    const width=length/count, r=width*.385, h=top-base;
    const spring=h-r-.13;
    const s=new THREE.Shape();
    s.moveTo(0,0);
    for (let i=0; i<count; i++) {
      const a=(i+.5)*width;
      s.lineTo(a-r,0); s.lineTo(a-r,spring);
      s.absarc(a,spring,r,pi,0,true);
      s.lineTo(a+r,0);
      if (!trim) continue;
      const ring=new THREE.Shape();
      ring.absarc(a,spring,r+.069,pi,0,true);
      ring.absarc(a,spring,r-.002,0,pi,false);
      ring.closePath();
      prism(ring,.035,white,x+(side?depth:0),base,z+(side?0:depth),side);
      for (const j of [-1,1]) {
        const c=a+(r+.043)*j;
        if (side) block(x+depth,x+depth+.052,base+spring-.04,base+spring+.015,z-c-.061,z-c+.061,roof);
        else block(x+c-.06,x+c+.06,base+spring-.04,base+spring+.015,z+depth,z+depth+.052,roof);
      }
    }
    s.lineTo(length,0); s.lineTo(length,h); s.lineTo(0,h); s.closePath();
    prism(s,depth,limestone,x,base,z,side);
  }
  function stairs(x0,x1,zFront,zBack,from,to,count) {
    const dz=(zFront-zBack)/count, dy=(to-from)/count;
    for (let i=0; i<count; i++) {
      const z=zFront-i*dz, y=from+(i+1)*dy;
      block(x0,x1,from-.025,y,z-dz,z,i%2?white:wall);
      block(x0-.005,x1+.005,y-.018,y+.002,z-dz,z+.012,roof);
    }
  }
  function aperture(x,y,z,w,h,side=false,lit=false) {
    const r=w*.5, s=new THREE.Shape();
    s.moveTo(-r,0);
    s.lineTo(-r,h-r); s.absarc(0,h-r,r,pi,0,true);
    s.lineTo(r,0); s.closePath();
    prism(s,.016,lit?lamp:shadow,x,y,z,side);
    if (side) block(x,x+.039,y-.025,y,z-r-.03,z+r+.03,white);
    else block(x-r-.03,x+r+.03,y-.025,y,z,z+.039,white);
  }
  function villa(x0,x1,z0,z1,floor,top,tint=white,lit=false) {
    const mid=(x0+x1)/2, y=top-.54;
    block(x0,x1,floor,top-.045,z0,z1,tint);
    block(x0-.016,x1+.016,top-.045,top,z0-.016,z1+.016,roof);
    for (const dx of [-.175,.175]) aperture(mid+dx,y,z1-.004,.102,.33,false,lit&&dx>0);
    aperture(x1-.005,y,z1-.25,.108,.34,true);
    if (z1-z0>.95) aperture(x1-.005,y,z0+.28,.108,.34,true,lit);
    if (top-floor>1.17) aperture(mid,floor,z1-.004,.27,.48);
  }
  function lantern(x,y,z) {
    pillar(x,y,z,.46,.019,.014,shadow);
    pillar(x,y,z,.077,.047,.032,shadow);
    pillar(x,y+.44,z,.046,.015,.055,brass);
    pillar(x,y+.486,z,.125,.045,.058,lamp);
    pillar(x,y+.611,z,.068,.077,.009,shadow);
  }

  // 退潮后可见的地下街。中层平台与水面一层的拱跨故意错开。
  block(-4.91,-4.22,-4.93,.12,-4.83,.57,limestone);
  block(-4.87,-3.34,-4.9,-4.6,-4.82,1.36,limestone);
  arcade(-4.87,1.08,-4.89,-2.58,1.82,.33,1);
  arcade(-3.41,1.35,-4.89,-2.58,5.93,.36,3,true);
  block(-4.91,-2.97,-2.58,-2.43,-4.82,1.49,limestone);
  arcade(-4.9,.64,-2.43,-.72,1.86,.33,2);
  arcade(-3.38,.91,-2.43,-.72,4.95,.34,3,true);
  block(-4.91,-2.92,-.72,-.61,-4.82,1.32,wall);
  arcade(-2.98,-3.07,-4.9,-2.1,1.02,.48,1);
  block(-2.98,-1.96,-2.1,-1.96,-4.82,-2.59,limestone);
  arcade(-2.96,-3.02,-1.97,-.7,1,.42,1);
  block(-3.24,-1.91,-.7,-.61,-4.81,-2.515,wall);
  block(-3.38,-3.25,-.62,1.025,-4.82,-2.3,limestone);
  block(-2.25,-1.97,-4.93,-.61,-3.87,-3.22,limestone);
  for (const x of [-4.86,-3.55,-2.97,-2.09]) block(x,x+.13,-4.93,-.59,-4.82,-4.07,wall);
  for (let i=0;i<12;i++) {
    const x=-3.03-.147*i, y=-2.46-.12*i;
    block(x-.16,x,y-.19,y,1.4,1.93,i%2?limestone:wall);
  }
  block(-4.89,-4.47,-4.93,-3.79,1.38,1.96);
  for (let i=0;i<8;i++) block(-3.41,-2.98,-2.42,-2.28+.19*i,-3.18-.17*i,-3.0-.17*i);

  // 主码头、沿水拱廊、断桥接驳台。
  arcade(-3.29,1.2,-.61,1.025,3.6,.36,3,true);
  arcade(-4.235,.79,-.61,1.025,1.305,.43,1);
  arcade(-3.32,-2.89,-.61,1.025,1.41,.39,1);
  block(-4.90,-2.87,1.025,1.12,-4.83,.48,white);
  block(-4.235,-2.87,1.025,1.12,.48,1.275,white);
  block(-4.82,-3.46,.117,1.025,-1.23,.47,limestone);
  aperture(-3.47,.25,.41,.217,.517,true,true);
  block(-2.87,-1.87,1.025,1.12,-4.83,-2.445,white);
  block(-4.89,-2.92,-.6,.16,1.19,1.85,limestone);
  for (let i=0;i<6;i++) {
    const x=-4.907+i*.337;
    block(x,x+.33,-.22,.193,1.77,1.97,i%2?wall:white);
  }
  block(-4.9,-2.9,.16,.19,1.216,1.778,roof);
  stairs(-4.85,-4.25,1.88,.48,.19,1.12,10);
  lantern(-3.17,.19,1.65);
  for (const x of [-4.05,-3.55]) {
    pillar(x,.19,1.868,.098,.032,.036,brass);
    pillar(x,.288,1.868,.018,.049,.049,shadow);
  }

  // 两级山坡。前景拱廊上是能够走通的登高阶梯与小广场。
  block(-4.90,-3.37,1.12,2.37,-4.83,-1.15,wall);
  block(-4.91,-3.34,2.37,2.435,-4.85,-1.135,roof);
  aperture(-3.373,1.12,-2.086,.35,.775,true);
  aperture(-3.373,1.854,-1.74,.116,.303,true,true);
  aperture(-3.373,1.854,-2.382,.116,.303,true);
  block(-4.9,-4.014,1.12,1.875,-1.22,.48,white);
  block(-4.916,-3.99,1.875,1.932,-1.25,.50,roof);
  aperture(-4.46,1.12,.477,.325,.635);
  stairs(-3.99,-3.44,.95,-1.14,1.12,2.435,14);
  villa(-4.82,-4.08,-1.25,-.315,1.932,2.715,white);
  olive(-4.45,1.932,.099,.815);
  cypress(-4.72,1.932,-.18,.84);
  olive(-3.22,1.12,.818,.65);
  block(-3.42,-2.96,1.12,1.548,-1.45,.388,wall);
  block(-3.445,-2.93,1.548,1.602,-1.45,.408,roof);
  cypress(-3.127,1.602,-.93,.795);
  cypress(-3.28,1.602,-1.205,.725);
  for (const z of [-1.17,-.73,-.295,.143]) aperture(-2.962,1.12,z,.149,.316,true);
  lantern(-3.12,1.12,-1.553);
  villa(-4.8,-3.965,-2.51,-1.365,2.435,3.388,white,true);
  cypress(-3.628,2.435,-1.72,.78);
  olive(-3.80,2.435,-2.575,.99);

  // 高处钟楼。双面贯通的拱顶开口与钟体。
  const tx=-4.33, tz=-3.81;
  block(-4.776,-3.882,2.43,3.587,-4.242,-3.378,white);
  block(-4.831,-3.83,3.587,3.66,-4.282,-3.33,roof);
  for (const z of [-4.2,-3.521]) arcade(-4.763,z,3.66,4.223,.865,.13,1,false,false);
  for (const x of [-4.76,-4.03]) arcade(x,-3.405,3.66,4.223,.794,.126,1,true,false);
  pillar(tx,3.781,tz,.19,.15,.063,brass);
  pillar(tx,3.965,tz,.205,.027,.027,timber);
  block(-4.797,-3.854,4.22,4.273,-4.237,-3.35,roof);
  const cap=new THREE.Shape();
  cap.moveTo(-.492,0);cap.lineTo(0,.207);cap.lineTo(.492,0);cap.closePath();
  prism(cap,.927,white,tx,4.273,-4.257);
  aperture(tx,2.855,-3.38,.156,.41);
  aperture(-3.886,2.95,tz,.141,.36,true);

  // 远岸拱门与靠桥一侧的屋舍，面向灯塔。
  block(-3.37,-1.943,1.12,1.995,-4.801,-3.588,wall);
  block(-3.385,-1.918,1.995,2.055,-4.83,-3.574,roof);
  villa(-2.842,-2.06,-4.759,-3.811,2.055,2.816,wall,true);
  stairs(-2.395,-1.963,-2.557,-3.579,1.12,2.055,10);
  arcade(-3.392,-3.16,1.12,2.584,.932,.526,1);
  block(-3.41,-2.427,2.584,2.639,-3.192,-2.592,roof);
  cypress(-3.13,2.639,-2.861,.733);
  olive(-3.155,2.055,-4.062,.917);
  block(-2.955,-1.952,-.625,1.025,-4.804,-3.523,limestone);
  return town;
}

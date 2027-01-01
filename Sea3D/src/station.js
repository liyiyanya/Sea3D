// 海港尽头的高架车站。长轴沿 Z，站台内侧给候船人留出位置。
function createStation() {
  const group = new THREE.Group();
  group.name = '海边车站';
  const material = (color, metalness=0, emissive=0) =>
    new THREE.MeshStandardMaterial({color, metalness, roughness:metalness ? .45 : .84, emissive});
  const cream=material(0xfff5dd), stone=material(0xe0ded2), shadow=material(0xb7c3bd),
    slate=material(0x43595e,.26), copper=material(0x678082,.23),
    brass=material(0xe5a951,.35), iron=material(0x24393d,.21),
    enamel=material(0x176365,.19), wood=material(0x8b755f),
    light=material(0xffdc8e,0,0xffac49), glow=material(0xfff3c8,0,0xffda72),
    glass=material(0x436470,.16);
  function add(geo,mat,x,y,z) {
    const item=new THREE.Mesh(geo,mat);
    item.position.set(x,y,z);
    group.add(item);
    return item;
  }
  function box(mat,x,y,z,w,h,d) {
    return add(new THREE.BoxGeometry(w,h,d),mat,x,y,z);
  }
  function post(mat,x,y,z,r,h,rBottom=r,n=12) {
    return add(new THREE.CylinderGeometry(r,rBottom,h,n),mat,x,y,z);
  }
  function disc(mat,x,y,z,r,h) {
    const item=post(mat,x,y,z,r,h,r,24);
    item.rotation.x=Math.PI/2;
    return item;
  }
  function slice(mat,outline,x,y,z,depth,turn=false) {
    const geo=new THREE.ExtrudeGeometry(outline,{depth,bevelEnabled:false,curveSegments:10});
    geo.translate(0,0,-depth/2);
    if(turn) geo.rotateY(Math.PI/2);
    return add(geo,mat,x,y,z);
  }
  // 空心券拱，拱脚以下由桥墩相接。正面与纵向都有可穿透的洞口。
  function arch(mat,x,y,z,r,depth,turn) {
    const s=new THREE.Shape();
    s.moveTo(-r,0);
    s.absarc(0,0,r,Math.PI,0,true);
    s.lineTo(r,r+.12);
    s.lineTo(-r,r+.12);
    s.closePath();
    slice(mat,s,x,y,z,depth,turn);
  }
  box(stone,3.96,.22,-.44,1.87,.13,4.07);
  box(cream,3.96,.299,-.44,1.88,.042,4.08);
  for(const x of [3.21,4.71]) {
    for(let i=0;i<=4;i++) {
      const z=-2.32+i*.94;
      box(stone,x,-1.32,z,.32,2.96,.28);
      box(cream,x,-.26,z,.35,.09,.31);
      box(shadow,x,-2.73,z,.37,.21,.32);
      if(i<4) arch(stone,x,-.29,z+.47,.33,.319,true);
    }
    // 边缘凹槽和残缺的水下支柱
    box(shadow,x,-2.86,-.44,.36,.15,4);
    for(let i=0;i<3;i++) {
      const z=-2.28+i*1.84;
      box(shadow,x,-3.86,z,.32,1.98,.34);
      box(stone,x,-4.7,z,.37,.3,.39);
      if(i<2) arch(shadow,x,-3.78,z+.92,.75,.31,true);
    }
  }
  for(const z of [-2.32,-.44,1.44]) {
    arch(stone,3.96,-.52,z,.59,.28,false);
    arch(shadow,3.96,-3.63,z,.59,.29,false);
  }
  // 灰绿色金属月台篷，弓形屋面以一系列独立的钢拱支撑。
  function vault(mat,x,y,z,halfWidth,rise,gauge,length) {
    const s=new THREE.Shape();
    s.moveTo(-halfWidth,0);
    s.absellipse(0,0,halfWidth,rise,Math.PI,0,true);
    s.lineTo(halfWidth-gauge,0);
    s.absellipse(0,0,halfWidth-gauge,rise-gauge,0,Math.PI,false);
    s.closePath();
    return slice(mat,s,x,y,z,length);
  }
  const roofX=4.19;
  box(stone,4.8,.96,-1.14,.17,1.28,2.58);
  box(cream,4.8,.44,-1.14,.19,.24,2.6);
  box(stone,roofX,.97,-2.36,1.28,1.3,.15);
  for(const x of [4.707,4.889]) {
    for(let i=0;i<4;i++) {
      const z=-2.09+i*.63;
      box(slate,x,1.04,z,.018,.85,.5);
      box(light,x,1.04,z,.021,.77,.419);
      box(iron,x,1.04,z,.022,.77,.022);
      box(iron,x,1.24,z,.023,.025,.45);
      box(cream,x,.594,z,.022,.055,.55);
    }
  }
  vault(copper,roofX,1.565,-1.1,.707,.477,.046,2.7);
  for(const x of [3.52,4.84]) {
    box(slate,x,1.55,-1.1,.092,.097,2.72);
    for(let i=0;i<4;i++) {
      const z=.19-i*.859;
      post(iron,x,.94,z,.027,1.24);
      post(slate,x,.423,z,.046,.2);
      post(brass,x,1.492,z,.054,.052);
      if(i<3) {
        box(slate,x,1.42,z-.115,.028,.024,.33).rotation.x=.76;
        box(slate,x,1.42,z-.743,.028,.024,.33).rotation.x=-.76;
      }
    }
  }
  for(let i=0;i<=6;i++) {
    vault(slate,roofX,1.565,.25-i*.45,.71,.493,.056,.036);
  }
  box(slate,roofX,2.058,-1.1,.083,.033,2.68);
  // 面向正前方的站钟和吊架
  box(iron,roofX,1.89,.286,.04,.25,.046);
  disc(iron,roofX,1.654,.311,.218,.085);
  disc(brass,roofX,1.654,.357,.198,.023);
  disc(cream,roofX,1.654,.372,.175,.016);
  for(let i=0;i<12;i++) {
    const a=Math.PI*i/6;
    box(iron,roofX+.145*Math.sin(a),1.654+.145*Math.cos(a),.383,.012,.027,.008).rotation.z=-a;
  }
  box(iron,roofX-.042,1.682,.389,.021,.12,.011).rotation.z=.96;
  box(iron,roofX+.047,1.703,.39,.017,.144,.011).rotation.z=-.76;
  disc(iron,roofX,1.654,.396,.019,.009);

  const railX=4.04;
  box(shadow,railX,.332,-.45,.8,.024,4.02);
  for(let i=0;i<25;i++) box(wood,railX,.35,-2.37+i*.16,.655,.028,.061);
  for(const dx of [-.204,.204]) {
    box(iron,railX+dx,.379,-.42,.036,.036,3.98);
    box(slate,railX+dx,.445,1.462,.07,.145,.105);
  }
  box(iron,railX,.531,1.455,.59,.087,.07);
  box(brass,railX,.535,1.495,.365,.054,.012);
  // 老式单节电车：落地窗门、腰线、车轮、圆顶、前后缓冲器与双灯。
  const cz=-.043;
  box(iron,railX,.515,cz,.56,.084,2.07);
  box(enamel,railX,.694,cz,.688,.305,2.21);
  box(cream,railX,.978,cz,.68,.317,2.195);
  box(brass,railX,.827,cz,.699,.033,2.217);
  box(slate,railX,1.14,cz,.735,.048,2.265);
  vault(slate,railX,1.155,cz,.356,.134,.12,2.232);
  for(const z of [-.74,.59]) box(copper,railX,1.302,z,.225,.049,.264);
  for(const side of [-1,1]) {
    const x=railX+.343*side;
    for(const z of [-.917,-.613,.55,.83]) {
      post(iron,railX+.218*side,.473,z,.083,.059).rotation.z=Math.PI/2;
    }
    for(let i=0;i<8;i++) {
      const z=cz+(i-3.5)*.268;
      const door=i===1 || i===6;
      box(door?slate:iron,x,door?.851:.98,z,.017,door?.512:.239,.227);
      box(i===0||i===7?glass:light,x+side*.011,.983,z,.012,.2,.193);
      if(door) box(enamel,x+side*.011,.746,z,.012,.214,.194);
    }
    const z=cz+1.1*side;
    box(enamel,railX,.981,z,.675,.268,.025);
    box(iron,railX,.573,z,.62,.056,.083);
    for(const dx of [-1,1]) {
      box(iron,railX+dx*.148,.985,z+side*.016,.259,.246,.02);
      box(glass,railX+dx*.148,.984,z+side*.03,.222,.211,.018);
      disc(brass,railX+dx*.228,.725,z+side*.02,.057,.046);
      disc(side===1?glow:light,railX+dx*.228,.725,z+side*.045,.041,.02);
    }
    disc(brass,railX,.738,z+side*.017,.054,.02);
    box(brass,railX,1.191,z+side*.021,.258,.081,.034);
    box(light,railX,1.191,z+side*.043,.218,.044,.01);
  }
  // 临海的一侧是候船站台
  box(brass,3.144,.325,-.44,.034,.009,3.98);
  for(const z of [-2.12,1.216]) {
    post(iron,3.211,.759,z,.02,.877,.031);
    post(slate,3.211,.405,z,.057,.17);
    post(brass,3.211,1.213,z,.08,.04,.053);
    post(glow,3.211,1.317,z,.077,.17,.056,8);
    post(iron,3.211,1.452,z,.009,.1,.115,8);
    post(brass,3.211,1.517,z,.017,.052);
  }
  for(let i=0;i<=4;i++) post(iron,3.182+i*.402,.49,1.55,.017,.34);
  for(const h of [.536,.658]) box(slate,3.986,h,1.55,1.64,.025,.027);
  return group;
}

// World space keeps the water horizontal even while the glass turns.
function makeOcean(scene, shell, renderer) {
  const T=THREE;
  const time={value:0}, boat={value:new T.Vector3()}, speed={value:0}, heading={value:0};
  const ripple={value:0}, dusk={value:0};
  const target=new T.WebGLRenderTarget(720,720,{depthBuffer:true});
  const reflected=new T.PerspectiveCamera();
  const shared={t:time,boat,speed,heading,ripple,dusk};
  const noise=`
    float hash(vec2 p) {
      vec3 p3=fract(vec3(p.xyx)*.1031);
      p3+=dot(p3,p3.yzx+33.33);
      return fract((p3.x+p3.y)*p3.z);
    }
    float noise(vec2 p){
      vec2 i=floor(p), f=fract(p);
      f=f*f*(3.-2.*f);
      return mix(mix(hash(i),hash(i+vec2(1.,0)),f.x),mix(hash(i+vec2(0,1.)),hash(i+1.),f.x),f.y);
    }
  `;
  const vertex=`
    varying vec3 w;
    varying vec3 loc;
    varying vec3 wn;
    void main(){
      loc=position;
      w=(modelMatrix*vec4(position,1.)).xyz;
      wn=normalize(mat3(modelMatrix)*normal);
      gl_Position=projectionMatrix*viewMatrix*vec4(w,1.);
    }`;

  // Back and front panes render separately so that the miniature stays clear.
  function pane(back) {
    const mat=new T.ShaderMaterial({
      uniforms:shared,vertexShader:vertex,side:back?T.BackSide:T.FrontSide,
      transparent:true,depthWrite:false,
      fragmentShader:`
      varying vec3 w,loc,wn;
      uniform float t,dusk,ripple;
      ${noise}
      void main(){
        vec3 v=normalize(cameraPosition-w);
        float grazing=pow(1.-abs(dot(v,wn)),3.);
        vec3 q=abs(loc);
        float edge=5.-min(max(q.x,q.y),max(q.z,min(q.x,q.y)));
        float salt=hash(gl_FragCoord.xy);
        float rim=1.-smoothstep(.004,.036,edge);
        float frost=exp(-edge*9.)*(.21+salt*.56);
        float bright=pow(.5+.5*cos(dot(w,vec3(1.,-.56,.2))*.76),8.);
        float sky=.5+.5*wn.y;
        float reflectivity=.009+.085*grazing+.065*bright+.045*sky;
        float waterLine=w.y-.013*sin(w.x*4.6+w.z*4.+t*1.9)-.016*sin(w.z*3.2+w.x*1.2-t*1.5);
        float depth=clamp(-waterLine*.2,0.,1.);
        float fringe=(1.-smoothstep(.006,.047,abs(waterLine)))*(.52+.38*salt);
        vec3 glass=mix(vec3(.76,.91,.97),vec3(1.),bright+.13);
        vec3 sea=mix(vec3(.052,.62,.63),vec3(.067,.302,.35),pow(depth,.65));
        sea*=.9+wn.x*.16-wn.z*.04;
        float stripe=w.x*.81-w.y*.38+w.z*.6;
        float beam=pow(noise(vec2(stripe*.77+t*.07,1.3)),2.)*.28+
                   noise(vec2(stripe*5.-t*.14,.7))*.089;
        sea+=vec3(.64,1.,.94)*beam*(1.-depth);
        float below=1.-smoothstep(-.01,.01,waterLine);
        float a=mix(reflectivity,${back?'1.':'.20+.13*depth+beam*.42'},below);
        vec3 c=mix(glass,sea,below);
        float light=clamp(frost+.83*rim+fringe,0.,1.);
        c=mix(c,vec3(.975,1.,.988),min(1.,light/(a+light+.001)));
        c*=mix(vec3(1.),vec3(.57,.73,.88),dusk);
        gl_FragColor=vec4(c,clamp(a+light,0.,1.));
      }`
    });
    const mesh=new T.Mesh(new T.BoxGeometry(10,10,10),mat);
    mesh.renderOrder=back?-8:12;
    shell.add(mesh);
    return mesh;
  }
  const back=pane(true),front=pane(false);
  const edges=new T.LineSegments(new T.EdgesGeometry(new T.BoxGeometry(10,10,10)),
    new T.LineBasicMaterial({color:0xf8ffff,transparent:true,opacity:.84,depthWrite:false}));
  shell.add(edges);
  edges.renderOrder=14;

  const surface=new T.Mesh(new T.PlaneGeometry(1,1,128,96),new T.ShaderMaterial({
    uniforms:{...shared,reflectedMap:{value:target.texture},project:{value:new T.Matrix4()},
      echoCenter:{value:new T.Vector2()},hasEcho:{value:false}},
    vertexShader:`
      uniform float t,ripple;
      varying vec3 w;
      void main(){
        w=(modelMatrix*vec4(position,1.)).xyz;
        w.y=.013*sin(w.x*4.6+w.z*4.+t*1.9)+.016*sin(w.z*3.2+w.x*1.2-t*1.5)
          +ripple*.055*sin(w.x*3.+t*5.)*cos(w.z*1.3);
        gl_Position=projectionMatrix*viewMatrix*vec4(w,1.);
      }`,
    fragmentShader:`
      uniform sampler2D reflectedMap;
      uniform mat4 project;
      uniform vec3 boat;
      uniform vec2 echoCenter;
      uniform bool hasEcho;
      uniform float speed,heading,t,ripple,dusk;
      varying vec3 w;
      ${noise}
      float chop(vec2 p){
        float a=noise(p*vec2(2.,4.)+vec2(t*.4,t*.64))-.5;
        float b=noise(p*vec2(6.,15.)+vec2(-t*.72,t*.86))-.5;
        float c=noise(p*vec2(17.,35.)-vec2(t*.3,t*.94))-.5;
        return a*.53+b*.34+c*.16;
      }
      void main(){
        vec2 p=w.xz;
        vec3 V=normalize(cameraPosition-w);
        vec2 n=vec2(chop(p),chop(p.yx+11.));
        vec3 N=normalize(vec3(n.x*.39,1.,n.y*.36));
        float fres=pow(1.-clamp(dot(V,N),0.,1.),3.);
        vec4 proj=project*vec4(w.x,0.,w.z,1.);
        vec2 st=proj.xy/proj.w*.5+.5;
        vec4 refl=texture2D(reflectedMap,st+n*vec2(.018,.09));
        vec3 color=mix(vec3(.064,.371,.414),vec3(.23,.617,.621),.52+.48*sin(p.y*.54+p.x*.32)+.5*n.x);
        color+=vec3(.021,.072,.04)*noise(p*.7);
        float nearEdge=smoothstep(1.95,4.8,abs(p.x))+.5*smoothstep(2.,4.9,-p.y);
        color*=1.-nearEdge*.18;
        color+=vec3(.21,.24,.22)*(n.x+n.y);
        color=mix(color,vec3(.82,.94,.97),fres*.48);
        vec3 reflection=pow(max(refl.rgb,vec3(.0)),vec3(.455));
        color=mix(color,reflection*vec3(.79,.93,.92),refl.a*(.37+.35*fres));
        vec3 sun=normalize(vec3(-.72,.53,-.62));
        float spec=pow(max(0.,dot(normalize(sun+V),N)),165.);
        color+=vec3(1.,.945,.78)*(spec*.66+.15*smoothstep(.27,.41,n.x));
        vec2 rel=p-boat.xz;
        vec2 dir=vec2(cos(heading),-sin(heading));
        vec2 local=vec2(dot(rel,dir),dot(rel,vec2(-dir.y,dir.x)));
        float radius=length(local*vec2(.58,1.));
        float wave=abs(radius-.41-.05*sin(6.*t+local.x*7.)-.13*n.x);
        float foam=(1.-smoothstep(.008,.058,wave))*(.62+.5*n.y);
        float wake=abs(abs(local.y)-.25+.32*local.x+.185*n.y);
        foam+=speed*smoothstep(.05,.42,-local.x)*(1.-smoothstep(.04,.21,wake))*(1.-smoothstep(.5,2.8,-local.x));
        color*=.69+.31*smoothstep(.18,.57,radius);
        foam+=.58*smoothstep(.285,.45,n.x+.07*sin(p.y*41.))*(.62+.3*sin(t*.94+p.x*1.68));
        // 无声时也能从水下白鲸正上方的两圈涟漪找到线索。
        if(hasEcho){
          float d=length(p-echoCenter)+.085*n.x;
          float phase=fract(t*.38+.29);
          for(int i=0;i<2;i++){
            float age=fract(phase+.5*float(i));
            float ring=abs(d-(.16+1.32*age));
            foam+=(1.-smoothstep(.012,.055,ring))*smoothstep(0.,.15,age)*(1.-smoothstep(.48,1.,age))*.9;
          }
        }
        color=mix(color,vec3(.97,1.,.99),min(1.,foam));
        color*=mix(vec3(1.),vec3(.34,.52,.76),dusk);
        gl_FragColor=vec4(color,.915);
      }`,
    transparent:true,depthWrite:true
  }));
  surface.rotation.x=-Math.PI/2;
  surface.renderOrder=-4;
  scene.add(surface);

  // Suspended specks make the water volume legible when the camera orbits.
  let seed=911;
  const rand=()=> (seed=seed*16807%2147483647)/2147483647;
  const particles=new T.BufferGeometry();
  particles.setAttribute('position',new T.Float32BufferAttribute(Array.from({length:262},()=>[rand()*8-4,-rand()*4.8,rand()*9.8-4.9]).flat(),3));
  const dust=new T.Points(particles,new T.ShaderMaterial({
    uniforms:{...shared,angle:{value:0}},transparent:true,depthWrite:false,
    vertexShader:`
      uniform float t,angle;
      varying float v;
      void main(){
        vec3 p=position;
        p.y=-mod(-p.y+t*.055,4.75);
        p.x+=.16*sin(t*.19+position.y);
        vec2 q=mat2(cos(angle),-sin(angle),sin(angle),cos(angle))*p.xy;
        v=1.-smoothstep(4.5,4.99,max(abs(q.x),abs(q.y)));
        gl_Position=projectionMatrix*modelViewMatrix*vec4(p,1.);
        gl_PointSize=1.+1.6*fract(position.x*854.377);
      }`,
    fragmentShader:`varying float v;void main(){
      gl_FragColor=vec4(.75,1.,.98,.6*v*(1.-smoothstep(.04,.5,length(gl_PointCoord-.5))));
    }`
  }));
  dust.renderOrder=-6;
  scene.add(dust);
  const waterShadow=new T.Mesh(new T.PlaneGeometry(1,1),new T.ShadowMaterial({opacity:.22,depthWrite:false}));
  waterShadow.receiveShadow=true;
  waterShadow.rotation.x=-Math.PI/2;
  waterShadow.position.y=.019;
  waterShadow.renderOrder=-3;
  scene.add(waterShadow);
  const uniforms=surface.material.uniforms;
  let last=-2;
  function update(camera,angle,model,seconds,velocity,surge,night,refresh,echo) {
    uniforms.hasEcho.value=!!echo;
    if(echo)uniforms.echoCenter.value.set(echo.x,echo.z);
    time.value=seconds; boat.value.copy(model.position);
    speed.value=velocity; heading.value=model.rotation.y; ripple.value=surge; dusk.value=night;
    const stretch=9.993/Math.max(Math.abs(Math.cos(angle)),Math.abs(Math.sin(angle)));
    surface.scale.set(stretch,9.998,1); waterShadow.scale.copy(surface.scale);
    dust.material.uniforms.angle.value=angle;
    if (refresh || seconds-last>.11) {
      last=seconds;
      reflected.position.copy(camera.position); reflected.position.y*=-1;
      reflected.lookAt(0,0,0); reflected.projectionMatrix.copy(camera.projectionMatrix);
      reflected.updateMatrixWorld();
      uniforms.project.value.multiplyMatrices(reflected.projectionMatrix,reflected.matrixWorldInverse);
      const layers=[front,back,edges,surface,dust,waterShadow];
      for (const obj of layers) obj.visible=false;
      renderer.setRenderTarget(target);
      renderer.clippingPlanes=[new T.Plane(new T.Vector3(0,1,0),-.012)];
      renderer.render(scene,reflected);
      renderer.clippingPlanes=[];
      renderer.setRenderTarget(null);
      for (const obj of layers) obj.visible=true;
    }
  }
  return {update};
}

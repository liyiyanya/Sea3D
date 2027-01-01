"""用 Blender 5 在后台生成首关模型。坐标统一为引擎中的右、上、远。
运行 blender -b --factory-startup --python harbor.py -- 输出目录
"""
import sys, os, math, random
from pathlib import Path
from math import sin, cos, pi, tau, sqrt
import bpy, bmesh
from mathutils import Vector, Euler
from mathutils.bvhtree import BVHTree

out = Path(sys.argv[sys.argv.index('--')+1])
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(62)
rand=rng.uniform
pick=rng.choice
V=Vector
ivory='fff1d7'
limestone='e2d5ba'
stone='b4ad99'
roof='347287'
iron='204359'
shadow='102f41'
wood='af6840'
teak='d9934a'
red='e95631'
orange='fc641c'
brass='d99f4e'
lamp='ffcb65'
glass='417589'
leaf=['63894f','91a655','42806a','49825d','9aaf66']
slate=['889697','787f7d','9b9c8c','bcb39c','c8bca7']
rocks=['427077','344e60','64837e','529087','739c8c']
white='fffcf3'
verts,faces,tones,smooth=[],[],[],[]
mat=bpy.data.materials.new("Harbor • vertex palette")
mat.use_nodes=True
color=mat.node_tree.nodes.new("ShaderNodeVertexColor")
color.layer_name='Paint'
mat.node_tree.links.new(color.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])

def mesh(points,polys,c,rounded=False):
    n=len(verts)
    verts.extend(points)
    for i,poly in enumerate(polys):
        faces.append(tuple(k+n for k in poly))
        tones.append(c if isinstance(c,str) else c[i%len(c)])
        smooth.append(rounded)
def bands(rows,c,rounded=False,caps=True):
    size=len(rows[0])
    end=size*(len(rows)-1)
    fs=[(k+j,k+(j+1)%size,k+size+(j+1)%size,k+size+j)
        for k in range(0,end,size) for j in range(size)]
    if caps: fs+=[list(reversed(range(size))),list(range(end,end+size))]
    mesh([p for row in rows for p in row],fs,c,rounded)
def box(pos,size,c,rot=(0,0,0)):
    a,b,d=(w*.5 for w in size)
    r=Euler(rot).to_matrix()
    bands([[V(pos)+r@V((x,y,z)) for x,z in ((-a,-d),(-a,d),(a,d),(a,-d))]
            for y in (-b,b)],c)
def beam(a,b,r,c,n=8,r2=None):
    u=(V(b)-V(a)).normalized()
    v=u.orthogonal().normalized()
    w=u.cross(v)
    bands([[V(o)+radius*(v*cos(t*tau/n)+w*sin(t*tau/n)) for t in range(n)]
           for o,radius in [(a,r),(b,r if r2 is None else r2)]],c)
def pole(x,y,z,r,h,c,n=12,top=None):
    beam((x,y,z),(x,y+h,z),r,c,n,top)
def hoop(o,axis,r,w,c,n=20,mark=None):
    u=V(axis).normalized()
    v=u.orthogonal().normalized()
    pts=[V(o)+r*(v*cos(i*tau/n)+u.cross(v)*sin(i*tau/n)) for i in range(n)]
    for i in range(n): beam(pts[i-1],pts[i],w,mark if mark and i%(n//4)==0 else c,6)
def blob(o,rad,c,rough=0,n=8,h=5,rot=(0,0,0)):
    r=Euler(rot).to_matrix()
    def pt(i,j):
        t=tau*j/n; b=pi*(i/h-.5)*.985
        x,y,z=rad
        return V(o)+r@V((x*cos(t)*cos(b),y*sin(b),z*sin(t)*cos(b)))*rand(1-rough,1+rough)
    bands([[pt(i,j) for j in range(n)] for i in range(h+1)],c,rough==0)
def finish(name,ao=True):
    # 每个活动件只输出一个网格。转为 Blender 的 Z 向上坐标。
    data=bpy.data.meshes.new(name)
    data.from_pydata([(-x,-z,y) for x,y,z in verts],[],faces)
    data.update()
    bm=bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    for poly,s in zip(data.polygons,smooth): poly.use_smooth=s
    data.update()
    colors=data.color_attributes.new(name='Paint',type='BYTE_COLOR',domain='CORNER')
    # 在局部空间烘焙短距离环境遮蔽，不把某个方向的日光写入贴图。
    shade=[1.0]*len(verts)
    if ao:
        tree=BVHTree.FromPolygons([v.co for v in data.vertices],faces)
        rays=[V((cos(i*2.4)*sqrt(1-y*y),sin(i*2.4)*sqrt(1-y*y),y))
              for i in range(18) for y in [(i+.5)/9-1]]
        for v in data.vertices:
            occ=0
            for d in rays:
                f=v.normal.dot(d)
                if f>.05:
                    hit=tree.ray_cast(v.co+v.normal*.004,d,.39)[3]
                    if hit is not None: occ+=f*(1-hit/.39)
            shade[v.index]=max(.51,1-occ*.098)
    for poly,tone in zip(data.polygons,tones):
        rgb=[int(tone[j:j+2],16)/255 for j in (0,2,4)]
        # 顶点透明度用作灯光、瓦顶和普通表面的标识。
        alpha=0 if tone==lamp else (.42 if tone==roof else 1)
        for j in poly.loop_indices:
            f=shade[data.loops[j].vertex_index] if alpha else 1
            colors.data[j].color_srgb=(*[x*f for x in rgb],alpha)
    data.materials.append(mat)
    obj=bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(obj)
    print(name,len(verts),len(faces))
    verts.clear(); faces.clear(); tones.clear(); smooth.clear()

def arch(x,y,z,rad,thick,depth,c,broken=False,steps=17,turn=False):
    def xyz(a,b,d):
        return (x+d,y+b,z+a) if turn else (x+a,y+b,z+d)
    for k in range(steps):
        if broken and abs(k-steps//2)<1: continue
        a=(k+.012)*pi/steps; b=(k+.988)*pi/steps
        outer=rad+thick*(1 if not broken else rand(.89,1.13))
        bands([[xyz(cos(t)*r,sin(t)*r,w) for t,r in [(a,rad),(a,outer),(b,outer),(b,rad)]]
               for w in (-depth*.5,depth*.5)],pick(c) if isinstance(c,list) else c)

def lantern(x,y,z,h=.42):
    pole(x,y,z,.023,h,iron,8)
    pole(x,y,z,.042,.075,brass)
    pole(x,y+h,z,.052,.03,iron)
    pole(x,y+h+.03,z,.043,.098,lamp,8,.051)
    pole(x,y+h+.128,z,.072,.062,iron,10,.008)

def shrub(x,y,z,s):
    for _ in range(5):
        blob((x+rand(-1,1)*s,y+rand(0,.65)*s,z+rand(-.6,.6)*s),
             (s*.74,s*.7,s*.81),pick(leaf),.15,6,4)
    for _ in range(6):
        blob((x+rand(-1,1)*s,y+rand(.4,1)*s,z-s*.77),(.024,.027,.023),
             pick([ivory,'ffd25e','f7956d']),.1,5,3)
def cypress(x,y,z,h):
    pole(x,y,z,.035,h*.45,wood)
    for j in range(3):
        blob((x,y+h*(.36+j*.19),z),(h*(.138-.022*j),h*.33,h*(.13-.021*j)),
             ['386951','538350','7d9e54'][j],.09,7,4)

def canopy(x,y,z,w,d):
    # 青绿色卷顶，弧面由连续铜皮、檐口和等间距屋脊构成。
    def pt(i,sz,t):
        a=(i/18-.5)*pi
        return (x+sin(a)*w*.5*sz,y+cos(a)*w*.37*sz,z+t)
    for i in range(18):
        bands([[pt(i,1,t),pt(i+1,1,t),pt(i+1,.91,t),pt(i,.91,t)]
              for t in (-d/2,d/2)],roof)
    for j in range(5):
        t=d*(j/4-.5)
        for i in range(18):
            beam(pt(i,1,t),pt(i+1,1,t),.014 if j in (0,4) else .008,brass if j==0 else iron,5)
    for s in (-1,1):
        box((x+s*w*.5,y,z),(.064,.052,d+.04),iron)

def life(x,y,z,r):
    hoop((x,y,z),(0,0,1),r,r*.235,red,20,white)
    hoop((x,y,z),(0,0,1),r*1.29,r*.04,wood,20)

# 右舷小车站
x,z=2.43,-1.3
box((x,.012,z),(.94,.185,1.84),stone)
for i in range(16):
    box((x,.12,z+(i-7.5)*.114),(.96,.048,.109),pick(['cf945e','d59e69','e2b480']))
for i in (-1,1):
    for j in (-1,0,1):
        a=x+i*.422; b=z+j*.838
        pole(a,-.35,b,.06,.6,wood)
        for h in (.042,.19):pole(a,h,b,.068,.026,iron)
    for j in (-1,1):
        a=x+i*.336;b=z+.19+j*.524
        pole(a,.14,b,.046,.73,ivory,10)
        for h in (.15,.78):box((a,h,b),(.14,.086,.14),limestone)
    box((x+.336*i,.869,z+.19),(.11,.09,1.22),teak)
    arch(x+.336*i,.476,z+.19,.46,.053,.07,ivory,False,15,True)
box((x,.51,z+.708),(.7,.72,.08),ivory)
box((x,.5,z+.652),(.55,.43,.042),wood)
box((x,.52,z+.624),(.46,.31,.027),lamp)
for i in range(4):box((x-.207+i*.138,.52,z+.602),(.018,.34,.02),iron)
canopy(x,.902,z+.19,.94,1.35)
for i in (-1,1):beam((x,.902,z-.41),(x+i*.38,.91,z-.41),.024,wood)
pole(x,.728,z-.395,.053,.12,lamp)
pole(x,.836,z-.395,.087,.066,brass,8,.01)
life(2.74,.435,-1.738,.104)
lantern(2.8,.14,-2.055,.35)
for i in range(3):box((2.32,.19+i*.042,-.68),(.41,.04,.19),teak)
finish("Station")

# 车站旅客
pole(0,0,0,.078,.172,'e89a27',10,.05)
blob((0,.212,0),(.056,.066,.056),'d88a5e')
pole(0,.25,0,.092,.018,teak)
pole(0,.267,0,.056,.04,'f3be6d')
for i in (-1,1):
    beam((i*.04,.155,0),(i*.101,.09,-.01),.023,'ffc83a')
    pole(.03*i,-.061,0,.022,.09,iron)
finish("Traveller",False)

# 灯塔和礁石
x,z=-1.78,2.08
for i in range(27):
    t=i*2.4;rad=rand(.34,.76)
    blob((x+rad*cos(t),rand(-.25,.14),z+rad*sin(t)),(.29,rand(.24,.54),.24),pick(slate),.19)
pole(x,-1.28,z,.53,1.68,stone,12,.57)
for y,r,h,t,c in [(.39,.61,.075,.61,ivory),(.465,.422,.1,.41,limestone),(.565,.352,.758,.269,ivory),
    (1.323,.269,.27,.239,'d65a44'),(1.593,.239,.41,.197,ivory),(2.003,.198,.112,.32,stone),
    (2.115,.339,.062,.339,ivory),(2.177,.335,.026,.335,iron),(2.203,.189,.286,.189,lamp),
    (2.489,.25,.042,.25,iron),(2.531,.249,.194,.04,brass),(2.725,.027,.14,.018,iron)]:
    pole(x,y,z,r,h,c,24,t)
blob((x,2.83,z),(.05,.049,.05),brass)
for i in range(16):
    t=tau*i/16
    pole(x+.302*cos(t),2.188,z+.302*sin(t),.009,.133,iron,6)
    if not i%2:pole(x+.189*cos(t),2.19,z+.189*sin(t),.015,.3,iron,6)
for h in (2.241,2.32):hoop((x,h,z),(0,1,0),.307,.012,iron,24)
for y,r in [(.96,.307),(1.75,.224)]:
    for i in range(4):
        t=tau*i/4
        box((x+r*sin(t),y,z+r*cos(t)),(.082,.169,.029),iron,(0,t,0))
        box((x+(r+.02)*sin(t),y,z+(r+.02)*cos(t)),(.042,.11,.011),lamp,(0,t,0))
box((x,.68,z-.341),(.2,.37,.066),wood)
for i in range(6):
    box((x,.422-i*.075,z-.54-i*.113),(.53,.09,.14),limestone)
shrub(-2.21,.39,1.84,.19)
cypress(-2.44,.16,2.39,.79)
finish("Beacon")

# 桥洞随海港转动，两岸地标保持竖直，便于辨认目的地。
arch(0,.205,1.17,.79,.24,.43,[limestone,'eee1cb','c2b499','cfbca7'],True,13)
for side in (-1,1):
    for i in range(6):
        box((side*.916,.076-i*.245,1.17),(.285,.237,.422),pick([stone,limestone]))
    box((side*.92,.21,1.17),(.366,.052,.48),ivory)
    box((side*1.24,.507,1.17),(.512,.103,.486),limestone)
    for x in (1.076,1.43):pole(side*x,.55,1.17,.031,.25,brass)
    beam((side*1.076,.8,1.17),(side*1.43,.8,1.17),.018,iron)
    lantern(side*1.44,.56,1.17,.24)
finish('Bridge')

def house(x,y,z,w,h,d):
    box((x,y+h/2,z),(w,h,d),pick([ivory,white,limestone]))
    box((x,y+.075,z),(w+.02,.15,d+.03),stone)
    box((x,y+h-.022,z),(w+.052,.059,d+.046),ivory)
    canopy(x,y+h,z,w+.094,d+.11)
    # 山墙藏在弧形屋顶之内，避免石拱从瓦片上方露出。
    bands([[(x+.5*w*cos(j*pi/15),y+h+.343*w*sin(j*pi/15),z+s*d*.49)
            for j in range(16)] for s in (-1,1)],ivory)
    pole(x+w*.277,y+h+.021,z+.124,.047,.326,limestone,8)
    pole(x+w*.277,y+h+.347,z+.124,.065,.047,iron,8)
    # 拱顶门窗和百叶
    for k in (-1,1):
        a=x+w*.219*k; b=z-d/2
        box((a,y+.184,b-.014),(.152,.369,.033),wood if k==1 else iron)
        box((a,y+.237,b-.036),(.094,.188,.016),lamp)
        box((a,y+.245,b-.049),(.014,.198,.015),wood)
        box((a,y+.25,b-.051),(.115,.014,.016),wood)
        box((x-w/2,y+.31,z+d*.219*k),(.046,.241,.147),iron)
        box((x-w/2-.024,y+.31,z+d*.219*k),(.011,.194,.099),lamp)
        box((x-w/2-.024,y+.177,z+d*.219*k),(.092,.024,.195),limestone)
        if h>.74:
            box((a,y+h-.19,b-.011),(.14,.207,.04),iron)
            box((a,y+h-.19,b-.035),(.085,.166,.015),lamp)
    box((x+.22*w,y+.042,z-d/2-.096),(.244,.084,.18),limestone)

for k in range(36):
    x=rand(1.14,2.63);z=rand(.85,2.62)
    blob((x,-.33,z),(.302,rand(.42,1.04),.33),pick(slate),.14)
for x,y,z,w,h,d in [(2.38,1.164,2.47,.792,.91,.697),(1.49,.809,2.33,.632,.696,.684),
                     (2.31,.567,1.36,.755,.592,.656),(.788,.423,2.56,.482,.514,.551)]:
    box((x,y*.5-.355,z),(w+.139,y+.71,d+.199),stone)
    box((x,y-.055,z),(w+.167,.11,d+.243),ivory)
    house(x,y,z,w,h,d)
for i in range(10):
    box((1.61,.034+i*.082,.53+i*.134),(.418,.11,.169),pick([limestone,'cdbeaa']))
for x,y,z,h in [(2.756,.49,1.622,1.24),(1.887,.92,2.21,1.21),(1.094,.27,1.85,.87),
                (2.595,.35,.794,.596),(.395,.133,2.62,.746)]:
    cypress(x,y,z,h)
    shrub(x,y,z,.134)
for x,y,z in [(1.88,.533,1.05),(2.28,.346,.796),(.916,.57,2.213),
              (1.443,.792,1.866),(2.046,1.23,2.009)]:
    shrub(x,y,z,.159)
lantern(1.807,.344,.76,.362)
finish("Village")

# 可升降的青铜闸
for s in (-1,1):
    box((.694*s,0,0),(.119,1.05,.177),iron)
    for j in (-1,1):
        box((.69*s,.43*j,0),(.169,.078,.225),brass)
    box((0,s*.393,0),(1.31,.113,.117),iron)
for i in range(-5,6):
    box((i*.115,0,0),(.081,.697,.037),roof)
hoop((0,0,-.084),(0,0,1),.228,.022,brass)
for i in range(8):
    a=tau*i/8
    beam((0,0,-.086),(.295*cos(a),.295*sin(a),-.086),.017,brass)
beam((0,0,-.071),(0,0,-.126),.066,lamp)
finish('Gate')

# 沉没的阶梯和古港
arch(.08,-2.19,.079,.704,.264,.58,rocks,True,17)
for side in (-1,1):
    for i in range(3):
        box((.08+side*.857,-2.27-i*.23,.079),(.312,.22,.615),pick(rocks))
    box((.08+side*.845,-2.19,.079),(.422,.122,.716),'709995')
for i in range(14):
    box((1.528,-2.922+.169*i,-1.24+.205*i),(.69,.215,.22),pick(rocks))
    if i%3==0:
        pole(1.855,-2.849+.169*i,-1.288+.205*i,.065,.334,'498282')
for i in range(92):
    x=rand(-2.69,2.69);z=rand(-2.62,2.62)
    r=rand(.144,.36)
    blob((x,-2.789,z),(r,rand(.14,.579),r*.918),pick(rocks),.24,6,4)
    if i%4==0:
        for j in range(6):
            a=rand(-.4,.4);h=rand(.24,.86)
            blob((x+rand(-.151,.15),-2.603+h*.5,z),(h*.091,h*.55,h*.027),
                 pick(['439690','63b8a0','238583','509a78']),.08,6,4,(0,0,a))
for i in range(14):
    x=rand(-.013,1.396);y=rand(-1.8,-1.254);z=rand(-2.66,-1.593)
    blob((x,y,z),(.061,.029,.022),'9ddad2',0,6,3)
    beam((x-.089,y,z),(x-.044,y,z),.029,'81c8c2',4,.007)
finish('Reef')

# 橘红色救援艇，船艏沿 X 轴。船舷前高后低。
def hull(y,scale):
    return [(x*scale,y+max(x-.22,0)**2*.59,z*s*scale)
            for s in (1,-1) for x,z in (outline if s==1 else outline[::-1])]
outline=[(-.549,.116),(-.501,.192),(-.321,.226),(.093,.228),(.282,.195),(.461,.121),(.564,.025)]
for a,b,h,r,c in [(-.205,.77,-.091,.931,iron),(-.091,.931,.066,1,orange),
                  (.066,1,.103,1.026,ivory),(.104,1.016,.138,1.013,red)]:
    bands([hull(a,b),hull(h,r)],c)
bands([hull(.14,.925),hull(.146,.925)],teak)
box((-.013,.207,0),(.459,.142,.344),white)
box((-.013,.35,0),(.431,.164,.319),iron)
for s in (-1,1):
    for a in (-.224,-.044,.201):
        box((a,.353,.16*s),(.025,.175,.028),ivory)
    box((.203,.353,0),(.033,.175,.021),ivory)
    for a in (-.34,.32):
        hoop((a,.018,.221*s),(0,0,1),.078,.021,shadow,16)
        beam((a,.17,.177*s),(a,.087,.221*s),.008,limestone)
    life(-.115,.213,.184*s,.063)
    for a,b in [((.258,.137,s*.173),(.258,.244,s*.173)),((.258,.244,s*.173),(.503,.254,s*.05)),
                ((.503,.254,s*.05),(.503,.174,s*.05)),((.503,.254,s*.05),(.543,.272,0))]:
        beam(a,b,.008,ivory)
box((-.018,.445,0),(.506,.043,.412),white)
pole(-.34,.145,0,.069,.37,iron)
pole(-.34,.45,0,.075,.044,red)
pole(-.34,.52,0,.081,.021,shadow)
pole(.026,.464,0,.047,.069,lamp)
pole(-.127,.466,0,.012,.3,iron)
box((-.193,.708,0),(.127,.076,.012),red)
finish("Launch")

# 白鲸。前额、狭窄的尾柄和左右水平尾叶连成渐变的轮廓。
pearl='f9f8f2'
profile=[(-.951,-.01,.028,.046),(-.903,-.012,.085,.137),(-.813,.021,.122,.182),
         (-.739,.089,.188,.216),(-.636,.095,.249,.259),(-.482,.067,.289,.293),
         (-.319,.039,.281,.28),(-.155,.029,.249,.26),(.041,-.009,.224,.212),
         (.215,-.046,.166,.146),(.461,-.062,.114,.091),(.627,-.038,.079,.074),
         (.742,.009,.049,.064),(.849,.031,.021,.025)]
bands([[(x,y+ry*cos(t*tau/26),rz*sin(t*tau/26)) for t in range(26)]
       for x,y,ry,rz in profile],pearl,True)
for s in (-1,1):
    def fin(rows):
        bands([[(a+b*cos(t*tau/14),h+r*sin(t*tau/14),z*s) for t in range(14)]
               for a,b,h,r,z in rows],pearl,True)
    fin([(.762,.164,.029,.035,.017),(.803,.171,.03,.042,.125),
         (.884,.143,.043,.028,.246),(.98,.08,.073,.014,.347),(1.039,.011,.114,.006,.405)])
    fin([(-.343,.107,-.103,.061,.171),(-.29,.134,-.149,.052,.263),
         (-.202,.128,-.221,.046,.36),(-.119,.085,-.271,.028,.426),(-.054,.014,-.302,.009,.466)])
    blob((-.636,.06,s*.256),(.037,.041,.026),shadow,0,12,8)
    blob((-.647,.072,s*.273),(.011,.012,.009),white)
    smile=[(-.948,-.03,.044),(-.905,-.045,.129),(-.821,-.043,.164),(-.745,-.018,.187)]
    for a,b in zip(smile,smile[1:]):
        beam((a[0],a[1],a[2]*s),(b[0],b[1],b[2]*s),.006,'758997')
finish("Beluga",False)


# 先导出，避免 FBX 的 ApplicationNativeFile 记录作者的本机路径。
bpy.ops.export_scene.fbx(filepath=str(out/'Harbor.fbx'),object_types={'MESH'},
    use_selection=False,bake_anim=False,bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
    colors_type='SRGB',add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Harbor.blend'))

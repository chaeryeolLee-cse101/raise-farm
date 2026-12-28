"""Original hand-bound knapping bench & mallet. Blender 4.5, background, -- output_directory."""
import math,random,sys
from pathlib import Path
from math import sin,cos,pi
import bpy
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

out=Path(sys.argv[sys.argv.index("--")+1])
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(5391)
Z=V((0,0,1));X=V((1,0,0));Y=V((0,1,0))
families=dict(Wood=1.72,Reed=3.4,Stone=3.2,Cloth=4.5)
oak=0x8c572e
elm=0xad7549
flax=0xd2a265
slate=0x6d7372
hide=0x7f4129
parts=[]

def part(fam,tone,axis,b=0,turn=None):
    o=bpy.context.object
    if turn is not None:
        o.rotation_mode='QUATERNION';o.rotation_quaternion=turn
    if b:
        mod=o.modifiers.new('Hand dressed','BEVEL')
        mod.width=b;mod.segments=2;mod.harden_normals=True
    parts.append((o,fam,tone,V(axis).normalized(),random.random(),random.random()))
    return o

def post(a,b,r,c=oak,kind='Wood',tip=None,n=12):
    a,b=V(a),V(b);axis=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=tip if tip else r,depth=axis.length,location=(a+b)*.5)
    return part(kind,c,axis,min(.007,r*.14,axis.length*.1),axis.to_track_quat('Z','Y'))

def beam(p,size,c=oak,angle=0,bevel=.009,fam='Wood',axis=None):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p,rotation=(0,0,angle))
    o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    i=max(range(3),key=lambda i:size[i])
    return part(fam,c,o.rotation_euler.to_matrix() @ (axis or [X,Y,Z][i]),bevel)

def stone(p,r,c,angle=0,d=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=d,radius=1,location=p,rotation=(0,.055,angle))
    o=bpy.context.object
    for v in o.data.vertices:
        v.co*=random.uniform(.92,1.06)
        v.co.z=max(-.84,min(.83,v.co.z*1.25))
    o.scale=r
    return part('Stone',c,X)

def wrap(p,rad,thick,c=flax,tilt=0,kind='Reed',n=20):
    bpy.ops.mesh.primitive_torus_add(major_segments=n,minor_segments=6,major_radius=rad,minor_radius=thick,location=p,rotation=(tilt,0,0))
    return part(kind,c,Z)

def bake(title):
    dg=bpy.context.evaluated_depsgraph_get()
    buckets={};verts=[];faces=[]
    for o,fam,tint,axis,u,v in parts:
        ev=o.evaluated_get(dg);mesh=ev.to_mesh()
        pts=[ev.matrix_world @ v.co for v in mesh.vertices]
        start=len(verts)
        vs,fs,spec=buckets.setdefault(fam,([],[],[]))
        offset=len(vs);vs.extend(pts);verts.extend(pts)
        for face in mesh.polygons:
            fs.append([offset+i for i in face.vertices])
            faces.append([start+i for i in face.vertices])
            spec.append((tint,axis,u,v))
        ev.to_mesh_clear()
    tree=BVHTree.FromPolygons(verts,faces)
    bpy.ops.object.select_all(action='DESELECT')
    for fam,(coords,polys,specs) in buckets.items():
        name=f'RF_{fam}_{title}'
        m=bpy.data.meshes.new(name)
        m.from_pydata(coords,[],polys);m.update()
        uv=m.uv_layers.new(name='Grain')
        col=m.color_attributes.new(name='Pigment',type='BYTE_COLOR',domain='CORNER')
        uv=m.uv_layers['Grain']
        occlusion=[]
        for v in m.vertices:
            p=v.co;normal=v.normal.normalized()
            t=normal.orthogonal().normalized()
            b=t.cross(normal)
            shade=.86 if title=='KnappingBench' and p.z<.045 else 1.
            for k in range(7):
                phi=2.4*k;z=.19+.108*k
                r=(t*cos(phi)+b*sin(phi))*math.sqrt(1-z*z)+normal*z
                dist=tree.ray_cast(p+normal*.0015,r,.18)[-1]
                if dist is not None:shade-=.055*(1-dist/.18)
            occlusion.append(shade)
        for face,(tint,axis,u0,v0) in zip(m.polygons,specs):
            n=face.normal;u=n.cross(axis)
            if u.length<.19:u=n.orthogonal()
            u.normalize();v=u.cross(n).normalized()
            scale=families[fam]
            for k in face.loop_indices:
                i=m.loops[k].vertex_index;p=coords[i]
                uv.data[k].uv=(p.dot(u)*scale+u0,p.dot(v)*scale+v0)
                col.data[k].color_srgb=tuple(((tint>>s)&255)*occlusion[i]/255 for s in (16,8,0))+(1,)
        if m.validate(verbose=True):raise ValueError('Invalid geometry in '+name)
        m.update(calc_edges=True)
        obj=bpy.data.objects.new(name,m)
        bpy.context.collection.objects.link(obj)
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/('RF_Wood_'+title+'.fbx')),use_selection=True,
        object_types={'MESH'},bake_anim=False,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,use_triangles=True,
        colors_type='SRGB',use_custom_props=False,path_mode='STRIP')
    print(title,len(verts),'vertices',len(faces),'faces')
    parts.clear()

# trestles flecked with pegs and a long stretch rail
for side in [-1,1]:
    x=side*.52
    beam((x,0,.706),(.142,.77,.106),0x724228)
    beam((x,0,.268),(.08,.695,.077),0x87552f)
    for edge in [-1,1]:
        y=edge*.247
        post((x*1.1,y*1.19,-.032),(x,y,.728),.082,0x80502f,tip=.071,n=9)
        post((x-side*.01,y,.316),(x*.27,y,.717),.039,0x996438,tip=.031,n=8)
        for i in range(4):
            wrap((x*1.019,y*1.041,.591+i*.016),.074,.0092,[flax,0xb28650][i%2],-.063*edge)
        post((x-.04,y*1.3,.591),(x+.04,y*1.32,.649),.009,0xbd8a48,'Reed',n=6)
        post((x,y*1.38,.71),(x,y*1.595,.71),.02,elm,n=10)
beam((0,0,.314),(1.256,.11,.12),0x663d24)
for i in range(3):
    y=(i-1)*.239
    beam((.012*(i%2),y,.809),(1.515+.034*sin(i*2),.232,.105),[0x98643d,0xb88350,0x945f38][i],.004*cos(i),.012)
    for x in [-.535,.535]:
        post((x,y,.855),(x,y,.865),.017,0x61391f,n=9)
        post((x,y,.861),(x,y,.867),.008,0xbf8a54,n=7)
# lower rack with spare rough shafts
for i in range(4):
    y=.088+i*.058
    post((-.787,y,.334),(.72+.07*sin(i),y,.334),.026,[elm,oak][i%2],tip=.019,n=9)
# chipped stone anvil, hide mat, partly bound shaft
beam((-.026,-.05,.866),(.777,.456,.014),hide,-.047,.006,'Cloth')
stone((0,-.057,.906),(.323,.189,.053),0x727371,-.25,3)
post((-.61,-.102,.969),(.424,-.042,.969),.022,0xc48c4f,tip=.018,n=12)
for k in range(7):
    x=.242+.012*k
    bpy.ops.mesh.primitive_torus_add(major_segments=12,minor_segments=5,major_radius=.021,minor_radius=.007,location=(x,-.053,.969),rotation=(0,pi/2,0))
    part('Reed',0xe6b06b,X)
stone((.386,-.047,.971),(.106,.049,.019),0x525155,.13)
for side in [-1,1]:
    x=.49*side if side<0 else .364
    y=-.099 if side<0 else -.042
    beam((x,y,.906),(.066,.149,.089),oak,.08,.009)
# coil, awl, shavings and spare flint
for k in range(4):
    wrap((-.551,.159,.874+.022*k),.105-k*.005,.012,flax if k!=1 else 0xc18d48,.026*k)
post((-.56,.053,.878),(-.315,.19,.875),.009,flax,'Reed',n=6)
for k in range(3):
    stone((.603-.12*k,.182+.02*cos(k),.895),(.075,.088,.038),[0x65706e,0x454b52,0x9b907b][k],k*.9)
post((-.286,.246,.885),(.027,.226,.885),.024,0x693d22,tip=.016)
post((.023,.226,.885),(.227,.212,.871),.016,slate,'Stone',tip=.002)
for i in range(16):
    x=random.uniform(.418,.662);y=random.uniform(-.296,-.126)
    beam((x,y,.866),(.029+random.random()*.045,.009,.006),random.choice([0xe9b771,0xd5954e,0xbf8143]),i,.002)
bake('KnappingBench')

# Barreled stone hammer. Root is the right hand's grip, local up points to the head.
post((0,0,-.132),(0,0,.354),.026,oak,tip=.021,n=14)
post((0,0,-.136),(0,0,-.113),.031,elm,n=12)
for i in range(12):
    wrap((0,0,-.097+.015*i),.025,.0085,[0x723a24,0x935334][i%2],-.1,'Cloth',14)
stone((0,0,.305),(.062,.134,.072),0x616364,0,3)
for i in range(5):wrap((0,.017*(i-2),.305),.065,.010,flax if i%2 else 0xab7338,pi/2)
for i in range(6):wrap((0,0,.171+.013*i),.025,.007,0xc29350)
for s in [-1,1]:
    post((s*.026,0,.189),(s*.059,-.031,.29),.01,flax,'Reed',n=7)
bake('StoneMallet')

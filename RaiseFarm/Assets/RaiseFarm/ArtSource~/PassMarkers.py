"""Bake a set of low-poly carved waymarks. Run in a clean Blender background process."""
import bpy, sys, struct, math, random
from mathutils import Vector
from pathlib import Path
from math import pi, sin, cos
dest=Path(sys.argv[sys.argv.index("--")+1])
dest.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(675)
palette=[0xbd3922,0x168383,0xd6851f,0x484677]
def rgb(col):return [(col>>s)&255 for s in (16,8,0)]
def rod(a,b,r,colour,tip=None,emit=0,sides=14):
    a,b=Vector(a),Vector(b)
    bpy.ops.mesh.primitive_cone_add(vertices=sides,radius1=r,radius2=r if tip is None else tip,depth=(a-b).length,location=(a+b)/2)
    ob=bpy.context.object
    ob.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    ob['pigment']=colour
    ob['lit']=emit
    bevel=ob.modifiers.new('Carved edges','BEVEL')
    bevel.width=min(.013,r*.16,(a-b).length*.16)
    bevel.segments=1
    return ob
def upright(x,y,z,h,r,c,tip=None,light=0):
    return rod((x,y,z),(x,y,z+h),r,c,tip,light)
wood=0x67402a
rope=0xc99a5c
brass=0xbc8840
iron=0x473d3b
ivory=0xffe0a0
for index,tint in enumerate(palette):
    start=set(bpy.context.scene.objects)
    for k in range(4):
        stone=upright(0,0,.109*k-.05,.15,.36-.04*k,(0x6d6455,0x948871,0x7a7164,0xa68d69)[k],.318-.039*k)
        stone.rotation_euler.z=k*.86
    upright(0,0,.28,3.98,.12,wood,.085)
    upright(0,0,4.22,.39,.13,brass,.001)
    rod((-.25,0,4),(1.33,0,4),.063,wood,.05)
    rod((0,.065,3.44),(.56,.065,4),.043,wood)
    for h in [.51,.565,1.32,1.38,2.82,3.89,3.95,4.06,4.12]:
        upright(0,0,h,.046,.124 if h<2 else .11,rope if h!=2.82 else brass)
    for x in [.22,.66,1.10]:
        rod((x,0,3.88),(x,0,4.08),.033,rope)
    for k in range(4):
        for i in range(2):
            # lashing wrapped around both the cross-arm and the vertical timber
            s=2*i-1
            rod((-.16,-.101,4-.08*s+k*.016),(.14,-.1,4+.08*s+k*.016),.012,rope,sides=7)
    for end in [-.247,1.308]:
        rod((end-.034,0,4),(end+.046,0,4),.079,brass)
    for x,z in [(1.268,3.64),(-.212,3.72)]:
        rod((x,0,4),(x,-.01,z),.011,rope)
        upright(x,-.01,z-.045,.06,.033,brass)
        upright(x,-.01,z-.241,.195,.048,tint,.018)
        for k in range(6):
            a=k*pi/3
            rod((x+.038*cos(a),.038*sin(a)-.01,z-.243+random.uniform(-.04,.03)),(x,-.01,z-.052),.007,rope if k%3==0 else tint,sides=5)
    # hooded oil lantern on the outer face
    rod((0,0,1.78),(0,-.39,1.78),.053,iron)
    for z,r,h,c,t in [(1.69,.16,.11,iron,.21),(1.8,.163,.39,0xff9c32,.16),(2.19,.235,.17,iron,.066),(2.36,.06,.068,brass,.017)]:
        upright(0,-.34,z,h,r,c,t,0.62 if z==1.8 else 0)
    for k in range(6):
        a=k*pi/3
        upright(.169*cos(a),-.34+.169*sin(a),1.795,.41,.013,iron)
    for h in (1.78,1.815,2.156,2.19):
        upright(0,-.34,h,.019,.182,brass if h in (1.815,2.156) else iron)
    # Bias cut and a reinforced split hem. Normal smoothing follows the warp of the cloth.
    n,m=36,36
    vs=[];fs=[]
    for j in range(m+1):
        for i in range(n+1):
            u,v=i/n,j/m
            wave=.05*sin(u*10+v*4)+.017*sin(u*19-v*3.1)+.008*sin(32*u+v*7)
            hem=abs(u-.5)*2
            vs.append((.164+u*.98+.088*v*sin(v*7),-.077+wave*(.56+v)+.19*v**2,
                       3.95-v*1.75+v**6*.37*(1-hem)+.026*(v+.3)*sin(u*8+2*v)))
            if i and j:
                t=j*(n+1)+i
                fs.append((t-1,t,t-n-1,t-n-2))
    mesh=bpy.data.meshes.new('Forked silk')
    mesh.from_pydata(vs,[],fs)
    cloth=bpy.data.objects.new('Gate cloth',mesh)
    bpy.context.collection.objects.link(cloth)
    for poly in mesh.polygons:poly.use_smooth=True
    cloth['pigment']=tint
    for obj in set(bpy.context.scene.objects)-start:
        c=obj['pigment']
        key='Dye %06x'%c
        mat=bpy.data.materials.get(key) or bpy.data.materials.new(key)
        mat.use_nodes=True
        shader=next(s for s in mat.node_tree.nodes if s.type=='BSDF_PRINCIPLED')
        shader.inputs['Base Color'].default_value=[(x/255)**2.2 for x in rgb(c)]+[1]
        obj.data.materials.append(mat)
    bpy.context.view_layer.update()
    graph=bpy.context.evaluated_depsgraph_get()
    with (dest/('Banner%d.bin'%index)).open('wb') as out:
        for obj in sorted(set(bpy.context.scene.objects)-start,key=lambda o:o.name):
            ev=obj.evaluated_get(graph)
            mesh=ev.data
            mesh.calc_loop_triangles()
            for tri in mesh.loop_triangles:
                colour=obj['pigment']
                for vid in reversed(tri.vertices):
                    v=ev.matrix_world@mesh.vertices[vid].co
                    flutter=max(0,3.93-v.z)*.61 if obj==cloth else 0.
                    uv=(vid%(n+1)/n,vid//(n+1)/m) if obj==cloth else (-1.,-1.)
                    normal=ev.matrix_world.to_3x3()@(mesh.vertices[vid].normal if obj==cloth else tri.normal)
                    out.write(struct.pack('<fffBBBfffffff',v.x,v.z,v.y,*rgb(colour),flutter,obj.get('lit',0.),*uv,normal.x,normal.z,normal.y))
    for obj in set(bpy.context.scene.objects)-start:obj.location.x+=index*2.45
bpy.ops.wm.save_as_mainfile(filepath=str(dest/'Waymarks.blend'))

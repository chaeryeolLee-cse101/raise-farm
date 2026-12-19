"""Build Raise Farm's HearthWatch art in Blender 4.5. Run with --background --factory-startup --python build.py -- <output-folder>."""
import bpy, bmesh, sys, struct, os, math, random, time
from math import sin,cos,pi,sqrt,tau
from mathutils import Vector as V,Quaternion as Q
from mathutils.bvhtree import BVHTree
import numpy as np
from pathlib import Path
if not bpy.app.background or '--factory-startup' not in sys.argv or '--' not in sys.argv:
    raise SystemExit("Run in a separate factory-startup Blender background process and choose an output directory.")
out=Path(sys.argv[-1]); out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
r=random.Random(429);U=r.uniform;R=r.random
start=time.time()
def tex():
    # Periodic fractal noise. Channels share a single tile across every prop.
    rng=np.random.default_rng(502)
    N=1024
    y,x=np.mgrid[:N,:N].astype('f')/N
    def noise(w,h,x=x,y=y):
        a=rng.normal(.0,1,(h,w)).astype('f')
        u=x*w;v=y*h
        i=np.floor(u).astype('i');j=np.floor(v).astype('i')
        u-=i;v-=j
        u=u*u*(3-2*u);v=v*v*(3-2*v)
        return (a[j%h,i%w]*(1-u)+a[j%h,(i+1)%w]*u)*(1-v)+(a[(j+1)%h,i%w]*(1-u)+a[(j+1)%h,(i+1)%w]*u)*v
    pat=sum(noise(i,i)*k for i,k in [(4,.38),(13,.38),(35,.33),(66,.23),(160,.3),(340,.3),(706,.28)])
    wave=x+.012*noise(7,3)+.0026*noise(31,9)+.0009*noise(128,41)
    knot=x*0
    for a,b,size in [(.28,.27,.056),(.78,.63,.07),(.55,.88,.031),(.87,.142,.042)]:
        u=x-a;v=(y-b)*.52;d=np.sqrt(u*u+v*v)/size;e=np.exp(-d*d*1.42)
        wave-=u*e*.91;knot+=e*(1.1+.55*np.cos(d*35))
    lines=noise(305,13,wave)+noise(575,38,wave)*.61
    fissures=np.maximum(0,noise(179,8,wave)-1.02)*.22
    timber=.55+.061*noise(41,3,wave)+.072*lines+.039*noise(704,98,wave)+.054*pat-.35*knot-fissures-.058*np.sin(wave*235+3*noise(7,4))
    fiber=.52+.108*noise(186,9,wave)+.061*lines+.054*pat-.13*np.maximum(0,np.sin(620*wave))
    mottled=.53+.18*pat+.045*noise(857,756)
    height=timber+.035*pat
    def save(name,a,b,c):
        image=bpy.data.images.new(name,N,N,alpha=False,float_buffer=False,is_data=True)
        image.pixels.foreach_set(np.clip(np.stack((a,b,c,np.ones_like(a)),axis=-1).flatten(),0,1).astype('f'))
        image.filepath_raw=str(out/(name+'.png'));image.file_format='PNG';image.save();image.pack()
        return image
    grain=save('RivenGrain',timber,mottled,fiber)
    save('RivenNormal',.5+.73*(np.roll(height,1,1)-np.roll(height,-1,1)),.5+.55*(np.roll(height,1,0)-np.roll(height,-1,0)),x*0+.97)
    return grain
texture=None if '--annex' in sys.argv else tex()
X=V((1,0,0));Y=V((0,1,0));Z=V((0,0,1));O=V((0,0,0))
def xyz(v):return V((v[0],v[2],v[1]))
def rgb(c):
    return [(c>>k & 255)/255 for k in (16,8,0)] if isinstance(c,int) else list(c)
def tone(c,f):return [max(.015,min(.998,q*f)) for q in rgb(c)]
def mix(c,d,t):return [u*(1-t)+v*t for u,v in zip(rgb(c),rgb(d))]
WOOD,REED,IRON,CLOTH,LEAF,FUR,GLASS,CHAR=range(8)
timber=0x986a42;oak=0x795337;bark=0x5b402a;end=0x9d7648;rope=0xba935d;straw=0xb69154
iron=0x51545a;lead=0x343638;steel=0xa3a399;brass=0xb68a47;copper=0xb27041;ash=0x36312c
leather=0x72432a;hide=0x554237;wax=0xffba50;leaf=0x699040;teal=0x75dada
result=[];parts=[];groups={};total=0
def begin(key,pos=(0,0,0),group='Yard'):
    global verts,faces,tags,specs,edges,name,origin,collection
    name=key;origin=xyz(pos);verts=[];faces=[];tags=[];specs=[];edges=[]
    if group not in groups:
        groups[group]=bpy.data.collections.new(group);bpy.context.scene.collection.children.link(groups[group])
    collection=groups[group]
def shape(points,polys,col,kind,axis,bevel=False,smooth=True):
    base=len(verts);verts.extend(xyz(p) for p in points)
    uvAxis=xyz(axis).normalized()
    specs.append((rgb(col),kind,uvAxis,U(-3,3),U(-3,3),smooth))
    for poly in polys:
        faces.append([base+j for j in poly]);tags.append(len(specs)-1)
    if bevel:edges.append((base,len(verts)))
def frame(d,ref=None):
    v=V(d).normalized()
    u=v.cross(Z if abs(v.z)<.83 else X).normalized() if ref==None else V(ref).normalized()
    return u,v.cross(u).normalized()
def block(a,b,width,depth,c=oak,k=WOOD,ref=None,rot=0):
    a=V(a);b=V(b);axis=(b-a).normalized()
    u,v=frame(axis,ref)
    if rot:u,v=Q(axis,rot)@u,Q(axis,rot)@v
    pts=[pt+u*i*width*.5+v*j*depth*.5 for pt in [a,b] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    shape(pts,[(0,1,2,3),(4,7,6,5)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)],c,k,axis,True,False)
def box(o,size,c=oak,k=WOOD):
    o=V(o);a,b,d=size
    if a>=max(b,d):block(o-X*a/2,o+X*a/2,b,d,c,k,Y)
    elif d>=b:block(o-Z*d/2,o+Z*d/2,a,b,c,k,X)
    else:block(o-Y*b/2,o+Y*b/2,a,d,c,k,X)
def loft(seq,c,k=WOOD,n=10,axis=Y,ref=None,jitter=0,closed=True,smooth=True,phase=0):
    u,v=frame(axis,ref);pts=[];polys=[]
    scales=[U(1-jitter,1+jitter) for i in range(n)]
    for row in seq:
        pt=V(row[0]);a,b=row[1],row[-1]
        for i in range(n):
            t=i*tau/n+phase
            pts.append(pt+(u*(max(.0001,a)*cos(t))+v*(max(.0001,b)*sin(t)))*scales[i]*U(1-jitter*.23,1+jitter*.23))
    for j in range(len(seq)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;polys.append((a,b,b+n,a+n))
    if closed:
        polys.append(tuple(range(n)));polys.append(tuple(range(len(pts)-n,len(pts))))
    shape(pts,polys,c,k,axis,False,smooth)
def tube(a,b,w,t=None,c=oak,k=WOOD,n=10,j=0):
    a=V(a);b=V(b)
    if (a-b).length<.00005:return
    loft([(a,w),(b,w if t is None else t)],c,k,n,b-a,jitter=j,smooth=n>=7)
def path(pts,w,c,k=IRON,n=6):
    for a,b in zip(pts,pts[1:]):tube(a,b,w,None,c,k,n)
def hoop(p,rad,w,c=iron,k=IRON,axis=Y,n=18,m=5):
    p=V(p);u,v=frame(axis);pts=[];fs=[]
    for i in range(n):
        a=i*tau/n;d=u*cos(a)+v*sin(a)
        for q in range(m):
            b=q*tau/m;pts.append(p+d*(rad+w*cos(b))+axis*(w*sin(b)))
            x=i*m+q;y=i*m+(q+1)%m;fs.append((x,y,(y+m)%(m*n),(x+m)%(m*n)))
    shape(pts,fs,c,k,axis)
def oval(o,size,c,k=IRON,n=10,m=6,tilt=0):
    o=V(o);x,y,z=size;axis=Y*cos(tilt)+Z*sin(tilt)
    rings=[]
    for i in range(m+1):
        t=(i/m-.5)*pi*.99;rings.append((o+axis*y*sin(t),x*cos(t),z*cos(t)))
    loft(rings,c,k,n,axis,X)
def wrap(a,d,rad,num,w=.007,c=rope):
    a=V(a)
    for i in range(num):hoop(a+d*w*i,rad,w*.57,tone(c,U(.76,1.1)),REED,d,10,3)
def finish(bevel=.004,ao=.125,detail=True):
    global total
    me=bpy.data.meshes.new(name)
    me.from_pydata(verts,[],faces)
    for poly,t in zip(me.polygons,tags):poly.material_index=t
    bm=bmesh.new();bm.from_mesh(me)
    if edges:
        mask=set(j for lo,hi in edges for j in range(lo,hi))
        chosen=[e for e in bm.edges if e.verts[0].index in mask]
        bmesh.ops.bevel(bm,geom=chosen,offset=bevel,segments=2 if detail else 1,affect='EDGES',clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    for f in bm.faces:f.smooth=specs[f.material_index][-1]
    bm.to_mesh(me);bm.free();me.update()

    tex=me.uv_layers.new(name="Grain");extra=me.uv_layers.new(name="Surface")
    colour=me.color_attributes.new(name='Pigment',type='BYTE_COLOR',domain='CORNER')
    tex,extra=me.uv_layers["Grain"],me.uv_layers["Surface"]
    colour=me.color_attributes["Pigment"]
    coords=[v.co.copy() for v in me.vertices];norms=[v.normal.copy() for v in me.vertices]
    shade=[1.]*len(coords)
    if ao>0:
        tree=BVHTree.FromPolygons(coords,[f.vertices[:] for f in me.polygons])
        for ii,(p,n) in enumerate(zip(coords,norms)):
            if n.length<.02:continue
            u,v=frame(n);acc=0
            for step in range(6):
                ang=step*2.4+1.7;vi=(.18+step*.127)
                d=(u*cos(ang)+v*sin(ang))*sqrt(1-vi*vi)+n*vi
                distance=tree.ray_cast(p+n*.0014,d,ao)[-1]
                if distance!=None:acc+=1-distance/ao
            shade[ii]=1-.41*acc/6
    for face in me.polygons:
        col,k,ax,s,t,sm=specs[face.material_index];face.material_index=0
        fn=face.normal
        if sm:
            primary=max(range(3),key=lambda a:abs(fn[a]))
            fn=(X,Y,Z)[primary]*(1 if fn[primary]>0 else -1)
        u=fn.cross(ax)
        if u.length<.26:u=frame(ax)[0]
        else:u.normalize()
        v=u.cross(fn).normalized()
        scale=[1.74,3.4,3.2,4.5,4.2,4.9,1,3.1][k]
        for l in face.loop_indices:
            idx=me.loops[l].vertex_index;pt=coords[idx]
            tex.data[l].uv=(s+pt.dot(u)*scale,t+pt.dot(v)*scale)
            extra.data[l].uv=(k,shade[idx])
            colour.data[l].color_srgb=(*tone(col,shade[idx]),1)
    me.materials.append(material)
    me.update();me.calc_loop_triangles()
    pool={};ix=[];data=bytearray()
    for tri in me.loop_triangles:
        for li in tri.loops:
            l=me.loops[li];p=xyz(coords[l.vertex_index]);n=xyz(me.corner_normals[li].vector)
            uv=tex.data[li].uv; kind,shade0=extra.data[li].uv;rgb0=colour.data[li].color_srgb
            record=struct.pack('<10f4B',*p,*n,*uv,kind,shade0,*[round(255*h) for h in rgb0])
            if record not in pool:pool[record]=len(pool);data+=record
            ix.append(pool[record])
    ob=bpy.data.objects.new(name,me);collection.objects.link(ob);ob.location=origin
    parts.append((name,len(pool),data,ix));total+=len(ix)//3
    result.append(f"{name} {len(pool)} verts {len(ix)//3} tris")
material=bpy.data.materials.new('Hearthwood • wood, fibre and forged iron')
material.use_nodes=True
nt=material.node_tree
bsdf=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
bsdf.inputs['Roughness'].default_value=.71
a=nt.nodes.new('ShaderNodeVertexColor');a.layer_name='Pigment';a.location=(-650,210)
b=nt.nodes.new('ShaderNodeTexImage');b.image=texture;b.location=(-720,-40)
mixnode=nt.nodes.new('ShaderNodeMixRGB');mixnode.blend_type='MULTIPLY';mixnode.inputs[0].default_value=.41;mixnode.location=(-270,190)
grey=nt.nodes.new('ShaderNodeRGBToBW');grey.location=(-400,-90)
nt.links.new(b.outputs[0],grey.inputs[0]);nt.links.new(grey.outputs[0],mixnode.inputs[2]);nt.links.new(a.outputs[0],mixnode.inputs[1]);nt.links.new(mixnode.outputs[0],bsdf.inputs['Base Color'])
if '--annex' in sys.argv:
    import runpy
    build_extra=runpy.run_path(str(Path(__file__).with_name('annex.py')))['build']
    build_extra(globals(),sys.argv[sys.argv.index('--annex')+1])
    with (out/'Annex.meshpack').open('wb') as f:
        f.write(struct.pack('<i',len(parts)))
        for title,count,data,ix in parts:
            f.write(title.encode('ascii').ljust(40,b'\0'))
            f.write(struct.pack('<ii',count,len(ix)));f.write(data);f.write(np.array(ix,dtype='<i4').tobytes())
    print('\n'.join(result))
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Annex.blend'),compress=True)
    raise SystemExit(0)
# Raised timber crib. Leave the centre open so the stored food is seen from the path.
begin('Granary 0')
for x in [-1,1]:
    for z in [-1,1]:
        o=X*.455*x+Z*.318*z
        oval(o+Y*.054,(.143,.109,.133),tone(0x737064,U(.75,1)),CHAR,9,5)
        loft([(o+Y*y+X*.009*sin(y*4),t) for y,t in [(.05,.066),(.21,.069),(.82,.048),(1.17,.056),(1.26,.05)]],tone(oak,U(.78,1.21)),WOOD,11,Y,X,.118)
        for y in [.173,.708,1.102]:wrap(o+Y*y,Y,.062 if y<.3 else .053,4,.009,0xb08650)
        block(o+Y*.892,o-X*x*.23+Y*1.184,.06,.055,oak,WOOD,Z)
        block(o+Y*.885,o-Z*z*.204+Y*1.136,.042,.054,timber,WOOD,X)
    block((x*.45,.184,-.404),(x*.45,.192,.405),.12,.093,bark)
    block((x*.44,1.16,-.553),(x*.45,1.15,.543),.085,.086,oak)
    for b in range(5):
        y=.303+b*.088
        block((.432*x,y,-.31),(.432*x,y+.004,.314),.057,.084,tone(timber,U(.75,1.04)),WOOD,X)
    for b in range(5):
        y=.291+b*.087
        block((-.454,y+U(-.008,.008),x*.337),(.455,y+U(-.007,.007),x*.338),.084,.048,tone(timber,U(.91,1.24)),WOOD,Y,U(-.047,.047))
    for i in [-1,1]:
        pos=X*.312*i+Z*.369*x
        block(pos+Y*.239,pos+Y*.748,.046,.024,tone(oak,1.06),WOOD,X)
        for y in [.295,.445,.662]:tube(pos+Y*y,pos+Y*y+Z*x*.016,.011,.008,lead,IRON,8)
        block((0,1.505,x*.457),(i*.661,1.116,x*.457),.069,.059,oak,WOOD,Z)
    block((-.521,.745,.34*x),(.534,.739,.34*x),.041,.083,end,WOOD,Y)
    block((-.492,1.18,x*.327),(.483,1.18,x*.327),.069,.075,timber,WOOD,Y)
    block((0,1.174,x*.327),(0,1.506,x*.327),.069,.066,bark)
    for i in [-1,1]:
        block((0,1.184,.327*x),(.298*i,1.325,.327*x),.045,.046,oak,WOOD,Z)
    for b in range(7):
        z=-.466+b*.155
        tube((0,1.508,z),(.678*x,1.116,z),.032,.024,tone(oak,U(.68,.87)),WOOD,8,.085)
    # Shingled reed bundles sit on light rafters with uneven tips and a bound ridge.
    for layer in range(3):
        t=layer*.234
        for b in range(18):
            z=(b-8.5)*.063
            a=V((x*(t+.001),1.597-.613*t-.027*layer,z))
            l=.286+U(-.013,.015)
            endp=a+V((x*l,-.618*l+U(-.017,.009),U(-.007,.007)))
            dye=tone(0xb7935c,U(.80,1.16))
            block(a,endp,.067,.057,dye,REED,Z,U(-.102,.102))
            for j in range(4):
                delta=Z*(j-1.5)*.0155+Y*.025
                q=endp+delta+V((x*U(.008,.024),-U(.014,.045),U(-.009,.009)))
                tube(a+delta,q,.009,.006,tone(dye,U(.75,1.34)),REED,5,.125)
                if layer==2:
                    tube(q+Y*.006,q+V((x*.014,-U(.029,.088),U(-.008,.007))),.006,.0018,tone(dye,.96),REED,4)
    for lx in [.148,.388,.6]:
        y=1.668-lx*.61-.027*int(lx/.23)
        tube((lx*x,y,-.595),(lx*x,y,.594),.014,.012,bark,WOOD,9,.08)
        for p in range(5):
            wrap((lx*x,y,-.514+p*.243),Z,.014,3,.0049,rope)
for i in range(7):box((0,.225,-.3+i*.1),(1.075,.046,.097),tone(oak,U(.75,1.1)))
tube((0,1.604,-.63),(0,1.604,.624),.066,.061,oak,WOOD,12,.09)
for z in [-.532,-.286,.013,.278,.515]:wrap((0,1.604,z),Z,.066,5,.009)
# A hemp sack, two baskets, loose grain, tied sheaves and a scoop.
for i in range(3):
    o=X*(i-1)*.265+Z*[.024,-.071,.075][i]
    f=[.93,1,1.12][i]
    loft([(o+Y*(.57+y*f),size*f) for y,size in [(0,.114),(.14,.157),(.277,.133),(.31,.127),(.32,.136),(.34,.13),(.329,.114),(.25,.108)]],0xad895a if i==1 else 0x9b7442,CLOTH if i==1 else REED,15,Y,X,.095)
    if i!=1:
        for j in range(10):
            hoop(o+Y*(.735+j*.019*f),f*(.155-.003*j),.009,tone(straw,U(.69,1.14)),REED,Y,14,4)
    hoop(o+Y*(.57+.328*f),.135*f,.011,rope,REED)
    oval(o+Y*(.57+.302*f),(.121*f,.057,.12*f),0xc89a4d,REED)
    for j in range(36):
        a=j*2.4;rr=.111*sqrt(j/36)
        p=o+V((rr*cos(a)*f,.57+.303*f+.055*sqrt(1-(rr/.122)**2),rr*sin(a)*f))
        oval(p,(.007,.0075,.014),tone(0xecc475,U(.72,1.08)),REED,5,3,U(-1,1))
for i in range(19):
    a=i*2.4;b=.081*sqrt(i/18)
    q=V((-.354+b*cos(a),1.024+U(-.064,.04),.115+b*sin(a)))
    tube((-.322,.72,.118),q,.0035,.002,rope,REED,5)
    oval(q,(.009,.047,.009),tone(straw,U(.8,1.21)),REED,5,4,U(-.37,.26))
for i in [-1,1]:
    tube((-.26,.727,i*.384),(-.27,.552,i*.391),.007,.005,rope,REED,6)
    tube((-.22,.721,i*.384),(-.26,.552,i*.391),.007,.005,rope,REED,6)
    block((-.298,.552,i*.404),(-.164,.609,i*.413),.091,.017,timber,WOOD,Y)
finish(.0065,.146,False)
# Each later detail fits around the original roof and visible contents.
for age in range(1,7):
    begin('Granary '+str(age),(0,0,0),'Granary additions')
    for s in [-1,1]:
        if age==1:
            for x in [-1,1]:
                box((.41*x,.505,s*.384),(.091,.474,.02),copper,IRON)
                for q in [.326,.492,.68]:oval((x*.41,q,s*.4),(.011,.011,.009),brass)
            hoop(Y*.53+Z*.411*s,.068,.009,brass,IRON,Z)
            box((0,.62,s*.4),(.067,.106,.025),copper,IRON)
        if age==2:
            for x in [-1,1]:
                block((.33*x,.14,.376*s),(.51*x,.52,.374*s),.041,.033,iron,IRON,Z)
            box((0,.271,.392*s),(.965,.039,.028),iron,IRON)
        if age==3:
            for i in [-1,1]:
                block((0,1.538,.617*s),(.731*i,1.1,.617*s),.052,.061,0x693624,WOOD,Z)
                for q in range(6):oval((i*(.08+q*.108),1.49-q*.065,.645*s),(.012,.012,.009),brass)
            tube((0,1.478,.607*s),(0,1.741,.607*s),.023,.017,timber)
            oval((0,1.741,.607*s),(.028,.059,.029),brass)
        if age==4:
            for q in range(4):
                block((s*.206,1.603,-.586+q*.3),(s*.206,1.603,-.29+q*.3),.053,.035,iron,IRON)
        if age==5:
            for i in range(3):
                tube((s*.534,1.118,-.28+i*.2),(s*.534,.992,-.28+i*.2),.013,.027,iron,IRON)
                oval((s*.534,.983,-.28+i*.2),(.034,.042,.034),wax,GLASS)
        if age==6:
            tube((0,.827,.412*s),(0,1.1,.412*s),.012,.012,steel,IRON)
            hoop((0,1.029,.434*s),.095,.013,iron,IRON,Z)
            hoop((0,1.029,.45*s),.085,.005,teal,GLASS,Z)
    if age==4:
        tube((.351,1.173,.231),(.351,1.973,.231),.054,.053,lead,IRON,16)
        for y in [1.58,1.841,1.965]:hoop((.351,y,.231),.053,.008,copper)
        tube((.351,1.98,.231),(.351,2.043,.231),.113,.026,copper,IRON,14)
    if age==5:
        for d in [-1,1]:
            for j in range(7):
                block((.09*d,1.656,-.47+j*.15),(.665*d,1.216,-.47+j*.15),.143,.021,0x375061,IRON,Z)
    if age==6:
        for j in range(3):hoop((0,1.716+j*.056,0),.178-j*.034,.006,teal,GLASS)
    finish(.003,.06,False)
begin('Lantern',(1.4,0,0))
loft([(Y*y,sz) for y,sz in [(-.055,.065),(.061,.065),(.159,.049),(.981,.038),(1.196,.049),(1.248,.045)]],oak,WOOD,12,Y,X,.09)
for y in [.106,1.035,1.107,1.203]:wrap(Y*y,Y,.05 if y<1 else .046,4,.008,timber)
loft([(Y*y,rad) for y,rad in [(1.193,.044),(1.228,.073),(1.242,.074),(1.27,.125),(1.297,.117),(1.312,.126),(1.328,.105)]],lead,IRON,12)
loft([(Y*y,rad) for y,rad in [(1.565,.099),(1.578,.132),(1.59,.144),(1.607,.12),(1.66,.052),(1.68,.026)]],0x695039,IRON,12)
for y,rad in [(1.276,.124),(1.315,.123),(1.568,.116),(1.588,.143),(1.667,.046)]:hoop(Y*y,rad,.006,brass)
for i in range(6):
    a=i*pi/3;v=X*cos(a)+Z*sin(a);u=X*cos(a+pi/3)+Z*sin(a+pi/3)
    tube(v*.113+Y*1.31,v*.111+Y*1.58,.008,.008,iron,IRON,7)
    tube(v*.112+Y*1.33,u*.112+Y*1.55,.003,.003,0x5d4331,IRON,6)
    tube(v*.122+Y*1.592,v*.039+Y*1.674,.004,.003,copper,IRON,6)
hoop(Y*1.725,.048,.007,iron,IRON,Z)
tube(Y*1.308,Y*1.374,.059,.043,0xb97c45,IRON)
oval(Y*1.412,(.023,.066,.023),0xc19c58,REED)
finish(.002,.09)
begin('Oil paper',(1.4,0,0))
loft([(Y*y,rad) for y,rad in [(1.321,.09),(1.398,.099),(1.493,.099),(1.562,.089)]],0xffb35b,GLASS,12)
finish(ao=0)

# Fixed attachment pivots match the existing first-person grip and wrists.
def sword(h,bronze=True):
    blade=0xd29c59 if bronze else steel
    loft([(Y*(h+a),w,d) for a,w,d in [(0,.029,.012),(.058,.039,.012),(.19,.029,.009),(.376,.036,.008),(.49,.027,.007),(.601,.0006,.0004)]],blade,IRON,4,Y,X,smooth=False)
    for sign in [-1,1]:
        tube(Y*h,Y*(h-.017)+X*sign*.133,.023,.012,copper if bronze else lead,IRON,12)
        oval((.131*sign,h-.017,0),(.016,.016,.02),brass)
        tube(Y*h+Z*.010*sign,Y*(h+.527)+Z*.006*sign,.006,.001,brass,IRON,8)
        for q in range(5):hoop(X*sign*(.021+q*.016)+Y*(h-.003-q*.002),.022-q*.001,.0028,brass,IRON,X,10,4)
    oval((0,-.153,0),(.033,.038,.031),brass)
def rifle(a):
    color=[0x854c2d,0x545c47,0x446264][a-4]
    casing=tone(color,.7)
    stock=WOOD if a==4 else IRON
    block((0,.006,-.273),(0,.068,-.077),.054,.098,color,stock,X)
    block((0,.058,-.107),(0,.068,.159),.064,.08,iron,IRON,X)
    block((0,.069,.105),(0,.082,.42),.063,.066,color,stock,X)
    tube((0,.11,-.076),(0,.11,.74),.023,.012,lead,IRON,16)
    for i in [-1,1]:
        for z in [-.04,.011,.133,.381]:
            tube((i*.029,.073,z),(i*.036,.073,z),.005,.005,brass,IRON,8)
        block((i*.031,.099,.014),(i*.031,.098,.179),.006,.011,steel,IRON,X)
        for q in range(9):
            block((i*.032,.06,.174+.021*q),(i*.032,.085,.183+.021*q),.003,.008,casing,stock,X)
    tube((0,.099,-.005),(.059,.08,-.01),.006,.006,steel,IRON)
    oval((.062,.084,-.016),(.012,.012,.012),oak,WOOD)
    hoop((0,.021,.047),.031,.004,brass if a==4 else lead,IRON,X)
    for q in [0,.112,.13,.4,.423,.65,.724]:
        hoop((0,.11,q),.023 if q<.21 else .017,.003,brass if a==4 else iron,IRON,Z)
    box((0,.14,.647),(.007,.045,.013),iron,IRON)
    box((0,.132,.048),(.046,.016,.018),lead,IRON)
    for i in [-1,1]:
        box((.018*i,.143,.045),(.008,.017,.015),lead,IRON)
    if a>=5:
        block((0,.053,.115),(0,-.118,.153),.045,.07,lead,IRON,X)
        tube((0,.11,.18),(0,.11,.506),.028,.027,casing,IRON,12)
        for q in range(13):
            hoop((0,.11,.189+q*.024),.028,.004,teal if a==6 and q%2==0 else iron,GLASS if a==6 and q%2==0 else IRON,Z,12,4)
        for i in [-1,1]:
            for j in range(3):box((i*.034,.069,.025+j*.022),(.007,.018,.013),teal if a==6 else ash,GLASS if a==6 else CHAR)
    if a==6:
        hoop((0,.161,.117),.031,.0045,lead,IRON,Z)
        hoop((0,.161,.115),.026,.0016,teal,GLASS,Z)
        tube((0,.11,.605),(0,.11,.722),.026,.034,casing,IRON,12)
for i in range(7):
    begin('Watch arm '+str(i),(-2.6+.87*i,1,3.3),'Arms')
    tube(-Y*.15,Y*.114,.018,.019,oak,WOOD,12)
    wrap(-Y*.116,Y,.019,18,.011,leather)
    for y in [-.129,.086]:wrap(Y*y,Y,.021,3,.0043,rope)
    if i==0:
        tube(-Y*.335,Y*.65,.016,.018,timber,WOOD,13,.04)
        wrap(Y*.483,Y,.0185,8,.007,hide)
        for q in range(8):
            t=q*2.4;p=X*cos(t)+Z*sin(t)
            tube(Y*.142+p*.018,Y*U(.26,.49)+p*.018,.0009,.0001,bark,WOOD,5)
        loft([(Y*y,sz,d) for y,sz,d in [(.614,.017,.012),(.665,.038,.014),(.708,.042,.016),(.77,.03,.012),(.839,.019,.008),(.924,.0005,.0005)]],0x686762,CHAR,7,Y,X,jitter=.19,smooth=False)
        for a in [-1,1]:
            for q in range(7):
                v=Y*(.708+.025*q)+X*(a*(.041-q*.004))
                shape([v,v+Y*.026-X*.004*a,Y*(v.y+.025)+Z*.015*a+X*.009*a],[(0,1,2)],tone(0x959997,U(.61,1.1)),CHAR,Y,False,False)
            for q in range(3):
                tube(Y*(.608+q*.009)+X*.017*a+Z*.01,Y*(.688+q*.005)-X*.024*a+Z*.013,.003,.004,tone(rope,.84),REED,6)
        wrap(Y*.587,Y,.02,9,.008,leather)
    elif i==1:sword(.112)
    elif i in (2,3):
        cross=i==2;base=Y*.103+(Z*.421 if cross else O)
        if cross:
            block((0,.046,-.216),(0,.083,.51),.06,.063,oak,WOOD,X)
            for s in [-1,1]:box((s*.019,.118,.194),(.007,.021,.609),brass,IRON)
            hoop((0,.025,.055),.047,.005,copper,IRON,X)
        for s in [-1,1]:
            prior=base
            for q in range(1,13):
                f=q/12
                point=base+(X*.423 if cross else Y*.627)*s*f+Z*(-.258*f*f+.051*sin(f*pi))
                block(prior,point,.035-.022*f,.029-.019*f,tone(oak,1.22 if q%4 else .94),WOOD,Y if cross else X)
                if q in [3,4,10,12]:tube(prior,point,.023-f*.012,None,rope if i==3 else brass,REED if i==3 else IRON,10)
                prior=point
            tube(prior,Y*.123-Z*.17,.0018,.0017,rope,REED,5)
        shaft=Y*.137-X*(0 if cross else .024)
        tube(shaft-Z*.183,shaft+Z*.669,.006,.006,timber,WOOD,9)
        tube(shaft+Z*.66,shaft+Z*.757,.017,.0002,steel,IRON,6)
        block(shaft+Z*.449,shaft+Z*.543,.018,.026,copper,IRON,Y)
    else:rifle(i)
    finish(.002,.057,False)
    begin('Tines '+str(i),(-2.6+.87*i,0,3.3),'Tools')
    endp=Y*.266+Z*.353;metal=copper if i<2 else iron
    block(endp-X*(.115+i*.015),endp+X*(.115+i*.015),.041,.061,metal,IRON,Y)
    for j in range(-i-1,i+2):
        a=endp+X*j*.027
        loft([(a,.012),(a+Z*.047,.014),(a+Z*.08-Y*.019,.009),(a+Z*.119-Y*.049,.002)],brass if i==1 else steel,IRON,6,Z)
        if j%2==0:tube(a+Y*.019,a+Y*.027,.007,.006,teal if i==6 else brass,GLASS if i==6 else IRON,8)
    finish(.003,.035,False)

# Ribbed, folded leaves with a tapered stem and curved seed heads.
def blade(a,b,width,arc,c,steps=5,twist=0):
    d=b-a;side=V((d.z,0,-d.x)).normalized();pts=[];polys=[]
    if not side.length:side=X
    for j in range(steps+1):
        t=j/steps;w=width*(.034+sin(pi*t)**.71)
        p=a+d*t+Y*(sin(pi*t)*arc);slant=side+Y*(twist*t)
        pts.extend([p-slant*w+Y*w*.23,p,p+slant*w+Y*w*.33])
        if j:i=j*3;polys.extend([(i-3,i-2,i+1,i),(i-2,i-1,i+2,i+1)])
    shape(pts,polys,c,LEAF,d)
    if width>.061:path(pts[1::3],.0033,tone(c,1.37),LEAF,4)
def rose(o,scale,n=23):
    for j in range(n):
        a=j*2.4;k=j/n;v=X*cos(a)+Z*sin(a)
        side=X*sin(a)-Z*cos(a);points=[];polys=[]
        for m in range(8):
            t=m/7;w=scale*(.021+.115*sin(t*pi)**.57)*(1-.42*k)
            pos=o+scale*(v*((.44-.41*k)*t+.081*sin(pi*t))+Y*(t*(.085+.435*k)))
            for b in range(5):
                q=(b-2)*.5
                points.append(pos+side*w*q+Y*w*q*q*.41-v*w*k*q*q*.66+Y*U(-.008,.008))
                if m*b:f=m*5+b;polys.append((f-6,f-5,f,f-1))
        col=mix(0x39633b,0xc5cc68,k)
        shape(points,polys,col,LEAF,v+Y*k)
        path(points[2::5],.004,tone(col,1.48),LEAF,4)
for i in range(7):
    begin('Harvest '+str(i),((i-3)*1.25,0,1.7),'Harvest')
    if i==3:rose(O,1.09,25)
    counts=[19,5,25,0,3,3,12]
    for j in range(counts[i]):
        a=j*2.4;v=X*sin(a)+Z*cos(a);o=.34*sqrt(j/counts[i])*v
        h=[.88,.61,.9,.45,1.52,1.33,1.01][i]*U(.81,1.15)
        sole=o+v*.076+Y*h;green=tone([0x9a913e,0x4d7e37,0xb6903b,leaf,0x779238,0x64813c,0x51866f][i],U(.84,1.22))
        tube(o,sole,.016 if i in [1,4,5] else .006,.006,green,LEAF,6)
        for k0 in range(7 if i in [1,4,5] else 4):
            q=a+k0*2.408;d=X*sin(q)+Z*cos(q);b=o.lerp(sole,.16+k0*(.111 if i in [1,4,5] else .17))
            length=[.207,.168,.164,0,.37,.287,.227][i]
            blade(b,b+length*U(.7,1.15)*d+Y*U(-.044,.125),[.016,.062,.01,0,.061,.108,.023][i],U(.049,.134),tone(green,U(.8,1.17)),4,U(-.61,.5))
            if i==1:
                pod=b+d*.107+Y*.058
                tube(b,pod,.004,.003,green,LEAF,5)
                for m in [-1,1]:
                    loft([(pod,.006),(pod-Y*.054+d*(m*.03),.014),(pod-Y*.106+d*(m*.039),.01),(pod-Y*.13+d*(m*.04),.002)],0xb7a148,LEAF,6)
            if i==4 and k0 in [2,4]:
                tip=b+Y*.32+d*.076
                tube(b,tip,.046,.024,straw,REED,9)
                for s in [-1,1]:blade(b,tip+d*.051*s,.051,.043,green,6)
                for q1 in range(9):hoop(tip-Y*.02*q1-d*.004*q1,.021+.0014*q1,.006,0xe5b94b,REED,Y,8,4)
        if i in [0,2,6]:
            tip=sole+Y*(.164 if i else .118)+v*(.062 if i else .126)
            tube(sole,tip,.006,.003,green,LEAF,5)
            for row in range(7):
                u=row/7;at=sole.lerp(tip,u)+Y*(sin(pi*u)*.015)
                d=V((cos(row*2.39),0,sin(row*2.39)))
                col=tone([0xd3af51,0,0xe4bf66,0,0,0,teal][i],U(.73,1.14))
                oval(at+d*.009,(.013,.027,.014),col,GLASS if i==6 else REED,5,3,U(-.56,.7))
                if i==2:tube(at,at+Y*.055+d*.026,.0014,.0002,straw,REED,4)
        if i==5:
            oval(sole,(.102,.103,.043),0x67401d,REED,16,7,.04)
            for s in range(24):
                d=X*cos(s*tau/24)+Y*sin(s*tau/24);side=d.cross(Z)
                p=sole+d*.072;tip=sole+d*U(.169,.2)-Z*.042
                shape([p,p+d*.061+side*.026,tip,p+d*.061-side*.026,p+d*.054-Z*.041],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],tone(0xe79921,U(.85,1.17)),LEAF,d)
            for b in range(35):
                at=sole+(X*cos(b*2.4)+Y*sin(b*2.4))*.087*sqrt(b/35)-Z*(.044-.019*b/35)
                oval(at,(.011,.009,.007),tone(0x87521c,U(.71,1.24)),REED,5,3)
    finish(.001,.051 if i==3 else 0,False)

# Soil implements, steam tractor, narrow track field tractor and autonomous harvester.
for i in range(3):
    begin('Agriculture '+str(i),(i*1.43-1.4,0,-2.9),'Engines')
    paint=[0x924a2d,0x436045,0x486e76][i]
    box((0,.252,0),(.476,.109,.74),lead,IRON)
    box((0,.351,.093),(.43,.184,.539),paint,IRON)
    for x in [-1,1]:
        for z in [-1,1]:
            radius=.24 if z<0 else .175;hub=V((.277*x,radius,.227*z))
            tube(hub-X*.1,hub+X*.1,.116,.116,lead,IRON,14)
            hoop(hub,radius-.053,.054,ash,CHAR,X,20,7)
            for j in range(16):
                a=j*pi/8;v=Y*cos(a)+Z*sin(a)
                p=hub+v*(radius-.012)
                block(p-X*.055,p+X*.055,.027,.038,lead if i==0 else ash,CHAR,v)
                if i==0:tube(hub,hub+v*(radius-.073),.009,.009,iron,IRON,5)
            hub+=X*.086*x
            tube(hub,hub+X*.02*x,.096,.097,paint,IRON,16)
            hoop(hub+X*.022*x,.081,.008,brass if i==0 else steel,IRON,X)
            tube(hub,hub+X*.044*x,.035,.03,iron,IRON)
            for j in range(6):
                p=hub+(Y*cos(j*pi/3)+Z*sin(j*pi/3))*.059
                tube(p,p+X*x*.028,.008,.008,steel,IRON,6)
        box((.256*x,.521,-.22),(.15,.031,.378),paint,IRON)
        tube((x*.216,.343,-.192),(x*.213,.674,-.321),.013,.014,iron,IRON)
    if i==0:
        tube((0,.524,-.25),(0,.524,.327),.186,.186,0x534539,IRON,20)
        for z in [-.216,-.094,.15,.327]:hoop((0,.524,z),.185,.012,copper,IRON,Z)
        tube((0,.515,.211),(0,.988,.211),.039,.047,lead,IRON)
        hoop((0,.989,.211),.051,.011,iron)
        tube((0,.551,-.053),(0,.759,-.053),.058,.057,copper,IRON)
        oval((0,.76,-.053),(.058,.061,.058),brass)
    else:
        box((0,.532,.114),(.39,.225,.485),paint,IRON)
        box((0,.526,.359),(.329,.176,.024),lead,IRON)
        for j in range(-7,8):box((.02*j,.52,.377),(.006,.156,.009),iron,IRON)
        for x in [-1,1]:
            tube((x*.14,.61,.326),(x*.14,.61,.404),.039,.043,steel,IRON)
            oval((x*.14,.61,.404),(.031,.032,.009),wax if i==1 else teal,GLASS)
        if i==1:
            box((0,.52,-.271),(.278,.069,.169),hide,CLOTH)
            block((0,.507,-.351),(0,.706,-.375),.274,.052,hide,CLOTH,X)
            tube((0,.423,.034),(0,.724,-.139),.013,.013,lead,IRON)
            hoop((0,.724,-.139),.094,.009,lead,IRON)
            tube((.13,.569,.224),(.13,.911,.224),.026,.024,lead,IRON)
        else:
            oval((0,.634,-.027),(.239,.102,.334),0x889b94,IRON)
            hoop((0,.729,-.047),.128,.011,teal,GLASS)
            tube((0,.706,-.047),(0,.8,-.047),.064,.044,iron,IRON)
    tube((-.351,.185,.447),(.351,.185,.447),.036,.036,steel,IRON)
    for j in range(-4,5):
        block((j*.078,.312,.308),(j*.078,.078,.519),.031,.03,iron,IRON,X)
    finish(.008,.074,False)

# Front is Unity +Z. Hip, hock and jaw positions are relative to their original joints.
def raider(key,part,off=O):
    pt=V((['Wolf','Boar','Scout','Soldier','Knight','Gunner','Walker','Drone'].index(key)*1.63-5.2,0,5.9))
    begin(key+' '+part,pt+V(off),key)
def signal(key,y):
    raider(key,'warning',(0,y,0))
    loft([(Y*.048,.012),(Y*.193,.035),(Y*.214,.018)],0xff5527,GLASS,6)
    oval(Y*-.01,(.023,.026,.021),wax,GLASS,7,4);finish(ao=0)
for key in ['Wolf','Boar']:
    boar=key=='Boar';fur=0x795339 if boar else 0x878378
    lightfur=0x956e4c if boar else 0xcebf99; mane=0x4b362b if boar else 0x535351
    scale=1.23 if boar else 1
    raider(key,'body')
    back=[(-.584,.585,.069,.101),(-.506,.584,.174,.189),(-.355,.582,.219,.244),(-.153,.589,.176,.206),(.074,.554,.209,.244),(.244,.56,.224,.297),(.375,.61,.205,.273),(.476,.689,.179,.206),(.522,.747,.137,.117)]
    loft([((0,y,z),a*scale,b*scale) for z,y,a,b in back],fur,FUR,16,Z,X,.048)
    loft([((0,y+b*scale*.653,z),a*scale*.809,b*.432) for z,y,a,b in back],mane,FUR,12,Z,X,.052)
    if not boar:
        loft([((0,.62,-.45),.059),((0,.494,-.619),.096),((.026,.375,-.71),.088),((.044,.243,-.867),.056),((.07,.189,-.967),.004)],mane,FUR,11,Z,X,.14)
        oval((0,.499,.396),(.174,.233,.144),lightfur,FUR,11,7,.29)
    else:
        path([(0,.599,-.561),(.038,.522,-.625),(.061,.415,-.602),(.083,.392,-.639)],.013,mane,FUR)
    for s in [-1,1]:
        for j in range(38):
            z=U(-.47,.411);a=U(.22,.99)
            _,y,t,h=min(back,key=lambda q:abs(q[0]-z))
            p=V((t*scale*a*s,y+.81*h*scale*sqrt(1-a*a),z))
            tube(p,p+V((s*.015,-.061 if not boar else .055,-U(.061,.122))),.031,.002,tone(mane,U(.72,1.32)),FUR,5)
        oval((s*.134,.55,.286),(.099*scale,.237,.13),tone(fur,1.07),FUR,11,7,.233)
        oval((s*.129,.56,-.314),(.099*scale,.218,.167),tone(fur,.97),FUR,11,7,-.22)
    finish(.002,.093,False)
    raider(key,'head',(0,.729,.49))
    loft([((0,y,z),a*scale,d) for z,y,a,d in [(-.16,.004,.096,.108),(-.081,.004,.191,.191),(.043,.0,.186,.204),(.129,-.014,.16,.156),(.18,-.046,.116,.101),(.264,-.073,.087,.072),(.366,-.089,.061,.048)]],fur,FUR,14,Z,X,.042)
    oval((0,-.139,.239),(.083*scale,.037,.155),ash,FUR)
    oval((0,-.175,.223),(.084*scale,.042,.147),lightfur,FUR)
    oval((0,-.077,.36),(.097 if boar else .061,.069 if boar else .044,.052),0x62483d if boar else 0x292522,FUR,11,6)
    for s in [-1,1]:
        oval((.029*s,-.078,.406),(.014,.009,.008),0x261d1a,CHAR,7,4)
        oval((s*.099,0,.172),(.046,.037,.033),mane,FUR,9,5)
        tube((s*.058,.046,.195),(s*.164,.077,.11),.024,.037,tone(fur,.91),FUR)
        oval((s*.089,-.084,.184),(.063,.056,.086),lightfur,FUR)
        for q in range(7):
            p=V((s*.14,.03-q*.026,.105))
            tube(p,p+V((s*U(.044,.116),-U(.04,.105),-.081)),.046,.002,tone(lightfur if q>2 else fur,U(.76,1.09)),FUR,5)
        tip=V((s*(.279 if boar else .157),.231 if boar else .33,-.062))
        aa=V((s*.073,.139,.041));bb=V((s*.186,.075,.045));cc=V((s*.136,.106,-.129));mid=V((s*.142,.167,.055))
        shape([tip,aa,bb,cc,mid],[(0,1,3),(2,0,3),(3,1,2),(0,4,1),(2,4,0),(1,4,2)],mane,FUR,Y,False,False)
        shape([tip*.89+Z*.041,aa+Z*.018,mid+Z*.012,bb+Z*.015],[(0,1,2),(0,2,3),(1,3,2)],0x9e7052,FUR,Y)
        if boar:
            loft([((.098*s,-.17,.251),.029),((.16*s,-.122,.326),.024),((.173*s,-.076,.352),.017),((.17*s,.032,.337),.002)],0xeed6a5,CHAR,8)
        else:
            tube((.073*s,-.107,.295),(.077*s,-.178,.31),.012,.001,0xe9cc98,CHAR,6)
    finish(.002,.051,False)
    raider(key,'eyes',(0,.729,.49))
    for s in [-1,1]:oval((s*.097,.005,.202),(.024,.011,.012),0xffad4f,GLASS,9,5)
    finish(ao=0)
    raider(key,'leg',(-.121,.548,.295))
    loft([((0,y,z),a*scale,d*scale) for y,z,a,d in [(.135,-.012,.059,.08),(.045,-.01,.103,.124),(-.046,-.001,.104,.13),(-.156,.003,.073,.081),(-.224,-.036,.051,.056),(-.273,-.049,.046,.043)]],fur,FUR,11)
    finish(ao=0)
    raider(key,'foot',(-.121,.293,.295))
    loft([((0,y,z),a*scale,d*scale) for y,z,a,d in [(.036,-.041,.048,.051),(-.006,-.049,.054,.061),(-.161,-.023,.034,.042),(-.222,.002,.031,.035),(-.244,.016,.042,.041)]],tone(fur,.81),FUR,10)
    oval((0,-.251,.024),(.065,.042,.082),mane if boar else lightfur,FUR,10,5)
    for j in range(3):oval((.037*(j-1),-.267,.077),(.024,.024,.039),mane if boar else fur,FUR,6,4)
    finish(ao=0);signal(key,1.16)

# Layered equipment follows the existing combat pivots.
for idx,key in enumerate(['Scout','Soldier','Knight','Gunner','Walker']):
    hue=[0x9a5437,0x82392a,0x495872,0x515842,0x616c67][idx]
    plate=[leather,0x57534f,0x81868a,0x39453f,0x454d50][idx]
    trim=[rope,copper,brass,0x746b52,steel][idx]
    bot=idx==4;guarded=idx in [1,2,4];med=idx<3
    raider(key,'body')
    loft([((0,y,z),x,d) for y,z,x,d in [(.688,0,.231,.165),(.75,0,.245,.171),(.967,-.012,.181,.144),(1.13,0,.197,.137),(1.272,.012,.235,.17),(1.354,0,.246,.142),(1.415,-.012,.221,.124),(1.471,0,.113,.107)]],hue,CLOTH if not bot else IRON,14)
    tube(Y*1.402,Y*1.568,.101,.084,hide,CLOTH,11)
    if guarded:
        for q in range(5):
            y=1.017+q*.078
            loft([(Y*y,.21+.012*q,.166+.006*q),(Y*(y+.015),.214+.012*q,.171+.006*q),(Y*(y+.092),.205+.011*q,.159+.007*q)],tone(plate,.86+.049*q),IRON,12)
        for x in [-1,1]:
            for j in range(5):oval((x*.109,1.04+.077*j,.155+.008*j),(.009,.009,.008),trim,IRON,6,3)
    if idx<3:
        loft([((0,1.27,-.09),.242,.148),((0,1.414,-.049),.275,.214),((0,1.485,0),.16,.147)],tone(hue,.85),CLOTH,16,jitter=.04)
        block((-.22,1.407,-.155),(-.26,.654,-.277),.205,.04,hue,CLOTH,X)
    else:
        box((0,1.173,-.201),(.368,.475,.179),lead,IRON)
        for s in [-1,1]:
            for j in range(3):box((s*.081,1.101+.112*j,.195),(.134,.097,.073),plate,CLOTH)
    loft([(Y*.948,.216,.17),(Y*1.023,.213,.164)],hide,CLOTH,14)
    box((0,.985,.182),(.102,.066,.018),trim,IRON)
    box((0,.985,.197),(.071,.038,.015),bark,IRON)
    block((-.146,1.006,.171),(.182,1.388,.199),.048,.024,leather,CLOTH,Z)
    for s in [-1,1]:
        box((.169*s,.926,.122),(.096,.135,.079),leather,CLOTH)
        oval((.169*s,.945,.166),(.012,.01,.007),trim,IRON)
    finish(.006,.113,False)
    raider(key,'head',Y*1.594)
    oval(O,(.143,.174,.145),0x382a26 if med else lead,CLOTH,14,9)
    loft([(Y*y,w,d) for y,w,d in [(.016,.168,.17),(.068,.16,.167),(.128,.14,.14),(.173,.11,.108),(.199,.048,.049),(.203,.005,.005)]],plate,IRON if idx else CLOTH,16)
    hoop(Y*.036,.165,.011,trim,IRON,Y,18)
    loft([((0,-.147,.017),.108,.119),((0,-.091,.04),.144,.143),((0,-.021,.016),.151,.151)],hue if idx==0 else plate,IRON if guarded else CLOTH,12)
    if idx==0:
        loft([((0,-.103,-.087),.172,.114),((0,.058,-.038),.175,.149),((0,.176,-.047),.159,.133),((0,.236,-.064),.067,.066)],hue,CLOTH,12)
    if idx==2:
        box((0,-.022,.167),(.02,.166,.027),trim,IRON)
        for s in range(-3,4):box((s*.027,-.081,.184-abs(s)*.011),(.008,.049,.008),ash,CHAR)
        loft([(Y*.189,.024),((0,.333,-.058),.05),((0,.36,-.156),.05),((0,.276,-.271),.028)],0xb53c28,FUR,9,Z)
    if idx>=3:
        for s in [-1,1]:
            box((s*.152,0,0),(.059,.118,.084),iron,IRON)
            tube((s*.122,.082,.156),(s*.122,.101,.191),.023,.021,trim,IRON)
    finish(.003,.043,False)
    raider(key,'eyes',Y*1.594)
    if med:
        for s in [-1,1]:oval((s*.053,.002,.143),(.027,.0075,.009),wax,GLASS,7,4)
    else:box((0,.001,.159),(.193,.017,.015),0xff7436,GLASS)
    finish(.001,0,False)
    raider(key,'leg',(-.121,.81,0))
    loft([((0,y,z),w,d) for y,z,w,d in [(.091,0,.084,.088),(-.024,0,.113,.119),(-.21,.018,.101,.103),(-.321,.026,.071,.087),(-.413,.021,.056,.06)]],hue if bot else 0x544637,CLOTH if not bot else IRON,10)
    oval((0,-.349,.086),(.079,.104,.062),plate,IRON)
    finish(ao=0)
    raider(key,'foot',(-.121,.43,0))
    loft([((0,y,z),w,d) for y,z,w,d in [(.053,.014,.063,.08),(-.047,.014,.084,.087),(-.123,.002,.081,.092),(-.279,0,.052,.059),(-.358,0,.059,.07)]],plate if guarded else leather,IRON if guarded else CLOTH,10)
    for y in [-.129,-.272]:hoop(Y*y,.088 if y>-.15 else .064,.009,trim,IRON)
    oval((0,-.359,.041),(.08,.067,.141),lead if guarded else hide,CHAR)
    box((0,-.41,.046),(.157,.038,.25),ash,CHAR)
    finish(.008,.05,False)
    for s in [-1,1]:
        raider(key,'arm '+str(s),(.251*s,1.363,0))
        fist=V((s*.036,-.561,.031))
        loft([(O,.081),((s*.036,-.131,-.017),.104),((s*.059,-.267,-.027),.072),(fist+Y*.194,.081),(fist+Y*.035,.052)],hue,CLOTH,10)
        oval((s*.021,-.019,0),(.128,.134,.151),plate,IRON,12,6)
        hoop((s*.021,-.086,0),.121,.009,trim,IRON)
        tube(fist+Y*.226,fist+Y*.044,.083,.058,plate,IRON,10)
        hoop(fist+Y*.09,.065,.009,trim,IRON)
        oval(fist,(.073,.085,.073),hide,CLOTH)
        for j in range(4):oval(fist+V((s*.04,.024,-.044+.029*j)),(.038,.052,.017),leather,CLOTH,6,4)
        if s==1:
            tube(fist-Z*.17,fist+Z*.262,.023,.025,timber,WOOD,10)
            if med:
                if idx==0:
                    loft([(fist+Z*.168,.026),(fist+Z*.29,.071),(fist+Z*.446,.011)],0x776554,CHAR,7,Z)
                else:
                    tube(fist+Z*.127-X*.119,fist+Z*.127+X*.118,.016,.016,trim,IRON)
                    loft([(fist+Z*.146,.039,.016),(fist+Z*.491,.039,.011),(fist+Z*.641,.001,.001)],steel,IRON,4,Z,X,smooth=False)
            else:
                box(fist+Z*.19,(.125,.18,.36),iron,IRON)
                tube(fist+Z*.293,fist+Z*.647,.066,.034,lead,IRON,12)
                for j in range(5):hoop(fist+Z*(.42+j*.041),.061-.003*j,.01,trim,IRON,Z,10)
        elif med:
            center=fist+Y*.151-X*.055
            tube(center-X*.023,center+X*.021,.272,.262,hue,WOOD,18)
            hoop(center-X*.025,.266,.016,trim,IRON,X)
            oval(center-X*.036,(.074,.095,.095),plate,IRON)
            for a in range(10):oval(center-X*.052+.217*(Y*cos(a*.628)+Z*sin(a*.628)),(.008,.012,.012),trim,IRON,6,3)
        else:box(fist+Y*.147-X*.046,(.065,.291,.135),plate,IRON)
        finish(.004,.053,False)
    signal(key,2.04)
raider('Drone','body',Y*1.58)
oval(O,(.249,.137,.226),iron,IRON,14,8)
for s in [-1,1]:
    for z in [-1,1]:
        p=V((s*.398,.085,z*.251))
        block(O,p,.054,.069,lead,IRON)
        hoop(p,.196,.016,iron,IRON,Y,18)
        tube(p-Y*.067,p+Y*.047,.046,.032,lead,IRON)
        for j in range(3):block(p+Y*.014,p+Y*.022+.185*(X*sin(2.094*j)+Z*cos(2.094*j)),.033,.009,steel,IRON,Y)
    path([(s*.127,-.067,.05),(s*.177,-.197,.03),(s*.177,-.197,-.18)],.012,lead,IRON)
    oval((s*.213,0,.083),(.021,.024,.032),0xff5e29,GLASS)
finish(.004,.063,False)
raider('Drone','head',(0,1.54,.174))
oval(O,(.112,.096,.121),lead,IRON)
hoop(Z*.096,.064,.009,steel,IRON,Z);finish(ao=0)
raider('Drone','eyes',(0,1.54,.174))
oval(Z*.107,(.059,.052,.021),0xff6633,GLASS);finish(ao=0);signal('Drone',1.99)

for j,title in enumerate(['Axe flake','Axe haft','Axe binding','Hoe flake','Hoe haft','Hoe binding','Straight branch','Dry gourd','River clay','Reed heads','Fiber plant','Pearl shell']):
    begin('Found '+title,((j%6-2.5)*1.2,0,-4.4-1.5*(j//6)),'Gathering')
    if j in [0,3]:
        loft([((x,y,z),w,d) for x,y,z,w,d in [(-.24,.021,.03,.007,.037),(-.139,.012,.013,.066,.086),(.076,-.004,.01,.089,.131),(.201,.021,-.02,.056,.094),(.239,.027,-.021,.014,.021)]],0x797672,CHAR,9,X,Y,jitter=.234,smooth=False)
        for q in range(5):
            p=V((U(-.17,.145),.038,U(-.064,.065)))
            tube(p,p+X*U(.033,.085)-Y*.012,.023,.002,0xafa498,CHAR,4)
    elif j in [1,4,6]:
        half=.466 if j==6 else .38
        loft([((half*i/4,.015*sin(i),.023*cos(i)),.039-.003*i) for i in range(-4,5)],timber,WOOD,11,X,Y,.107)
        for i in range(5):
            p=V((U(-.21,.31),.012,U(-.024,.022)))
            tube(p,p+V((.14,.048 if j!=6 else .008,U(-.138,.129) if j!=6 else .033)),.018,.006,oak,WOOD,7,.09)
    elif j in [2,5]:
        for q in range(4):
            path([V((.196*sin(a*.28+q),-.014+.013*q+.02*sin(a*.81),.179*cos(a*.28+q)+q*.014)) for a in range(27)],.012,tone(0x85703b,U(.81,1.24)),REED,6)
        for m in [-1,1]:wrap(X*m*.188-Z*.019,Z,.045,5,.011,rope)
    elif j==7:
        loft([((.031*sin(y*15),y,0),w) for y,w in [(-.021,.047),(.001,.103),(.066,.133),(.149,.141),(.21,.116),(.266,.057),(.318,.044),(.359,.072),(.411,.075),(.454,.039),(.452,.009)]],0xbb7e39,REED,23,Y,X,.052)
        path([(-.004,.44,0),(.019,.512,-.014),(.084,.536,-.053)],.014,oak,WOOD,9)
    elif j==8:
        for i in range(13):
            oval((U(-.201,.191),U(.021,.079),U(-.169,.164)),(.129,.098,.103),tone(0x9f6247,U(.67,1.09)),CHAR,8,4,U(-.381,.38))
    elif j in [9,10]:
        for i in range(16 if j==9 else 6):
            a=i*2.4;v=X*sin(a)+Z*cos(a)
            p=v*U(.01,.261 if j==9 else .13)-Y*.09
            endp=p+v*U(.026,.163)+Y*U(.553,1.127 if j==9 else .922)
            tube(p,endp,.008,.003,0x869448,LEAF,5)
            if j==9:oval(endp,(.019,.118,.019),tone(0x996636,U(.75,1.1)),FUR,7,5,.082)
            for q in range(6):
                y=q*2.4+a;d=X*cos(y)+Z*sin(y);stem=p.lerp(endp,.17+.112*q)
                for u in ([-1,0,1] if j==10 else [0]):
                    leafdir=Q(Y,u*.49)@d
                    blade(stem,stem+leafdir*(U(.117,.219) if j==10 else .359)+Y*(.058 if j==10 else .259),.032 if j==10 else .018,U(.031,.132),tone(0x5e853d if j==10 else 0x888732,U(.72,1.18)),5,U(-.47,.47))
    elif j==11:
        for i in range(-15,16):
            p=V((.34*sin(i*.072),.027,.33*cos(i*.072)))
            loft([(O,.004),(p*.27+Y*.034,.021),(p*.68+Y*.06,.031),(p,.016)],tone(0xd0b68d,U(.77,1.09)),CHAR,8,p,X)
    finish(.002,.039,False)
begin('Flash',(3.3,.5,-3),'Arms')
oval((0,0,.034),(.027,.032,.127),wax,GLASS,9,5)
for j in range(10):
    tube(O,(.066*sin(j*2.4),.079*cos(j*2.4),U(.052,.149)),.014,.0003,wax,GLASS,5)
finish(ao=0)
# Blender to Unity FBX example for a static untextured prop.
begin('RF_Wood_GrainScoop',O,'Utensils')
loft([((0,.012,0),.023,.041),((0,.021,0),.043,.066),((0,.056,0),.057,.076),((0,.061,0),.058,.077),((0,.064,0),.054,.071),((0,.033,0),.036,.056),((0,.023,0),.02,.039)],0xac7e4f,WOOD,16,Y,X,.035)
loft([((0,.042,.037),.018),((0,.071,.097),.014),((0,.153,.211),.012),((0,.181,.249),.017),((0,.185,.26),.009)],timber,WOOD,10,Z)
finish(.001,.051,False)
parts.pop()
item=bpy.data.objects['RF_Wood_GrainScoop']
item.select_set(True);bpy.context.view_layer.objects.active=item
bpy.ops.export_scene.fbx(filepath=str(out/'RF_Wood_GrainScoop.fbx'),use_selection=True,object_types={'MESH'},bake_anim=False,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,colors_type='SRGB',use_custom_props=False,path_mode='STRIP')
item.location=xyz((.21,.867,-.081))

with (out/'Hearth.meshpack').open('wb') as f:
    f.write(struct.pack('<i',len(parts)))
    for title,count,data,ix in parts:
        f.write(title.encode('ascii').ljust(40,b'\0'))
        f.write(struct.pack('<ii',count,len(ix)));f.write(data);f.write(np.array(ix,dtype='<i4').tobytes())
(out/'catalog.txt').write_text('\n'.join(result))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Hearth.blend'),compress=True)
print(len(parts),'meshes',total,'tris', round(time.time()-start,2),'s')

"""blender -b --factory-startup -P CoastalTrees.py -- Temp/BasinWaymarks"""
import bpy, math, random, struct, sys
from mathutils import Vector
from pathlib import Path

dest=Path(sys.argv[sys.argv.index('--')+1])
dest.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
up=Vector((0,0,1))
def radial(a):
    return Vector((math.cos(a),math.sin(a),0))
def tone(c,k):
    return tuple(min(255,int(((c>>s)&255)*k)) for s in (16,8,0))
R=random.uniform

class Part:
    def __init__(self):
        self.v=[]; self.tri=[]; self.rgb=[]; self.wind=[]
    def point(self,p,col,w=0):
        self.v.append(p); self.rgb.append(col); self.wind.append(w)
        return len(self.v)-1
    def branch(self,line,radii,sides):
        t=len(self.v)
        axis=(line[-1]-line[0]).normalized()
        u=axis.orthogonal().normalized()
        offset=R(0,6)
        ridges=[R(.89,1.1) for _ in range(sides)]
        for j,p in enumerate(line):
            axis=(line[min(j+1,len(line)-1)]-line[max(j-1,0)]).normalized()
            v=axis.cross(u).normalized()
            u=v.cross(axis).normalized()
            for k in range(sides):
                a=2*math.pi*k/sides+offset+.045*j
                pos=p+(u*math.cos(a)+v*math.sin(a))*radii[j]*ridges[k]
                self.point(pos,tone(0x92765b,ridges[k]*.95))
                if j:
                    a=t+(j-1)*sides+k; b=t+(j-1)*sides+(k+1)%sides
                    self.tri.extend(((a,b,b+sides),(a,b+sides,a+sides)))
        last=len(self.v)-sides
        for k in range(1,sides-1):self.tri.append((last,last+k,last+k+1))
    def leaf(self,p,d,length,hue,lum):
        # Keep the two random draws per leaf. This keeps every attachment on
        # its original twig and the wind weight at the joint exactly zero.
        length*=.86
        side=up.cross(d).normalized()*length*R(.137,.184)
        side.z=R(-.42,.42)*side.length
        near=p+length*d*.285+up*length*.084
        far=p+length*d*.688+up*length*.092
        tip=p+length*d+side*.13
        a=self.point(p,tone(hue,lum*.56),0)
        self.point(near+side*.94,tone(hue,lum*.77),.068)
        self.point(near-side,tone(hue,lum*.89),.078)
        self.point(far+side*.84+up*length*.033,tone(hue,lum*.91),.19)
        self.point(far-side*.72,tone(hue,lum*1.03),.17)
        self.point(tip,tone(hue,lum*1.12),.235)
        self.tri.extend(((a,a+2,a+1),(a+1,a+2,a+3),(a+3,a+2,a+4),(a+3,a+4,a+5)))
    def export(self,name,i):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.v,[],self.tri)
        mesh.update()
        colours=mesh.color_attributes.new(name='Tint',type='BYTE_COLOR',domain='POINT')
        for v,c in zip(colours.data,self.rgb):v.color_srgb=(*[x/255 for x in c],1)
        obj=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(obj)
        obj.location=(3.55*(i%3),4*(i//3),0 if name.startswith('Flare') else .65)
        for poly in mesh.polygons:poly.use_smooth=True
        with (dest/(name+'.bin')).open('wb') as f:
            f.write(struct.pack('<ii',len(self.v),len(self.tri)))
            for k,v in enumerate(mesh.vertices):
                p=v.co;n=v.normal
                f.write(struct.pack('<fffBBBffff',p.x,p.z,p.y,*self.rgb[k],self.wind[k],n.x,n.z,n.y))
            for a,b,c in self.tri:f.write(struct.pack('<iii',a,c,b))

def flare(index):
    """Build a broad root collar as one bark surface. The upper ring fits
    the original axe cut at 43.4 cm. A separate seed preserves every bough."""
    rand=random.Random(14291+index*151)
    n=48
    tree=Part()
    count=(6,5,7,6,7,5)[index]
    phase=index*2.399+.43
    roots=[]
    for k in range(count):
        angle=phase+(k+rand.uniform(-.14,.14))*math.tau/count
        reach=rand.uniform(.268,.323) if k==0 else rand.uniform(.158,.292)
        width=rand.uniform(.158,.211)
        roots.append((angle,reach,width,rand.uniform(-.245,.245)))
    # Below-ground shelf, toe, arch, shoulder, stem and cut.
    rings=[(-.069,.398,1.17,1),(.026,.388,1.04,.94),(.098,.374,.696,.71),
           (.198,.361,.323,.37),(.323,.348,.098,.12),(.434,.34,0,0)]
    for j,(top,base,weight,sweep) in enumerate(rings):
        for k in range(n):
            a=k*math.tau/n
            swell=.007*math.cos(3*a+phase)+.005*math.sin(8*a+2*phase)
            for az,length,width,turn in roots:
                d=a-az-turn*sweep
                # Broad at the shoulder, curving into a narrower toe.
                falloff=width*(1.34-.34*sweep)
                swell+=length*math.exp((math.cos(d)-1)/(falloff*falloff))
            if index==0:
                # Ground beside the binding on the first tree is packed down.
                # Turn the flare into the soil before it reaches the coiled rope.
                bearing=math.atan2(-.2191,-.76)
                swell*=1-.955*math.exp((math.cos(a-bearing)-1)/.145)
            y=top
            if 0<j<len(rings)-1:
                y+=.009*math.sin(4*a+phase)*math.sin(math.pi*j/(len(rings)-1))
            tree.point(radial(a)*(base+weight*swell)+up*y,
                       tone(0x78604b,.87+.10*math.sin(9*a+phase)+.13*min(1,2*swell)))
            if j:
                x=(j-1)*n+k
                b=(j-1)*n+(k+1)%n
                tree.tri.extend(((x,b,x+n),(x+n,b,b+n)))
    # Separate cap normals. The buried end may be concave between two roots.
    for start,direction in ((0,-1),((len(rings)-1)*n,1)):
        middle=tree.point(up*tree.v[start].z,tone(0x78604b,1))
        edge=len(tree.v)
        for k in range(n):
            tree.point(tree.v[start+k],tree.rgb[start+k])
        for k in range(n):
            tree.tri.append((middle,edge+k,edge+(k+direction)%n))
    return tree

for i in range(6):
    random.seed(4251+i*87)
    bark,leaves=Part(),Part()
    h=(2.96,3.48,2.69,3.26,2.83,3.61)[i]
    az=i*2.4+.33
    bend=radial(az)*R(.15,.34)
    breeze=Vector((-.23,.07,0))
    # Leave headroom for circling the bole, even at the top of a jump.
    # Extend the clear stem below the first fork. Move the limbs, twigs
    # and their attached leaves together, keeping the old growth pattern.
    first=(.215,.358,.249,.303,.417,.259)[i]
    clearance=(1.56,.92,1.41,1.19,1.06,1.28)[i]
    def trunk(u):
        return up*(h*u+clearance*min(u/first,1))+bend*(u+.34*math.sin(7*u))+breeze*u*u
    # The trunk overlaps the axe notch at 0.85 metres above ground.
    stem=[Vector((0,0,.168)),Vector((0,0,.24)),trunk(.08),trunk(.128),trunk(.19),trunk(.29),trunk(.43),trunk(.57),trunk(.71),trunk(.85),trunk(.98)]
    bark.branch(stem,[.316,.301,.288,.266,.24,.189,.147,.108,.08,.052,.012],16)
    # Uneven tiers of older side limbs and steeper leaders. Each tree has a
    # different clear bole, but the entire stem below the forks stays registered
    # to the same felling hinge. Keep leaf placement on its own random stream.
    growth=random.Random(3463+329*i)
    crown_top=(.847,.922,.787,.851,.878,.895)[i]
    weight=[.72,1.52,.63,1.27,.56,1.53,1.18,.59]
    growth.shuffle(weight)
    lower=(11,32,17,23,36,12)[i]
    lean=(-.25,.21,.11,-.36,.33,-.16)[i]
    for j in range(9):
        u=first+(crown_top-first)*sum(weight[:j])/sum(weight)
        base=trunk(u)
        a=az+j*2.399+growth.uniform(-.42,.42)
        f=radial(a)
        reach=(1.10-.062*j)*R(.79,1.15)
        lift=(.75-.025*j)*R(.72,1.19)
        size=math.hypot(reach,lift)*growth.uniform(.91,1.03)
        pitch=math.radians(lower+(65-lower)*j/9+growth.uniform(-8,8))
        sailing=1+lean*f.x
        end=base+size*(f*math.cos(pitch)*sailing+up*math.sin(pitch))+breeze*growth.uniform(.21,.83)
        # Downward bow on the older limbs. The exposed shoot turns back
        # toward the sun instead of following the same zigzag at every node.
        sweep=radial(a+math.pi*.5)*growth.uniform(-.19,.19)
        drop=math.cos(pitch)*size*growth.uniform(.054,.158)
        knee=base.lerp(end,growth.uniform(.28,.47))+sweep*.68-up*drop
        wrist=base.lerp(end,growth.uniform(.66,.79))+sweep-up*(drop*.52)+breeze*.16
        root=(.098-.0063*j)*growth.uniform(.84,1.11)
        bark.branch([base,knee,wrist,end],[root,root*.69,root*.393,.009],8)
        for s in range(5):
            angle=a+(-1 if s%2 else 1)*R(.58,1.64)
            p=knee.lerp(wrist,s*.5) if s<3 else wrist.lerp(end,.5*(s-2))
            b=p+radial(angle)*R(.21,.44)+up*R(.19,.47)
            joint=p.lerp(b,.54)+f*.084
            bark.branch([p,joint,b],[.027,.018,.005],5)
            for k in range(5):
                r=joint.lerp(b,k*.25)
                yaw=angle+k*2.4+R(-.28,.28)
                d=radial(yaw)*R(.21,.38)+up*R(.03,.31)+breeze*.39
                bark.branch([r,r+d],[.009,.003],4)
                hue=random.choice((0x718636,0x7e9a44,0x889e4a,0xa7ae4e,0x64904a,0x76884b))
                lum=(.79+.31*r.z/h)*R(.86,1.18)
                for l in range(10):
                    anchor=r+d*(.1+.1*l)
                    delta=radial(yaw+(.89 if l%2 else -.89)+R(-.62,.62))+up*R(-.42,1.01)
                    leaves.leaf(anchor,delta.normalized(),R(.138,.228),hue,lum)
    bark.export('Bole'+str(i),i)
    leaves.export('Sprays'+str(i),i)
    flare(i).export('Flare'+str(i),i)
bpy.ops.wm.save_as_mainfile(filepath=str(dest/'CoastalTrees.blend'))

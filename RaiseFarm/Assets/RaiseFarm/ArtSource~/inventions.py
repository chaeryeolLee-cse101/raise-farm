"""Raise Farm five invention art. Use build.py -- --annex invention0 OUTPUT (0..4)."""
def build(api,age):
    globals().update({k:v for k,v in api.items() if not k.startswith('__')})
    globals()[['stone','bronze','plough','water','powder'][age]]()

def haft(h=.32,c=0x795337,base=-.135):
    loft([((0,base,0),.019),((0,base+.025,0),.025),((0,.018,0),.020),((0,.125,0),.019),((.003,h-.07,.007),.023),((0,h,0),.02)],c,WOOD,14,jitter=.046)
    for y in [-.081,.116]:wrap(Y*y,Y,.021,3,.006,leather)

def spear(name,mat,length=.76,edge=.204):
    begin(name)
    haft(length,oak,-.45)
    wrap(Y*(length-.077),Y,.024,7,.009)
    loft([(Y*(length-.03),.018,.015),(Y*length,.034,.014),(Y*(length+.065),.044,.014),(Y*(length+edge),.001,.001)],mat,IRON,8,Y,X,.06)
    tube(Y*(length-.026)+Z*.014,Y*(length+edge)-Y*.008,.006,.001,mat,IRON)
    finish(.001,.044)

def dibble():
    # The origin remains the palm. Carve a tapered, charred digging point.
    begin('AshDibble')
    haft(1.048,0x895029,-.177)
    loft([((0,1.013,0),.022),((-.003,1.054,.007),.029),
          ((-.014,1.131,.02),.025),((-.019,1.216,.05),.018),
          ((-.019,1.26,.064),.003)],0x674125,WOOD,14,jitter=.077)
    loft([((-.019,1.218,.051),.017),((-.019,1.248,.060),.011),
          ((-.019,1.26,.064),.002)],0x41281a,WOOD,10,jitter=.06)
    wrap(Y*.975,Y,.023,6,.007)
    wrap(Y*.202,Y,.022,3,.005,leather)
    for j in range(3):
        tube((.006,.157+.014*j,.018),(-.012,.178+.014*j,.016),.002,.001,0xce984a,WOOD,6)
    finish(.002,.04)

def adze():
    # A full-length hoe. Keep the tang, flared edge and the grip unscaled.
    begin('BronzeAdze')
    haft(1.272,0x8e643b,-.195)
    tube((0,1.25,-.038),(0,1.25,.189),.031,.017,copper,IRON,14)
    tube((0,1.192,0),(0,1.274,0),.032,.034,0x94734a,IRON,14)
    wrap((0,1.133,0),Y,.025,6,.009)
    wrap((0,.286,0),Y,.022,4,.006,hide)
    loft([((0,1.25,.079),.022,.036),((0,1.241,.171),.055,.022),
          ((0,1.231,.238),.114,.018),((0,1.215,.293),.144,.003)],0xb87836,IRON,13,Z,X)
    block((-.14,1.22,.282),(.14,1.22,.282),.012,.015,brass,IRON)
    for s in [-1,1]:
        tube((s*.061,1.25,.195),(s*.119,1.234,.276),.005,.003,0x43756b,IRON)
        oval((s*.032,1.228,.003),(.007,.008,.008),brass,IRON,9,5)
    finish(.002)

def field_tools(api):
    globals().update({k:v for k,v in api.items() if not k.startswith('__')})
    dibble()
    adze()

def stone():
    dibble()
    begin('FlintKnife')
    haft(.165)
    loft([((0,.122,0),.022,.017),((0,.193,0),.054,.018),((-.012,.258,0),.042,.015),((-.042,.344,.012),.002,.002)],0x736c60,CHAR,9,Y,X,.21,smooth=False)
    for i in range(7):
        x=-.045+i*.0007
        tube((x,.164+.02*i,0),(x+.035,.18+.02*i,-.014),.005,.002,0xbeb3a0,CHAR,5)
    wrap(Y*.118,Y,.027,6,.008)
    finish(.001,.02)
    begin('HearthAxe')
    haft(.354)
    loft([((0,.307,-.068),.027,.043),((0,.311,-.015),.036,.051),((0,.303,.092),.026,.066),((0,.298,.168),.004,.076)],0x57534c,CHAR,10,Z,X,.08)
    wrap((0,.255,0),Y,.042,8,.012)
    for s in [-1,1]:tube((s*.038,.27,-.03),(s*.038,.347,.042),.008,.008,rope,REED)
    finish(.003)
    spear('RiverSpear',0x9b9990)
    begin('PineTorch')
    haft(.325)
    wrap((0,.198,0),Y,.042,10,.014,hide)
    flame(Y*.31,.145)
    finish(.003)
    begin('HearthRing')
    for i in range(13):
        a=tau*i/13
        oval((.51*cos(a),.073,.45*sin(a)),(.14,.095,.122),tone(0x6c6353,U(.65,1.13)),CHAR,9,5)
    for i in range(7):
        a=tau*i/7
        tube((.34*cos(a),0,.29*sin(a)),(.052*cos(a),.49,.05*sin(a)),.06,.044,bark,WOOD)
    flame(Y*.18,.46)
    finish()
    begin('BrushPit')
    oval((0,.012,0),(.55,.017,.41),0x24180d,CHAR,22,5)
    for i in range(21):
        a=i*tau/21
        oval((.54*cos(a),.038,.41*sin(a)),(.11,.05,.09),tone(0x614630,U(.82,1.17)),CHAR,8,4)
    for i in range(14):
        x=U(-.45,.45);z=U(-.305,.305)
        tube((x,.008,z),(x+.034,.155,z),.028,.001,end,WOOD,7)
    finish()
    begin('BearHide')
    oval((0,.72,-.02),(.365,.435,.52),0x452e21,FUR,18,12)
    oval((0,.87,.237),(.347,.395,.34),0x573829,FUR,17,10)
    for i in range(52):
        a=i*2.4;y=U(.55,1.08)
        v=V((.299*cos(a),y,.238+.241*sin(a)))
        tube(v,v-Y*U(.12,.25)-Z*.1,.049,.003,tone(0x492f1f,U(.73,1.33)),FUR,7)
    finish(.002)
    begin('BearMuzzle')
    oval((0,.147,.048),(.259,.247,.241),0x503728,FUR,16,11)
    oval((0,.086,.238),(.13,.101,.143),0x947559,FUR,16,9)
    oval((0,.129,.348),(.074,.057,.045),0x1e1914,FUR,12,7)
    for s in [-1,1]:
        oval((s*.173,.326,-.022),(.081,.089,.052),0x3d2919,FUR,12,8)
        oval((s*.102,.207,.263),(.022,.017,.019),0xf4ad51,GLASS)
    finish(.002)
    sword5('ScoutKnife',copper,.34)
    begin('WrappedArm')
    fist=V((.036,-.561,.031))
    loft([(O,.09),((.036,-.131,-.017),.105),((.059,-.267,-.027),.072),(fist+Y*.194,.081),(fist+Y*.035,.052)],0x7c6040,CLOTH,12)
    oval((.021,-.019,0),(.128,.134,.151),leather,CLOTH,12,8)
    tube(fist+Y*.226,fist+Y*.044,.083,.058,hide,CLOTH,12)
    wrap(fist+Y*.055,Y,.066,4,.013)
    oval(fist,(.073,.085,.073),hide,CLOTH)
    for j in range(4):oval(fist+V((.04,.024,-.044+.029*j)),(.038,.052,.017),leather,CLOTH,7,4)
    finish(.003)
    begin('Arrow')
    tube((0,-.121,0),(0,.35,0),.007,.008,end,WOOD)
    tube((0,.35,0),(0,.431,0),.022,.001,iron,IRON)
    for i in [-1,1]:block((0,-.05,0),(.03*i,-.145,0),.018,.005,straw,REED)
    finish()

def flame(p,h):
    for a in range(11):
        v=p+V((.29*cos(2.4*a),0,.29*sin(2.4*a)))*h
        loft([(v,h*.14),(v+Y*h*.33,h*.22),(v+Y*h*U(.54,1.14)+X*.039,.002)],0xff8e25 if a%3 else wax,GLASS,7)
def sword5(name,c,h=.49):
    begin(name)
    haft(.166,hide)
    block((-.099,.15,0),(.099,.15,0),.035,.028,brass,IRON)
    loft([(Y*.157,.044,.012),(Y*.22,.036,.014),(Y*(h+.064),.027,.01),((-.01,h+.155,0),.001,.002)],c,IRON,8,Y,X)
    tube((0,.154,-.012),(0,h+.108,-.007),.005,.001,brass,IRON,6)
    finish(.002,.05)

def sickle(name,c,length=.36,radius=.167):
    begin(name)
    haft(.23,0x894822)
    wrap(Y*.156,Y,.026,6,.008)
    for strip in range(2):
        pts=[];faces=[]
        for i in range(19):
            t=i/18
            a=t*2.89-.12
            mid=V((radius*(cos(a)-1),.223+length*.47*sin(a),.026*t))
            along=V((cos(a),sin(a),.026)).normalized()
            wide=.033*(1-t**4)+.002
            for d in ([-1,-.64] if strip else [-.64,1]):
                q=mid+along*wide*d
                pts.extend([q+Z*.004,q-Z*.004])
            if i:
                for k,l in [(0,1),(1,3),(3,2),(2,0)]:faces.append([4*i+k-4,4*i+l-4,4*i+l,4*i+k])
        shape(pts,faces,0xe3c490 if strip else c,IRON,Y,False,False)
    for i in range(2):oval((-.008*i,.232+.021*i,-.012),(.009,.009,.008),brass)
    finish(.002,.03)

def bow5(name,color):
    begin(name)
    a=[]
    for j in range(-12,13):
        u=j/12
        a.append(V((.032*sin(u*pi),.516*u,.126*sin(pi*abs(u))-.077*u*u)))
    for j in range(24):
        w=.024-.01*abs(j/12-1)
        tube(a[j],a[j+1],w,w,color,WOOD,9)
    wrap((0,-.063,.006),Y,.026,12,.011,hide)
    tube(a[0],a[-1],.002,.002,rope,REED,6)
    for s in [-1,1]:
        tube(a[12+s*10],a[12+s*12],.019,.012,brass,IRON,8)
    finish(.002,.034)

def bronze():
    adze()
    sickle('BronzeHook',0xb17333)
    spear('CastPike',copper,.69,.29)
    bow5('MulberryBow',0xa35d25)
    begin('HideShield')
    haft(.168)
    for i in range(-4,5):
        x=i*.069
        box((x,0,.072-x*x*.6),(.071,2*sqrt(.328**2-x*x),.049),tone(0x6b3e21,U(.78,1.1)),CLOTH)
    hoop((0,0,.057),.32,.026,leather,CLOTH,Z,42)
    hoop((0,0,.064),.29,.009,copper,IRON,Z,38)
    for i in range(14):
        a=tau*i/14
        oval((.287*sin(a),.287*cos(a),.034),(.014,.014,.014),brass)
    for y in [-.09,.128]:tube((0,y,-.01),(0,y,.078),.017,.019,iron,IRON)
    finish()
    begin('CastBell')
    for side in [-1,1]:
        tube((.263*side,0,0),(.263*side,1.31,0),.052,.04,bark,WOOD)
        wrap((.263*side,1.17,0),Y,.061,5,.018)
    box((0,1.243,0),(.73,.097,.093))
    hoop((0,1.12,0),.084,.02,brass,IRON,Z)
    loft([((0,.59,0),.243),((0,.64,0),.221),((0,.733,0),.177),((0,.977,0),.152),((0,1.04,0),.092)],0x996f39,IRON,20)
    for y in [.62,.684,.92]:hoop((0,y,0),.171+max(.79-y,0)*.32,.009,brass)
    tube((0,.3,0),(0,.8,0),.013,.013,rope,REED)
    oval((0,.36,0),(.07,.081,.08),brass)
    finish()
    sword5('ChiefSteel',steel)

def draft(name,hideColor,ox):
    begin(name)
    hue=hideColor
    oval((0,.925,-.036),(.31,.348,.645),hue,FUR,21,12)
    oval((0,.956,-.475),(.294,.334,.292),tone(hue,.86),FUR,16,10)
    loft([((0,.91,.329),.286,.297),((0,1.126,.53),.247,.268),((0,1.297,.684),.184,.191)],hue,FUR,14)
    oval((0,1.317,.739),(.172,.219,.222),tone(hue,.91),FUR,18,11)
    oval((0,1.18,.88),(.143,.164,.208),hue,FUR,16,9)
    oval((0,1.107,1.004),(.152,.1,.127),0x4b3531,FUR,12,7)
    for s in [-1,1]:
        oval((s*.095,1.13,1.094),(.025,.014,.017),ash,CHAR)
        oval((s*.145,1.341,.837),(.031,.024,.027),0x281d19,CHAR)
        oval((s*.176,1.433,.682),(.053,.111,.061),tone(hue,.77),FUR,10,6,.31*s)
        if ox:
            loft([((s*.081,1.439,.76),.061),((s*.281,1.51,.82),.042),((s*.392,1.599,.81),.021),((s*.412,1.712,.796),.002)],0xe5cc94,CHAR,11)
        tube((s*.162,1.139,.961),(s*.191,1.485,.702),.017,.022,hide,CLOTH)
        tube((s*.165,1.178,.944),(s*.317,1.01,-.608),.012,.009,rope,REED)
    if not ox:
        for i in range(14):
            p=V((0,1.258+.021*i,.254+.026*i))
            tube(p,p+V((.06,.128,-.132)),.074,.01,0x2b1a12,FUR,8)
    path([V((0,1.131,-.69)),V((0,.81,-.81)),V((-.056,.374,-.86))],.031,hide,FUR)
    oval((-.059,.336,-.851),(.062,.162,.041),0x35241a,FUR)
    for i in range(-3,4):hoop((0,.924,.204+i*.017),.339,.014,leather,CLOTH,Z,24)
    finish(.004,.094)
    begin(name+'Leg')
    loft([((0,.098,0),.112,.14),((0,-.158,0),.103,.107),((0,-.331,-.044),.074,.069),((0,-.411,-.033),.079,.081),((0,-.629,.012),.048,.059),((0,-.724,.036),.057,.068)],hue,FUR,12)
    loft([((0,-.803,.07),.079,.111),((0,-.746,.061),.074,.087),((0,-.692,.034),.057,.071)],ash,CHAR,10)
    finish(.001,.042)
def plough():
    begin('TraceRope')
    tube(O,Y,.012,.012,rope,REED,8)
    finish()
    draft('Ox',0x7b5031,True)
    draft('Mount',0x70472b,False)
    begin('Share')
    box((0,1.192,.356),(1.02,.081,.119),oak)
    for s in [-1,1]:
        block((s*.409,1.162,.326),(s*.156,.267,-1.442),.055,.06,timber)
        block((s*.075,.137,-1.18),(s*.28,.728,-1.927),.054,.055,oak)
        wrap((s*.406,1.122,.343),Y,.063,4,.019)
    loft([((0,.09,-.811),.021,.061),((0,.135,-1.022),.17,.091),((0,.149,-1.331),.243,.157)],iron,IRON,12,Z)
    block((0,.161,-1.373),(0,.051,-.902),.29,.032,steel,IRON)
    finish()
    begin('PloughGrip')
    haft(.174)
    for s in (0,1):
        a=X*(-.34*s)
        if s:tube(a-Y*.11,a+Y*.179,.026,.019,timber)
        block(a-Y*.092,(a*.4-X*.082-Y*.175+Z*.451),.051,.043)
        wrap(a+Y*.101,Y,.027,5,.01)
    block((-.34,-.08,0),(0,-.08,0),.039,.032)
    block((-.173,-.125,.319),(-.173,-.062,.79),.08,.095)
    loft([((-.173,-.17,.734),.171,.064),((-.173,-.18,.884),.149,.061),((-.173,-.192,1.036),.006,.02)],iron,IRON,9,Z,X)
    finish(.003)
    sickle('IronHook',0x76777a,.427,.202)
    sword5('IronEdge',0xa3a599,.53)
    spear('LongPike',steel,.921,.32)
    bow5('HornBow',0x654128)
    begin('StoneGate')
    for s in [-1,1]:
        for j in range(7):
            box((s*.496,.096+j*.186,0),(.427+U(-.048,.02),.179,.362),tone(0x827669,U(.84,1.175)),CHAR)
        box((s*.267,.55,0),(.095,1.1,.241))
    for j in range(-2,3):box((j*.087,.52,0),(.082,1.026,.127),bark)
    for y in [.23,.88]:box((0,y,.08),(.55,.061,.04),iron,IRON)
    finish(.011)
    begin('TowerDeck')
    for s in [-1,1]:
        for k in [-1,1]:tube((s*.507,0,k*.445),(s*.404,2.1,k*.386),.064,.054,bark,WOOD,11)
        block((s*.46,.3,-.384),(s*.46,1.465,.36),.058,.067)
        box((s*.435,2,0),(.047,.062,.915),oak)
    for i in range(-4,5):box((i*.13,1.675,0),(.127,.096,1.06),tone(oak,U(.81,1.3)))
    for i in range(7):box((0,.17+i*.218,-.448),(.956,.049,.061),timber)
    finish()
    crossbow('FirstBolt',False)
def crossbow(name,repeating):
    begin(name)
    haft(.121)
    block((0,.082,-.129),(0,.14,.719),.098,.079,0x784521)
    box((0,.195,.412),(.023,.011,.65),steel,IRON)
    for s in [-1,1]:
        a=V((.391*s,.153,.477))
        block((0,.149,.663),(.23*s,.151,.609),.049,.037)
        block((.23*s,.151,.609),a,.04,.026)
        tube(a,(0,.193,.162),.004,.004,rope,REED)
        tube((.035*s,.176,.18),(.035*s,.176,.66),.009,.009,brass,IRON)
    if repeating:
        box((0,.257,.321),(.143,.149,.342),timber)
        for i in range(5):tube((-.048+.024*i,.341,.279),(-.048+.024*i,.341,.618),.009,.008,end,WOOD)
    finish()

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

def grainfield(sorghum):
    begin("Sorghum" if sorghum else "Rice")
    for i in range(9):
        o=V(((i%3-1)*.279+U(-.035,.035),0,(i//3-1)*.235+U(-.05,.05)))
        for q in range(1 if sorghum else 2):
            a=U(0,2*pi)
            d=V((cos(a),0,sin(a)))
            h=U(.75,.99) if sorghum else U(.45,.68)
            top=o+Y*h+d*U(.041,.116)
            tube(o,top,.013 if sorghum else .006,.005,0xa59b3a,LEAF,6)
            for j in range(6):
                g=o.lerp(top,.08+.093*j);v=d*cos(j*2.28)+X*sin(j*2.28)
                blade(g,g+v*U(.19,.305)+Y*U(.06,.29),.049 if sorghum else .018,.14,tone(0x779737 if sorghum else 0x94a442,U(.68,1.15)),4,.66)
            if sorghum:
                for j in range(28):
                    v=j*2.4
                    p=top+Y*(j*.008)+V((cos(v),0,sin(v)))*(.05-.0016*j)
                    oval(p,(.027,.047,.028),tone(0xa9471e,U(.72,1.38)),REED,6,4)
            else:
                for j in range(2):
                    mid=top+d*.076+Y*(.08-j*.04)
                    g=mid+d*.11-Y*.062+X*(.05-j*.1)
                    path([top,mid,g],.004,0xc9b455,LEAF,5)
                    for k in range(10):
                        v=mid.lerp(g,k*.101)+V((.019*(k%2-.5),U(-.035,0),U(-.01,.01)))
                        oval(v,(.011,.024,.009),tone(0xe3b546,U(.84,1.24)),REED,6,4)
    finish()

def water():
    grainfield(False)
    begin("Paddy")
    box((0,0,0),(1.206,.006,.959),0x538480,GLASS)
    for j in range(23):
        box((U(-.494,.494),.006,U(-.393,.393)),(U(.038,.198),.004,.011),0xabc8ab,GLASS)
    finish()
    begin('SluiceKey')
    haft(.356,0x794023)
    for s in [-1,1]:
        block((0,.289,0),(.149*s,.328,0),.047,.045,oak)
        tube((.146*s,.298,0),(.146*s,.421,0),.015,.013,steel,IRON)
        wrap((.113*s,.32,0),X,.031,3,.007,rope)
    box((0,.374,0),(.305,.059,.03),iron,IRON)
    hoop((0,.421,0),.061,.009,brass,IRON,Z)
    finish(.004)
    begin("WaterHouse")
    for z in [-.23,.23]:
        for s in [-1,1]:
            block((s*.48,0,z),(s*.061,1.134,z),.097,.107,bark)
        box((0,1.163,z),(.435,.08,.124),oak)
    tube((0,1,-.32),(0,1,.35),.08,.078,iron,IRON)
    for x in [-.262,.262]:box((x,.312,-.431),(.08,.605,.081))
    for x in [-.274,.274]:box((x,.164,-.827),(.061,.21,1.94),bark)
    box((0,.141,-.818),(.5,.026,1.94),0x619b97,GLASS)
    finish(.006)
    begin('WaterGate')
    for y in [-.12,-.04,.04,.12]:box((0,y,-.434),(.459,.078,.067),oak)
    tube((0,.05,-.45),(0,.36,-.45),.028,.028,steel,IRON)
    hoop((0,.357,-.45),.068,.012,brass,IRON,Z)
    finish()
    begin('WaterWheel')
    for z in [-.117,.117]:
        hoop((0,0,z),.823,.052,oak,WOOD,Z,28,7)
        hoop((0,0,z),.73,.039,bark,WOOD,Z,28,7)
    for i in range(16):
        d=X*cos(i*pi/8)+Y*sin(i*pi/8)
        if i%2==0:block(O,d*.78,.09,.089)
        block(d*.732,d*.944,.328,.049,tone(0x805137,U(.82,1.2)),WOOD,Z)
    tube(-Z*.196,Z*.196,.147,.147,bark,WOOD,16)
    finish(.004)
    sickle("RiceKnife",0xb6afa2,.361,.221)
    sword5('Sabre',0xc2c6ba,.598)
    crossbow("Recurved",False)
    crossbow("Magazine",True)
    begin("Ballista")
    for x in [-.419,.419]:
        for z in [-.283,.283]:block((x,0,z),(x*.91,1.135,z),.09,.091,bark)
        block((x,0,-.28),(x,1,.28),.066,.061,timber)
    for i in range(6):box((0,1.126,i*.12-.3),(1.001,.086,.117),oak)
    box((0,1.31,0),(.29,.36,.36),bark)
    box((0,1.52,.06),(.139,.129,1.12),oak)
    for s in [-1,1]:
        block((0,1.531,.427),(s*.79,1.544,.163),.068,.073,iron,IRON)
        tube((s*.79,1.54,.163),(0,1.609,-.429),.01,.01,rope,REED)
    tube((0,1.615,-.451),(0,1.615,.787),.019,.015,timber,WOOD)
    tube((0,1.615,.785),(0,1.615,1),.061,.001,steel,IRON)
    finish(.006)
    begin('Moat')
    box((0,.045,0),(2.27,.068,.863),0x377a85,GLASS)
    for i in range(15):
        box((U(-.92,.92),.084,U(-.359,.359)),(.18,.006,.014),0x92b6af,GLASS)
        for s in [-1,1]:oval((i*.15-1.05,.06,.47*s),(.126,U(.09,.16),.091),tone(0x736a53,U(.7,1.14)),CHAR,7,4)
    finish()
    begin('SiegeRam')
    for s in [-1,1]:
        box((s*.42,.452,.81),(.078,.112,1.353),oak)
        for z in [.366,1.241]:
            block((s*.42,.47,z),(0,1.275,z),.079,.077,bark)
            hoop((s*.459,.286,z),.234,.055,iron,IRON,X)
            tube((s*.527,.286,z),(0,.286,z),.041,.043,oak,WOOD)
            for j in range(6):
                d=Y*cos(j*pi/3)+Z*sin(j*pi/3)
                p=V((s*.459,.286,z))
                block(p,p+d*.211,.033,.033)
    tube((0,.904,-.014),(0,.904,1.683),.141,.123,bark,WOOD)
    for z in [.2,1.49,1.64]:tube((0,.904,z),(0,.904,z+.068),.149,.15,iron,IRON)
    finish()
    begin("FirePipe")
    haft(.21)
    tube((0,.146,-.311),(0,.146,.659),.046,.044,bark,WOOD)
    tube((0,.146,.064),(0,.146,.744),.059,.055,brass,IRON,14)
    flame(V((.04,.207,.064)),.087)
    finish()

def axle(x,y,z,r):
    p=V((x,y,z))
    hoop(p,r,.038,iron,IRON,X,22,6)
    hoop(p,r-.043,.033,timber,WOOD,X,20,6)
    for j in range(10):
        a=j*pi/5;d=Y*cos(a)+Z*sin(a)
        block(p,p+d*(r-.052),.036,.034,timber)
    tube(p-X*.061,p+X*.061,.065,.061,brass,IRON)

def powder():
    grainfield(True)
    begin('Rake')
    haft(.415,0x8a5937)
    tube((-.235,.422,0),(.235,.422,0),.024,.027,timber,WOOD)
    for i in range(-4,5):
        x=i*.052
        tube((x,.422,0),(x,.433,.119),.014,.009,steel,IRON,8)
        tube((x,.433,.119),(x,.393,.175),.011,.002,iron,IRON,8)
    wrap((0,.346,0),Y,.023,7,.009)
    finish()
    begin('DrillGrip')
    for x in [0,-.34]:
        tube((x,-.12,0),(x,.147,0),.019,.021,oak,WOOD,14)
        wrap((x,.06,0),Y,.024,7,.008)
        block((x,-.09,-.02),(x,-.143,.66),.052,.048,timber)
        block((x,-.15,.445),(x,.045,.581),.045,.042,oak)
    for i in range(5):
        box((-.17,-.127+i*.035,.459+i*.021),(.47,.032,.026),tone(oak,U(.76,1.28)))
    for x in [-.394,.054]:box((x,-.065,.536),(.026,.179,.186),bark)
    for i in range(49):oval((U(-.366,.02),.021,U(.54,.599)),(.023,.018,.024),tone(0xaf5727,U(.72,1.28)),REED,6,4)
    for x in [-.314,-.17,-.026]:tube((x,-.132,.59),(x,-.381,.72),.027,.022,iron,IRON)
    finish(.003)
    begin("SeedBox")
    for s in [-1,1]:
        block((s*.22,.812,-.318),(s*.405,.452,-1.289),.054,.067,timber)
        box((0,.616,-1.108+.115*s),(1.147,.223,.031),oak)
        box((s*.536,.616,-1.108),(.062,.233,.267),bark)
    box((0,.686,-1.108),(1.044,.043,.209),0xbb642e,REED)
    for j in [-1,0,1]:
        tube((j*.438,.56,-1.108),(j*.438,.074,-1.382),.052,.034,iron,IRON)
    finish()
    begin("SeedAxle")
    for s in [-1,1]:axle(.647*s,0,0,.306)
    tube(X*-.7,X*.7,.052,.052,oak,WOOD)
    finish()
    sickle('GrainScythe',0x92958f,.496,.259)
    sword5("LongBlade",0xacb6ad,.659)
    begin('Matchlock')
    haft(.145,bark)
    block((0,.081,-.21),(0,.156,.751),.091,.086,0x6c3120)
    tube((0,.207,-.01),(0,.207,1.065),.049,.036,iron,IRON,14)
    tube((0,.207,1.067),(0,.207,1.069),.023,.022,0x181819,IRON)
    for z in [.041,.245,.557,.733,1.021]:
        tube((0,.207,z),(0,.207,z+.031),.051,.05,brass,IRON)
    hoop((0,.044,.112),.057,.008,brass,IRON,X)
    block((.038,.096,.012),(.055,.277,.141),.018,.025,brass,IRON)
    path([V((.071,.265,.089)),V((.063,.267,.158)),V((.069,.244,.183))],.009,rope,REED)
    flame(V((.069,.235,.187)),.036)
    finish()
    begin('ChargeCask')
    loft([((0,-.07,0),.103),((0,.069,0),.127),((0,.232,0),.104)],0x88432b,WOOD,16)
    for y in [-.037,.049,.157,.202]:
        hoop((0,y,0),.111 if y<0 or y>.197 else .122,.012,iron,IRON,Y)
    path([Y*.222,Y*.276,Y*.305+X*.073],.011,rope,REED)
    finish()
    begin('TowerGun')
    for x in [-.427,.427]:
        for z in [-.273,.273]:block((x,0,z),(x,.844,z),.127,.123,bark)
        axle(x,1.136,0,.273)
    for i in range(6):box((0,.801,i*.135-.34),(1.18,.141,.131),timber)
    box((0,1.078,0),(.492,.355,.762),0x7b3725,WOOD)
    tube((0,1.276,-.42),(0,1.276,.853),.209,.116,iron,IRON,18)
    for z in [-.401,.12,.743]:tube((0,1.276,z),(0,1.276,z+.076),.188-.078*z,.188-.078*z,brass,IRON,16)
    tube((0,1.276,.854),(0,1.276,.856),.084,.084,0x171210,CHAR,16)
    finish()
    begin('Earthwork')
    for i in range(8):
        x=i*.296-1.035
        h=U(.99,1.13)
        loft([((x,0,0),.494,.574),((x,.31,0),.39,.493),((x,h,0),.244,.261),((x,h+.093,0),.137,.13)],tone(0x6d4d37,U(.85,1.18)),CHAR,10,Y,X,.072)
        tube((x,0,.388),(x,.937,.273),.064,.046,bark,WOOD)
    finish()

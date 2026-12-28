"""Uses the same grain UVs, custom normals and contact shading as the granary."""
def build(api,section):
    globals().update({k:v for k,v in api.items() if not k.startswith('__')})
    if section.startswith('invention'):
        import runpy
        runpy.run_path(str(Path(__file__).with_name('inventions.py')))['build'](api,int(section[-1]))
    elif section=='field_tools':
        import runpy
        runpy.run_path(str(Path(__file__).with_name('inventions.py')))['field_tools'](api)
    elif section=='coastwear':
        import runpy
        runpy.run_path(str(Path(__file__).with_name('RaidWear.py')))['build'](api)
    elif section=='defences':
        defences()
    else:
        landscape(section)

def defences():
    for i in range(7):
        metal=[0xa88656,copper,iron,steel,0x384044,0x53665c,0x466675][i]
        wood=[bark,oak,timber,oak,0x7b604b,0x5b5244,0x584b39][i]
        begin('Palisade'+str(i))
        for j in range(-4,5):
            x=j*.143
            h=.68+U(-.042,.05)+.092*(abs(j)==4)+.016*i
            if i<3:
                tube((x,-.055,0),(x,h,.017),.079,.063,tone(wood,U(.78,1.21)),WOOD,12,.05)
            else:
                box((x,h*.5-.02,.006),(.127,h+.045,.103),tone(wood,U(.8,1.12)) if i<5 else metal,WOOD if i<5 else IRON)
            if i<5:
                loft([((x,h-.027,.017),.066),((x,h+.026,.018),.055),((x+U(-.012,.012),h+.163,.022),.002)],end if not i else metal,WOOD if not i else IRON,10,jitter=.045)
            else:box((x,h,.006),(.133,.045,.118),steel,IRON)
            for y in [.195,.54]:
                if i<2:wrap((x,y-.015,.01),Y,.076,3,.011)
                else:oval((x,y,.115),(.021,.022,.019),brass if i<4 else steel,IRON,8,4)
        for y in [.195,.54]:box((0,y,.083),(1.36,.077,.054),wood if i<3 else metal,WOOD if i<3 else IRON)
        if i>=4:
            for side in [-1,1]:block((0,.21,.14),(side*.54,.54,.14),.06,.045,metal,IRON,Z)
        if i==6:box((0,.55,.119),(1.22,.019,.018),teal,GLASS)
        finish(.005)
        begin('Snare'+str(i))
        for z in [-.14,.14]:
            box((0,.041,z),(1.19,.08,.081),wood,WOOD)
            for j in range(-4,5):
                x=.125*j+.025*(z>0)
                a=V((x,.035,z));b=a+V((U(-.016,.016),.218+U(-.035,.043),z*.67))
                tube(a,b,.036,.004,end if i==0 else metal,WOOD if i==0 else IRON,10)
                hoop(a+Y*.034,.039,.006,rope if i<3 else iron,REED if i<3 else IRON,Y,9,4)
        for side in [-1,1]:box((side*.5,.029,0),(.075,.058,.43),wood)
        if i>=4:hoop((0,.067,0),.126,.023,teal if i==6 else steel,GLASS if i==6 else IRON,Y,24,8)
        finish(.004)

def landscape(section):
    if section=='epochs':
        for i in range(7): epoch(i)
    else:
        surroundings()

def epoch(i):
    # Units are metres. Positive Y is up, the player approaches from +X.
    wood=[0x694129,0xa95628,0x4b3930,0x653726,0x4c3731,0x687677,0x283b47][i]
    panel=[0x775437,0xe2ab63,0x374653,0xe9ce95,0x9c4628,0xe5e1c8,0x445c70][i]
    lid=[0x967340,0x4eaca0,0x283038,0xbf603d,0x455156,0x36778e,0x223343][i]
    band=[rope,0xd89c53,0xb1afb2,0x704734,0xcf8e49,0x444e55,0x77e5dd][i]
    base=[0x59402b,0xbd8555,0x503129,0xcaaf80,0x6c4533,0xbfc4bf,0x283c48][i]
    body=WOOD if i<2 else IRON
    roofkind=REED if i==0 else WOOD if i==3 else IRON
    stripe=REED if not i else GLASS if i==6 else IRON
    begin('Granary'+str(i))
    h=[1.02,1.28,1.35,1.36,1.47,1.49,1.62][i]
    for a in [-1,1]:
        for b in [-1,1]:
            x=a*.56;z=b*.49
            box((x,.086,z),(.203,.18,.195),tone(bark,1.2) if i==0 else 0x696462,IRON)
            if i<2:
                tube((x,.08,z),(x,h,z),.085,.064,wood,WOOD,13,.04)
                wrap((x,h-.15,z),Y,.069,4,.014)
            else:
                box((x,(h+.14)*.5,z),(.115,h-.14,.125),wood,WOOD if i==3 else IRON)
                box((x,h-.13,z),(.145,.12,.147),band,stripe)
    for y in [.22,.78,h-.02]:box((0,y,0),(1.29,.084,1.16),wood,body)
    for side in [-1,1]:
        for t in range(6):
            y=.303+.083*t
            box((side*.587,y,0),(.058,.078,1.05),tone(panel,U(.82,1.09)),body)
            box((0,y,side*.538),(1.12,.078,.06),tone(panel,U(.82,1.12)),body)
        # Storage slot below the eaves, on each face.
        for x in [-.42,.42]:
            box((x,(h+.8)*.5,side*.513),(.205,h-.82,.079),panel,body)
        for z in [-.356,.356]:
            box((side*.556,(h+.8)*.5,z),(.075,h-.82,.192),panel,body)
        if i in [0,1,3]:
            for x in [-.45,.45]:
                block((x,.25,side*.58),(0,.77,side*.58),.047,.062,wood,WOOD,Z)
            for z in [-.42,.42]:
                block((side*.623,.28,z),(side*.623,.75,0),.046,.059,wood,WOOD,X)
        elif i in [2,4]:
            for x in range(-2,3):
                for y in [.305,.706]:
                    oval((x*.22,y,side*.58),(.028,.027,.02),band,IRON,9,4)
                    oval((side*.635,y,x*.19),(.02,.027,.028),band,IRON,9,4)
        else:
            for y in [.34,.68,.84]:
                box((0,y,side*.588),(1.22,.026,.023),band,stripe)
                box((side*.634,y,0),(.029,.026,1.05),band,stripe)
        if i>0:
            hoop((side*.657,.48,0),.122,.021,band,stripe,X,24,6)
            for n in range(3):tube((side*.654,.42,-.068+n*.062),(side*.654,.54-.027*(n%2),-.038+n*.058),.009,None,band,stripe)
        if i==1:
            for z in [-.408,.408]:
                tube((side*.66,.14,z),(side*.66,1.275,z),.091,.068,band,IRON,14)
                for y in [.22,.78,1.19]:
                    hoop((side*.66,y,z),.086,.014,0x358479,IRON,Y,18,6)
            for j in range(5):
                a=j*pi/4
                tube((side*.666,.47,0),(side*.666,.47+.18*sin(a),.218*cos(a)),.011,None,0xf6c965,IRON,8)
            box((side*.069,1.23,side*.616),(1.26,.14,.129),0xd39c53,IRON)
        if i==2:
            for z in [-.4,.4]:
                block((side*.697,.09,z),(side*.597,1.28,z),.085,.121,0x383d3c,IRON,Z)
                for y in [.33,.71,1.07]:
                    oval((side*(.745-y*.074),y,z),(.025,.037,.037),steel,IRON,10,4)
            box((0,.93,side*.595),(1.23,.151,.12),wood)
        if i==3:
            for x in [-.35,.35]:
                box((x,.16,side*.565),(.64,.224,.14),0xd4b182,WOOD)
            block((side*.643,.87,-.46),(side*.643,1.32,-.15),.057,.065,wood,WOOD,X)
            block((side*.643,.87,.46),(side*.643,1.32,.15),.057,.065,wood,WOOD,X)
        if i==5:
            box((side*.644,.65,0),(.092,.057,1.032),0x26576f,IRON)
            box((side*.63,1.41,0),(.09,.073,1.08),0x26576f,IRON)
            for z in [-.427,.427]:
                box((side*.65,.74,z),(.077,1.217,.074),0xe4dfcb,IRON)
    # Peaked thatch, a two-tier patinated copper canopy, gambrel tiles,
    # terracotta gables, factory clerestory, compact barrel roof, energy louvers.
    if i<4:
        slope=[.72,.52,.39,.83][i]
        for sign in [-1,1]:
            for k in range(6):
                x0=k/6*.84;x1=(k+1.22)/6*.84
                a=V((sign*x0,h+slope*(1-x0/.84),0))
                b=V((sign*x1,h+slope*(1-x1/.84),0))
                block(a,b,1.53,.061,lid,roofkind,Z)
                for n in range(-5,6):
                    z=(n+.14*(k%2))*.136
                    if i==0:
                        for s in [-.043,0,.043]:
                            tube(a+Z*(z+s)+Y*.024,b+Z*(z+s)+Y*.042,.025,.018,tone(lid,U(.75,1.2)),REED,6)
                    else:
                        block(a+Z*z+Y*.053,b+Z*z+Y*.043,.131,.039,tone(lid,U(.82,1.17)),roofkind,Z)
            for z in [-.775,.775]:
                block((0,h+slope+.032,z),(sign*.919,h-.055,z),.064,.102,wood,WOOD,Z)
        tube((0,h+slope+.073,-.822),(0,h+slope+.073,.822),.072,None,wood,WOOD,14)
        if i==1:
            for k in range(3): box((0,h+.55+k*.072,0),(.68-.16*k,.076,.92-.12*k),band if k==1 else lid,IRON)
            for edge in [-1,1]:
                tube((edge*.76,h+.018,-.779),(edge*.76,h+.018,.779),.046,None,band,IRON,16)
                for z in [-.78,.78]:
                    tube((edge*.757,h+.013,z),(edge*.93,h+.165,z),.052,.02,band,IRON,14)
                    oval((edge*.93,h+.185,z),(.031,.042,.031),0xdaa04a,IRON,12,6)
        if i==3:
            for z in [-.57,.57]:
                loft([((0,h,z),.57,.041),((0,h+.655,z),.023,.035)],panel,WOOD,14)
                box((0,h+.289,z*1.1),(.065,.664,.047),wood)
    elif i==4:
        box((0,h+.04,0),(1.56,.137,1.31),lid,IRON)
        for j in range(-6,7):box((.114*j,h+.131,0),(.051,.061,1.33),tone(lid,U(.85,1.2)),IRON)
        for x in [-.5,-.2]:
            tube((x,h,.38),(x,h+.73,.38),.106,.073,wood,IRON,18)
            for y in [h+.22,h+.61,h+.71]:hoop((x,y,.38),.081,.015,band,IRON)
        oval((.31,h+.12,0),(.332,.235,.387),panel,IRON,18,9)
    elif i==5:
        for n in range(-9,10):
            x=n*.08
            box((x,h+.32*(1-(x/.76)**2),0),(.092,.091,1.34),tone(lid,U(.88,1.21)),IRON)
        for side in [-1,1]:box((0,h,side*.64),(1.52,.087,.107),panel,IRON)
        box((0,h+.369,0),(.325,.081,.53),band,IRON)
    else:
        for k in range(3):
            box((0,h+k*.091,0),(1.61-k*.175,.065,1.42-k*.156),band if k==1 else lid,GLASS if k==1 else IRON)
        for n in range(9):box(((n-4)*.124,h+.265,0),(.106,.076,.97),panel,IRON)
        for k in range(2):hoop((0,h+.32+k*.05,0),.32-k*.11,.014,teal,GLASS,Y,28,5)
    finish(.005,.12)
    begin('Furrow'+str(i))
    # Keep the hand contact patch clear. Layer the bed edges low to the soil.
    for sign in [-1,1]:
        if i==0:
            for n in range(-4,5):
                oval((sign*.58,.013,n*.13),(.082,.045,.086),tone(base,U(.61,1.41)),WOOD,8,4)
            for n in range(-4,5):tube((n*.138,.025,sign*.463),(n*.136+.14,.027,sign*.454),.02,None,oak,WOOD,6)
        elif i in [1,3,5]:
            for n in range(-3,4):
                box((sign*.579,.039,n*.167),(.17,.087,.157),tone(base,U(.85,1.13)),body)
                box((n*.138,.033,sign*.517),(.134,.071,.154),tone(base,U(.88,1.13)),body)
            if i==3:box((sign*.68,.033,0),(.059,.038,1.2),0x488287,IRON)
        else:
            box((sign*.563,.057,0),(.182,.115,1.14),base,body)
            box((0,.054,sign*.515),(.99,.112,.104),base,body)
            for z in [-.45,.45]:oval((sign*.56,.121,z),(.029,.012,.034),band,stripe,8,4)
            if i==6:
                for z in [-.25,.25]:box((sign*.558,.118,z),(.018,.017,.404),band,stripe)
                box((0,.114,sign*.52),(.903,.018,.016),teal,GLASS)
        for j in range(2):
            x=sign*(.343+j*.089)
            tube((x,.012,-.41),(x,.012,.41),.041,.042,0x4d3321,WOOD,9,.07)
        if i==4:tube((sign*.63,.118,-.59),(sign*.63,.118,.59),.026,None,brass,IRON,12)
    if i in [1,3,5]:
        for sign in [-1,1]:
            for n in range(-5,6):
                if i==3:
                    box((n*.126,.021,sign*.611),(.125,.05,.09),0x6d9c96,IRON)
                elif i==1:
                    tube((sign*.688,.026,n*.103),(sign*.69,.037,n*.103+.093),.039,None,0xc79157,WOOD,8)
                else:
                    box((sign*.692,.023,n*.105),(.055,.048,.101),0x2579a2,IRON)
    finish(.004,.06)

def surroundings():
    for i in range(7):
        wall=[0x86603e,0xe3a666,0x706259,0xf2d39e,0xbb6237,0xf3ede2,0x889fb6][i]
        roof=[0xab823e,0x43928b,0x3e4653,0xb34a31,0x4b6069,0x3788ac,0x283650][i]
        trim=[rope,0xd59b4a,0xa1a197,0xede4a2,0xe18f46,0x3a6b8b,0x76f5ea][i]
        post=[bark,0x653a20,0x393c40,0x63381b,0x49322b,0x455054,0x334451][i]
        frame=WOOD if i<4 else IRON
        rim=REED if i==0 else GLASS if i==6 else IRON
        skin=REED if not i else WOOD if i==3 else IRON
        def start(prefix):begin(prefix+str(i))
        def pole(x,z,h,rad=.067):
            if i<2:tube((x,-.05,z),(x,h,z),rad*1.1,rad,post,WOOD,11,.04)
            else:box((x,h*.5-.025,z),(rad*1.76,h+.05,rad*1.76),post,frame)
            tube((x,h-.08,z),(x,h+.032,z),rad*1.26,rad*1.22,trim,rim,10)
        def pitch(x,z,h,dx,dz,rise):
            for side in (-1,1):
                for k in range(6):
                    f=k/6
                    block((x+side*dx*f,h+rise*(1-f),z),(x+side*dx*(f+.186),h+rise*(.814-f),z),dz*2,.113,tone(roof,U(.81,1.08)),skin,Z)
                for b in (-1,1):
                    block((x,h+rise+.05,z+dz*b),(x+dx*side*1.043,h-.065,z+dz*b),.126,.137,post,frame,Z)
                box((x+dx*side,h-.045,z),(.133,.14,dz*2+.13),trim,rim)
            tube((x,h+rise+.03,z-dz-.14),(x,h+rise+.03,z+dz+.14),.098,None,post,frame,10)
        # Paving at ground level, with staggered joints and edge stones.
        start('Footway')
        if i==0:
            for a in range(3):
                for b in range(2):
                    oval(((a-1)*.32,.008,(b-.5)*.357),(.162,.026,.165),tone(0x897365,U(.8,1.24)),IRON,9,4)
        else:
            rows=[0,5,3,6,3,2,1][i]
            for a in range(rows):
                for b in range(2):
                    box(((a+.5)/rows-.5,.01,(b-.5)*.354),(.99/rows,.045,.338),tone(wall,U(.81,1.08)),frame)
            for s in [-1,1]:
                box((0,.019,s*.35),(.98,.041,.028),trim,rim)
                if i>=4:box((s*.237,.033,0),(.032,.012,.683),post,IRON)
        finish(.007,.06,False)
        start('Hurdle')
        h=[.43,.53,.57,.51,.52,.49,.42][i]
        for side in [-1,1]:
            pole(side*.53,0,h)
            if i in [0,1,3]:wrap((side*.53,h-.16,0),Y,.075,3,.014)
            elif i==2:loft([((side*.53,h,0),.07),((side*.53,h+.16,0),.004)],trim,IRON,9)
        for y in [.133,h-.129]:
            if i==0:tube((-.56,y,-.049),(.56,y,-.05),.043,.038,oak,WOOD,9,.03)
            else:box((0,y,-.04),(1.156,.073,.054),wall if i!=6 else trim,frame if i<6 else GLASS)
        if i in [1,2,5]:
            for n in range(-3,4):box((n*.136,h*.44,.012),(.082,h*.76,.041),tone(wall,U(.81,1.12)),frame)
        if i in [3,4]:
            for side in [-1,1]:block((side*.49,.11,.04),(-side*.48,h-.089,.04),.042,.054,wall,frame,Z)
        finish(.004,.068,False)
        # Granary-side workshop. A thatched shed gives way to a smithy,
        # a half-timbered barn, a boiler house and then a vaulted greenhouse.
        start('Workshop')
        h=[1.42,1.84,2,2.16,2.36,2.15,2.16][i]
        for x in [-1.67,-.57,.57,1.67]:
            for z in [-1.77,1.77]:
                pole(x,z,h,.139)
                box((x,.14,z),(.343,.28,.334),0x675b50,IRON)
        for sign in [-1,1]:
            for n in range(8):
                y=(n+.5)*h/8
                box((sign*1.67,y,0),(.144,h/8-.009,3.55),tone(wall,U(.79,1.06)),frame)
                for side in [-1,1]:box((side*1.135,y,1.77*sign),(1.06,h/8-.009,.128),tone(wall,U(.85,1.14)),frame)
            for k in range(-1,2):
                z=k*1.06
                box((sign*1.755,h*.6,z),(.045,h*.43,.692),0x344653 if i<5 else 0x86b3b7,GLASS)
                for p in [-1,0,1]:box((sign*1.79,h*.6,z+p*.356),(.09,h*.47,.067),post,frame)
                for y in [.389,.605,.824]:box((sign*1.8,h*y,z),(.102,.068,.777),trim,rim)
            for side in [-1,1]:
                block((side*.61,.24,1.852*sign),(side*1.61,h-.12,1.852*sign),.095,.132,post,frame,Z)
            box((0,h*.48,1.691*sign),(1.13,h*.96,.083),tone(post,.71),frame)
            for j in range(-3,4):box((j*.149,h*.46,1.739*sign),(.14,h*.912,.034),tone(oak if i<5 else roof,U(.79,1.31)),frame)
            for y in [.1,.83]:box((0,h*y,1.78*sign),(1.093,.082,.045),post,frame)
        if i<=4:
            rise=[1.84,.93,1.29,1.74,.829][i]
            pitch(0,0,h,2.04,2.073,rise)
            for b in [-1,1]:
                for j in range(-6,7):
                    rh=rise*(1-abs(j)/7.3)
                    box((j*.247,h+rh*.5,1.743*b),(.237,rh,.099),tone(wall,U(.81,1.08)),frame)
                hoop((0,h+rise*.36,1.826*b),.236,.054,trim,rim,Z,16,6)
            if i in [2,3,4]:
                tube((1.14,.012,.4),(1.14,h+1.73,.4),.29,.212,0x52433d if i<4 else iron,IRON,12)
                for f in [1.2,1.63]:tube((1.14,h+f,.4),(1.14,h+f+.09,.4),.248,None,trim,rim,12)
        else:
            for k in range(15):
                a=pi*k/15;b=pi*(k+1)/15
                block((1.9*cos(a),h+sin(a)*1.31,0),(1.9*cos(b),h+sin(b)*1.31,0),3.96,.106,roof if k%3 else trim,IRON if k%3 else rim,Z)
            for side in [-1,1]:
                for k in range(-6,7):
                    rh=1.31*sqrt(1-(k/7.5)**2)
                    box((.26*k,h+rh*.48,side*1.76),(.242,rh,.068),wall,GLASS)
            if i==6:
                for y in [.17,.29]:hoop((0,h+1.3+y,0),1.02,.062,teal,GLASS,Y,32,6)
        finish(.017,.18,False)
        start('Lookout')
        top=[3,3.42,3.83,4.32,4.76,4.58,4.88][i]
        if i<4:
            for a in [-1,1]:
                for b in [-1,1]:
                    pole(a*.556,b*.48,top,.105)
                    block((a*.52,.195,b*.49),(-a*.52,top-1.36,b*.49),.091,.107,wall,WOOD,Z)
                for j in range(3):box((0,top-1.18+j*.15,a*.52),(1.29,.134,.085),wall,frame)
            box((0,top-1.22,0),(1.63,.112,1.41),post,WOOD)
            pitch(0,0,top,.86,.739,.757)
            if i==3:
                for k in range(4):
                    a=.24+pi*.5*k
                    block((0,2.77,-.94),(1.97*cos(a),2.77+1.97*sin(a),-.94),.079,.067,post,WOOD,Z)
                    block((.63*cos(a),2.77+.63*sin(a),-.98),(1.96*cos(a),2.77+1.96*sin(a),-.98),.044,.359,trim,CLOTH,Z)
                tube((0,2.77,-.38),(0,2.77,-1.15),.154,None,post,IRON,14)
        elif i==4:
            for s in [-1,1]:
                y=top+s*.48
                tube((s*.49,-.2,0),(s*.49,y,0),.439,.251,wall,IRON,18)
                for j in range(6):hoop((s*.49,y*(j+1)/6,0),.423-.029*j,.041,trim,IRON,Y,18,5)
        elif i==5:
            loft([((0,-.1,0),.782),((0,top-.83,0),.756),((0,top-.54,0),.666),((0,top-.18,0),.131)],wall,IRON,22)
            for j in range(7):hoop((0,.41+j*.562,0),.772,.053,roof,IRON,Y,20,5)
            tube((0,top-.3,0),(0,top,0),.17,None,trim,IRON)
        else:
            tube((0,-.1,0),(0,top,0),.28,.128,post,IRON,15)
            for j in range(3):
                hoop((0,top-1.01+j*.451,0),.68-.08*j,.048,teal,GLASS,Y,24,7)
                loft([((0,top-.67+j*.432,0),.498),((0,top-.344+j*.432,0),.338)],wall,IRON,12)
        finish(.01,.137,False)

        start('FieldLamp')
        pole(0,0,1.274,.055)
        for h in [1.285,1.599]:
            tube((0,h-.028,0),(0,h+.026,0),.155,None,trim,rim,8+i)
        for j in range(4):
            a=pi*j/2+pi*.25
            tube((.14*cos(a),1.287,.14*sin(a)),(.14*cos(a),1.58,.14*sin(a)),.013,None,post,frame,6)
        loft([((0,1.61,0),.204),((0,1.649,0),.194),((0,1.82-i*.016,0),.046+i*.012)],roof,skin,6+i)
        if i>3:hoop((0,1.69,0),.194,.011,trim,rim,Y,15,5)
        finish(.003,.05,False)
        start('FieldTag')
        pole(0,0,.18,.021)
        if i<3:
            tube((0,.116,0),(0,.214,0),.041,.033,wall,frame,6+i)
            hoop((0,.12,0),.043,.011,trim,rim,Y,10,5)
        else:
            box((0,.17,-.022),(.116,.077,.021),roof,skin)
            for j in range(i-1):box((j*.018-.032,.17,-.035),(.008,.04,.007),trim,rim)
        finish(.002,.04,False)
        start('Cistern')
        n=10+2*i
        loft([((0,-.032,0),.377),((0,.079,0),.453),((0,.49,0),.431),((0,.514,0),.345),((0,.368,0),.322)],wall,frame,n,jitter=.019)
        tube((0,.404,0),(0,.42,0),.337,None,0x47776c,GLASS,n)
        for y in [.085,.391]:hoop((0,y,0),.443,.021,trim,rim,Y,n,6)
        if i in [0,1,3]:
            for x in [-.426,.426]:pole(x,0,1.13,.042)
            pitch(0,0,1.14,.542,.339,.32)
            tube((-.43,.851,0),(.43,.851,0),.044,None,post,WOOD,10)
            tube((0,.85,0),(0,.419,0),.015,None,rope,REED,6)
        else:
            path([(.39,.019,0),(.39,.851,0),(.04,.851,0),(.04,.771,0)],.043,trim,rim,9)
            hoop((.39,.731,-.068),.079,.016,post,IRON,Z,12,5)
        finish(.005,.085,False)
        start('BaleStack')
        for j in range(3):
            x=(j-.5)*.417 if j<2 else 0
            y=.207 if j<2 else .562
            if i<=3:
                tube((x,y,-.389),(x,y,.389),.205,.198,tone(straw,1-.067*i),REED,14,.032)
                for z in [-.212,.206]:hoop((x,y,z),.206,.018,trim,rim,Z,15,5)
                tube((x,y,-.407),(x,y,-.376),.091,None,end,WOOD,11)
            else:
                box((x,y,0),(.397,.348,.723),tone(roof,1+j*.09),IRON)
                for z in [-.216,.216]:box((x,y,z),(.416,.362,.055),trim,rim)
                box((x,y,-.367),(.19,.072,.019),wall,IRON)
        finish(.007,.08,False)
        start('Waypost')
        h=1.16+.071*i
        pole(0,0,h,.071)
        for s in [-1,1]:
            y=h-.17-.13*s
            box((.073*s,y,0),(.769,.154,.074),tone(wall,1+s*.095),frame)
            for d in [-1,1]:block((s*.229,y+.048*d,-.05),(s*.32,y,-.05),.014,.026,trim,rim,Z)
            for x in [-.028,.028]:oval((x,y,-.042),(.017,.017,.015),post,IRON,7,4)
        finish(.005,.079,False)

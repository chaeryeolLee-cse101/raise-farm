"""Fitted cloth for the existing Scout rig. Run through build.py -- --annex coastwear <directory>."""
def build(api):
    globals().update({k:v for k,v in api.items() if not k.startswith('__')})
    tobacco=0x714524
    hem=0xd29d55
    brassEdge=0xdba954
    leatherDark=0x412b20
    metalPatina=0x527667
    smoke=0x282328
    oxblood=0x752f24
    reedGrey=0x7d896e
    # Elliptic garment strips with a dropped hem around the shoulder or mouth.
    def cloth(rows,col,k=CLOTH,n=16,wrinkle=.011,shift=0):
        pts=[];quads=[]
        for a,(x,y,z,w,d,sag) in enumerate(rows):
            for i in range(n):
                t=tau*i/n
                bend=sin(5*t+shift+a*.31)+.4*sin(7*t-shift+a*.23)
                rr=1+wrinkle*bend
                pts.append((x+sin(t)*w*rr,y+sag*(.25*sin(t)+.75*cos(t))+.29*wrinkle*bend,z+cos(t)*d*rr))
                if a:
                    lo=(a-1)*n+i
                    hi=(a-1)*n+(i+1)%n
                    quads.append((lo,hi,hi+n,lo+n))
        quads.append(tuple(range(n-1,-1,-1)))
        quads.append(tuple(range((len(rows)-1)*n,len(pts))))
        shape(pts,quads,col,k,Y,False,True)
    def rivet(pt,metal=brassEdge,radius=.009):
        oval(pt,(radius,radius,radius*.68),metal,IRON,7,4)
    def thong(a,b,radius=.004,c=tobacco):
        tube(a,b,radius,None,c,CLOTH,6)
    # Preserve the exact wrist/weapon sockets of WrappedArm and the shoulder pivots.
    for s,key in [(-1,'WatchCuff'),(1,'KnifeCuff')]:
        begin(key)
        hand=V((s*.036,-.561,.031))
        sleeve=0x66715b if s<0 else 0x686251
        cloth([(s*.055,-.371,-.014,.061,.066,0),(s*.052,-.289,-.041,.076,.072,-.007),
               (s*.047,-.242,-.038,.071,.07,.012),(s*.033,-.179,-.027,.09,.086,-.006),
               (s*.029,-.119,-.016,.084,.095,.015),(s*.012,-.058,-.005,.103,.107,.007),
               (0,.012,0,.087,.09,0),(0,.064,0,.041,.06,0)],sleeve,n=14,wrinkle=.032)
        # Overlapping rawhide shoulder shingles instead of a sphere at the pivot.
        for j in range(2):
            y=-.165+j*.071
            x=s*(.032-j*.014)
            cloth([(x,y,-.016,.105,.11,-.022),(x,y+.014,-.012,.116,.116,-.02),
                (x,y+.058,-.008,.113,.119,-.012),(x*.6,y+.119,-.007,.085,.097,0),
                (x*.18,y+.161,-.003,.05,.073,0),(0,y+.165,-.002,.025,.045,0)],
                tobacco if not j else 0x553623,n=16,wrinkle=.009,shift=j*.53)
            cloth([(x,y+.009,-.011,.115,.117,-.019),(x,y+.022,-.01,.118,.12,-.019)],
                  hem if j==1 else leatherDark,k=IRON,n=16,wrinkle=.002)
            for f in (-.7,0,.7):
                rivet((x+.110*sin(f),y+.032-.017*cos(f),-.011+.113*cos(f)))
        # Bent elbow, tapered wrist and cracked leather wristband.
        elbow=V((s*.049,-.304,-.029))
        v=hand-elbow
        loft([(elbow,.073),(elbow+.12*v,.082),(elbow+.38*v,.078),
              (elbow+.7*v,.056),(elbow+.88*v,.052)],leatherDark,CLOTH,14,v)
        for factor,radius in [(.14,.089),(.56,.073),(.69,.066)]:
            center=elbow+v*factor
            tube(center,center+v*.062,radius,radius-.003,hem if factor>.6 else 0x91522b,IRON,14)
        for j in range(4):
            p=elbow+v*(.22+j*.086)
            rivet(p+V((s*.044,.009,.059-j*.004)),metalPatina if j==2 else brassEdge,.007)
        # Leather glove, overlapping fingers and a thumb alongside the existing haft.
        oval(hand,(.062,.074,.065),0x5f3c29,CLOTH,10,6)
        for j in range(4):
            offset=hand+V((s*.037,-.016,-.043+j*.028))
            grip=V((-s*.043,-.041,.003))
            tube(offset+Y*.041,offset,.018,.019,0x744a32,CLOTH,7)
            tube(offset,offset+grip,.019,.014,0x67422c,CLOTH,7)
        tube(hand+V((-s*.043,.026,.047)),hand+V((s*.01,-.027,.058)),.025,.018,0x875332,CLOTH,9)
        finish(.002,.058,False)
    # Head pivot and the original two glints are retained. The scarf rises over the nose.
    for label,fabric,trim in [('BayHood',oxblood,0xc58141),('ReedHood',0x365653,0xaf985c),('CoalHood',0x302928,0xbc4c23)]:
        begin(label)
        oval((0,-.007,-.01),(.125,.16,.143),0x1e1715,CLOTH,16,9)
        cloth([(0,-.122,-.062,.134,.102,-.017),(0,.001,-.064,.142,.129,0),
               (0,.093,-.05,.133,.121,.02),(0,.155,-.061,.096,.091,0),
               (0,.188,-.076,.045,.06,0)],fabric,n=18,wrinkle=.026)
        cloth([(0,.023,-.007,.153,.169,.01),(0,.053,-.007,.15,.164,.008),
               (0,.104,-.016,.139,.146,0),(0,.154,-.044,.113,.117,0),
               (0,.193,-.073,.06,.07,0),(0,.202,-.083,.007,.013,0)],tone(fabric,.9),n=18,wrinkle=.017)
        # Sewn edges and sloping brow tuck at the temple.
        cloth([(0,.019,-.006,.152,.172,.008),(0,.033,-.007,.154,.176,.008),
               (0,.053,-.009,.154,.169,.009)],tobacco,n=18,wrinkle=.004)
        cloth([(0,.027,-.006,.155,.174,.008),(0,.033,-.007,.155,.177,.008)],trim,k=IRON,n=18,wrinkle=.002)
        for s in (-1,1):
            path([(s*.009,.029,.144),(s*.069,.037,.126),(s*.123,.031,.079)],.009,smoke,CLOTH,7)
            # Flaps keep the side profile continuous when the head turns.
            loft([((s*.112,-.112,-.027),.021,.079),((s*.127,-.038,.001),.029,.108),
                  ((s*.133,.057,0),.023,.084)],tone(fabric,1.13),CLOTH,9)
            rivet((s*.126,-.033,.094),trim,.012)
        cloth([(0,-.188,0,.114,.097,-.022),(0,-.12,.009,.145,.141,-.023),
               (0,-.071,.018,.142,.151,-.007),(0,-.026,.018,.134,.145,.012)],
               fabric,n=18,wrinkle=.022)
        for j in range(3):
            y=-.131+j*.031
            cloth([(0,y-.016,.015,.136,.144,-.018+j*.012),
                   (0,y,.021,.151,.157,-.02+j*.011),(0,y+.014,.018,.14,.148,-.018+j*.012)],
                   tone(fabric,.8+j*.16),n=18,wrinkle=.012,shift=.9*j)
        if label=='CoalHood':
            for x in (-.07,-.035,0,.035,.07):
                block((x,-.116,.192-abs(x)*.36),(x,-.025,.168-abs(x)*.23),
                      .018,.009,0x774523,IRON,X)
        elif label=='ReedHood':
            for j in range(3):
                tube((.114,.041,-.07+j*.021),(.15+.018*j,.236-j*.018,-.21+j*.035),.016,.003,0xc1aa6e if j==0 else 0x5e8066,FUR,7)
        finish(.002,.042,False)
    # These layers go over the original body. Waist, hips and gait stay with the Scout.
    for label,colour,sash in [('BayVest',0x463429,oxblood),('ReedVest',0x445343,0x537f6a),('CoalVest',0x302823,0x90502f)]:
        begin(label)
        cloth([(0,1.016,0,.208,.169,0),(0,1.064,0,.226,.183,-.006),
               (0,1.184,0,.24,.192,-.018),(0,1.309,-.016,.264,.223,-.013),
               (0,1.354,-.026,.26,.209,-.009),(0,1.405,-.029,.217,.172,.015)],
               colour,n=18,wrinkle=.025)
        for j in range(3):
            y=1.057+j*.059
            cloth([(0,y-.023,0,.217+.009*j,.176+.007*j,-.026),(0,y,0,.23+.009*j,.191+.007*j,-.03),
                   (0,y+.055,-.002,.22+.009*j,.184+.007*j,-.02)],tone(colour,.86+.085*j),n=16,wrinkle=.01)
        cloth([(0,1.236,-.043,.19,.19,-.027),(0,1.314,-.032,.267,.239,-.067),
              (0,1.398,-.031,.296,.239,-.041),(0,1.446,-.022,.249,.207,-.043),
              (0,1.504,-.013,.153,.167,-.032)],sash,n=20,wrinkle=.027)
        cloth([(0,1.31,-.021,.258,.229,-.056),(0,1.336,-.028,.28,.24,-.056),
              (0,1.341,-.031,.272,.235,-.056)],tone(sash,.65),n=20,wrinkle=.012)
        cloth([(0,1.386,-.022,.226,.192,-.06),(0,1.419,-.023,.274,.248,-.06),
              (0,1.447,-.028,.204,.222,-.041)],tone(sash,1.24),n=18,wrinkle=.021)
        strap=[(-.166,1.024,.15),(-.091,1.121,.206),(.002,1.242,.226),(.089,1.342,.215),
               (.153,1.394,.173),(.196,1.437,.102),(.204,1.437,.005),(.178,1.431,-.213)]
        for a,b in zip(strap,strap[1:]):
            aa=V(a);bb=V(b);vec=(bb-aa).normalized()
            block(aa-.005*vec,bb+.005*vec,.018,.065,leatherDark,CLOTH,Z if abs(vec.z)<.65 else Y)
        for j in range(5):
            t=j*.19
            rivet((-.077+.161*t,1.147+.185*t,.212+.018*t),hem,.007)
        # A round brooch anchors the diagonal strap to the mantle.
        o=V((.09,1.347,.225))
        tube(o-Z*.012,o+.01*Z,.043,.042,0x93572d,IRON,12)
        hoop(o+Z*.012,.036,.006,brassEdge,IRON,Z,14,4)
        rivet(o+Z*.017,metalPatina,.021)
        cloth([(0,.923,0,.227,.175,0),(0,.946,0,.236,.181,0),
               (0,1.016,0,.232,.183,0),(0,1.031,0,.21,.173,0)],0x312622,n=17,wrinkle=.009)
        # Three distinct silhouettes without a change to the original weapon.
        if label=='ReedVest':
            bot=V((-.132,.868,-.266));top=V((.238,1.548,-.288))
            v=(top-bot).normalized()
            tube(bot,top,.081,.113,tobacco,CLOTH,13)
            for ratio in [.07,.81,.98]:
                hoop(bot.lerp(top,ratio),.085+.028*ratio,.01,hem,REED,v,13,4)
            for j in range(6):
                tip=top+V((U(-.074,.063),0,U(-.047,.059)))
                f=tip+v*(.266-.013*j)
                tube(tip-v*.063,f,.007,None,0xba8c54,WOOD,6)
                block(f-v*.102,f-v*.013,.034,.008,0xe2cc98 if j%2 else 0x8cb598,FUR,Z)
        elif label=='CoalVest':
            for h in range(3):
                p=V((-.186+h*.049,.931-h*.027,.169+h*.011))
                loft([(p-Y*.161,.021),(p-Y*.131,.045),(p-Y*.052,.043),(p-Y*.035,.016),(p,.016)],0x362620,CLOTH,9)
                wrap(p-Y*.073,Y,.042,2,.009,0xd37b33)
        else:
            for j in range(3):
                block((-.264+j*.032,1.396,-.23),(-.176+j*.054,.795+j*.048,-.31),
                      .082,.021,tone(sash,1-.127*j),CLOTH,Z)
        finish(.003,.094,False)

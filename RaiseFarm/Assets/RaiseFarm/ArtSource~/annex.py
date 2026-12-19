"""Uses the same grain UVs, custom normals and contact shading as the granary."""
def build(api,section):
    globals().update({k:v for k,v in api.items() if not k.startswith('__')})
    if section=='defences':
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

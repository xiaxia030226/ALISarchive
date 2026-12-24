# 按部件构建校园素材，章节生成器会按名称取用并重新摆放。
"""Run in Blender with -b --factory-startup -P Tools/build_campus.py."""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from mesh_kit import *

blue=paint('Cerulean',0x058ce0)
azure=paint('Pool',0x63d6fa,.52)
navy=paint('Slate',0x335891)
mint=paint('Mint',0x1cbbac)
pink=paint('Peach',0xff82a0)
wood=paint('Beech',0xffce94)
pine=paint('Leaves',0x3ab78c)
lime=paint('Lime',0x9ae472)
petal=paint('Sakura',0xffbfd8)
bark=paint('Cherry bark',0x985a58)
denim=paint('Denim',0x4285cd,.02,.8)
velvet=paint('Upholstery',0x74cefb,.02,.77)
def tube(name,path,r,mat,n=7):
    # Sweep a continuous round section along the centreline, including the apex.
    path=[Vector(p) for p in path]
    vertices=[]
    faces=[]
    side=Vector((0,1,0))
    for j,p in enumerate(path):
        tangent=(path[min(j+1,len(path)-1)]-path[max(j-1,0)]).normalized()
        if abs(side.dot(tangent))>.999:side=Vector((1,0,0))
        up=tangent.cross(side).normalized()
        side=up.cross(tangent)
        for i in range(n):
            a=i*2*pi/n
            vertices.append(tuple(p+r*(side*cos(a)+up*sin(a))))
            if j:
                k=(j-1)*n+i
                other=(j-1)*n+(i+1)%n
                faces.append((k,other,other+n,k+n))
    faces.extend([tuple(reversed(range(n))),tuple(range(len(vertices)-n,len(vertices)))])
    return form(name,vertices,faces,mat,smooth=True,closed=True)
def box(x,y,z,w,d,h,m,b=.025,rot=(0,0,0)):
    block(m.name,(x,y,z),(w,d,h),m,b,rot)
def display(x,y,z,w,h,trim):
    box(x,y,z,w,.13,h,ink,.04)
    box(x,y-.07,z,.91*w,.019,.85*h,navy)
    box(x,y-.084,z+.29*h,.9*w,.015,.14*h,trim)
    for j in range(4):
        box(x-w*.21,y-.085,z+h*(.099-j*.12),w*(.34-.064*(j%3)),.014,h*.053,shell if j%2 else ice,.002)
    for j in range(3):
        box(x+w*(.11+j*.091),y-.085,z-h*.13,w*.05,.015,h*(.18+j*.1),gold if j==2 else trim,.003)
def chevrons(x,y,z,c=ice):
    for k in [-1,0,1]:box(x+.17*k,y,z,.093,.015,.26,c,.003,(0,-28,0))
def bolt(x,y,z,r=.04):
    disc('Pin',(x,y,z),r,.037,bright,'Y',.002,8)
def joint(x,y,z,r):
    for j,(c,f) in enumerate([(ink,1),(shade,.82),(mint,.54),(ice,.29)]):
        disc('Hinge',(x,y-j*.05,z),r*f,.53-j*.049,c,'Y',.012)
def side(x,y,z,pts,w,c):
    plate('Shell',[(a,-b) for a,b in pts],0,w,c,.022).rotation_euler.x=-pi/2
    o=groups[list(groups)[-1]].objects[-1]
    o.location=(x,y,z)
    o.rotation_euler.z=pi/2

for label,trim in [('Arcade',blue),('Candy',pink)]:
    group(label)
    for s in [-1,1]:
        side(.532*s,0,0,[(-.54,0),(.54,0),(.54,2.61),(-.41,2.61),(-.45,2.33),(-.18,2.18),(-.34,1.32),(-.59,1.19)],.099,trim)
    box(0,0,.55,1.05,1.04,1.1,shell,.06)
    box(0,.141,1.778,.98,.739,1.432,ink)
    box(0,-.256,1.79,.86,.077,.85,glass)
    for j,line in enumerate(['0011100','0111110','1101011','1111111','0100010','1010101']):
        for i,k in enumerate(line):
            if k=='1':box((i-3)*.089,-.304,2.052-.088*j,.091,.015,.09,ice if trim==pink else hot,.002)
    for k in range(4):box(-.315+.116*k,-.305,1.463,.078,.015,.05,red,.002)
    box(0,-.071,2.441,1.154,.8,.33,ink)
    chevrons(0,-.478,2.447,gold)
    box(0,-.431,1.174,1.14,.44,.158,shell)
    for s in [-1,1]:
        box(.359*s,-.481,2.442,.169,.031,.131,trim)
        box(.359*s,-.501,2.442,.11,.02,.038,ice,.005)
        box(.448*s,-.312,1.806,.038,.035,.731,trim,.011)
        for i in range(4):
            box(.401*s,-.533,.23+i*.062,.106,.03,.028,metal,.005)
        side(.591*s,0,0,[(-.31,.34),(.34,.72),(.34,1.87),(-.31,1.09)],.032,shell)
        side(.614*s,0,0,[(-.26,.46),(.27,.77),(.27,1.29),(-.26,.95)],.023,navy)
        disc('Bezel',(.239+.097*s,-.483,1.259),.086,.031,ink,count=12)
        disc('Button',(.239+.097*s,-.483,1.265),.069,.057,red if s==1 else gold)
    disc('Boot',(-.266,-.473,1.274),.117,.047,ink,count=12)
    box(0,-.648,1.167,1.032,.027,.047,trim,.006)
    for i in range(3):box(0,-.113+i*.122,2.611,.697,.051,.018,navy,.006)
    disc('Stick',(-.266,-.473,1.37),.035,.238,metal)
    ball('Joystick',(-.266,-.473,1.476),(.096,)*3,red,16)
    box(0,-.52,.631,.386,.1,.55,ink)
    box(0,-.58,.728,.182,.043,.126,gold)
    box(0,-.605,.734,.119,.014,.027,ink,.004)
    box(0,-.58,.491,.19,.048,.122,metal)
    box(0,0,.12,1.19,1.14,.194,ink)

group('Desk')
box(0,0,.931,4,1.479,.143,wood,.048)
box(0,-.733,.894,3.888,.024,.032,shell,.009)
box(0,.531,.49,3.83,.09,.671,mint)
for s in [-1,1]:
    x=s*.96
    box(s*1.681,0,.423,.469,1.287,.846,shell)
    for j in range(3):
        box(s*1.681,-.65,.196+j*.241,.415,.05,.207,shade)
        box(s*1.681,-.687,.234+j*.241,.178,.041,.042,metal)
    box(x,.311,1.231,.122,.091,.417,metal)
    box(x,.322,1.032,.567,.314,.063,ink)
    display(x,.346,1.581,1.37,.803,mint if s==1 else pink)
    box(x,-.224,1.014,1.393,.726,.026,navy)
    box(x-.107,-.182,1.043,.882,.34,.056,ink)
    for j in range(3):
        for k in range(8):box(x-.456+k*.1,-.28+j*.097,1.08,.087,.08,.022,shade if k<7 else mint,.003)
    ball('Mouse',(x+.527,-.214,1.079),(.089,.143,.071),shell,12)
    box(x+.527,-.171,1.147,.021,.056,.016,metal,.004)
    box(x+.522,.27,1.251,.148,.041,.205,petal if s==1 else gold,.009,(0,9*s,0))
    for j in range(2):box(x+.52,.246,1.274-j*.051,.09-j*.02,.01,.018,navy,.002)
    tube('Mouse cable',[(x+.524,-.117,1.068),(x+.543,.061,1.048),
         (x+.682,.154,1.039),(x+.713,.349,1.026),(x+.53,.503,1.026)],.012,ink)
    disc('Speaker',(s*1.826,.289,1.212),.126,.211,ink,'Y',count=12)
    box(s*1.826,.392,1.187,.279,.23,.361,shade,.035)
    disc('Driver',(s*1.826,.177,1.212),.084,.032,metal,'Y',count=12)
    disc('Dust cap',(s*1.826,.158,1.212),.042,.025,ink,'Y',count=12)
disc('Can',(0,0,1.162),.094,.331,red)
disc('Can lid',(0,0,1.331),.093,.016,metal)
disc('Can stripe',(0,0,1.193),.096,.077,shell,count=16)
rim('Pull tab',(0,0,1.344),.039,.021,.012,ink,b=0)

group('Lounge')
def cushion(center,dimensions,angles,mat):
    # Rounded, slightly inflated fabric sections with narrower seams.
    w,d,h=dimensions
    o=loft('Cushion',[(t*d,f*w,f*h,0) for t,f in
           [(-.5,.32),(-.465,.427),(-.372,.479),(0,.504),(.372,.479),(.465,.427),(.5,.32)]],
           mat,20,.45)
    o.location=center
    o.rotation_euler=tuple(map(radians,angles))
    return o
box(0,0,.322,3.97,1.35,.512,navy,.119)
box(0,-.669,.317,3.746,.037,.057,denim,.015)
box(0,.494,.939,3.952,.411,1.15,denim,.145,(-7,0,0))
for i in range(-1,2):
    x=i*1.131
    cushion((x,-.157,.659),(1.129,1.03,.319),(0,0,0),velvet)
    cushion((x,.252,1.097),(1.126,.355,.795),(-8,0,0),velvet)
    tube('Piping',[(x-.542,-.516,.66),(x-.489,-.634,.66),(x-.369,-.67,.66),
          (x+.369,-.67,.66),(x+.489,-.634,.66),(x+.542,-.516,.66)],.014,bright)
    for dx in [-.217,.217]:
        ball('Tuft',(x+dx,.098,1.178),(.043,.029,.043),denim,8)
for s in [-1,1]:
    cushion((1.839*s,0,.731),(.321,1.31,.656),(0,0,0),denim)
    for j in [-1,1]:disc('Foot',(1.721*s,.51*j,.071),.105,.142,wood,count=10)
    pillow=cushion((s*1.256,-.179,1.09),(.629,.306,.633),(-14,s*24,s*15),gold if s==1 else pink)
    star=plate('Embroidery',[(cos(j*pi/4)*(.168 if j%2==0 else .074),
            sin(j*pi/4)*(.195 if j%2==0 else .074)) for j in range(8)],0,.027,shell)
    star.parent=pillow
    star.location=(0,-.15,0)
    star.rotation_euler.x=pi/2

group('Service')
box(0,0,.543,2.073,1.38,1.086,shell,.106)
box(0,-.662,.571,1.797,.111,.674,navy)
box(0,0,1.115,2.118,1.431,.145,mint)
display(.389,-.705,.583,.84,.54,mint)
for k in range(6):box(-.503,-.726,.363+k*.079,.49,.04,.039,bright,.005)
disc('Socket',(0,0,1.222),.461,.133,metal)
rim('Bearing',(0,0,1.295),.422,.34,.04,ink)
for j in range(0,360,60):
    rim('Index',(0,0,1.318),.416,.362,.022,ice,j,j+37)
tube('Hydraulic hose',[(0,.186,1.36),(-.29,.34,1.5),(-.64,.344,1.87),
     (-.74,.284,2.191),(-.562,.206,2.301)],.046,rubber)
box(-.264,0,1.769,.334,.345,1.317,gold,.06,(0,-26,0))
box(0,0,2.174,1.375,.324,.329,shell,.071,(0,16,0))
for x,z in [(0,1.39),(-.536,2.332),(.563,2.006)]:joint(x,0,z,.253)
for s in [-1,1]:box(.566+s*.143,0,1.718,.071,.142,.371,ink,.017,(0,s*15,0))

group('Freight')
box(0,0,.586,1.873,1.306,1.135,navy,.083)
box(0,0,1.123,1.905,1.327,.203,gold,.046)
box(0,-.644,.574,1.633,.093,.744,metal)
for i in range(-4,5):box(i*.164,-.696,.588,.083,.057,.631,ink,.014)
for s in [-1,1]:
    box(.677*s,0,.622,.135,1.424,1.244,shell)
    box(s*.67,-.72,.739,.18,.073,.251,ink)
    bolt(s*.67,-.773,.752)
    for d in [-1,1]:
        box(s*.819,d*.552,.112,.267,.243,.196,ink,.043)
        box(s*.818,d*.544,1.156,.27,.248,.179,metal,.041)
        disc('Stud',(s*.827,d*.556,1.249),.044,.021,bright,count=8)
    box(s*.938,0,.702,.054,.662,.31,ink,.023)
    box(s*.972,0,.753,.069,.49,.069,bright,.016)
box(0,-.731,.631,.682,.043,.36,navy)
chevrons(0,-.761,.631)
for i in range(-2,3):box(i*.194,0,1.233,.082,1.04,.025,ink,.003,(0,0,-12))

group('Shelf')
for s in [-1,1]:
    for t in [-1,1]:box(s*2,t*.608,1.119,.115,.118,2.238,gold)
    for j in range(2):
        x=s*(.481+j*.907)
        box(x,0,1.832,.867,1.126,.746,wood if j else blue,.042)
        box(x,0,1.83,.132,1.137,.763,shell)
        box(x+.209,-.574,1.791,.205,.026,.137,navy)
box(0,0,1.364,4.18,1.404,.18,ink)
box(0,-.708,1.36,3.87,.027,.092,gold)

group('Pads')
for i in range(3):
    box(0,0,.165+.284*i,1.09,.775,.322,blue,.111,(0,0,(-1)**i*5))
    box(0,0,.165+.284*i,1.098,.79,.035,navy,.012,(0,0,(-1)**i*5))
box(.386,-.39,.426,.691,.352,.902,blue,.109,(19,0,-9))
chevrons(.361,-.567,.48,shell)
for i in range(-1,2):box(i*.152,0,.9,.077,.24,.013,shell,.003,(0,0,-21))

group('Bumper')
box(0,0,.083,1.43,.582,.164,metal)
box(0,0,.298,1.26,.306,.371,gold,.043)
for k in range(-2,3):box(k*.226,0,.302,.108,.316,.348,ink,.006,(0,-22,0))
for s in [-1,1]:box(.623*s,0,.472,.081,.22,.056,hot)

group('Gate')
box(0,0,1.861,5.93,.483,4.113,navy)
# Overhanging sunshade and staggered pillars leave the sliding panels readable.
box(0,-.28,3.923,5.92,1.13,.19,shell,.082)
box(0,-.786,3.84,5.43,.125,.071,azure,.025)
for s in [-1,1]:
    box(2.72*s,-.275,3.68,.233,.792,.176,metal,.049,(-24,0,0))
    box(2.72*s,-.423,3.51,.597,.75,.456,blue,.097)
    box(2.72*s,-.445,.476,.631,.771,1.04,shell,.088)
    box(2.72*s,-.848,.662,.322,.055,.101,azure,.021)
for s in [-1,1]:
    box(2.721*s,-.27,1.821,.504,.583,4.13,shade,.056)
    box(2.671*s,-.551,1.74,.16,.079,2.68,blue)
    box(1.197*s,-.231,1.446,2.344,.19,2.948,metal)
    box(1.197*s,-.332,1.696,2.121,.09,1.787,glass)
    box(1.197*s,-.39,1.721,2,.04,1.63,blue)
    box(1.197*s,-.416,2.073,2,.027,.637,azure)
    box(.155*s,-.449,1.549,.055,.063,2.56,ice)
    box(1.18*s,-.39,.423,2.191,.094,.241,ink)
    for i in range(6):box(s*(.371+i*.302),-.447,.423,.137,.023,.236,gold,.003,(0,-23,0))
box(0,-.373,3.31,5.129,.522,.595,shell)
box(0,-.647,3.296,4.841,.075,.35,ink)
chevrons(0,-.704,3.305)
for s in [-1,1]:box(1.39*s,-.691,3.306,1.609,.039,.086,ice)


for label,c1,c2 in [('Cherry',pink,petal),('Garden',pine,lime)]:
    group(label)
    box(0,0,.276,2.748,1.269,.55,shell,.089)
    box(0,0,.483,2.795,1.301,.056,mint)
    box(0,0,.549,2.619,1.144,.111,pine)
    for i in range(-4,5):
        ball('Bush',(i*.273,-.283,.728),(.341,.323,.253),pine if i%2 else lime,10)
        x,y,z=i*.265,-.397+.081*sin(7*i),.935+.029*cos(4*i)
        for j in range(5):
            a=j*2*pi/5+i*.71
            p=ball('Petal',(x+.072*cos(a),y+.055*sin(a),z+.039*sin(a)),
                   (.064,.054,.037),petal if i%3 else shell,6)
            p.rotation_euler=(.55,0,a)
        ball('Pollen',(x,y-.029,z+.035),(.049,)*3,gold,8)
    def branch(a,b,base,tip):
        axis=Vector(b)-Vector(a)
        bpy.ops.mesh.primitive_cone_add(vertices=8,radius1=base,radius2=tip,
            depth=axis.length,location=(Vector(a)+Vector(b))*.5)
        twig=bpy.context.object
        twig.name='Branch'
        twig.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
        finish(twig,bark)
    branch((0,.12,.55),(-.105,.09,1.47),.157,.112)
    branch((-.105,.09,1.42),(.22,.15,2.64),.118,.051)
    # Offset boughs with overlapping, lobed crowns. Keep a gap under the canopy.
    for j,(x,y,z,r) in enumerate([(-.93,.07,1.89,.69),(.91,.16,2.12,.76),
              (-.42,.56,2.43,.85),(.22,-.29,2.32,.73),(-.43,-.21,2.62,.63),
              (.21,.14,2.97,.78)]):
        elbow=(x*.66,y*.52,z-.39)
        branch((-.09,.09,1.44),elbow,.082,.054)
        branch(elbow,(x,y,z),.057,.029)
        for k in range(4):
            a=k*2*pi/3+j*1.71
            reach=r*.56 if k!=3 else 0
            center=(x+reach*cos(a),y+.8*reach*sin(a),z+(.21 if k==3 else .097*sin(a*2)))
            o=ball('Blossoms',center,(r*.73,r*.63,r*.59),c2 if k==3 or j>=4 else c1,10)
            for v in o.data.vertices:
                v.co*=1+.095*sin(v.co.x*16+j)*cos(v.co.y*12+k)
            if k==1:
                ball('Bud',(x+reach*1.78*cos(a),y+reach*1.44*sin(a),z-.14),(.226,.208,.173),c2,8)

group('Spring')
for z,r,h,m in [(.16,1.942,.32,shade),(.31,1.878,.135,blue),(.421,1.854,.132,azure),(.601,.602,.346,shell),(1.021,.289,.769,blue),(1.48,.879,.16,shell),(1.582,.777,.061,azure)]:
    disc('Tier',(0,0,z),r,h,m,'Z',.023,48)
rim('Ledge',(0,0,.455),1.947,1.771,.246,shell)
for j in range(8):
    a=j*pi/4
    path=[]
    for k in range(19):
        t=k/18
        r=.72+.807*t
        path.append((cos(a)*r,sin(a)*r,1.61+1.282*t-2.424*t*t))
    tube('Stream',path,.042,ice)
    x,y=cos(a)*1.523,sin(a)*1.523
    rim('Ripple',(x,y,.496),.177,.15,.019,shell,b=0)
    for s in [-1,1]:
        ball('Splash',(x+s*.081*sin(a),y-s*.081*cos(a),.56+.031*s),(.033,.033,.066),ice,8)
    rim('Inlay',(0,0,.58),1.91,1.876,.014,blue,j*45+3,j*45+42,b=0)
disc('Shaft',(0,0,1.894),.119,.581,shell)
for y,size,mat in [(0,.676,gold),(-.113,.5,bright),(-.15,.417,azure),(-.18,.22,shell)]:
    jewel=plate('Prism',[(0,size*.798),(.651*size,0),(0,-size*.798),(-.651*size,0)],0,.206 if not y else .06,mat,.021)
    jewel.rotation_euler.x=pi/2
    jewel.location=(0,y,2.351)
for j in range(4):
    orbit=rim('Orbit',(0,0,0),.714,.662,.061,blue,j*90+7,j*90+85)
    orbit.location.z=2.351
    orbit.rotation_euler.y=.27

group('Tower')
box(0,0,1.252,1.599,1.117,4.749,shell,.09)
for s in [-1,1]:
    box(s*.792,.036,2.72,.167,1.01,1.81,shade,.057,(-13,0,0))
    box(s*.567,0,3.71,.152,.67,.6,blue,.046,(0,s*21,0))
box(0,-.551,1.541,1.217,.178,3.748,navy)
for s in [-1,1]:box(s*.499,-.657,1.53,.058,.053,3.27,ice)
for i in range(7):box(0,-.659,.29+.367*i,.672,.039,.147,blue,.009,(0,-24,0))
box(0,0,3.457,1.604,1.124,.13,blue)
disc('Beacon',(0,0,3.761),.231,.34,ice)

group('Server')
box(0,0,1.721,2.887,1.46,5.193,navy,.099)
box(0,-.16,4.322,2.917,1.94,.257,metal,.078)
for s in [-1,1]:
    box(s*.772,-.58,4.548,.307,.871,.38,ink,.059,(-22,0,0))
    box(s*.77,-1.03,4.49,.189,.062,.052,coral,.012)
for s in [-1,1]:
    box(s*1.199,-.7,1.764,.252,.31,4.791,ink)
    box(s*1.201,-.874,1.964,.115,.061,3.82,coral)
box(0,-.731,1.963,1.973,.289,4.062,ink)
for i in range(10):
    box(0,-.896,.281+i*.35,1.716,.094,.223,metal)
    for j in range(3):box(.68-.151*j,-.949,.281+i*.35,.091,.024,.072,coral if i%3 else gold,.003)
box(0,-.928,2.434,1.341,.122,.611,glass)
chevrons(0,-1,2.434,coral)

group('Reactor')
def arc(radius,w,y,c,a=0,b=360):
    o=rim('Stator',(0,0,0),radius,radius-w,.187,c,a,b,.014)
    o.rotation_euler.x=pi/2
    o.location=(0,y,2.384)
disc('Backing',(0,0,2.384),3.31,.46,ink,'Y',.036,48)
for r,w,y,c in [(3.21,.29,-.294,shade),(2.73,.071,-.321,coral),(1.841,.188,-.42,metal),(1.52,.049,-.429,hot),(1.088,.203,-.585,red)]:arc(r,w,y,c)
for a in range(0,360,30):
    arc(2.612,.577,-.414,navy,a+2,a+28)
    arc(2.472,.123,-.526,gold if a%90==0 else red,a+4,a+26)
    arc(3.24,.352,-.495,ink,a+9,a+20)
    arc(1.364,.145,-.613,coral,a+3,a+24)
ball('Power cell',(0,-.623,2.384),(.79,.354,.79),ruby)
box(0,-.981,2.384,.716,.113,.716,coral,.039,(0,45,0))
box(0,-1.051,2.384,.366,.094,.366,hot,.025,(0,45,0))

# Separate editable modules in the source, with local pivots for Unity.
for i,(key,c) in enumerate(groups.items()):
    origins[key]=Vector(((i%4)*7,(i//4)*5,0))
    for obj in c.objects:
        if not obj.parent:obj.location+=origins[key]
save_model('CampusKit')

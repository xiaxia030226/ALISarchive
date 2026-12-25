# 由命令行选择要构建的安保机型，共用眼部和推进器造型。
"""blender -b --factory-startup -P Tools/build_security.py -- Guard|Marksman|Mine|Sentinel"""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from mesh_kit import *

purple=paint('Iris',0x7651de)
uv=paint('UV',0xb85bff,glow=3)
brass=paint('Brass',0xc35b17,.52)
navy=paint('Midnight',0x293666,.48)
sides=((-1,'L'),(1,'R'))

def eye(y,z,r,lamp=coral):
    group('Lens',(0,y,z))
    for i,(k,m) in enumerate([(1,metal),(.88,rubber),(.72,lamp),(.57,glass)]):
        disc('Focus',(0,y-i*.06*r,z),r*k,.13*r,m,'Y',.003,28)
    ball('Iris',(0,y-.23*r,z),(.43*r,.18*r,.43*r),lamp)
    ball('Reflection',(-.1*r,y-.4*r,z+.12*r),(.15*r,.04*r,.15*r),hot,12)

def thruster(x,y,z,r):
    for i,(scale,m) in enumerate([(1,metal),(.9,rubber),(.74,ice),(.5,glass)]):
        disc('Jet',(x,y,z-r*i*.1),r*scale,.2*r,m)
    for a in range(0,360,90):
        rim('Shield',(x,y,z+.12*r),1.1*r,.98*r,r*.6,shell,a+4,a+86)

def guard():
    group('Hull')
    loft('Hull',[(-.5,.31,.16,0),(-.42,.426,.258,0),(-.1,.48,.33,0),(.37,.42,.28,0),(.5,.32,.21,0)],ink,24,.55)
    loft('Brow',[(-.54,.345,.04,.148),(-.45,.435,.085,.203),(.15,.47,.112,.262),(.42,.43,.09,.21)],gold,24,.44)
    block('Chin',(0,-.31,-.205),(.8,.42,.153),shell,.055)
    block('Intake',(0,-.52,-.208),(.51,.034,.09),rubber,.014)
    for i in range(-3,4):block('Grille',(i*.064,-.54,-.21),(.024,.02,.071),metal,.003,(0,18,0))
    block('Bridge',(0,0,.347),(.29,.51,.073),ink,.024, (7,0,0))
    for i in range(4):block('Vent',(0,i*.091-.13,.387+i*.012-.016),(.219,.046,.02),bright,.004,(8,0,0))
    for s,_ in sides:
        block('Coupling',(s*.51,0,0),(.32,.46,.28),metal,.035)
        block('Slit',(s*.235,-.506,.02),(.13,.036,.04),coral,.007)
        thruster(.24*s,.16,-.32,.17)
    eye(-.51,0,.14)
    for s,key in sides:
        x=.707*s
        group('Pod'+key,(x,0,0))
        block('Cradle',(x,.02,0),(.46,1.07,.73),ink,.09)
        block('Reactive armour',(x,.062,.03),(.51,.79,.76),gold,.075)
        block('End cap',(x,.42,.025),(.5,.24,.755),shade,.046)
        block('Ceramic band',(x,-.183,.026),(.525,.126,.779),shell,.036)
        block('Pad',(x,-.51,0),(.425,.107,.634),brass,.057)
        for j in range(3):
            for i in (-1,1):
                at=x+.095*i
                z=(j-1)*.188
                disc('Tube',(at,-.57,z),.088,.055,metal,'Y',.005,12)
                disc('Bore',(at,-.6,z),.073,.018,rubber,'Y',.002,12)
                ball('Warhead',(at,-.606,z),(.049,.028,.049),red,12)
            block('Stripe',(x,.035+j*.092,.414),(.28,.046,.01),ink,.002,(0,0,19))
            block('Rib',(x+s*.258,.012+j*.091,.02),(.031,.037,.418),brass,.004,(15,0,0))
        block('Signal',(x,-.393,.364),(.239,.041,.024),coral)
        disc('Jet',(x,.56,.03),.16,.11,metal,'Y')
        disc('Burner',(x,.62,.03),.125,.022,ice,'Y')

def marksman():
    group('Hull')
    loft('Dart',[(-.5,.135,.14,.03),(-.22,.308,.237,.027),(.26,.34,.23,.025),(.69,.123,.097,.062)],navy)
    loft('Mantle',[(-.446,.165,.052,.158),(-.04,.32,.11,.202),(.33,.313,.116,.181),(.72,.08,.04,.124)],shell)
    plate('Sight',[(-.09,-.26),(.09,-.26),(.063,.53),(-.063,.53)],.286,.063,purple,.013)
    block('Stripe',(0,.107,.32),(.025,.51,.014),uv)
    thruster(0,.24,-.2,.173)
    for s,key in sides:
        group('Wing'+key,(.24*s,.024,.053))
        def fin(points,z,h,m):
            plate('Fin',[(s*x,y) for x,y in points],z,h,m,.014)
        fin([(.23,-.2),(.44,-.28),(.96,.66),(.78,.96),(.25,.31)],.02,.13,ink)
        fin([(.26,-.26),(.468,-.34),(1.055,.999),(.923,.93),(.3,.285)],.14,.153,purple)
        fin([(.32,-.167),(.442,-.215),(.89,.77),(.688,.541)],.224,.041,shell)
        fin([(.51,-.164),(.61,-.04),(1.1,1.03),(.997,.841)],.063,.042,uv)
        block('Stabiliser',(s*.405,.404,.284),(.05,.43,.371),purple,.016,(36,s*22,0))
        for i in range(3):block('Notch',(s*(.491+i*.049),.061+i*.104,.247),(.112,.035,.008),ink,.002,(0,0,-s*23))
    eye(-.496,.041,.145,uv)
    group('Barrel',(0,-.25,-.213))
    block('Stock',(0,-.33,-.212),(.3,1.26,.192),metal,.042)
    block('Charge',(0,-1.019,-.22),(.068,.949,.074),uv,.018)
    for s,_ in sides:
        block('Rail',(s*.104,-.922,-.217),(.085,1.3,.164),ink,.019)
        block('Sheath',(s*.108,-.83,-.182),(.101,.805,.147),shell,.025)
        block('Tip',(s*.102,-1.433,-.214),(.11,.326,.22),purple,.028)
        block('Tracer',(s*.105,-1.451,-.10),(.045,.217,.01),ice,.002)

def mine():
    group('Hull')
    ball('Pressure vessel',(0,0,0),(.428,.43,.36),ink)
    ball('Float',(0,0,.097),(.408,.406,.29),red)
    rim('Seam',(0,0,0),.44,.4,.048,coral)
    for i in range(4):
        rim('Armour',(0,0,-.081),.434,.39,.092,shell,90*i+6,90*i+84)
    disc('Plunger',(0,0,.35),.202,.08,rubber)
    ball('Fuse',(0,0,.393),(.157,.157,.106),coral)
    block('Alert',(0,0,.499),(.057,.14,.013),hot,.003)
    disc('Dot',(0,-.106,.486),.028,.026,hot)
    eye(-.411,.027,.114)
    group('Crown',(0,0,.31))
    for a in range(0,360,60):
        rim('Timer',(0,0,.324),.331,.247,.061,gold,a+2,a+47)
        rim('Led',(0,0,.359),.323,.295,.01,hot,a+2,a+29)
    for i in range(4):
        a=radians(45+i*90)
        def leg(name,r,z,dims,m,angle):
            block(name,(cos(a)*r,sin(a)*r,z),dims,m,.022,(0,angle,45+i*90))
        group('Foot'+str(i),(.31*cos(a),.31*sin(a),0))
        leg('Strut',.455,.02,(.282,.16,.134),metal,-27)
        leg('Claw',.622,-.13,(.158,.198,.527),ink,-19)
        leg('Boot',.614,-.038,(.207,.232,.323),red,-19)
        leg('Heel',.702,-.347,(.194,.161,.088),gold,0)
        leg('Band',.583,.059,(.21,.246,.063),shell,-19)

def sentinel():
    group('Hull')
    loft('Keel',[(-.96,.27,.3,-.035),(-.61,.64,.529,-.072),(.15,.777,.623,-.046),(.69,.586,.421,.052),(.97,.328,.264,.087)],navy,36,.64)
    loft('Mask',[(-1,.395,.175,.05),(-.716,.71,.28,.065),(-.44,.752,.29,.116)],glass)
    loft('Helmet',[(-1.03,.31,.053,.232),(-.709,.692,.152,.343),(-.15,.81,.199,.506),(.39,.74,.18,.531),(.84,.414,.072,.401)],shell)
    plate('Spine',[(0,-.62),(-.253,.09),(-.22,.48),(0,.79),(.22,.48),(.253,.09)],.656,.181,red,.046)
    for i in range(4):block('Vent',(0,.014+i*.115,.752),(.23,.052,.02),ink)
    thruster(0,0,-.638,.442)
    for s,key in sides:
        block('Brace',(.882*s,0,0),(.685,.47,.428),metal,.09)
        block('Horn',(s*.441,.159,.756),(.13,.314,.809),gold,.042,(35,22*s,0))
        block('Lip',(s*.362,-.738,-.299),(.389,.55,.167),shell,.049,(20,18*s,-22*s))
        block('Brow',(s*.393,-.946,.093),(.31,.072,.055),coral,.012,(0,-20*s,25*s))
        thruster(.47*s,.345,-.427,.229)
    eye(-1.024,.006,.288)
    group('Crown',(0,.11,1.239))
    rim('Orbit',(0,.11,1.216),1.07,1.033,.039,coral)
    for a in range(0,360,60):
        rim('Diadem',(0,.11,1.247),1.22,1.099,.068,gold,a+3,a+56)
        rim('Emitter',(0,.11,1.292),1.203,1.13,.032,hot,a+6,a+36)
        t=radians(a)
        block('Index',(cos(t)*1.148,.11+sin(t)*1.148,1.282),(.276,.096,.087),red,.014,(0,0,a))
    for s,key in sides:
        for row in range(2):
            z=.362-.65*row
            group(('Wing' if row==0 else 'Tail')+key,(s*.571,.34,z))
            def feather(points,d,h,m):
                plate('Vane',[(x*s,y) for x,y in points],z+d,h,m,.028)
            feather([(.49,.006),(1.1,.18),(2.51,1.69),(2.03,1.62),(.61,.887)],0,.184,navy)
            feather([(.66,.09),(1.238,.161),(2.68,1.844),(2.116,1.57),(.86,.766)],.112,.139,shell if not row else red)
            feather([(.893,.206),(1.212,.238),(2.445,1.632),(1.233,.724)],.183,.034,red if not row else gold)
            feather([(1.28,.163),(1.46,.241),(2.5,1.476),(2.284,1.279)],.053,.055,coral)
            for i in range(3):block('Slot',(s*(1.223+i*.092),.451+i*.111,z+.208),(.216,.05,.018),ink,.005,(0,0,-38*s))
        x=s*1.213
        group('Pod'+key,(x,-.31,.11))
        block('Breech',(x,-.215,.076),(.624,1.18,.803),navy,.129)
        block('Mantle',(x,-.167,.348),(.681,1.268,.486),shell,.105)
        block('Slab',(x,-.171,.531),(.325,1.29,.169),red,.052)
        for i in range(4):block('Louvre',(x,-.27+i*.13,.62),(.222,.061,.019),ink)
        for j,(y,r,h,m) in enumerate([(-.92,.298,.66,metal),(-1.124,.324,.338,ink),(-1.241,.333,.062,gold),(-1.31,.281,.1,red),(-1.365,.228,.04,rubber),(-1.39,.174,.033,coral),(-1.416,.09,.03,hot)]):
            disc('Bore',(x,y,-.02),r,h,m,'Y',.012,24)
        for i in [-1,1]:
            block('Rail',(x+i*.257,-.96,.279),(.11,.78,.177),navy,.022)
            block('Rail light',(x+i*.257,-1.045,.371),(.051,.468,.015),coral)
        thruster(x,.114,-.352,.241)

label=sys.argv[-1]
{'Guard':guard,'Mine':mine,'Marksman':marksman,'Sentinel':sentinel}[label]()
from security_finish import SecurityFinish
finish_sheet=SecurityFinish(label)
finish_sheet.save(ROOT/'Assets/Demos/ALISGame/Art/Chapter/Security_Panels.png')
save_model(label,finish_sheet)

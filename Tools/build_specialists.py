"""blender -b --factory-startup -P Tools/build_specialists.py
Blender -Y is Unity forward. Each assembly shares the host's local origin.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from mesh_kit import *

blue = paint('Cobalt', 0x1268ec)
mint = paint('First aid', 0x20d7a7)
jade = paint('Sea glass', 0x076e79)
green = paint('Indicator', 0x7fffd8, glow=2)
orange = paint('Tangerine', 0xff811a)
purple = paint('Amethyst', 0x653eb8)
violet = paint('Ultraviolet', 0xd884ff, glow=2)
sides = (-1, 1)


def pair(name, outline, z, height, mat, b=.008):
    for side in sides:
        plate(name, [(side*x, y) for x, y in outline], z, height, mat, b)


def front(name, outline, depth, thickness, mat, b=.008):
    o = plate(name, outline, 0, thickness, mat, b)
    o.rotation_euler.x = pi/2
    o.location.y = -depth


def cross(z, r, mat):
    # A single outline avoids z fighting through the centre of the cross.
    w = r*.32
    plate('Aid sign', [(-w,-r), (w,-r), (w,-w), (r,-w), (r,w), (w,w),
                       (w,r), (-w,r), (-w,w), (-r,w), (-r,-w), (-w,-w)], z, .032, mat, .006)


def bulwark():
    group('Bulwark')
    shield = [(-.96,.38), (-.68,.65), (-.29,.65), (-.22,.39), (.22,.39),
              (.29,.65), (.68,.65), (.96,.38), (.88,-.32), (.53,-.478),
              (0,-.553), (-.53,-.478), (-.88,-.32)]
    for size, y, d, mat in [(1.08,.82,.19,ink), (1.025,.923,.07,bright), (1,.972,.08,blue)]:
        front('Aegis' if mat == blue else 'Shield rim', [(x*size,z*size) for x,z in shield], y,d,mat,.024)
    # A raised optical repeater and a split crest keep the forward read at steep angles.
    for r,y,mat in [(.24,1.03,ink),(.187,1.066,bright),(.154,1.09,glass),(.109,1.112,ice)]:
        disc('Shield relay',(0,-y,.065),r,.042,mat,'Y',count=12)
    ball('Relay glint',(-.04,-1.14,.105),(.034,.016,.023),shell,10)
    for s in sides:
        def facet(points, y, mat):
            front('Escutcheon', [(s*x,z) for x,z in points], y,.035,mat)
        facet([(.055,-.175),(.74,.22),(.72,.053),(.055,-.335)],1.03,shell)
        facet([(.13,-.348),(.65,-.093),(.58,-.222),(.13,-.452)],1.03,ice)
        facet([(.44,.53),(.65,.53),(.89,.31),(.71,.31)],1.03,ink)
        facet([(.5,.495),(.63,.495),(.77,.37),(.68,.37)],1.054,ice)
        block('Brace',(s*.41,-.54,.22),(.16,.53,.19),metal,.03)
        for z in (-.25,.22):
            disc('Rivet',(s*.827,-1.02,z),.035,.027,bright,'Y',count=8)
    pair('Visor cap',[(.07,-.58),(.33,-.75),(.68,-.67),(.78,-.22),(.52,.39),(.17,.35)],.454,.168,blue,.034)
    pair('Brow stripe',[(.14,-.54),(.25,-.61),(.34,.17),(.22,.27)],.543,.024,shell)


def medic():
    group('Medic')
    disc('Collar',(0,0,.355),.35,.15,jade,count=12)
    disc('Triage',(0,0,.445),.452,.15,shell,b=.035,count=12)
    disc('Pack',(0,0,.529),.402,.075,mint,b=.018,count=12)
    cross(.585,.318,shell)
    for s in sides:
        x = s*.922
        block('Stretcher',(s*.562,.317,.248),(.85,.13,.115),jade,.022)
        pod = loft('Infusion pod',[(-.36,.067,.076,.3),(-.29,.132,.126,.3),
                   (.18,.14,.143,.3),(.37,.12,.11,.29),(.44,.068,.073,.29)],shell,12)
        pod.location.x = x
        for y, r, mat in [(-.2,.141,mint),(.175,.15,mint),(.265,.141,jade)]:
            disc('Clamp',(x,y,.30),r,.053,mat,'Y',count=12)
        disc('Injector',(x,-.366,.30),.073,.03,jade,'Y',count=12)
        disc('Lamp',(x,-.383,.30),.049,.02,green,'Y',count=12)
        block('Gauge',(x,0,.437),(.079,.246,.025),jade)
        block('Liquid',(x,-.043,.453),(.038,.138,.014),green,.002)


def mortar():
    group('Mortar')
    disc('Swivel',(0,0,.377),.421,.18,ink,count=12)
    disc('Bearing',(0,0,.478),.351,.06,metal,count=12)
    angle = radians(32)
    def sleeve(h,r,d,mat):
        pos = (0,.097-h*sin(angle),.497+h*cos(angle))
        disc('Howitzer',pos,r,d,mat,b=.009,count=16).rotation_euler.x = angle
    for args in [(.22,.248,.54,ink),(.50,.268,.27,orange),(.676,.234,.15,metal),
                 (.786,.267,.084,ink),(.833,.281,.038,rubber)]:
        sleeve(*args)
    # Concentric open sleeves reveal the recessed bore even from the side.
    for h,r,inner,d,mat in [(.885,.31,.166,.13,orange),(.966,.299,.166,.044,ink),
                             (.993,.213,.166,.026,bright),(.921,.167,.147,.166,rubber)]:
        part = rim('Muzzle',(0,0,0),r,inner,d,mat)
        part.rotation_euler.x = angle
        part.location = (0,.097-h*sin(angle),.497+h*cos(angle))
    for h in (.05,.148,.246,.345):
        sleeve(h,.272,.044,metal)
    for s in sides:
        block('Recoil guard',(s*.345,.043,.53),(.201,.682,.36),orange,.062)
        disc('Trunnion',(s*.453,.066,.56),.13,.062,ink,'X',count=12)
        disc('Pin',(s*.489,.066,.56),.068,.028,bright,'X',count=8)
        x = s*.826
        block('Tread',(x,.016,-.444),(.415,1.596,.515),rubber,.124,segments=3)
        block('Tread guard',(x,0,-.25),(.446,1.47,.145),orange,.045)
        for i in (-1,0,1):
            disc('Roller',(x+s*.208,.46*i,-.474),.205,.053,metal,'X',count=12)
            disc('Hub',(x+s*.236,.46*i,-.474),.127,.046,orange,'X',count=10)
            disc('Bolt',(x+s*.266,.46*i,-.474),.07,.038,ink,'X',count=6)
        for d in sides:
            for j in (-1,0,1):
                block('Grouser',(x,d*(.803-.028*abs(j)),-.46+.149*j),(.385,.079,.081),metal,.012,(-d*j*19,0,0))
            block('Running light',(x,d*.741,-.25),(.187,.029,.051),hot)


def phantom():
    group('Phantom')
    swept = [(.245,-.33),(.4,-.215),(1.32,.67),(1.28,.813),(.69,.561),(.22,.14)]
    pair('Chameleon',swept,.168,.105,ink,.015)
    pair('Spectre',[(.293,-.201),(.4,-.148),(1.258,.73),(.763,.533),(.28,.135)],.234,.044,purple)
    pair('Phase light',[(.498,.037),(1.18,.668),(.964,.549)],.263,.018,violet,.002)
    pair('Cloak emitter',[(.027,-.33),(.31,-.128),(.259,.22),(.106,.446)],.344,.145,purple,.017)
    pair('Spines',[(.108,-.165),(.229,.02),(.278,.685),(.165,.573)],.452,.073,ink)
    pair('Spine light',[(.155,.001),(.2,.055),(.245,.562)],.494,.02,violet,.002)
    for s in sides:
        disc('Emitter',(s*.333,-.267,.213),.084,.153,glass,'Y',count=10)
        disc('Emitter lens',(s*.333,-.351,.213),.052,.031,violet,'Y',count=10)

def turret():
    group('Turret')
    for z,r,d,mat in [(-.688,.615,.275,ink),(-.55,.649,.062,coral),(-.459,.686,.145,purple),
                      (-.352,.498,.087,metal),(-.282,.418,.068,glass)]:
        disc('Turntable',(0,0,z),r,d,mat,b=.012,count=16)
    for a in (45,135,225,315):
        x,y = cos(radians(a)),sin(radians(a))
        block('Shoe',(.71*x,.71*y,-.704),(.515,.368,.251),ink,.038,(0,0,a))
        block('Anchorage',(.718*x,.718*y,-.545),(.432,.32,.175),shell,.038,(0,0,a))
        disc('Actuator',(.69*x,.69*y,-.463),.107,.054,glass,count=10)
        disc('Status',(.69*x,.69*y,-.431),.051,.039,coral,count=10)
        block('Foot strip',(.97*x,.97*y,-.693),(.025,.231,.054),coral,.006,(0,0,a))
    for s in sides:
        block('Condenser',(s*.365,-.039,.237),(.17,.544,.22),purple,.026)
        for y in (-.142,0,.142):
            block('Capacitor',(s*.365,y,.35),(.112,.058,.023),coral,.006)


def carrier():
    group('Carrier')
    pair('Spar',[(.21,.099),(.42,.25),(1.19,.301),(1.27,.597),(.36,.525),(.08,.376)],.164,.148,ink,.018)
    pair('Bridge',[(.047,-.172),(.295,-.133),(.424,.414),(.129,.624)],.381,.128,blue,.023)
    pair('Bridge stripe',[(.101,-.062),(.169,-.02),(.218,.441),(.16,.486)],.457,.031,ice)
    for s in sides:
        x = s*1.14
        bay = loft('Launch bay',[(-.787,.126,.155,.18),(-.728,.208,.219,.196),
                  (-.43,.232,.284,.218),(.35,.223,.278,.231),(.623,.189,.228,.214),
                  (.736,.136,.151,.206)],shell,16,.55)
        bay.location.x = x
        for y in (-.386,.298):
            block('Cargo band',(x,y,.225),(.497,.103,.59),ink,.046)
            block('Marker',(x,y,.528),(.248,.057,.023),ice)
        block('Hatch',(x,-.024,.503),(.199,.466,.044),metal,.015)
        for j in range(4):
            block('Louvre',(x,.125-.091*j,.532),(.154,.053,.026),ink,.004)
        for d in sides:
            disc('Dock',(x,d*.771,.18),.17,.135,ink,'Y',count=12)
            disc('Dock rim',(x,d*.848,.18),.137,.027,metal,'Y',count=12)
            disc('Dock port',(x,d*.868,.18),.104,.024,glass,'Y',count=12)
            block('Ready',(x,d*.889,.18),(.137,.021,.039),ice,.003)


def elite():
    group('Elite')
    pair('Pauldron',[(.402,-.385),(.743,-.703),(1.102,-.603),(1.211,.222),
                    (.926,.681),(.51,.424)],.388,.346,ink,.051)
    pair('Rank',[(.548,-.328),(.774,-.609),(1.034,-.519),(1.086,.233),(.721,.48)],.587,.089,crimson,.018)
    pair('Blade',[(.826,-.407),(.954,-.357),(1.003,.106),(.858,.234)],.643,.044,coral)
    pair('Guard',[(.031,-.524),(.364,-.537),(.491,-.162),(.323,.466),(.146,.576)],.432,.212,ink,.024)
    for s in sides:
        block('Epaulet',(s*1.07,-.07,.053),(.273,.933,.512),ink,.061)
        for j in range(3):
            block('Gill',(s*1.211,-.325+.223*j,.062),(.032,.106,.295),red,.007,(24,0,0))
        block('Shoulder lamp',(s*.884,-.667,.411),(.224,.076,.068),coral,.011,(0,0,s*15))
    for j in range(2):
        y = -.428+j*.247
        plate('Chevron',[(0,y-.044),(.268,y+.119),(.242,y+.201),(0,y+.09),
                         (-.242,y+.201),(-.268,y+.119)],.559,.04,gold if j else red)
    pair('Horn',[(.068,.039),(.208,.103),(.473,.549),(.453,.703),(.148,.464)],.63,.175,ink,.022)
    pair('Flare',[(.172,.223),(.239,.237),(.392,.553),(.283,.461)],.725,.033,red)


def support():
    group('Support')
    disc('Transponder',(0,0,.349),.304,.175,ink,count=12)
    disc('Dial',(0,0,.459),.389,.124,blue,b=.023,count=12)
    disc('Dial face',(0,0,.526),.345,.028,glass,count=12)
    cross(.562,.307,ice)
    for a in range(0,360,90):
        rim('Beacon',(0,0,.542),.403,.358,.039,ice,a+8,a+82)
    pair('Beacon wing',[(.224,-.18),(.428,-.163),(.912,.342),(.544,.291),(.32,.164)],.232,.108,blue,.013)
    pair('Flash',[(.387,-.104),(.483,-.039),(.706,.231),(.514,.131)],.297,.035,ice)


for build in (bulwark, medic, mortar, phantom, turret, carrier, elite, support):
    build()
export(ROOT/'Assets/Demos/ALISGame/Art/Resources/ALISGame/Chapter/Specialists.fbx')
if '--fbx-only' not in sys.argv:
    # Spread out only in the editable file. Re-export uses the common mounting pivot.
    for index, collection in enumerate(groups.values()):
        for obj in collection.objects:
            obj.location += Vector(((index%4-1.5)*3.3,(index//4-.5)*3,0))
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Models/Specialists.blend'),compress=True)


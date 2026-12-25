"""Blender 5.3: blender -b --factory-startup -P Tools/build_core_drops.py
Each pick-up has a floor pivot. Its name is the corresponding UI emblem key.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from mesh_kit import *

mint = paint('Enamel | mint', 0x4de7ba)
jade = paint('Enamel | jade', 0x138c82)
sky = paint('Enamel | azure', 0x419bfc)
blue = paint('Enamel | cobalt', 0x1756bb)
scarlet = paint('Enamel | scarlet', 0xf13f43)
peach = paint('Enamel | blush', 0xff7273)
sun = paint('Buckle | yellow', 0xffce45, .38)
white = paint('Porcelain trim', 0xfffeff, glow=.3)


def face(name, outline, y, thickness, mat, bevel=.006):
    obj = plate(name, outline, 0, thickness, mat, bevel)
    obj.rotation_euler.x = pi/2
    obj.location.y = y
    return obj


def seat(name, pitch=0, roll=0):
    # Tilt the front towards the elevated gameplay camera, then rest on the lowest edge.
    objects = groups[name].objects
    bpy.context.view_layer.update()
    turn = Matrix.Rotation(radians(roll),4,'Y') @ Matrix.Rotation(radians(pitch),4,'X')
    for obj in objects:
        obj.matrix_world = turn @ obj.matrix_world
    bpy.context.view_layer.update()
    pts = [obj.matrix_world @ v.co for obj in objects for v in obj.data.vertices]
    center = Vector([(min(v[i] for v in pts)+max(v[i] for v in pts))/2 for i in range(3)])
    center.z = min(v.z for v in pts)
    for obj in objects:
        obj.location -= center


group('Blast')
ball('Liner',(0,0,.347),(.302,.302,.355),ink,20)
disc('Foot',(0,0,.028),.199,.071,ink,count=12)
# Separate sloped armour plates around the black pressure vessel.
for k,(low,high,r0,r1) in enumerate([(.047,.202,.218,.339),(.226,.475,.346,.343),(.495,.656,.331,.215)]):
    for j in range(8):
        angle = j*pi/4
        points = [(r*sin(angle+d),-r*cos(angle+d),z) for r,z in
                  [(r0-.098,low),(r0,low),(r1,high),(r1-.098,high)] for d in (-.365,.365)]
        form('Shell',points,[(0,1,3,2),(2,3,5,4),(4,5,7,6),(6,7,1,0),(0,2,4,6),(1,3,5,7)],
             crimson if k==0 else peach if j==7 and k==2 else scarlet,.017,closed=True)
face('Warning', [(-.11,.268),(0,.443),(.11,.268)],-.333,.038,sun)
face('Cutout', [(-.045,.309),(0,.382),(.045,.309)],-.356,.018,crimson)
for z,r,h,m in [(.675,.208,.072,ink),(.723,.154,.078,metal),(.77,.174,.041,bright)]:
    disc('Fuse',(0,0,z),r,h,m,count=12)
block('Lever',(.057,0,.811),(.49,.232,.102),metal,.025)
block('Latch',(.313,0,.607),(.098,.219,.456),metal,.022,(0,-15,0))
disc('Pin',(.165,-.12,.805),.058,.065,ink,'Y',count=10)
block('Safety stripe',(-.091,0,.863),(.094,.178,.011),bright,.003)
pull=rim('Pull ring',(0,0,0),.155,.12,.04,sun,b=.005)
pull.rotation_euler=(pi/2,radians(13),radians(-17))
pull.location=(.27,-.182,.757)
seat('Blast',-19,12)

group('Repair')
block('Case',(0,0,.347),(1.024,.477,.68),jade,.092,segments=4)
block('Door',(0,-.029,.35),(.962,.476,.607),mint,.063,segments=3)
block('Rib',(0,0,.37),(1.034,.487,.052),ink,.02)
block('Rim',(0,-.245,.348),(.923,.068,.597),shade,.034)
block('Enamel',(0,-.268,.348),(.867,.049,.536),mint,.022)
block('Back',(0,.23,.348),(.888,.05,.538),mint,.023)
for side in (-1,1):
    x=side*.402
    for z in (.112,.582):
        block('Corner',(x,0,z),(.241,.524,.222),shell,.039,segments=3)
        block('Clasp',(x,-.258,z),(.158,.088,.222),bright,.02)
        block('Face plate',(x,-.305,z),(.122,.02,.167),shell,.009)
    block('Foot',(x,0,.031),(.13,.318,.074),ink,.019)
    block('Handle socket',(side*.211,0,.699),(.142,.204,.072),sun,.015)
    block('Post',(side*.211,0,.776),(.095,.124,.179),metal,.024)
block('Handle',(0,0,.848),(.499,.131,.103),metal,.028)
block('Grip',(0,0,.848),(.291,.147,.117),ink,.024)
for side in (-1,1):
    block('Latch',(side*.287,-.29,.594),(.061,.044,.137),shade,.008)
    block('Latch tip',(side*.287,-.318,.557),(.059,.016,.038),bright,.004)
    block('Rubber rail',(side*.51,0,.37),(.042,.43,.047),jade,.009)
for y in (-.315,.27):
    face('Aid cross',[(x,.35+z) for x,z in [(-.071,-.204),(.071,-.204),(.071,-.071),(.204,-.071),
        (.204,.071),(.071,.071),(.071,.204),(-.071,.204),(-.071,.071),(-.204,.071),
        (-.204,-.071),(-.071,-.071)]],y,.047,white,.008)
seat('Repair',-16)

group('Guard')
outline=[(0,.529),(.468,.341),(.439,-.087),(.326,-.298),(0,-.531),
         (-.326,-.298),(-.439,-.087),(-.468,.341)]
for y,size,h,m in [(0,1,.16,ink),(-.079,.967,.096,bright),(-.121,.825,.063,metal),(-.15,.757,.056,blue)]:
    face('Ward',[(x*size,z*size) for x,z in outline],y,h,m,.014)
for side in (-1,1):
    face('Facet',[(0,.38),(.336*side,.233),(.31*side,-.046),(.222*side,-.212),(0,-.374)],-.18,.018,sky if side<0 else blue)
    block('Running lamp',(side*.399,-.141,.017),(.047,.042,.171),ice,.009,(0,side*5,0))
    block('Bracket',(side*.245,.109,0),(.106,.175,.526),metal,.031)
    block('Stop',(side*.245,.13,-.198),(.136,.206,.214),ink,.034)
for z in (.139,-.073):
    face('Chevron',[(-.2,z+.109),(0,z-.005),(.2,z+.109),(.19,z-.02),(0,z-.155),(-.19,z-.02)],-.21,.044,white)
seat('Guard',-44)

group('Chassis')
for z,r,h,m in [(.051,.427,.1,ink),(.111,.363,.079,metal),(.16,.28,.07,glass),(.196,.149,.034,ice)]:
    disc('Hub',(0,0,z),r,h,m,count=8,b=.009)
for j in range(4):
    a=j*pi/2
    block('Coupling',(.344*sin(a),.344*cos(a),.145),(.236,.149,.138),shade,.023,(0,0,-90*j))
    block('Status',(.344*sin(a),.344*cos(a),.217),(.156,.075,.018),ice,.004,(0,0,-90*j))
rim('Power',(0,0,.217),.219,.189,.014,sky,b=0)

group('Core')
block('Processor',(0,0,.333),(.678,.678,.658),ink,.064)
for side in (-1,1):
    for end in (-1,1):
        for z in (.093,.57):
            block('Corner',(side*.269,end*.269,z),(.18,.18,.18),sun,.022)
    block('Circuit',(0,side*.341,.33),(.361,.024,.104),ice)
rim('Bus',(0,0,.67),.207,.164,.028,ice)
disc('Chip',(0,0,.67),.116,.043,sky,count=8)
seat('Core',-12)
export(ROOT/'Assets/Demos/ALISGame/Art/Resources/ALISGame/Chapter/CoreDrops.fbx')
if '--fbx-only' not in sys.argv:
    for i,collection in enumerate(groups.values()):
        for obj in collection.objects: obj.location.x += (i-2)*1.5
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Models/CoreDrops.blend'),compress=True)

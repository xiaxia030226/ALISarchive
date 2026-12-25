# 在 Blender 中制作侦察机和预览所用的灯光、相机，供 Unity 生成预制体。
"""Build the original CS-01 scout in Blender. Run with --background --factory-startup."""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import mesh_kit as kit
from mesh_kit import *

FBX = ROOT / "Assets/Demos/ALISGame/Art/Scout/CS01.fbx"
SOURCE = ROOT / "Models/CS01.blend"
PREVIEW = ROOT / "Previews/CS01.png"
for path in (SOURCE, FBX, PREVIEW):
    path.parent.mkdir(parents=True, exist_ok=True)
scene.render.filepath = str(PREVIEW)
group('Airframe')
loft('Pressure hull',[(-.367,.178,.139,.012),(-.29,.277,.224,.005),(-.15,.314,.252,.003),(.085,.306,.229,.008),(.28,.251,.171,.021),(.43,.146,.108,.035)],ink)
loft('Belly fairing',[(-.28,.187,.075,-.122),(-.18,.263,.121,-.137),(.04,.284,.113,-.114),(.28,.205,.061,-.088),(.35,.138,.037,-.064)],shade)
loft('Wraparound visor',[(-.448,.121,.087,.036),(-.418,.218,.127,.031),(-.348,.283,.154,.023),(-.226,.307,.139,.027),(-.176,.299,.119,.035)],glass,32,.75)
loft('Upper gasket',[(-.389,.182,.022,.134),(-.302,.277,.067,.16),(-.12,.318,.104,.166),(.107,.303,.086,.161),(.31,.234,.056,.129),(.399,.146,.027,.112)],rubber)
hood=loft('Ceramic hood',[(-.392,.17,.017,.158),(-.358,.241,.039,.172),(-.27,.294,.075,.191),(-.127,.325,.092,.203),(.065,.327,.092,.202),(.21,.291,.073,.174),(.352,.232,.045,.151),(.431,.163,.023,.125)],shell,36,.63)
def decal(name,xy,mat):
    verts=[]
    for x,y in xy:
        hit,point,normal,_=hood.ray_cast((x,y,.5),(0,0,-1))
        assert hit
        verts.append(tuple(point+.0014*normal))
    return form(name,verts,[(i,i+1,i+3,i+2) for i in range(0,len(verts)-2,2)],mat,smooth=True)
# Dorsal spine with a recessed air intake and stacked cooling vanes.
decal('Rescue stripe',[(s*w,y) for y,w in [(-.358,.046),(-.27,.057),(-.127,.058),(.065,.058),(.21,.048),(.352,.035)] for s in (-1,1)],red)
block('Intake surround',(0,.055,.29),(.193,.23,.035),shade,.016,(0,0,0),3)
block('Intake floor',(0,.055,.305),(.165,.203,.02),rubber,.009)
for i in range(5):
    block('Louvre',(0,-.016+.036*i,.321),(.144,.021,.025),metal,.004,(30,0,0),1)
block('Navigation light',(0,-.183,.296),(.082,.034,.023),coral,.008,(9,0,0))
block('Chin bumper',(0,-.328,-.123),(.396,.087,.064),red,.026,(0,0,0),3)
for s in (-1,1):
    block('Visor catch',(s*.279,-.292,.048),(.048,.094,.115),red,.015,(0,0,-s*20))
    block('Running light',(s*.219,-.414,.044),(.069,.017,.018),coral,.003,(0,0,s*29))
    block('Cheek armour',(s*.265,-.202,-.091),(.091,.228,.083),shell,.024,(0,0,-s*20))
    block('Boom',(s*.366,.049,.026),(.282,.219,.128),ink,.03,(0,0,s*11))
    block('Pylon cap',(s*.372,.047,.091),(.151,.186,.052),shade,.015,(0,0,s*11))
    disc('Tilt axle',(s*.343,.055,.031),.102,.112,metal,'X')
    block('Catch',(s*.352,.01,.134),(.038,.095,.022),gold,.006)
    # The tail is swept back so the nose remains readable from above.
    block('Rudder root',(s*.16,.299,.169),(.077,.204,.065),ink,.014)
    block('Rudder',(s*.194,.36,.266),(.055,.148,.262),red,.014,(-32,s*22,0))
    block('Rudder tip',(s*.239,.423,.362),(.057,.15,.054),shell,.009,(-32,s*22,0))
    block('Aft heatsink',(s*.128,.413,.007),(.154,.083,.149),rubber,.019)
    for i in range(3):
        block('Exhaust',(s*.128,.458,-.031+.036*i),(.121,.018,.014),ice if i==1 else metal,.003)
    block('Ventral rail',(s*.179,.012,-.227),(.046,.34,.042),ink,.015,(0,s*10,0))
    block('Landing shoe',(s*.179,.056,-.251),(.052,.217,.025),rubber,.01)
    for i in range(3):
        decal('Crown hash',[(s*(.145+.029*i+.32*y)+x,-.127+y)
              for y in (-.033,0,.033) for x in (-.007,.007)],ink)

group('Optic',(0,-.417,.032))
for name,y,r,depth,mat in [
    ('Gimbal',-.411,.141,.087,ink),('Silver bezel',-.456,.12,.022,bright),
    ('Baffle',-.473,.111,.021,rubber),('Aperture ring',-.486,.092,.013,coral),
    ('Lens seat',-.495,.077,.011,crimson)]:
    disc(name,(0,y,.032),r,depth,mat,'Y',.004,32)
ball('Ruby lens',(0,-.499,.032),(.072,.033,.072),ruby)
ball('Iris',(0,-.525,.032),(.045,.017,.045),coral)
ball('Pilot light',(0,-.538,.032),(.021,.007,.021),hot,16)
ball('Catchlight',(.027,-.532,.062),(.013,.007,.013),shell,12)

group('Cannon',(0,-.208,-.186))
block('Gun cradle',(0,-.186,-.192),(.186,.417,.142),ink,.036,(0,0,0),3)
for y,r,d,mat in [(-.392,.078,.14,metal),(-.448,.085,.055,red),(-.514,.071,.098,ink),(-.568,.074,.028,bright),(-.586,.057,.016,rubber),(-.596,.032,.01,coral)]:
    disc('Emitter',(0,y,-.194),r,d,mat,'Y',.004,12)
for s in (-1,1):
    block('Slide',(s*.083,-.351,-.189),(.042,.203,.079),shade,.01)
for side in (-1,1):
    x,y=side*.672,.067
    kit.part=groups['Airframe']
    rim('Stator',(x,y,.032),.342,.249,.147,ink,b=.01)
    rim('Inner liner',(x,y,.057),.254,.239,.096,metal,b=.003)
    rim('Inner light guide',(x,y,.084),.249,.235,.014,ice,b=.002)
    rim('Skirt',(x,y,-.042),.334,.261,.049,shade,b=.006)
    rim('Underside glow',(x,y,-.068),.31,.29,.011,ice,b=.002)
    rim('Cowl seam',(x,y,.112),.35,.257,.034,rubber)
    # A pair of red crescents and white break lines divide the fan housings.
    for a,b,mat in [(-136,-57,red),(-54,23,shell),(26,122,red),(125,221,shell)]:
        if side<0:a,b=180-b,180-a
        rim('Segmented cowl',(x,y,.112),.364,.26,.114,mat,a,b,.009)
    for angle in (-119,-110,45,55,65):
        a=radians(angle if side>0 else 180-angle)
        block('Identification slash',(x+.314*cos(a),y+.314*sin(a),.17),(.065,.014,.004),shell,.001,(0,0,math.degrees(a)+15*side),1)
    for angle in (-36,6,143,202):
        a=radians(angle if side>0 else 180-angle)
        disc('Lock',(x+.307*cos(a),y+.307*sin(a),.17),.011,.006,metal,'Z',0,8)
    block('Position lamp housing',(x+side*.349,y,.085),(.048,.151,.064),ink,.012)
    block('Position lamp',(x+side*.37,y,.09),(.02,.107,.03),coral,.008)
    for j in range(3):
        a=2*pi*j/3
        block('Motor support',(x+.14*cos(a),y+.14*sin(a),-.02),(.224,.029,.027),metal,.004,(0,0,math.degrees(a)),1)
    disc('Motor',(x,y,0),.076,.116,ink)
    group('Fan_L' if side<0 else 'Fan_R',(x,y,.073))
    for k in range(7):
        a=k*2*pi/7
        def blade(points,z,h,mat):
            plate('Scimitar blade',[(x+u*cos(a)-side*v*sin(a),y+u*sin(a)+side*v*cos(a)) for u,v in points],z,h,mat,.002)
        blade([(.033,-.017),(.166,-.061),(.22,-.037),(.23,.02),(.124,.01),(.05,.025)],.063,.024,metal)
        blade([(.197,-.042),(.218,-.034),(.226,.012),(.204,.011)],.077,.005,shell)
    disc('Spindle',(x,y,.077),.079,.076,ink,'Z',.01,20)
    disc('Spindle cap',(x,y,.116),.063,.028,red,'Z',.009,20)
    disc('Arbor',(x,y,.13),.028,.017,bright,'Z',.003,8)
kit.part=groups['Airframe']
# Tapered tail and stamped chevron.
block('Aft spine',(0,.316,.203),(.119,.12,.024),ink,.007,(-17,0,0))
for s in (-1,1):
    block('Chevron',(s*.02,.316,.218),(.057,.016,.006),ice,.002,(-17,0,s*36))
# Low-polygon stencilled digits on top of the white outer armour.
for s in (-1,1):
    x=s*.979
    for j in (-1,1):
        block('Zero stem',(x-.018+j*.012,.023,.171),(.007,.042,.002),ink,0)
        block('Zero bar',(x-.018,.023+.019*j,.171),(.024,.006,.002),ink,0)
    block('One stem',(x+.015,.023,.171),(.008,.044,.002),ink,0)
    block('One barb',(x+.009,.04,.171),(.017,.006,.002),ink,0,(0,0,30))


from scout_finish import ScoutFinish
export(FBX, ScoutFinish(FBX.with_name('CS01_Albedo.png')))
if '--fbx-only' in sys.argv:
    sys.exit(0)

group('Studio')
def aim(o,point=(0,0,0)):
    o.rotation_euler=(Vector(point)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,loc,energy,size,color):
    lamp=bpy.data.lights.new(name,'AREA')
    lamp.energy=energy;lamp.shape='DISK';lamp.size=size;lamp.color=color
    obj=bpy.data.objects.new(name,lamp)
    kit.part.objects.link(obj)
    obj.location=loc
    aim(obj)
light('Softbox',(-2,-3.5,5),390,3,(1,.96,.91))
light('Top rim',(1,3,3.5),490,2.3,(.75,.88,1))
light('Bounce',(4,-1,1.5),130,3,(.72,.84,1))
scene.world=bpy.data.worlds.new('Sky')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.37,.46,.6,1)
block('Backdrop',(0,0,-.52),(40,40,.05),paint('Porcelain seamless',0xadc8e0,0,.9),0)
data=bpy.data.cameras.new('Showcase')
cam=bpy.data.objects.new('Camera',data)
kit.part.objects.link(cam)
cam.location=(2.1,-4.35,2.95)
aim(cam,(0,0,.026))
cam.data.type='ORTHO'
cam.data.ortho_scale=2.62
scene.camera=cam
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        space=area.spaces.active
        space.region_3d.view_perspective='CAMERA'
        space.shading.color_type='MATERIAL'
        space.overlay.show_overlays=False
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE))
if '--render' in sys.argv:
    bpy.ops.render.render(write_still=True)


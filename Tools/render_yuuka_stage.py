# 从项目根目录运行 blender -b --factory-startup -P Tools/render_yuuka_stage.py
# 生成首领比例与三向弹的静帧方案，原始 GLB 仅读取。
import bpy, math, os, sys
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=15
s.cycles.use_denoising=True
s.cycles.max_bounces=1
s.cycles.transparent_max_bounces=10
s.render.resolution_percentage=100
s.view_settings.view_transform='Standard'
s.world=bpy.data.worlds.new('World')
s.world.color=(.42,.64,.85)
bpy.ops.import_scene.gltf(filepath=os.path.abspath('../BlueArchiveModel/Yuuka (Pajama).glb'))
def pose(actors,clip,frame):
 for o in actors:
  if o.animation_data:
   for nt in o.animation_data.nla_tracks:
    nt.mute=not nt.name.startswith(clip)
    if not nt.mute: print('clip',o.name,nt.name)
  if o.name.startswith('Icosphere'): o.hide_render=True
 s.frame_set(frame)
def shade():
 for m in bpy.data.materials:
  if not m.node_tree:continue
  nodes=m.node_tree.nodes
  tex=next((node for node in nodes if node.type=='TEX_IMAGE'),None)
  if not tex:continue
  out=nodes.get('Material Output')
  emi=nodes.new('ShaderNodeEmission')
  ln=m.node_tree.links.new
  ln(tex.outputs[0],emi.inputs[0])
  if 'Eye' in m.name or 'Mouth' in m.name or 'Halo' in m.name or 'eyebrow' in m.name.lower():
   mx=nodes.new('ShaderNodeMixShader')
   tr=nodes.new('ShaderNodeBsdfTransparent')
   ln(tex.outputs[1],mx.inputs[0]);
   if 'Halo' in m.name:
    mask=nodes.new('ShaderNodeRGBToBW')
    ln(tex.outputs[0],mask.inputs[0]);ln(mask.outputs[0],mx.inputs[0]);emi.inputs[1].default_value=2
   ln(tr.outputs[0],mx.inputs[1]);ln(emi.outputs[0],mx.inputs[2]);ln(mx.outputs[0],out.inputs[0])
  else: ln(emi.outputs[0],out.inputs[0])
def bbox(o):
 deps=bpy.context.evaluated_depsgraph_get()
 obj=o.evaluated_get(deps)
 pts=[obj.matrix_world@v.co for v in obj.data.vertices]
 return Vector([min(p[i] for p in pts) for i in range(3)]),Vector([max(p[i] for p in pts) for i in range(3)])

def place(objs,name,location,scale,angle):
 root=bpy.data.objects.new(name,None)
 s.collection.objects.link(root)
 for ob in objs:
  if not ob.parent:ob.parent=root
 root.location=location
 root.rotation_euler.z=math.radians(angle)
 root.scale=(scale,)*3
yuuka=list(s.objects)
pose(yuuka,'Normal_Attack_Ing',5)
place(yuuka,'Y',(2.9,1.45,.08),6,-22)
existing=set(s.objects)
bpy.ops.import_scene.gltf(filepath=os.path.abspath('Assets/Demos/ALISGame/Art/Arisu.glb'))
aris=list(set(s.objects)-existing)
pose(aris,'Normal_Attack_Ing',5)
place(aris,'A',(-3.5,-3.35,.02),1,126)
shade()
bpy.context.view_layer.update()
for n in ['CH0284_Body','Aris_Original_Body']:
 l,h=bbox(next(o for o in s.objects if o.type=='MESH' and o.name.startswith(n)));print(n,l,h)
def camera(where,target,width):
 bpy.ops.object.camera_add(location=where)
 cam=bpy.context.object
 cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler()
 cam.data.type='ORTHO';cam.data.ortho_scale=width;s.camera=cam

def mat(name,color,emit=0):
 m=bpy.data.materials.new(name);m.use_nodes=True
 node=m.node_tree.nodes.get('Principled BSDF')
 node.inputs['Base Color'].default_value=(*color,1)
 node.inputs['Roughness'].default_value=.49
 node.inputs['Emission Color'].default_value=(*color,1)
 node.inputs['Emission Strength'].default_value=emit
 return m
navy=mat('navy',(.025,.06,.16))
blue=mat('blue',(.07,.29,.66))
aqua=mat('aqua',(.025,.77,.95),.75)
gold=mat('gold',(1,.52,.06),.25)
white=mat('white',(.91,.97,1))
tile=mat('tile',(.6,.78,1))
red=mat('pop',(.94,.07,.13),.2)
darkred=mat('red',(.45,.026,.065))
def block(x,y,z,w,d,h,m,r=.04):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=bpy.context.object;o.dimensions=w,d,h;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if r:
  mod=o.modifiers.new('corner','BEVEL');mod.width=r;mod.segments=3
 o.data.materials.append(m);return o
def tube(x,y,z,r,h,m):
 bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=r,depth=h,location=(x,y,z))
 o=bpy.context.object;o.data.materials.append(m)
 mod=o.modifiers.new('edge','BEVEL');mod.width=.025;mod.segments=2
 return o
def ring(x,y,z,r,d,m):
 bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=d,location=(x,y,z));o=bpy.context.object;o.data.materials.append(m);return o
def label(x,y,z,st,size,m):
 bpy.ops.object.text_add(location=(x,y,z),rotation=(math.pi/2,0,0))
 c=bpy.context.object.data;c.body=st;c.size=size;c.align_x='CENTER';c.align_y='CENTER';c.extrude=.012;c.bevel_depth=.006;c.materials.append(m)
for i in range(-6,7):
 for j in range(-4,5):
  block(2*i,2*j,-.09,1.994,1.994,.17,tile if (i+j)%2 else white,.016)
for r in [2.9,3.05,5.95,6.15]:
 ring(0,0,.008,r,.023,blue)
for i in range(-10,11):
 x=i*1.55
 block(x,6,1.5,1.51,.25,3,navy)
 block(x,5.83,1.9,1.38,.2,1.55,blue)
 block(x,5.675,.95,1.38,.08,.08,aqua)
 block(x,5.65,2.55,.65,.06,.035,aqua)
 block(x,6.5,4.7,1.5,.35,3.4,blue if i%2 else navy)
 block(x,6.2,4.1,.14,.08,1.75,aqua)
 block(x,6.27,6.4,1.49,.4,.08,white)
for z in (3.0,6.6):
 block(0,5.95,z,32,.7,.22,white)
 block(0,5.57,z,32,.1,.09,aqua)
for x in [-7,7]:
 block(x,4.6,3,.55,1,6,white)
 block(x,4.05,3,.22,.12,4,aqua)
block(-3.6,5.29,4.65,5.8,.2,1.9,navy,.13)
label(-3.6,5.16,4.91,'FINAL BOSS',.72,white)
label(-3.6,5.16,4.24,'Y U U K A',.46,aqua)
# 示意第一阶段的一轮三向弹。相机仅用于检查比例，未接管游戏视角。
shot=mat('shot',(1,.04,.035),.8)
light=mat('inner',(1,.59,.13),1.25)
for angle in (-.29,0,.29):
 a=math.atan2(-4.8,-6.4)+angle
 x=2.9+4.15*math.cos(a)
 y=1.45+4.15*math.sin(a)
 p=Vector((x,y,.75))
 d=Vector((math.cos(a),math.sin(a),0))
 for dist,size,m in [(0,.16,shot),(.055,.12,light),(-.28,.095,shot),(-.52,.052,shot)]:
  bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=size,location=p+d*dist)
  bpy.context.object.data.materials.append(m)
for i in range(5):
 block(-5.4+.48*i,-2.2,.012,.25,.43,.015,gold,.002).rotation_euler.z=-.35
s.world.use_nodes=True
bg=s.world.node_tree.nodes['Background'];bg.inputs['Color'].default_value=(.56,.76,1.,1);bg.inputs[1].default_value=.65
bpy.ops.object.light_add(type='SUN',location=(1,0,5))
lamp=bpy.context.object;lamp.data.energy=1.33;lamp.data.angle=.15;lamp.rotation_euler=(.4,-.52,-.28)
camera((0,-20,9.25),(0,0,3.11),16.25)
s.render.resolution_x=1600;s.render.resolution_y=900
s.render.filepath=os.path.abspath('Previews/Yuuka-Boss.png')
bpy.ops.render.render(write_still=True)

# 各机型共用的几何、材质与导出工具。导出临时网格后恢复原模型的倒角设置。
"""Shared Blender modelling tools for the campus and security fleet."""
import math
import sys
from math import cos, sin, pi, radians, copysign
from pathlib import Path

import bpy
import bmesh
from mathutils.bvhtree import BVHTree
from academy_paint import project
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 12
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 5
scene.view_settings.view_transform = 'Khronos PBR Neutral'
scene.view_settings.exposure = -.58
scene.render.resolution_x, scene.render.resolution_y = 1500, 1050
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.film_transparent = False
scene.render.use_file_extension = True
bpy.context.preferences.filepaths.save_version = 0

def linear(rgb):
    def channel(x):
        x /= 255.0
        return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
    return tuple(channel((rgb>>i)&255) for i in (16,8,0))

def paint(name, color, metal=.14, roughness=.32, glow=0):
    m = bpy.data.materials.new(name)
    rgb = linear(color)
    m.diffuse_color = (*rgb,1)
    m.use_nodes = True
    bs = m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*rgb,1)
    bs.inputs['Roughness'].default_value = roughness
    bs.inputs['Metallic'].default_value = metal
    if glow:
        bs.inputs['Emission Color'].default_value = (*rgb,1)
        bs.inputs['Emission Strength'].default_value = glow
    m['signal'] = .20 if glow else (.55 if metal>.45 else 1)
    return m

shell = paint('Glacier | porcelain',0xf4f9ff)
shade = paint('Glacier | underside',0xacc4df)
red = paint('Rescue | vermilion',0xff3151,.15,.26)
crimson = paint('Rescue | shadow',0xb61742)
ink = paint('Abyss | graphite',0x18243d,.34)
rubber = paint('Gasket',0x090f23,.03,.53)
metal = paint('Machined | titanium',0x627da3,.65,.27)
bright = paint('Aluminium',0xc2dbef,.68)
glass = paint('Visor',0x101836,.61,.14)
ruby = paint('Optical coating',0xa60732,.64,.16)
coral = paint('Beacon',0xff143b,glow=2)
hot = paint('Optical core',0xffc1a2,glow=4)
ice = paint('Position light',0x3defff,glow=2)
gold = paint('Caution',0xffb334)
groups = {}
origins = {}
def group(name,origin=(0,0,0)):
    global part
    part = bpy.data.collections.new(name)
    scene.collection.children.link(part)
    groups[name] = part
    origins[name] = Vector(origin)

def finish(obj,material,bevel=0,segments=2):
    if obj.name not in part.objects:
        for c in list(obj.users_collection):
            c.objects.unlink(obj)
        part.objects.link(obj)
    obj.data.materials.append(material)
    if bevel:
        mod=obj.modifiers.new('Machined edges','BEVEL')
        mod.width=bevel
        mod.segments=segments
        mod.harden_normals=True
        mod.limit_method='ANGLE'
        mod.angle_limit=radians(28)
        obj.modifiers.new('Face weights','WEIGHTED_NORMAL')
    return obj

def form(name,verts,faces,material,bevel=0,smooth=False,closed=False):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    if closed:
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
    if smooth:
        for p in mesh.polygons:
            p.use_smooth=len(p.vertices)==4
    obj=bpy.data.objects.new(name,mesh)
    part.objects.link(obj)
    return finish(obj,material,bevel)

def block(name,loc,size,mat,b=.008,rot=(0,0,0),segments=2):
    mesh=bpy.data.meshes.new(name)
    bm=bmesh.new()
    bmesh.ops.create_cube(bm,size=1)
    bm.to_mesh(mesh)
    bm.free()
    o=bpy.data.objects.new(name,mesh)
    o.location=loc
    o.data.transform(Matrix.Diagonal((*size,1)))
    o.rotation_euler=tuple(radians(a) for a in rot)
    return finish(o,mat,b,segments)

def disc(name,loc,r,h,mat,axis='Z',b=.004,count=20):
    rot={'X':(0,pi/2,0),'Y':(pi/2,0,0),'Z':(0,0,0)}[axis]
    bpy.ops.mesh.primitive_cylinder_add(vertices=count,radius=r,depth=h,location=loc,rotation=rot)
    o=bpy.context.object
    o.name=name
    for f in o.data.polygons:
        f.use_smooth=len(f.vertices)==4
    return finish(o,mat,b)

def ball(name,loc,scale,mat,n=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=n,ring_count=n//2,location=loc)
    o=bpy.context.object
    o.name=name
    o.data.transform(Matrix.Diagonal((*scale,1)))
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,mat)

def loft(name,rings,mat,n=28,exponent=.72):
    # Cross sections along the fuselage, with continuous shoulder curvature.
    verts=[]
    def power(x):return copysign(abs(x)**exponent,x)
    for y,w,h,z in rings:
        verts.extend((w*power(cos(2*pi*i/n)),y,z+h*power(sin(2*pi*i/n))) for i in range(n))
    faces=[tuple(range(n)),tuple(reversed(range(len(verts)-n,len(verts))))]
    for k in range(len(rings)-1):
        for i in range(n):
            a=k*n+i
            b=k*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    return form(name,verts,faces,mat,smooth=True,closed=True)

def rim(name,center,outer,inner,h,mat,start=0,end=360,b=.004):
    span=end-start
    full=span==360
    count=max(2,round(36*span/360))
    verts=[]; faces=[]
    for j in range(count+int(not full)):
        a=radians(start+span*j/count)
        for r,z in ((inner,-h/2),(outer,-h/2),(outer,h/2),(inner,h/2)):
            verts.append((center[0]+cos(a)*r,center[1]+sin(a)*r,center[2]+z))
    for j in range(count):
        for i in range(4):
            a=j*4+i;d=j*4+(i+1)%4
            faces.append((a,d,(d+4)%len(verts),(a+4)%len(verts)))
    if not full:faces.extend([(0,3,2,1),tuple(range(len(verts)-4,len(verts)))])
    return form(name,verts,faces,mat,b,closed=True)

def plate(name,points,z,height,mat,b=.003):
    verts=[(x,y,z+h) for h in (-height/2,height/2) for x,y in points]
    n=len(points)
    faces=[tuple(range(n)),tuple(range(n,n*2))]
    faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    return form(name,verts,faces,mat,b,closed=True)

def bake_contacts(mesh, colors, normals, distance):
    # Cast within each rigid part so moving rotors never leave a fixed shadow.
    tree=BVHTree.FromPolygons([v.co for v in mesh.vertices],
                              [p.vertices[:] for p in mesh.polygons])
    samples=[Vector((cos(i*2.4),sin(i*2.4),.45+i*.13)).normalized() for i in range(12)]
    cache={}
    for loop in mesh.loops:
        i,k=loop.index,loop.vertex_index
        r,g,b,signal=colors[i]
        if signal<.36:continue
        key=k,normals[i]
        if key not in cache:
            n=Vector(normals[i])
            rot=n.to_track_quat('Z','Y')
            start=mesh.vertices[k].co+n*.002
            hits=[tree.ray_cast(start,rot@ray,distance)[3] for ray in samples]
            cache[key]=sum(1-d/distance for d in hits if d is not None)/len(samples)
        ao=cache[key]
        colors[i]=(r*(1-.58*ao),g*(1-.49*ao),b*(1-.32*ao),signal)

def export(FBX, coating=None):
    # Bake evaluated modifiers; keep the artist-friendly source meshes editable.
    # Write the assemblies as single-material vertex-coloured meshes.
    # Small chamfers occupy less than a pixel at the game camera distance.
    bevels=[(mod,mod.segments) for obj in scene.objects for mod in obj.modifiers if mod.type=='BEVEL']
    for mod,_ in bevels:
        if mod.width<.0035:mod.show_viewport=False
        elif mod.width<.016:mod.segments=1
    dg=bpy.context.evaluated_depsgraph_get()
    temp=bpy.data.collections.new('Export')
    scene.collection.children.link(temp)
    bpy.ops.object.select_all(action='DESELECT')
    objects=[]
    for name,collection in groups.items():
        vertices=[];faces=[];colors=[];normals=[];uvs=[];paint_uvs=[]
        origin=origins[name]
        for o in collection.objects:
            obj=o.evaluated_get(dg)
            m=obj.data
            normal=obj.matrix_world.to_3x3().inverted().transposed()
            base=len(vertices)
            vertices.extend(tuple(obj.matrix_world@v.co-origin) for v in m.vertices)
            material=o.data.materials[0]
            col=(*material.diffuse_color[:3],material['signal'])
            points=[Vector(v) for v in vertices[base:]]
            if FBX.stem!='CampusKit':
                points=[v+origin for v in points]
            detail=project(FBX.stem,name,o.name,material,points)
            if coating:
                if coating.replace_color:col=(1,1,1,material['signal'])
                uvs.extend(coating.uv(o.name.split('.')[0],material,v) for v in points)
            for p in m.polygons:
                faces.append(tuple(i+base for i in p.vertices))
                # Leave perpendicular side walls in their original base colour.
                painted=False
                if detail:
                    coords,axis=detail
                    painted=axis is None or abs((normal@p.normal).normalized()[axis])>.24
                for i in p.loop_indices:
                    paint_uvs.append(coords[m.loops[i].vertex_index] if painted else (0,0))
                    normals.append(tuple((normal@m.corner_normals[i].vector).normalized()))
                    colors.append(col)
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(vertices,[],faces)
        mesh.update()
        for p in mesh.polygons:p.use_smooth=True
        mesh.normals_split_custom_set(normals)
        layer=mesh.uv_layers.new(name='Paint')
        if coating:
            for loop in mesh.loops:layer.data[loop.index].uv=uvs[loop.vertex_index]
        layer=mesh.uv_layers.new(name='Academy')
        for loop in mesh.loops:layer.data[loop.index].uv=paint_uvs[loop.index]
        bake_contacts(mesh,colors,normals,.19 if FBX.stem=='CampusKit' else .078)
        layer=mesh.color_attributes.new(name='Coating',type='FLOAT_COLOR',domain='CORNER')
        layer.data.foreach_set('color',[x for c in colors for x in c])
        obj=bpy.data.objects.new(name,mesh)
        temp.objects.link(obj)
        obj.location=origin
        objects.append(obj)
        obj.select_set(True)
        print(name,len(vertices),'vertices',sum(len(face)-2 for face in faces),'triangles')
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(FBX),use_selection=True,object_types={'MESH'},
        apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,axis_forward='-Z',axis_up='Y',
        bake_anim=False,colors_type='LINEAR',use_triangles=True)
    for obj in objects:
        mesh=obj.data
        bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.meshes.remove(mesh)
    bpy.data.collections.remove(temp)
    for mod,steps in bevels:
        mod.segments=steps
        mod.show_viewport=True

def save_model(label,coating=None):
    file=ROOT/'Assets/Demos/ALISGame/Art/Chapter'/f'{label}.fbx'
    file.parent.mkdir(parents=True,exist_ok=True)
    export(file,coating)
    if '--fbx-only' in sys.argv:return
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Models'/f'{label}.blend'),compress=True)

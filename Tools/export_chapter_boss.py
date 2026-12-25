"""Run from project root with Blender -b --factory-startup -P Tools/export_chapter_boss.py."""
import bpy, os, struct
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.abspath('../BlueArchiveModel/Yuuka (Pajama).glb'))
s=bpy.context.scene
for o in s.objects:
    if o.animation_data:
        for t in o.animation_data.nla_tracks:
            t.mute=not t.name.startswith("Normal_Attack_Ing")
s.frame_set(5)
deps=bpy.context.evaluated_depsgraph_get()
folder="Assets/Demos/ALISGame/Art/Resources/ALISGame/Chapter"
os.makedirs(folder,exist_ok=True)
objects=[o for o in s.objects if o.type=='MESH' and not o.name.startswith('Icosphere')]
with open(folder+'/Yuuka.bytes','wb') as out:
    def write(fmt,*args):
        out.write(struct.pack('<'+fmt,*args))
    for obj in objects:
        evaluated=obj.evaluated_get(deps)
        mesh=evaluated.data
        mesh.calc_loop_triangles()
        for i,m in enumerate(mesh.materials):
            if not m or not m.node_tree: continue
            image=next((n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE'),None)
            if image is None: continue
            tris=[t for t in mesh.loop_triangles if t.material_index==i]
            if not tris:continue
            name=image.name.rsplit('.',1)[0].replace(' ','_')
            image.filepath_raw=os.path.abspath(folder+'/'+name+'.png')
            image.file_format='PNG'
            image.save()
            mask=2 if 'halo' in m.name.lower() else int(any(w in m.name.lower() for w in ['eye','mouth','brow']))
            print('PART',obj.name,m.name,name,mask,len(tris))
            data=name.encode()
            write('iii',len(data),mask,len(tris)*3)
            out.write(data)
            for t in tris:
                for j in reversed(t.loops):
                    p=evaluated.matrix_world@mesh.vertices[mesh.loops[j].vertex_index].co
                    uv=mesh.uv_layers.active.data[j].uv
                    write('5f',p.x,p.z,-p.y,uv.x,uv.y)

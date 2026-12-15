import bpy, os, json, math
from mathutils import Matrix, Vector
OUT=r'C:/Users/ADMIN/AppData/Local/Temp/CharacterPipeline/output'
os.makedirs(OUT,exist_ok=True)
srcscene=bpy.context.scene; src=bpy.data.objects['Character_Rig']
frame=srcscene.frame_current; mode=bpy.context.object.mode; selected=list(bpy.context.selected_objects); active=bpy.context.view_layer.objects.active
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/Source_Before_Unity_Integration.blend',copy=True)
print('PIPELINE saved backup',flush=True)
if mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
names=[b.name for b in src.data.bones if b.use_deform]
samples={}
for f in range(1,26):
    srcscene.frame_set(f);samples[f]={n:src.pose.bones[n].matrix.copy() for n in names}
print('PIPELINE sampled source',flush=True)
srcscene.frame_set(frame)
scene=bpy.data.scenes.new('Unity_Export_Staging');scene.render.fps=24;bpy.context.window.scene=scene
print('PIPELINE staging scene',flush=True)
rig=bpy.data.objects.new('Character_Skeleton',src.data.copy());scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for b in list(rig.data.edit_bones):
    if b.name not in names:rig.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT')
for pb in rig.pose.bones:
    for c in list(pb.constraints):pb.constraints.remove(c)
    pb.custom_shape=None;pb.rotation_mode='QUATERNION';pb.matrix_basis=Matrix.Identity(4)
meshes=[]
for name in ['Body','Head']:
    source=bpy.data.objects[name];ob=source.copy();ob.data=source.data.copy();ob.animation_data_clear();scene.collection.objects.link(ob)
    ob.parent=rig;ob.matrix_parent_inverse=Matrix.Identity(4);ob.matrix_world=source.matrix_world.copy()
    for m in ob.modifiers:
        if m.type=='ARMATURE':m.object=rig
    meshes.append(ob)
bpy.context.view_layer.update()
vs=[];dg=bpy.context.evaluated_depsgraph_get()
for ob in meshes:
    ev=ob.evaluated_get(dg);me=ev.to_mesh();vs.extend([ob.matrix_world@v.co for v in me.vertices]);ev.to_mesh_clear()
low=min(v.z for v in vs);high=max(v.z for v in vs);scale=1.75/(high-low)
print('PIPELINE bounds',low,high,flush=True)
T=Matrix.Scale(scale,4)@Matrix.Translation((0,0,-low));rig.data.transform(T)
for ob in meshes:ob.matrix_world=T@ob.matrix_world
bpy.ops.object.select_all(action='DESELECT')
for ob in meshes:
    ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True);ob.select_set(False)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
mat=bpy.data.materials.new('M_Character_Base_Neutral');mat.use_nodes=True;mat.diffuse_color=(.55,.55,.55,1)
node=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');node.inputs['Base Color'].default_value=(.55,.55,.55,1);node.inputs['Roughness'].default_value=.65
for ob in meshes:ob.data.materials.append(mat)
def key(f,mats):
    scene.frame_set(f)
    for pb in rig.pose.bones:
        pb.matrix=mats[pb.name];bpy.context.view_layer.update()
        for p in ('location','rotation_quaternion','scale'):pb.keyframe_insert(p,frame=f,group=pb.name)
def linear(act):
    act.use_fake_user=True
    for l in act.layers:
        for st in l.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for k in fc.keyframe_points:k.interpolation='LINEAR'
rig.animation_data_create();walk=bpy.data.actions.new('EXPORT_Walk_Loop');rig.animation_data.action=walk
def converted(m):
    result=m.copy();result.translation=T@m.translation;return result
for f,mats in samples.items():key(f,{n:converted(m) for n,m in mats.items()})
print('PIPELINE baked walk',flush=True)
linear(walk);err=0
for f in range(1,26):
    scene.frame_set(f)
    for n in names:
        target=converted(samples[f][n]);err=max(err,max(abs(rig.pose.bones[n].matrix[i][j]-target[i][j]) for i in range(4) for j in range(4)))
loop=max(abs(samples[1][n][i][j]-samples[25][n][i][j]) for n in names for i in range(4) for j in range(4))
rig.animation_data.action=None
for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update();idle=bpy.data.actions.new('EXPORT_Idle');rig.animation_data.action=idle
for f in range(1,98):
    scene.frame_set(f);breath=math.sin((f-1)/96*2*math.pi)
    for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    for side,angle in [('L',75),('R',-75)]:
        pb=rig.pose.bones['UpperArm.'+side];rest=pb.bone.matrix_local.copy();pose=Matrix.Rotation(math.radians(angle),4,'Y')@rest;pose.translation=rest.translation;pb.matrix=pose;bpy.context.view_layer.update()
    from mathutils import Quaternion
    rig.pose.bones['Spine'].rotation_quaternion=Quaternion((1,0,0),math.radians(.35)*breath)
    rig.pose.bones['Chest'].rotation_quaternion=Quaternion((1,0,0),math.radians(.2)*breath)
    for pb in rig.pose.bones:
        for p in ('location','rotation_quaternion','scale'):pb.keyframe_insert(p,frame=f,group=pb.name)
linear(idle)
print('PIPELINE baked idle',flush=True)
def export(name,action=None,end=25,mesh=True):
    rig.animation_data.action=action;scene.frame_start=1;scene.frame_end=end;scene.frame_set(1)
    if action is None:
        for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
    if mesh:
        for ob in meshes:ob.select_set(True)
    bpy.context.view_layer.objects.active=rig;path=OUT+'/'+name+'.fbx'
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'ARMATURE','MESH'},global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=False,use_mesh_modifiers=True,mesh_smooth_type='FACE',use_triangles=True,add_leaf_bones=False,use_armature_deform_only=True,bake_anim=action is not None,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0,use_custom_props=False)
    return {'file':path,'bytes':os.path.getsize(path)}
files=[export('Character_Base'),export('Character_Base@Walk_Loop',walk,25,False),export('Character_Base@Idle',idle,97,False)]
rig.animation_data.action=walk;scene.frame_start=1;scene.frame_end=25;scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/Character_Export_Editable.blend',copy=True)
report={'files':files,'bones':names,'uniform_scale':scale,'source_ground':low,'source_height':high-low,'unity_height':1.75,'walk_reference_speed':3.2571428571428567*scale,'max_bake_matrix_error':err,'walk_loop_matrix_error':loop,'walk_frames':[1,25],'fps':24,'source':bpy.data.filepath}
with open(OUT+'/export_report.json','w') as file:json.dump(report,file,indent=2)
bpy.context.window.scene=srcscene;srcscene.frame_set(frame);bpy.ops.object.select_all(action='DESELECT')
for ob in selected:ob.select_set(True)
bpy.context.view_layer.objects.active=active
if mode=='POSE':bpy.ops.object.mode_set(mode='POSE')
print(json.dumps(report))

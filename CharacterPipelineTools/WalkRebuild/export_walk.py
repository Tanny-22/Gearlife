import bpy,json,math,os
from mathutils import Matrix
O=r'C:/Users/ADMIN/AppData/Local/Temp/WalkRebuild';S=.15545108234144397;G=6.969682693481445
src=bpy.data.objects['Character_Rig'];data=json.load(open(O+'/rebuilt_source_samples.json'));frames={x['frame']:{n:Matrix(b['matrix']) for n,b in x['bones'].items()} for x in data['samples']}
scene=bpy.data.scenes.new('Walk_Rebuilt_Baked_Deform');scene.render.fps=30;scene.frame_start=0;scene.frame_end=37;bpy.context.window.scene=scene
for name in ['Character_Base','Character_Skeleton']:
 old=bpy.data.objects.get(name)
 if old:old.name='Preserved_'+name
wrapper=bpy.data.objects.new('Character_Base',None);scene.collection.objects.link(wrapper)
r=bpy.data.objects.new('Character_Skeleton',src.data.copy());scene.collection.objects.link(r);r.parent=wrapper;bpy.context.view_layer.objects.active=r;r.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for b in list(r.data.edit_bones):
 if not b.use_deform:r.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT');T=Matrix.Scale(S,4)@Matrix.Translation((0,0,G));r.data.transform(T)
a=bpy.data.actions.new('BAKED_Walk_Loop_Rebuilt');a.use_fake_user=True;r.animation_data_create();r.animation_data.action=a;prev={}
scene.frame_set(0)
for p in r.pose.bones:
 p.rotation_mode='QUATERNION';p.matrix_basis=Matrix.Identity(4)
 for prop in ['location','rotation_quaternion']:p.keyframe_insert(prop,frame=0,group=p.name)
for f,mats in frames.items():
 scene.frame_set(f)
 for p in r.pose.bones:
  m=mats[p.name].copy();m.translation=T@m.translation;p.rotation_mode='QUATERNION';p.matrix=m;p.scale=(1,1,1)
  if p.name in prev:p.rotation_quaternion.make_compatible(prev[p.name])
  prev[p.name]=p.rotation_quaternion.copy();bpy.context.view_layer.update()
  for prop in ['location','rotation_quaternion']:p.keyframe_insert(prop,frame=f,group=p.name)
for layer in a.layers:
 for strip in layer.strips:
  for cb in strip.channelbags:
   for fc in cb.fcurves:
    for k in fc.keyframe_points:k.interpolation='LINEAR'
def check(rig,sc):
 maxp=0;maxr=0;worst=''
 for f,mats in frames.items():
  sc.frame_set(f+(0 if rig==r else 1));bpy.context.view_layer.update()
  for p in rig.pose.bones:
   expected=mats[p.name];pos=T@expected.translation;actual=rig.matrix_world@p.matrix;err=(actual.translation-pos).length
   if err>maxp:maxp=err;worst=p.name
   angle=actual.to_quaternion().rotation_difference(expected.to_quaternion()).angle;maxr=max(maxr,math.degrees(min(angle,abs(2*math.pi-angle))))
 return {'position_error_m':maxp,'rotation_error_deg':maxr,'worst_bone':worst}
bake=check(r,scene);assert bake['position_error_m']<1e-4 and bake['rotation_error_deg']<.1,bake
scene.frame_set(0);bpy.context.view_layer.update();bpy.ops.object.select_all(action='DESELECT');r.select_set(True);wrapper.select_set(True);bpy.context.view_layer.objects.active=r
path=O+'/Character_Base@Walk_Loop_Rebuilt.fbx'
bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'ARMATURE','EMPTY'},global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,use_armature_deform_only=True,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_step=1,bake_anim_simplify_factor=0,use_custom_props=False)
sc=bpy.data.scenes.new('Walk_Rebuilt_FBX_Roundtrip');bpy.context.window.scene=sc;bpy.ops.import_scene.fbx(filepath=path,use_anim=True);rr=next(o for o in sc.objects if o.type=='ARMATURE');print('IMPORT_DIAGNOSTIC',sc.render.fps,sc.render.fps_base,list(rr.animation_data.action.frame_range),bake);roundtrip=check(rr,sc)
assert len(rr.data.bones)==19 and not any(o.type=='MESH' for o in sc.objects)
assert roundtrip['position_error_m']<1e-4 and roundtrip['rotation_error_deg']<.1,roundtrip
report={'stageB_baked':bake,'stageC_roundtrip':roundtrip,'bones':len(rr.data.bones),'duration':(rr.animation_data.action.frame_range[1]-rr.animation_data.action.frame_range[0])/sc.render.fps,'fps':sc.render.fps,'fbx_bytes':os.path.getsize(path)}
open(O+'/export_gate.json','w').write(json.dumps(report,indent=2))
bpy.context.window.scene=bpy.data.scenes['Scene'];bpy.context.scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=O+'/Walk_Rebuild_Validated.blend',copy=True);print(json.dumps(report))





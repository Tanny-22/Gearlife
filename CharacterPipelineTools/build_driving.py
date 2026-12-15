import bpy,json,math,os
from mathutils import Matrix,Vector,Quaternion
sc=bpy.data.scenes['Scene'];bpy.context.window.scene=sc;r=bpy.data.objects['Character_Rig'];S=.15545108234144397
for a in list(bpy.data.actions):
 if a.name.startswith(('Driving_','Enter_Vehicle','Exit_Vehicle')):bpy.data.actions.remove(a)
OUT=r'C:/Users/ADMIN/AppData/Local/Temp/DriverRework';seat=Vector((.55,.21,-.12))
ns={};exec(bpy.data.texts['Walk_Build_Helpers'].as_string(),ns);R=ns['R'];delta=ns['set_delta']
controls=[p for p in r.pose.bones if not p.bone.use_deform and not p.name.startswith('MCH_')]
def original(v):
 d=Vector(v)-seat;return Vector((-d.x/S,-d.z/S,d.y/S-1.6))
def target(name,pos,rot):
 pb=r.pose.bones[name];m=(rot@pb.bone.matrix_local.to_quaternion()).to_matrix().to_4x4();m.translation=pos;pb.matrix=m
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def pose(name,p):
 for pb in controls:pb.matrix_basis=Matrix.Identity(4)
 amount=1
 if name=='Enter_Vehicle':amount=smooth((p-.12)/.82)
 elif name=='Exit_Vehicle':amount=1-smooth((p-.10)/.82)
 breath=math.sin(p*2*math.pi)*.10
 delta('CTRL_Hips',R((1,0,0),10*amount))
 delta('CTRL_Spine',R((1,0,0),(20+breath)*amount))
 delta('CTRL_Chest',R((1,0,0),25*amount)@R((0,0,1),(-1 if name=='Driving_Steer_Left' else 1 if name=='Driving_Steer_Right' else 0)*amount))
 delta('CTRL_Neck',R((1,0,0),-30*amount));delta('CTRL_Head',R((1,0,0),-25*amount))
 for side,sign in [('L',1),('R',-1)]:
  delta('FK_UpperArm.'+side,R((0,1,0),sign*77));delta('FK_Forearm.'+side,R((0,0,1),-sign*14))
  r.pose.bones['IK_Hand.'+side]['IK_FK']=0;r.pose.bones['IK_Foot.'+side]['IK_FK']=0
 bpy.context.view_layer.update()
 standHands={s:r.pose.bones['Hand.'+s].head.copy() for s in ['L','R']}
 standFeet={s:r.pose.bones['Foot.'+s].head.copy() for s in ['L','R']}
 for side,sign in [('L',1),('R',-1)]:
  hand=Vector((.5907-sign*.115,.493,.515-.13))
  if name in ['Driving_Shift_Gear','Driving_Handbrake'] and side=='L':
   a=math.sin(p*math.pi)**2;goal=Vector((.08,.16,.08 if name=='Driving_Shift_Gear' else -.13));hand=hand.lerp(goal,a)
  h=standHands[side].lerp(original(hand),amount)
  target('IK_Hand.'+side,h,R((0,0,1),-sign*90))
  r.pose.bones['IK_Hand.'+side]['IK_FK']=amount
  sh=r.pose.bones['UpperArm.'+side].head.copy();m=r.pose.bones['IK_ElbowPole.'+side].matrix.copy();m.translation=sh+Vector((sign*2,.3,-2));r.pose.bones['IK_ElbowPole.'+side].matrix=m
  foot=Vector((.5907,.10,.17)) if side=='R' else Vector((.40,.025,.17))
  if name=='Driving_Brake' and side=='R':foot.x-=.16
  if name=='Driving_Accelerate' and side=='R':foot.y-=.015;foot.z+=.015
  fp=standFeet[side].lerp(original(foot),amount)
  if name in ['Enter_Vehicle','Exit_Vehicle']:
   fp.z+=.25*math.sin(math.pi*p)**2*(1 if side=='R' else .5)
  target('IK_Foot.'+side,fp,R((1,0,0),-50*amount if side=='R' else 0))
  r.pose.bones['IK_Foot.'+side]['IK_FK']=amount
 bpy.context.view_layer.update();ns['fit_knee_poles']();bpy.context.view_layer.update()
def key(f):
 for pb in controls:
  pb.rotation_mode='QUATERNION'
  for prop in ['location','rotation_quaternion']:pb.keyframe_insert(prop,frame=f,group=pb.name)
 for s in ['L','R']:
  for part in ['IK_Foot','IK_Hand']:r.pose.bones[part+'.'+s].keyframe_insert('["IK_FK"]',frame=f)
clips={'Driving_Idle':121,'Driving_Steer_Left':61,'Driving_Steer_Right':61,'Driving_Accelerate':61,'Driving_Brake':61,'Driving_Shift_Gear':37,'Driving_Handbrake':37,'Enter_Vehicle':61,'Exit_Vehicle':61}
samples={};fit=[]
for name,end in clips.items():
 action=bpy.data.actions.new(name);action.use_fake_user=True;r.animation_data.action=action;samples[name]={}
 for f in range(1,end+1):
  sc.frame_set(f);p=(f-1)/(end-1);pose(name,p);key(f)
  samples[name][f]={b.name:b.matrix.copy() for b in r.pose.bones if b.bone.use_deform}
 for l in action.layers:
  for st in l.strips:
   for cb in st.channelbags:
    for fc in cb.fcurves:
     for k in fc.keyframe_points:k.interpolation='LINEAR'
 if name=='Driving_Idle':
  sc.frame_set(1);ev=bpy.data.objects['Head'].evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();maxY=max(((ev.matrix_world@v.co).z+1.6)*S+seat.y for v in me.vertices);ev.to_mesh_clear()
  fit.append({'head_top_vehicle_y':maxY,'roof_inner_y':.9201,'hands_target_error_m':{s:(r.pose.bones['Hand.'+s].head-r.pose.bones['IK_Hand.'+s].head).length*S for s in ['L','R']},'feet_target_error_m':{s:(r.pose.bones['Foot.'+s].head-r.pose.bones['IK_Foot.'+s].head).length*S for s in ['L','R']}})
r.animation_data.action=bpy.data.actions['Walk_Loop'];samples['Walk_Loop']={}
for f in range(1,38):sc.frame_set(f);samples['Walk_Loop'][f]={p.name:p.matrix.copy() for p in r.pose.bones if p.bone.use_deform}
sc.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=OUT+'/Character_Animation_Rework.blend',copy=True)
# Export only the existing compatible deform hierarchy; source remains editable.
exportScene=bpy.data.scenes.new('Driver_Animation_Export');exportScene.render.fps=30;bpy.context.window.scene=exportScene
existing=bpy.data.objects.get('Character_Skeleton')
if existing:existing.name='Previous_Character_Skeleton'
rig=bpy.data.objects.new('Character_Skeleton',r.data.copy());exportScene.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig;rig.select_set(True)
wrapper=bpy.data.objects.new('Character_Base',None);exportScene.collection.objects.link(wrapper);rig.parent=wrapper
bpy.ops.object.mode_set(mode='EDIT')
for b in list(rig.data.edit_bones):
 if not b.use_deform:rig.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT');T=Matrix.Scale(S,4)@Matrix.Translation((0,0,6.969682693481445));rig.data.transform(T)
for pb in rig.pose.bones:pb.rotation_mode='QUATERNION';pb.custom_shape=None
rig.animation_data_create();outputs=[]
for name,frames in samples.items():
 a=bpy.data.actions.new('BAKED_'+name);rig.animation_data.action=a;end=max(frames);exportScene.frame_start=1;exportScene.frame_end=end
 for f,mats in frames.items():
  exportScene.frame_set(f)
  for pb in rig.pose.bones:
   m=mats[pb.name].copy();m.translation=T@m.translation;pb.matrix=m;pb.scale=(1,1,1);bpy.context.view_layer.update()
   for prop in ['location','rotation_quaternion','scale']:pb.keyframe_insert(prop,frame=f,group=pb.name)
 bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);wrapper.select_set(True);bpy.context.view_layer.objects.active=rig
 path=OUT+'/Character_Base@'+name+'.fbx'
 bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'ARMATURE','EMPTY'},global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,use_armature_deform_only=True,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_step=1,bake_anim_simplify_factor=0,use_custom_props=False)
 outputs.append({'clip':name,'frames':end,'duration':(end-1)/30,'bytes':os.path.getsize(path)})
with open(OUT+'/driving_blender_report.json','w') as f:json.dump({'clips':outputs,'fit':fit,'seat':list(seat),'note':'Existing head/thigh proportions require forward torso lean; no geometry or rig rest edits.'},f,indent=2)
print(json.dumps({'clips':outputs,'fit':fit}))


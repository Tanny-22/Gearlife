import bpy,math,json,os
from mathutils import Matrix,Vector,Quaternion
r=bpy.data.objects['Character_Rig'];sc=bpy.data.scenes['Scene'];bpy.context.window.scene=sc
old=bpy.data.actions['Walk_Loop'];old.name='Walk_Loop_PreRework';old.use_fake_user=True
act=bpy.data.actions.new('Walk_Loop');act.use_fake_user=True;r.animation_data.action=act
sc.render.fps=30;sc.frame_start=1;sc.frame_end=37
params={'half_stroke':1.4,'duty':.60,'swing_clearance':.24,'ground_z':-6.9696855545043945,'cog_base_down':.40,'cog_bob':.04,'sway':.09}
source=bpy.data.texts['Walk_Build_Helpers'].as_string()
source=source.replace("params=json.loads(r['Walk_Parameters'])",'params='+repr(params))
source=source.replace('((frame-1)%24)/24','((frame-1)%36)/36')
source=source.replace('sign*17*math.cos','sign*8*math.cos').replace('bend=16-sign*4','bend=14-sign*2')
source=source.replace('-3*math.cos(theta)','-1.5*math.cos(theta)').replace('4.5*math.cos(theta)','2.0*math.cos(theta)')
source=source.replace('-1.0*math.cos(theta)','-.3*math.cos(theta)').replace('-.7*math.sin(2*theta-.25)','-.2*math.sin(2*theta-.25)')
ns={};exec(source,ns)
# Continuous stance velocity and a smooth swing with matching endpoint velocities.
def foot_motion(p):
 p=p%1.;A=params['half_stroke'];d=params['duty'];V=2*A/d
 if p<=d:return -A+V*p,0.,0.
 u=(p-d)/(1-d);h00=2*u**3-3*u*u+1;h10=u**3-2*u*u+u;h01=-2*u**3+3*u*u;h11=u**3-u*u
 y=h00*A+h10*V*(1-d)+h01*(-A)+h11*V*(1-d)
 lift=params['swing_clearance']*16*u*u*(1-u)*(1-u)
 return y,lift,math.radians(-2*math.sin(math.pi*u)**2)
ns['foot_motion']=foot_motion
controls=['CTRL_Global','CTRL_COG','CTRL_Hips','CTRL_Spine','CTRL_Chest','CTRL_Neck','CTRL_Head']+[n+'.'+s for s in ['L','R'] for n in ['CTRL_Shoulder','FK_UpperArm','FK_Forearm','FK_Hand','FK_Thigh','FK_Shin','FK_Foot','IK_Foot','IK_KneePole']]
metrics=[]
for f in range(1,38):
 sc.frame_set(f);ns['setup_body'](f);ns['setup_feet'](f);ns['fit_knee_poles']();ns['fit_ground'](f,iterations=3)
 for n in controls:
  pb=r.pose.bones[n];pb.rotation_mode='QUATERNION'
  for prop in ['location','rotation_quaternion']:pb.keyframe_insert(prop,frame=f,group=n)
 for s in ['L','R']:
  for part,value in [('IK_Foot',1.),('IK_Hand',0.)]:
   pb=r.pose.bones[part+'.'+s];pb['IK_FK']=value;pb.keyframe_insert('["IK_FK"]',frame=f)
 heights=ns['sole_heights']();metrics.append({'frame':f,'sole_z':heights,'foot_y':{s:r.pose.bones['Foot.'+s].head.y for s in ['L','R']},'hips':list(r.pose.bones['Hips'].head)})
for layer in act.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for fc in bag.fcurves:
    for k in fc.keyframe_points:k.interpolation='LINEAR'
sc.timeline_markers.clear()
for frame,name in [(1,'Left contact'),(5,'Left down'),(10,'Left passing'),(14,'Left up'),(19,'Right contact'),(23,'Right down'),(28,'Right passing'),(32,'Right up'),(37,'Loop closure')]:sc.timeline_markers.new(name,frame=frame)
r['Walk_Rework_Parameters']=json.dumps(params);r['Walk_Rework_Cycle_Seconds']=1.2;r['Walk_Rework_Reference_mps']=2*params['half_stroke']*.15545108234144397/(params['duty']*1.2)
text=bpy.data.texts.new('Walk_Rework_Build');text.write(source)
sc.frame_set(1);start={p.name:p.matrix.copy() for p in r.pose.bones if p.bone.use_deform};sc.frame_set(37)
loop=max(abs(p.matrix[i][j]-start[p.name][i][j]) for p in r.pose.bones if p.bone.use_deform for i in range(4) for j in range(4))
out=r'C:/Users/ADMIN/AppData/Local/Temp/DriverRework'
with open(out+'/walk_blender_samples.json','w') as f:json.dump({'reference_mps':r['Walk_Rework_Reference_mps'],'loop_error':loop,'samples':metrics},f,indent=2)
sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=out+'/Character_Animation_Rework.blend',copy=True)
print(json.dumps({'action':act.name,'frames':[1,37],'fps':30,'seconds':1.2,'loop_error':loop,'reference_mps':r['Walk_Rework_Reference_mps'],'ground_min':min(min(m['sole_z'].values()) for m in metrics),'source_ground':params['ground_z']}))

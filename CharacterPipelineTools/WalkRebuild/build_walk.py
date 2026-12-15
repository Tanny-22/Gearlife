import bpy,math,json,os
from mathutils import Vector,Matrix,Quaternion
OUT=r'C:/Users/ADMIN/AppData/Local/Temp/WalkRebuild';os.makedirs(OUT,exist_ok=True)
s=bpy.data.scenes['Scene'];bpy.context.window.scene=s;r=bpy.data.objects['Character_Rig']
assert not bpy.data.actions.get('Walk_Loop_Rebuilt'),'Do not overwrite existing rebuilt Action'
a=bpy.data.actions.new('Walk_Loop_Rebuilt');a.use_fake_user=True;r.animation_data.action=a
s.render.fps=30;s.frame_start=1;s.frame_end=37
S=.15545108234144397;GROUND=-6.969682693481445;A=1.45;D=.60;LIFT=.18
controls=[p for p in r.pose.bones if not p.bone.use_deform and not p.name.startswith('MCH_')]
# Independent trajectory construction: no previous Action keys or helper curves are read.
def hermite(t,p0,p1,v0,v1):
 return (2*t**3-3*t**2+1)*p0+(t**3-2*t**2+t)*v0+(-2*t**3+3*t**2)*p1+(t**3-t**2)*v1
def profile(t,keys):
 t=t%36
 for i in range(len(keys)-1):
  x,p=keys[i];nx,q=keys[i+1]
  if x<=t<=nx:
   prev=keys[i-1] if i else (keys[-2][0]-36,keys[-2][1]);nxt=keys[i+2] if i+2<len(keys) else (keys[1][0]+36,keys[1][1])
   m0=(q-prev[1])/(nx-prev[0]);m1=(nxt[1]-p)/(nxt[0]-x)
   return hermite((t-x)/(nx-x),p,q,m0*(nx-x),m1*(nx-x))
 return keys[0][1]
def trajectory(p):
 p=p%1
 if p<=D:return -A+2*A*p/D,0
 u=(p-D)/(1-D);v=2*A/D*(1-D)
 return hermite(u,A,-A,v,v),LIFT*64*u**3*(1-u)**3

def delta(name,rotation):
 p=r.pose.bones[name];rest=p.bone.matrix_local.to_quaternion();p.rotation_mode='QUATERNION';p.rotation_quaternion=rest.inverted()@rotation@rest

def aim(name,start,end):
 p=r.pose.bones[name];rest=p.bone
 q=(rest.tail_local-rest.head_local).rotation_difference(end-start)@rest.matrix_local.to_quaternion()
 m=q.to_matrix().to_4x4();m.translation=start;p.matrix=m;p.scale=(1,1,1)

def solve(side,goal):
 thigh=r.pose.bones['FK_Thigh.'+side];shin=r.pose.bones['FK_Shin.'+side]
 hip=thigh.head.copy();l1=thigh.bone.length;l2=shin.bone.length;axis=goal-hip;d=axis.length
 assert abs(l1-l2)+.02<d<l1+l2-.008,(side,d,l1+l2)
 axis.normalize();forward=Vector((0,-1,0));bend=(forward-axis*forward.dot(axis)).normalized()
 along=(l1*l1-l2*l2+d*d)/(2*d);height=math.sqrt(max(0,l1*l1-along*along));knee=hip+axis*along+bend*height
 aim('FK_Thigh.'+side,hip,knee);bpy.context.view_layer.update();aim('FK_Shin.'+side,knee,goal);bpy.context.view_layer.update()
 p=r.pose.bones['FK_Foot.'+side];m=p.bone.matrix_local.copy();m.translation=goal;p.matrix=m;p.scale=(1,1,1)

hidden={o.name:o.hide_viewport for o in [bpy.data.objects['Body'],bpy.data.objects['Head']]}
for n in hidden:bpy.data.objects[n].hide_viewport=True
samples=[];previous_quats={}
for f in range(1,38):
 s.frame_set(f)
 for p in controls:p.matrix_basis=Matrix.Identity(4)
 for side in ['L','R']:
  r.pose.bones['IK_Foot.'+side]['IK_FK']=0.;r.pose.bones['IK_Hand.'+side]['IK_FK']=0.
 t=(f-1)%36
 bob=profile(t,[(0,0),(4,-.035),(9,.035),(13,.015),(18,0),(22,-.035),(27,.035),(31,.015),(36,0)])
 sway=profile(t,[(0,0),(7,.035),(18,0),(25,-.035),(36,0)])
 cog=r.pose.bones['CTRL_COG'];m=cog.bone.matrix_local.copy();m.translation+=Vector((sway,0,-.28+bob));cog.matrix=m
 turn=profile(t,[(0,-.55),(9,0),(18,.55),(27,0),(36,-.55)])
 delta('CTRL_Hips',Quaternion((0,0,1),math.radians(turn)));delta('CTRL_Chest',Quaternion((0,0,1),math.radians(-turn*.65)))
 delta('CTRL_Head',Quaternion((0,0,1),math.radians(-turn*.35)))
 for side,sign,offset in [('L',1,0),('R',-1,18)]:
  swing=profile((t+offset)%36,[(0,-4),(9,0),(18,4),(27,0),(36,-4)])
  delta('FK_UpperArm.'+side,Quaternion((1,0,0),math.radians(-swing))@Quaternion((0,1,0),math.radians(sign*79)))
  delta('FK_Forearm.'+side,Quaternion((0,0,1),math.radians(-sign*12)))
 bpy.context.view_layer.update()
 for side,phase,sign in [('L',t/36,1),('R',t/36+.5,-1)]:
  y,lift=trajectory(phase);rest=r.data.bones['Foot.'+side];goal=Vector((rest.head_local.x,rest.head_local.y+y,rest.head_local.z+.016+lift));solve(side,goal)
 bpy.context.view_layer.update()
 for p in controls:
  p.rotation_mode='QUATERNION'
  if p.name in previous_quats:p.rotation_quaternion.make_compatible(previous_quats[p.name])
  previous_quats[p.name]=p.rotation_quaternion.copy()
  for prop in ['location','rotation_quaternion']:p.keyframe_insert(prop,frame=f,group=p.name)
 for side in ['L','R']:
  for part in ['IK_Foot','IK_Hand']:r.pose.bones[part+'.'+side].keyframe_insert('["IK_FK"]',frame=f)
 samples.append({'frame':f,'bones':{p.name:{'head':list(p.head),'tail':list(p.tail),'matrix':[list(row) for row in p.matrix]} for p in r.pose.bones if p.bone.use_deform}})
for layer in a.layers:
 for strip in layer.strips:
  for cb in strip.channelbags:
   for fc in cb.fcurves:
    # Dense 30 Hz samples carry the smooth designed arcs without Bezier overshoot.
    for k in fc.keyframe_points:k.interpolation='LINEAR'
for n,v in hidden.items():bpy.data.objects[n].hide_viewport=v
s.timeline_markers.clear()
for f,label in [(1,'Left contact'),(5,'Down'),(10,'Passing'),(14,'Up'),(19,'Right contact'),(23,'Down'),(28,'Passing'),(32,'Up'),(37,'Loop closure')]:s.timeline_markers.new(label,frame=f)
a['authored_speed_mps']=2*A*S/(D*1.2);a['virtual_cycle_distance_m']=2*A*S/D;a['trajectory']='constant-length analytic leg IK; stable forward bend plane; no rig constraint modifications'
report={'action':a.name,'fps':30,'duration':1.2,'half_stroke_source':A,'duty':D,'clearance_m':LIFT*S,'authored_speed_mps':a['authored_speed_mps'],'virtual_cycle_distance_m':a['virtual_cycle_distance_m'],'samples':samples}
open(OUT+'/rebuilt_source_samples.json','w').write(json.dumps(report))
s.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=OUT+'/Walk_Rebuild.blend',copy=True)
print(json.dumps({k:v for k,v in report.items() if k!='samples'}))




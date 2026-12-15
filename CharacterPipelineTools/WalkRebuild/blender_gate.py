import bpy,math,json,os,sys
from mathutils import Vector,Matrix
OUT=r'C:/Users/ADMIN/AppData/Local/Temp/WalkRebuild';S=.15545108234144397;G=-6.969682693481445
s=bpy.data.scenes['Scene'];bpy.context.window.scene=s;r=bpy.data.objects['Character_Rig'];a=bpy.data.actions['Walk_Loop_Rebuilt'];r.animation_data.action=a
metrics=[];samples={};prev=None;maxrot=0;maxscale=0;maxlen=0;support=[]
for i in range(145):
 f=1+i/4;s.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
 mats={p.name:p.matrix.copy() for p in r.pose.bones if p.bone.use_deform}
 if i%4==0:samples[int(f)]=mats
 row={'frame':f,'feet':{},'knee_forward':{}}
 for side in ['L','R']:
  th=r.pose.bones['Thigh.'+side];sh=r.pose.bones['Shin.'+side];ft=r.pose.bones['Foot.'+side]
  for p in [th,sh,ft]:
   maxscale=max(maxscale,max(abs(v-1) for v in p.matrix.to_scale()));maxlen=max(maxlen,abs((p.tail-p.head).length-p.bone.length)*S)
  axis=(ft.head-th.head).normalized();straight=th.head+axis*(sh.head-th.head).dot(axis);row['knee_forward'][side]=-(sh.head-straight).y*S
  ev=bpy.data.objects['Body'].evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();vg=bpy.data.objects['Body'].vertex_groups['Foot.'+side].index
  verts=[ev.matrix_world@v.co for v in me.vertices if any(g.group==vg and g.weight>.8 for g in v.groups)]
  row['feet'][side]={'sole':(min(v.z for v in verts)-G)*S,'ankle':[(ft.head.x)*S,(ft.head.z-G)*S,-ft.head.y*S]};ev.to_mesh_clear()
 if prev:maxrot=max(maxrot,max(math.degrees(min(prev[n].to_quaternion().rotation_difference(m.to_quaternion()).angle,abs(2*math.pi-prev[n].to_quaternion().rotation_difference(m.to_quaternion()).angle))) for n,m in mats.items()))
 prev=mats;metrics.append(row);support.append(min(v['sole'] for v in row['feet'].values()))
loop=max(abs(samples[1][n][i][j]-samples[37][n][i][j]) for n in samples[1] for i in range(4) for j in range(4))
# World-space stance foot test over five forward-moving cycles (normal and half-speed timing).
travel=[]
for timeScale in [1,.5]:
 maxslide=0;previous={}
 for k in range(5*144+1):
  phase=(k/4)%36;f=1+phase;s.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
  rootForward=k/144*a['virtual_cycle_distance_m']
  for side,offset in [('L',0),('R',.5)]:
   p=(phase/36+offset)%1
   point=Vector((r.pose.bones['Foot.'+side].head.x*S,r.pose.bones['Foot.'+side].head.y*S-rootForward,r.pose.bones['Foot.'+side].head.z*S))
   if side in previous and .01<p<.59:maxslide=max(maxslide,(point-previous[side]).length)
   previous[side]=point
 travel.append({'playback_rate':timeScale,'cycles':5,'max_stance_frame_displacement_m':maxslide})
report={'samples':metrics,'max_scale_deviation':maxscale,'max_limb_length_error_m':maxlen,'max_rotation_step_quarterframe_deg':maxrot,'loop_matrix_error':loop,'minimum_knee_forward_m':min(min(x['knee_forward'].values()) for x in metrics),'support_sole_min_m':min(support),'support_sole_max_m':max(support),'moving_preview':travel}
open(OUT+'/blender_gate.json','w').write(json.dumps(report,indent=2))
assert maxscale<1e-4 and maxlen<1e-5 and loop<1e-5
assert report['minimum_knee_forward_m']>0
# Diagnostic key-pose images; source geometry and all driving Actions stay untouched.
s.frame_set(1);sys.path.insert(0,r'C:/Users/ADMIN/.agents/skills/blender-asset-qa/scripts');import review_shots
for f in [1,5,10,14,19,23,28,32,37]:
 s.frame_set(f);review_shots.run(objects=['Body','Head'],out=OUT+'/pose_'+str(f)+'.png',views=['front','right','back','three_quarter'],mode='solid',res=256)
s.frame_set(10);review_shots.run(objects=['Body','Head'],out=OUT+'/wire_pose_10.png',views=['front','right'],mode='wire',res=350)
print(json.dumps({k:v for k,v in report.items() if k!='samples'}))


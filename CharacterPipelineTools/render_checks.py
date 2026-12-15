import bpy,sys,json
sys.path.insert(0,r'C:/Users/ADMIN/.agents/skills/blender-asset-qa/scripts')
import review_shots
s=bpy.data.scenes['Scene'];bpy.context.window.scene=s;r=bpy.data.objects['Character_Rig']
OUT=r'C:/Users/ADMIN/AppData/Local/Temp/DriverRework'
for name,frame in [('Walk_Loop',1),('Walk_Loop',10),('Driving_Idle',1),('Enter_Vehicle',30)]:
 r.animation_data.action=bpy.data.actions[name];s.frame_set(frame)
 print(review_shots.run(objects=['Body','Head'],out=OUT+'/'+name+'_'+str(frame)+'.png',views=['front','right','three_quarter'],mode='solid',res=360))

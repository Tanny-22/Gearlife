import bpy,sys,json
sys.path.insert(0,r'C:/Users/ADMIN/.agents/skills/blender-asset-qa/scripts')
import review_shots
scene=bpy.data.scenes['Unity_Export_Staging'];bpy.context.window.scene=scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
objects=[o.name for o in scene.objects if o.type=='MESH']
rig.animation_data.action=bpy.data.actions['EXPORT_Idle'];scene.frame_set(1)
print(review_shots.run(objects=objects,out=r'C:/Users/ADMIN/AppData/Local/Temp/CharacterPipeline/output/Idle_review.png',views=['front','right','back'],mode='solid',res=360))
rig.animation_data.action=bpy.data.actions['EXPORT_Walk_Loop'];scene.frame_set(7)
print(review_shots.run(objects=objects,out=r'C:/Users/ADMIN/AppData/Local/Temp/CharacterPipeline/output/Walk_wire.png',views=['front','right','back'],mode='wire',res=360))

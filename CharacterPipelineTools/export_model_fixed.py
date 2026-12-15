import bpy
from mathutils import Matrix
s=bpy.data.scenes.new('FixedRoot_Model_Export');bpy.context.window.scene=s
src=bpy.data.objects['Character_Rig'];old=bpy.data.objects.get('Character_Skeleton')
if old:old.name='Previous_Character_Skeleton'
root=bpy.data.objects.new('Character_Base',None);s.collection.objects.link(root)
rig=bpy.data.objects.new('Character_Skeleton',src.data.copy());s.collection.objects.link(rig);rig.parent=root
bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for b in list(rig.data.edit_bones):
 if not b.use_deform:rig.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT');T=Matrix.Scale(.15545108234144397,4)@Matrix.Translation((0,0,6.969682693481445));rig.data.transform(T)
meshes=[]
mat=bpy.data.materials.get('M_Character_Base_Neutral') or bpy.data.materials.new('M_Character_Base_Neutral')
for name in ['Body','Head']:
 source=bpy.data.objects[name];copy=source.copy();copy.data=source.data.copy();copy.animation_data_clear();s.collection.objects.link(copy)
 # Match the object/mesh names of the integrated model for stable local identifiers.
 existing=bpy.data.objects.get(name+'.001')
 if existing:existing.name='Previous_'+name
 copy.name=name+'.001';copy.parent=rig;copy.matrix_parent_inverse=Matrix.Identity(4);copy.matrix_world=T@source.matrix_world
 for m in copy.modifiers:
  if m.type=='ARMATURE':m.object=rig
 if not copy.data.materials:copy.data.materials.append(mat)
 meshes.append(copy)
bpy.ops.object.select_all(action='DESELECT')
for ob in meshes:
 ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.transform_apply(location=False,rotation=True,scale=True);ob.select_set(False)
root.select_set(True);rig.select_set(True)
for ob in meshes:ob.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=r'C:/Users/ADMIN/AppData/Local/Temp/DriverRework/Character_Base_FixedRoot.fbx',use_selection=True,object_types={'ARMATURE','MESH','EMPTY'},global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,use_armature_deform_only=True,bake_anim=False,use_mesh_modifiers=True,use_triangles=True,mesh_smooth_type='FACE',use_custom_props=False)
print('EXPORTED_FIXED_BIND_ROOT')

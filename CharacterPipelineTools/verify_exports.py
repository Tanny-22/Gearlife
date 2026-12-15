import bpy,os,json
root=r'C:/Users/ADMIN/AppData/Local/Temp/DriverRework';results=[];hier=None
files=['Character_Base_FixedRoot.fbx']+sorted(f for f in os.listdir(root) if f.startswith('Character_Base@') and f.endswith('.fbx'))
for file in files:
 s=bpy.data.scenes.new('QA_'+file);bpy.context.window.scene=s;bpy.ops.import_scene.fbx(filepath=root+'/'+file,use_anim=True)
 r=next(o for o in s.objects if o.type=='ARMATURE');desc=[(b.name,b.parent.name if b.parent else None) for b in r.data.bones]
 if hier is None:hier=desc
 assert desc==hier and len(desc)==19
 assert all(abs(v-1)<1e-4 for v in r.scale)
 meshes=[o for o in s.objects if o.type=='MESH'];item={'file':file,'bones':len(desc),'hierarchy_matches':True,'unit_scale':True,'meshes':len(meshes),'bytes':os.path.getsize(root+'/'+file)}
 if '@' in file:
  assert not meshes
  a=r.animation_data.action;first=int(a.frame_range[0]);last=int(a.frame_range[1]);s.frame_set(first);pose={p.name:p.matrix.copy() for p in r.pose.bones};s.frame_set(last)
  error=max(abs(p.matrix[i][j]-pose[p.name][i][j]) for p in r.pose.bones for i in range(4) for j in range(4))
  item.update(frames=last-first+1,fps=s.render.fps,seconds=(last-first)/s.render.fps,loop_matrix_error=error)
  if not any(n in file for n in ['Enter_Vehicle','Exit_Vehicle']):assert error<1e-4,(file,error)
 else:
  assert len(meshes)==2
  item['vertices']=sum(len(o.data.vertices) for o in meshes)
  item['weighted_vertices']=sum(sum(1 for v in o.data.vertices if v.groups and abs(sum(g.weight for g in v.groups)-1)<1e-4) for o in meshes)
  assert item['vertices']==item['weighted_vertices']
 results.append(item)
with open(root+'/fbx_validation.json','w') as f:json.dump(results,f,indent=2)
print(json.dumps(results))

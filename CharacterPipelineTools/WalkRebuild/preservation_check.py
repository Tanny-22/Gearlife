import bpy,json,hashlib,os
O=r'C:/Users/ADMIN/AppData/Local/Temp/WalkRebuild'
def signature(path):
 bpy.ops.wm.open_mainfile(filepath=path);result={}
 for name in ['Body','Head']:
  o=bpy.data.objects[name];m=o.data;data={'v':[list(v.co) for v in m.vertices],'p':[list(p.vertices) for p in m.polygons],'uv':[[list(d.uv) for d in l.data] for l in m.uv_layers],'weights':[[(g.group,g.weight) for g in v.groups] for v in m.vertices],'groups':[g.name for g in o.vertex_groups]};result[name]=hashlib.sha256(json.dumps(data,sort_keys=True).encode()).hexdigest()
 r=bpy.data.objects['Character_Rig'];data=[(b.name,b.parent.name if b.parent else None,[list(x) for x in b.matrix_local],b.use_deform) for b in r.data.bones];result['rest_bones']=hashlib.sha256(json.dumps(data).encode()).hexdigest()
 for a in bpy.data.actions:
  if a.name.startswith(('Driving_','Enter_Vehicle','Exit_Vehicle')) or a.name in ['Walk_Loop','Walk_Loop_PreRework']:
   rows=[]
   for l in a.layers:
    for st in l.strips:
     for cb in st.channelbags:
      for fc in cb.fcurves:rows.append((fc.data_path,fc.array_index,[(list(k.co),k.interpolation,list(k.handle_left),list(k.handle_right)) for k in fc.keyframe_points]))
   result[a.name]=hashlib.sha256(json.dumps(rows,sort_keys=True).encode()).hexdigest()
 return result
before=signature(O+'/Before_Walk_Rebuild.blend');after=signature(r'F:/Unity project/Diving in bangkok/CharacterPipelineTools/WalkRebuild/Character_Walk_Rebuilt.blend');report={'before':before,'after':after,'unchanged':before==after};assert report['unchanged'];open(O+'/source_preservation.json','w').write(json.dumps(report,indent=2));print(json.dumps(report))



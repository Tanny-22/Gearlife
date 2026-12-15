import bpy,json,hashlib
root=r'C:/Users/ADMIN/AppData/Local/Temp/DriverRework'
def fingerprint(path):
 bpy.ops.wm.open_mainfile(filepath=path)
 result={}
 for name in ['Body','Head']:
  o=bpy.data.objects[name];m=o.data
  data={'vertices':[list(v.co) for v in m.vertices],'faces':[list(p.vertices) for p in m.polygons],'uv':[[list(d.uv) for d in layer.data] for layer in m.uv_layers],'groups':[g.name for g in o.vertex_groups],'weights':[[(g.group,g.weight) for g in v.groups] for v in m.vertices],'materials':[slot.material.name if slot.material else None for slot in o.material_slots],'modifiers':[(x.type,getattr(x,'levels',None),getattr(x,'render_levels',None)) for x in o.modifiers]}
  result[name]=hashlib.sha256(json.dumps(data,sort_keys=True).encode()).hexdigest()
 r=bpy.data.objects['Character_Rig'];data=[(b.name,b.parent.name if b.parent else None,list(b.head_local),list(b.tail_local),[list(row) for row in b.matrix_local],b.use_deform) for b in r.data.bones]
 result['rig_rest']=hashlib.sha256(json.dumps(data,sort_keys=True).encode()).hexdigest()
 result['bone_count']=len(r.data.bones)
 return result
before=fingerprint(r'F:/Unity project/Diving in bangkok/CharacterPipelineBackups/DriverRework/Blender_Before_Rework.blend')
after=fingerprint(root+'/Character_Animation_Rework.blend')
report={'before':before,'after':after,'identical_source_meshes_weights_uvs_materials_and_rig_rest':before==after}
assert before==after,report
with open(root+'/source_integrity.json','w') as f:json.dump(report,f,indent=2)
print(json.dumps(report))

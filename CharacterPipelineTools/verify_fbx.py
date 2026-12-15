import bpy,json,os
ROOT=r'C:/Users/ADMIN/AppData/Local/Temp/CharacterPipeline/output'
result=[]
for file in ['Character_Base.fbx','Character_Base@Walk_Loop.fbx','Character_Base@Idle.fbx']:
    scene=bpy.data.scenes.new('Verify_'+file);bpy.context.window.scene=scene
    before=set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=ROOT+'/'+file, use_anim=True)
    rigs=[o for o in scene.objects if o.type=='ARMATURE'];meshes=[o for o in scene.objects if o.type=='MESH']
    rig=rigs[0]
    item={'file':file,'bone_count':len(rig.data.bones),'bones':[b.name for b in rig.data.bones],'roots':[b.name for b in rig.data.bones if b.parent is None],'armature_scale':list(rig.scale),'meshes':[],'actions':[{'name':a.name,'range':list(a.frame_range)} for a in set(bpy.data.actions)-before]}
    from mathutils import Vector
    vs=[]
    for o in meshes:
        vs.extend([o.matrix_world@v.co for v in o.data.vertices]);o.data.calc_loop_triangles()
        item['meshes'].append({'name':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'uv_layers':len(o.data.uv_layers),'unweighted':sum(1 for v in o.data.vertices if not v.groups),'max_influences':max(len(v.groups) for v in o.data.vertices),'materials':[m.name for m in o.data.materials]})
    if vs:item['bounds']={'min':[min(v[i] for v in vs) for i in range(3)],'max':[max(v[i] for v in vs) for i in range(3)]}
    if rig.animation_data and rig.animation_data.action:
        a=rig.animation_data.action;scene.frame_set(round(a.frame_range[0]));first={b.name:b.matrix.copy() for b in rig.pose.bones}
        scene.frame_set(round(a.frame_range[1]));item['loop_matrix_error']=max(abs(first[b.name][i][j]-b.matrix[i][j]) for b in rig.pose.bones for i in range(4) for j in range(4))
    assert len(rig.data.bones)==19
    assert not any(n.startswith(('CTRL_','MCH_','IK_','FK_')) for n in item['bones'])
    assert all(abs(s-1)<.0001 for s in rig.scale)
    result.append(item)
with open(ROOT+'/fbx_verification.json','w') as f:json.dump(result,f,indent=2)
print(json.dumps(result))

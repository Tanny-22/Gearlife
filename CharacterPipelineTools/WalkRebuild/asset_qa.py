import bpy,sys,json
sys.path.insert(0,r'C:/Users/ADMIN/.agents/skills/blender-asset-qa/scripts');import qa_check
r=qa_check.run(objects=['Body','Head'],profile='game')
open(r'C:/Users/ADMIN/AppData/Local/Temp/WalkRebuild/asset_qa.json','w').write(json.dumps(r,default=str,indent=2))
print(json.dumps({'pass':r.get('pass'),'errors':r.get('errors'),'warnings':r.get('warnings')},default=str))

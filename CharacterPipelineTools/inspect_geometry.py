import json,math
from collections import defaultdict
p=r'F:/Unity project/Diving in bangkok/CharacterPipelineQA/DriverRework/cockpit_geometry.json'
d=json.load(open(p));body=next(m for m in d['meshes'] if m['name']=='Body');v=[tuple(a[k] for k in ('x','y','z')) for a in body['vertices']];tris=body['triangles']
parent=list(range(len(v)));lookup={}
def root(i):
 while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
 return i
def union(a,b):parent[root(a)]=root(b)
for i,p in enumerate(v):
 key=tuple(round(x,4) for x in p)
 if key in lookup:union(i,lookup[key])
 else:lookup[key]=i
for j in range(0,len(tris),3):
 a,b,c=tris[j:j+3];union(a,b);union(a,c)
groups=defaultdict(set)
for i in range(len(v)):groups[root(i)].add(i)
report=[]
for g in groups.values():
 lo=[min(v[i][k] for i in g) for k in range(3)];hi=[max(v[i][k] for i in g) for k in range(3)]
 report.append({'count':len(g),'min':[round(x,5) for x in lo],'max':[round(x,5) for x in hi]})
print(json.dumps(sorted(report,key=lambda x:-x['count']),indent=2))
print('HORIZONTAL DRIVER TRIANGLES')
for j in range(0,len(tris),3):
 ps=[v[i] for i in tris[j:j+3]];cx=sum(x[0] for x in ps)/3;cy=sum(x[1] for x in ps)/3;cz=sum(x[2] for x in ps)/3
 if .2<cx<.85 and -.5<cz<.55 and max(x[1] for x in ps)-min(x[1] for x in ps)<.005:print([round(cx,4),round(cy,4),round(cz,4)])

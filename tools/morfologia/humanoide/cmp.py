# Compara cs.json (C#) con ts.json (CodeShip): la mayor diferencia y cuántas poses difieren más de 0,01 rad. Lo usa check.sh.
import json,collections
a=json.load(open('ts.json')); b=json.load(open('cs.json'))
worst=[]
for k in a:
  if k.startswith('_'):
    for s in a[k]: worst.append((abs(a[k][s]-b[k][s]),k,s))
    continue
  A,B=a[k],b[k]
  for f in ('y','pitch','roll'): worst.append((abs(A[f]-B[f]),k,f))
  for g in set(A['giro'])|set(B['giro']):
    va=A['giro'].get(g,[0,0,0]); vb=B['giro'].get(g,[0,0,0])
    worst.append((max(abs(x-y) for x,y in zip(va,vb)),k,g))
worst.sort(reverse=True)
print(len(a)); [print(w) for w in worst[:10]]
print(collections.Counter(w[1].split('|')[1] for w in worst if w[0]>0.01))

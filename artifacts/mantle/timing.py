from pathlib import Path
import csv,statistics
q=Path(__file__).parent/'bench'
for name in ('stock','mantle'):
 r=list(csv.DictReader((q/name/'frames.csv').open()))
 print(name,len(r),r[-1]['hull'],r[-1]['cabin'])
 for a,b in [(75,470),(690,1020),(1252,1677)]:
  x=sorted(float(f['ms']) for f in r[a:b])
  print(a,b,round(statistics.median(x),2),round(x[int(.95*len(x))],2),round(max(x),2))
 print('open',r[1050]['ms'], 'fold',r[1192]['ms'])

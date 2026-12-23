"""Test the two flight axes without touching the game, save files or input devices."""
from pathlib import Path
import math,subprocess
from itertools import repeat

root=Path(__file__).resolve().parent
# The reference response is fixed here, independent of Core.cs.
decay, gain, xscale, yscale, rate, cut = 16, 0.000027, 2.8, 1.4, 120, 190
scenarios={
    'small':[(1,1)]*12,
    'slow':[(1,1)]*120,
    'fast':[(16,16)]*45,
    'throw':[(300,-300)],
    'double':[(90,-55)]+[(0,0)]*2+[(-100,70)],
    'reverse':[(10,5)]*24+[(-10,-5)]*24,
    'mixed':[(int(5*math.cos(i*.366)),int(8*math.sin(i*.15))) for i in range(120)]
}
trajectories=[(n,s,v+list(repeat((0,0),120))) for n,v in scenarios.items() for s in [30,100,220]]
commands=''.join('reset\n'+''.join(f'{x},{y},{s}\n' for x,y in seq) for _,s,seq in trajectories)
run=subprocess.run([str(root/'Verify.exe')],input=commands,encoding='ascii',check=True,stdout=subprocess.PIPE)
vals=iter(run.stdout.splitlines())
peak=0
frac=1-math.exp(-decay/rate)
def clip(n,limit=1):
    return min(limit,max(-limit,n))
for name,s,seq in trajectories:
    x=y=0
    total=[0.0]*4
    for dx,dy in seq:
        x+=clip(dx,cut); y+=clip(dy,cut)
        sx,sy=x*frac,y*frac
        x-=sx;y-=sy
        target=[clip(sx*rate*gain*s/xscale),clip(sy*rate*gain*s/yscale)]
        out=list(map(float,next(vals).split(',')))
        peak=max(peak,abs(out[0]-target[0]),abs(out[1]-target[1]))
        total=[a+b for a,b in zip(total,out)]
    assert out[2:]==[0,0],(name,'stuck',out)
    if s==100 and name in ('slow','mixed','fast','reverse','throw'):
        assert max(abs(total[i]-total[i+2]) for i in range(2))<1.05,(name,total)
    if s==100:
        print(name, 'X(ms) ref %.2f -> digital %.2f, Y(ms) ref %.2f -> digital %.2f'%(total[0]*1000/rate,total[2]*1000/rate,total[1]*1000/rate,total[3]*1000/rate))
print('Max deviation before keyboard conversion:',peak)
assert peak<1e-10
assert next(vals,None) is None
print('Passed keyboard checks and',len(trajectories),'mouse trajectories.')

"""stems.py name: how loud the music, your car and the other cars are, every two seconds, from an RS run with rec=name"""
import sys,wave,numpy as np,csv
n=sys.argv[1]; L={}
for b in ('Music','Car','Rivals','Master'):
    w=wave.open(f'/tmp/rs_{n}_{b}.wav'); L[b]=np.frombuffer(w.readframes(1<<30),'<i2').reshape(-1,w.getnchannels())/32768; sr=w.getframerate()
def kw(x):
    X=np.fft.rfft(x,axis=0); f=np.fft.rfftfreq(len(x),1/sr); g=np.sqrt((f/60)**2/(1+(f/60)**2)*(1+.58*(f/1500)**2/(1+(f/1500)**2))); return np.fft.irfft(X*g[:,None],len(x),axis=0)
K={b:kw(x) for b,x in L.items()}; m=min(map(len,K.values()))//(2*sr)
rows=[r for r in csv.reader(open(f'/tmp/rs_{n}.csv'))]; T=np.array([[float(v) for v in r] for r in rows])
d=lambda x:10*np.log10((x**2).mean()*x.shape[1]+1e-9)
print('sec  idx kmh ice run off near | music car rivals (dB heard, stem before master volume)')
for i in range(m):
    q=T[(T[:,0]>=2*i)&(T[:,0]<2*i+2)]
    if len(q)==0: continue
    s=slice(2*i*sr,2*i*sr+2*sr); a=q.mean(0); print('%3d %5d %4d %.2f %.2f %.2f %5.0f | %6.1f %6.1f %6.1f  %s'%(2*i,q[0,1],a[2],a[5],a[6],a[7],a[9],d(K['Music'][s]),d(K['Car'][s]),d(K['Rivals'][s]),'  L-R %.1f'%(10*np.log10((L['Rivals'][s][:,0]**2).mean()+1e-9)-10*np.log10((L['Rivals'][s][:,1]**2).mean()+1e-9))))
for b in K: print(b,'overall %.1f peak %.2f'%(d(K[b]),abs(L[b]).max()))

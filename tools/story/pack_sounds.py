import glob, os, struct, subprocess, numpy as np, soundfile as sf
W='/home/claude/story/work/'; T='/home/claude/story/tools/'
subprocess.run(['gcc','-O3','-o',W+'adpcm',T+'adpcm.c'],check=True)
out=[]; n=0
for f in sorted(glob.glob(W+'voice/*.wav')+glob.glob(W+'snd/*.wav')):
    x,sr=sf.read(f,dtype='int16',always_2d=True); name=os.path.basename(f)[:-4]; b=[struct.pack('<B',len(name))+name.encode(),struct.pack('<iBi',sr,x.shape[1],len(x))]
    for c in range(x.shape[1]): e=subprocess.run([W+'adpcm'],input=np.ascontiguousarray(x[:,c]).tobytes(),capture_output=True).stdout; assert len(e)==(len(x)+1)//2; b.append(e)
    m=f[:-4]+'.npy'; q=np.load(m) if os.path.exists(m) else np.zeros((0,14),np.uint8); b.append(struct.pack('<i',len(q))); b.append(q.tobytes()); out+=b; n+=1
d=b''.join([b'SND1',struct.pack('<i',n)]+out); open('/home/claude/story/out/sounds.snd','wb').write(d); print(n,'sounds',len(d))

"""FLOORPLAN temporary recorder. Must be run from the exclusive local player slot."""
from pathlib import Path
import argparse, ctypes as c, ctypes.wintypes as w
import datetime, hashlib, json, os, re, shutil, struct, subprocess as sp, sys, threading, time, uuid
Q=Path(__file__).resolve().parent
K=c.WinDLL('kernel32.dll', use_last_error=True)
def bind(name, result, *args):
    f=getattr(K,name); f.restype=result; f.argtypes=list(args);return f
new_pipe=bind('CreateNamedPipeW',w.HANDLE,w.LPCWSTR,w.DWORD,w.DWORD,w.DWORD,w.DWORD,w.DWORD,w.DWORD,w.LPVOID)
connect=bind('ConnectNamedPipe',w.BOOL,w.HANDLE,w.LPVOID)
read=bind('ReadFile',w.BOOL,w.HANDLE,w.LPVOID,w.DWORD,c.POINTER(w.DWORD),w.LPVOID)
close=bind('CloseHandle',w.BOOL,w.HANDLE)
def check(ok,desc):
    if not ok: raise RuntimeError(str(desc))
def read_exact(handle,data,allow_end=False):
    pos=0;n=w.DWORD()
    while pos<len(data):
        buf=(c.c_ubyte*(len(data)-pos)).from_buffer(data,pos)
        if not read(handle,buf,len(buf),c.byref(n),None):
            err=c.get_last_error()
            if allow_end and pos==0 and err==109: return False
            raise c.WinError(err)
        check(n.value>0,'short read')
        pos+=n.value
    return True
def ffargs(wid,hei,target):
    return ['ffmpeg','-hide_banner','-loglevel','warning','-nostdin','-f','rawvideo','-pix_fmt','rgb24','-s',f'{wid}x{hei}','-framerate','60','-i','pipe:0',
            '-an','-vf','vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p',
            '-color_range','tv','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709',
            '-c:v','libx264','-threads','4','-crf','16','-preset','veryfast','-g','60','-maxrate','23M','-bufsize','46M',
            '-fps_mode','passthrough','-force_key_frames','0,50','-n',str(target)]
class Stream:
    def __init__(self,out):
        self.out=out
        self.pipe=r'\\.\pipe\SpaceDragonWalk-'+uuid.uuid4().hex
        self.handle=new_pipe(self.pipe,1,8,1,0,4*1024*1024,10000,None)
        if self.handle==w.HANDLE(-1).value:raise c.WinError(c.get_last_error())
        self.err=None;self.pieces=[];self.proc=None;self.frames=0
        self.worker=threading.Thread(target=self.collect,daemon=True)
        self.worker.start()
    def finish(self):
        if not self.proc:return
        p=self.proc;self.proc=None
        try:p.stdin.close()
        finally:rc=p.wait(timeout=45)
        check(rc==0,('encoder exit',rc))
        (self.out/'streams.json').write_text(json.dumps(self.pieces,indent=1))
    def collect(self):
        try:
            if not connect(self.handle,None) and c.get_last_error()!=535:raise c.WinError(c.get_last_error())
            with (self.out/'encode.log').open('wb') as err:
                header=bytearray(16);raw=None
                while read_exact(self.handle,header,True):
                    frame,beat,wid,hei=struct.unpack('<iiii',header)
                    check(0<=frame<60*720 and 320<=wid<=4096 and 180<=hei<=2160 and beat in (-1,0,1,3,4,5,6,7,9,10),(frame,beat,wid,hei))
                    if raw is None:raw=bytearray(wid*hei*3)
                    check(len(raw)==wid*hei*3,'capture resized')
                    read_exact(self.handle,raw)
                    part='Evenfall' if beat<=1 else ('Suit-up' if beat<9 else 'Map-and-goodnight')
                    if not self.pieces or self.pieces[-1]['part']!=part:
                        self.finish()
                        item=dict(part=part,start=frame,end=frame,pcm_frame=self.frames,width=wid,height=hei)
                        self.pieces.append(item)
                        self.proc=sp.Popen(ffargs(wid,hei,self.out/(part+'.silent.mp4')),stdin=sp.PIPE,stderr=err,stdout=sp.DEVNULL,creationflags=sp.CREATE_NO_WINDOW)
                    item=self.pieces[-1]
                    check(frame==item['end'],('lost step',frame,item))
                    check(self.proc.stdin.write(raw)==len(raw),'short frame')
                    item['end']+=1;self.frames+=1
                    if self.frames%240==1:print('streaming',part,frame,wid,hei,flush=True)
                self.finish()
        except BaseException as exc:
            self.err=exc
        finally:
            close(self.handle)
            if self.proc:
                try:self.finish()
                except Exception:pass

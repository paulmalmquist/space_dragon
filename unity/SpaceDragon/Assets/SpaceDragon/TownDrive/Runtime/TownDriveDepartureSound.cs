using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Short local effects are baked once when the player selects
    /// the walk. No downloads, microphone access or procedural audio callback.</summary>
    internal sealed class TownDriveDepartureSound : IDisposable
    {
        private enum Clip { Tile, Path, Latch, Close, Belt, Start, Idle, Breeze }
        private const int Rate=22050;
        private readonly AudioClip[] clips = new AudioClip[8];
        private readonly AudioSource action, engine, outside;
        private double lastStep, lastSeatTime, lastDoor;
        private bool paused, enabled;
        public TownDriveDepartureSound(Transform van,Transform camera)
        {
            action=Speaker(camera,"Door and steps",false);
            engine=Speaker(van,"Engine",true);
            outside=Speaker(camera,"Palm breeze",true);
            for(int i=0;i<clips.Length;i++) clips[i]=Bake((Clip)i);
            engine.clip=clips[(int)Clip.Idle];
            outside.clip=clips[(int)Clip.Breeze];
        }
        private static AudioSource Speaker(Transform root,string name,bool loop)
        {
            var node=new GameObject("Departure · "+name);
            node.transform.SetParent(root,false);
            var output=node.AddComponent<AudioSource>();
            output.playOnAwake=false;
            output.loop=loop;
            output.spatialBlend=0;
            return output;
        }
        private static AudioClip Bake(Clip kind)
        {
            double duration=kind==Clip.Breeze?4:kind==Clip.Idle?2:kind==Clip.Start?.69:.33;
            float[] signal=new float[(int)(Rate*duration)];
            var random=new System.Random(392);
            double brown=0,high=0;
            for(int i=0;i<signal.Length;i++)
            {
                double t=(double)i/Rate,a=2*Math.PI*t,noise=random.NextDouble()*2-1;
                high+=(noise-high)*.31;
                brown+=(noise-brown)*.021;
                double env=Math.Min(1,t*280)*Math.Min(1,(duration-t)*200);
                double sample;
                switch(kind)
                {
                    case Clip.Tile:
                    case Clip.Path:
                        sample=(.44*Math.Sin(a*(kind==Clip.Tile?112:73))+1.65*brown)*Math.Exp(-t*24)
                            +high*(kind==Clip.Tile?.38:.78)*Math.Exp(-t*35);
                        break;
                    case Clip.Start:
                        sample=(.27*Math.Sin(a*(26+22*t))+.09*Math.Sin(a*(94+50*t))+.27*high)
                            *(.68+.29*Math.Cos(a*8))*Math.Min(1,(duration-t)*4);
                        break;
                    case Clip.Idle:
                        sample=.26*Math.Sin(a*36)+.146*Math.Sin(a*72)+.07*Math.Sin(a*108)+.055*Math.Sin(a*54)
                            +.19*brown;
                        break;
                    case Clip.Breeze:
                        sample=(brown+.12*high)*(.57+.18*Math.Sin(a*.75)+.25*Math.Sin(a*.5));
                        break;
                    default:
                        double knock = Math.Abs(t-.058);
                        sample=(high+.22*Math.Sin(a*1370))*Math.Exp(-t*70) +
                            (.35*Math.Sin(a*(kind==Clip.Close?74:245))+.35*high)*Math.Exp(-knock*40);
                        if(kind==Clip.Close)sample+=(.55*Math.Sin(a*62)+1.4*brown)*Math.Exp(-t*18);
                        break;
                }
                signal[i]=(float)(env*sample);
            }
            var sound=AudioClip.Create("Departure."+kind,signal.Length,1,Rate,false);
            sound.SetData(signal,0);
            return sound;
        }
        private void Play(Clip name,float volume) => action.PlayOneShot(clips[(int)name],volume);
        public void Start()
        {
            Stop();
            enabled=true;
            outside.volume=.04f;
            outside.Play();
        }
        public void StartDriving()
        {
            Start();
            engine.volume = .12f;
            engine.Play();
        }
        public void Stop()
        {
            enabled=false;paused=false;
            action.Stop();engine.Stop();outside.Stop();
            lastStep=lastSeatTime=lastDoor=0;
        }
        public void Tick(DriveDeparture walk,double speed,bool stop,bool cabin,float dt)
        {
            if(!enabled)return;
            if(paused!=stop)
            {
                if(stop){action.Pause();engine.Pause();outside.Pause();}
                else{action.UnPause();engine.UnPause();outside.UnPause();}
                paused=stop;
            }
            if(stop)return;
            bool indoors=walk!=null&&walk.Distance<DriveDeparture.Threshold;
            float wind=indoors?.035f+.09f*(float)walk.Door:cabin?.049f:.21f;
            outside.volume=Mathf.MoveTowards(outside.volume,wind,dt*.44f);
            if(walk!=null)
            {
                if(lastDoor==0&&walk.Door>0)Play(Clip.Latch,.34f);
                if(lastDoor>0&&walk.Door==0)Play(Clip.Close,.22f);
                if(walk.Phase==DeparturePhase.Walking&&walk.FootTravel-lastStep>.68)
                {
                    Play(indoors?Clip.Tile:Clip.Path,.24f);
                    lastStep=walk.FootTravel;
                }
                if(lastSeatTime==0&&walk.SeatTime>0)Play(Clip.Latch,.37f);
                if(lastSeatTime<1.7&&walk.SeatTime>=1.7)Play(Clip.Belt,.29f);
                if(lastSeatTime<2.29&&walk.SeatTime>=2.29)Play(Clip.Close,.51f);
                if(lastSeatTime<2.45&&walk.SeatTime>=2.45){Play(Clip.Start,.35f);engine.volume=0;engine.Play();}
                lastSeatTime=walk.SeatTime;lastDoor=walk.Door;
            }
            if(engine.isPlaying)
            {
                float rate=(float)Math.Abs(speed);
                engine.pitch=Mathf.MoveTowards(engine.pitch,1+Mathf.Min(rate*.105f,1.6f),dt*2.9f);
                engine.volume=Mathf.MoveTowards(engine.volume,(cabin?.12f:.24f)+Mathf.Min(rate*.005f,.1f),dt*.48f);
            }
        }
        public void Dispose()
        {
            if(action!=null)Object.Destroy(action.gameObject);
            if(engine!=null)Object.Destroy(engine.gameObject);
            if(outside!=null)Object.Destroy(outside.gameObject);
            foreach(var clip in clips)if(clip!=null)Object.Destroy(clip);
        }
    }
}

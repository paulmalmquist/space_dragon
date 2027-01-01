using System;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Bind the existing sound events and controls to the selected film or player output.
using AudioSource = SpaceDragon.FilmVoice;
using AudioClip = SpaceDragon.FilmSample;
#endif

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Short local effects are baked once when the player selects
    /// the walk. No downloads, microphone access or procedural audio callback.</summary>
    internal sealed class TownDriveDepartureSound : IDisposable
    {
        private enum Clip { Tile, Path, Latch, Close, Belt, Start, Breeze, Count }
        private const int Rate=22050;
        private readonly AudioClip[] clips = new AudioClip[(int)Clip.Count];
        private readonly AudioSource action, outside, porch, driver;
        private double lastStep, lastSeatTime, lastDoor;
        private bool paused, enabled, disposed;
        private int foot;
        public TownDriveDepartureSound(Transform van,Transform camera)
        {
            try
            {
                action=Speaker(camera,"Belt and ignition",false);
                outside=Speaker(camera,"Palm breeze",true);
                porch=Speaker(null,"Porch latch",false);
                porch.transform.position=new Vector3((float)DriveDeparture.DoorX,1.14f,(float)DriveDeparture.EntryZ);
                driver=Speaker(van,"Driver latch",false);
                driver.transform.localPosition=new Vector3(-1,1.04f,.38f);
                foreach(var voice in new[] { porch, driver })
                {
                    voice.spatialBlend=1;
                    voice.spread=48;
                    voice.rolloffMode=AudioRolloffMode.Linear;
                    voice.minDistance=1;
                    voice.maxDistance=11;
                }
                for(int i=0;i<clips.Length;i++) clips[i]=Bake((Clip)i);
                outside.clip=clips[(int)Clip.Breeze];
            }
            catch (Exception e) when (e is UnityException || e is NotSupportedException)
            {
                Dispose();
                Debug.LogWarning("Departure audio unavailable. " + e.Message);
            }
            catch { Dispose(); throw; }
        }
        private static AudioSource Speaker(Transform root,string name,bool loop)
        {
            var node=new GameObject("Departure · "+name);
            node.transform.SetParent(root,false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var output = new FilmVoice(node);
#else
            var output=node.AddComponent<AudioSource>();
#endif
            output.playOnAwake=false;
            output.loop=loop;
            output.spatialBlend=0;
            output.dopplerLevel=0;
            return output;
        }
        private static readonly string[] Recorded = { "step-tile", "step-path", "door-latch", "door-close", "belt", "engine-start", "breeze-loop" };
        private static AudioClip Bake(Clip kind)
        {
            // A recording from Resources/TownDriveSound when there is one (SD-187).
            float[] take = TownDriveRecordings.Load(Recorded[(int)kind]);
            if (take != null)
            {
                var recording = AudioClip.Create("Departure." + kind, take.Length, 1, TownDriveRecordings.Rate, false);
                if (recording != null && recording.SetData(take, 0)) return recording;
                if (recording != null) Object.Destroy(recording);
            }
            double duration=kind==Clip.Breeze?4:kind==Clip.Start?.69:.33;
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
                    case Clip.Breeze:
                        sample=(brown+.12*high)*(.57+.18*Math.Sin(a*.75)+.25*Math.Sin(a*.5));
                        break;
                    case Clip.Belt:
                        sample=(.53*high+.23*Math.Sin(a*2140))*Math.Exp(-t*90)
                            +(.32*Math.Sin(a*620)+.43*high)*Math.Exp(-Math.Abs(t-.041)*77);
                        break;
                    default:
                        double knock = Math.Abs(t-.058);
                        sample=(high+.22*Math.Sin(a*1370))*Math.Exp(-t*70) +
                            (.35*Math.Sin(a*(kind==Clip.Close?74:245))+.35*high)*Math.Exp(-knock*40);
                        if(kind==Clip.Close)
                            sample=.78*(sample+(.55*Math.Sin(a*62)+1.4*brown)*Math.Exp(-t*18));
                        break;
                }
                signal[i]=(float)(env*sample);
            }
            var sound=AudioClip.Create("Departure."+kind,signal.Length,1,Rate,false);
            if(sound == null) throw new NotSupportedException("No audio clip");
            if(sound.SetData(signal,0)) return sound;
            Object.Destroy(sound);
            throw new NotSupportedException("No sample buffer");
        }
        public void Start()
        {
            if(disposed) return;
            Stop();
            enabled=true;
            outside.volume=.04f;
            outside.Play();
        }
        public void StartDriving() => Start();
        public void Stop()
        {
            if(disposed) return;
            enabled=false;paused=false;
            action.Stop();driver.Stop();porch.Stop();outside.Stop();
            foot=0;
            action.pitch=1;
            lastStep=lastSeatTime=lastDoor=0;
        }
        public void Tick(DriveDeparture walk,double speed,bool stop,bool cabin,float dt)
        {
            if(!enabled)return;
            if(paused!=stop)
            {
                if(stop){action.Pause();driver.Pause();porch.Pause();outside.Pause();}
                else{action.UnPause();driver.UnPause();porch.UnPause();outside.UnPause();}
                paused=stop;
            }
            if(stop)return;
            bool indoors=walk!=null&&walk.Distance<DriveDeparture.Threshold;
            float door=(float)(walk?.DriverDoor ?? 0);
            float wind=indoors ? .028f+.10f*(float)walk.Door : cabin ? .033f+.11f*door : .18f;
            wind *= 1 - .72f*Mathf.Clamp01((float)Math.Abs(speed)/19);
            outside.volume=Mathf.MoveTowards(outside.volume,wind,dt*.44f);
            if(walk!=null)
            {
                if(lastDoor==0&&walk.Door>0)porch.PlayOneShot(clips[(int)Clip.Latch],.34f);
                if(lastDoor>0&&walk.Door==0)porch.PlayOneShot(clips[(int)Clip.Close],.24f);
                if(walk.Phase==DeparturePhase.Walking&&walk.FootTravel-lastStep>.68)
                {
                    float shift=(foot++ % 7)*.008f;
                    action.pitch=(foot % 2 == 0 ? .94f : 1.015f)+shift;
                    action.PlayOneShot(clips[(int)(indoors?Clip.Tile:Clip.Path)],.25f-shift);
                    lastStep=walk.FootTravel;
                }
                if(lastSeatTime==0&&walk.SeatTime>0)driver.PlayOneShot(clips[(int)Clip.Latch],.37f);
                if(lastSeatTime<1.7&&walk.SeatTime>=1.7){action.pitch=1;action.PlayOneShot(clips[(int)Clip.Belt],.29f);}
                if(lastSeatTime<2.29&&walk.SeatTime>=2.29)driver.PlayOneShot(clips[(int)Clip.Close],.47f);
                if(lastSeatTime<2.45&&walk.SeatTime>=2.45)action.PlayOneShot(clips[(int)Clip.Start],.35f);
                lastSeatTime=walk.SeatTime;lastDoor=walk.Door;
            }
        }
        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            enabled=false;
            if(action!=null)Object.Destroy(action.gameObject);
            if(driver!=null)Object.Destroy(driver.gameObject);
            if(porch!=null)Object.Destroy(porch.gameObject);
            if(outside!=null)Object.Destroy(outside.gameObject);
            foreach(var clip in clips)if(clip!=null)Object.Destroy(clip);
        }
    }
}

using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.Dogfight
{
    // Console-specific motion stays with the equipment when the roster is reordered.
    internal enum CrewConsole { Pilot = 0, Shield = 1, Scanner = 2, Propulsion = 3, Weapons = 4 }

    // Metres in the measured service deck. A seated operator faces -Z.
    internal readonly struct CrewPost
    {
        public const float PadTop=.101f;
        public readonly FamilyMember Member;
        public string Id => Member.Id;
        public readonly CrewConsole Console;
        public DragonSystem Health => Console == CrewConsole.Propulsion ? DragonSystem.Propulsion
            : Console == CrewConsole.Weapons ? DragonSystem.Weapons : DragonSystem.Hull;
        public readonly Vector3 Hip;
        public readonly float Scale, Step, DeskHeight, DeskReach;
        public bool Standing => Console==CrewConsole.Shield;
        public bool Pilot => Console==CrewConsole.Pilot;
        public Quaternion Facing => Quaternion.Euler(0,Standing ? 90 : 180,0);
        public Vector3 Forward => Facing*Vector3.forward;
        public Vector3 Across => Facing*Vector3.right;
        public Vector3 Centre => Hip+Vector3.up*(DeskHeight-Hip.y)+Forward*DeskReach;
        public Vector3 Slope => Facing*Quaternion.Euler(Standing ? 0 : -17,0,0)*Vector3.forward;
        public Vector3 Normal => Vector3.Cross(Slope,Across);
        public Vector3 Touch(Vector2 button) =>
            Centre + (Across*button.x+Slope*button.y)*Scale;

        CrewPost(FamilyMember member,CrewConsole console,Vector3 hip,float unit,float shoe,float keys,float reach)
        {
            Member=member;
            Console=console;
            Hip=hip;
            Scale=unit;
            Step=shoe;
            DeskHeight=keys;
            DeskReach=reach;
        }

        // The smaller seats get a booster, back support and foot rail. Nobody
        // is resized to reach an adult location. Maria uses the actual yoke.
        public static readonly CrewPost[] Posts =
        {
            new CrewPost(FamilyMember.Paul, CrewConsole.Pilot, new Vector3(0,.598f,1.706f),1,.092f,.893f,.409f),
            new CrewPost(FamilyMember.Maria, CrewConsole.Shield, new Vector3(.987f,.879f,.91f),1,0,.763f+PadTop,.343f),
            new CrewPost(FamilyMember.Lyla, CrewConsole.Scanner, new Vector3(-1.05f,.644f,3.716f),.519f,.402f,.798f,.198f),
            new CrewPost(FamilyMember.Luna, CrewConsole.Propulsion, new Vector3(1.05f,.644f,3.716f),.519f,.402f,.798f,.198f),
            new CrewPost(FamilyMember.Luke, CrewConsole.Weapons, new Vector3(-1.05f,.59f,5.884f),.715f,.259f,.792f,.294f)
        };
    }

    internal readonly struct CrewStroke
    {
        public readonly Vector2 Key;
        public readonly float Lift, Pressure;

        public CrewStroke(Vector2 key,float lift,float pressure)
        {
            Key=key;
            Lift=lift;
            Pressure=pressure;
        }
    }

    // Absolute-time sampling allows uneven frames and a frozen pause frame.
    // No animation event can operate a puzzle or edit the combat simulation.
    internal static class CrewMotion
    {
        // Flash & Hogan's point-to-point minimum-jerk trajectory. Consecutive
        // segments meet at zero speed and acceleration, including the loop seam.
        public static float Ease(float t)
        {
            t=Mathf.Clamp01(t);
            return t*t*t*(10+t*(-15+6*t));
        }

        // A cue is one action on the physical panel. The sign selects the hand,
        // the magnitude is the one-based key. Across the long gaps the operator
        // can read the result, keeping the supporting hand on the console.
        readonly struct Cue
        {
            public readonly float Start, Duration;
            public readonly int Button;
            public readonly bool Slide;
            public Cue(float start,int button,float duration=.53f,bool slide=false)
            {
                Start=start;
                Button=button;
                Duration=duration;
                Slide=slide;
            }
        }

        const float Period=16;
        static readonly Cue[][] tasks =
        {
            // Trim, hold course, confirm.
            new Cue[] {new(0,4),new(.62f,6,.41f),new(1.1f,-3,.83f,true),new(3.2f,1),
                new(4.01f,-5),new(5.39f,-2,.79f,true),new(6.4f,3),new(8.68f,-4),
                new(9.21f,5),new(9.96f,5,.31f),new(11.3f,2,.93f,true),new(12.64f,-1),new(14.57f,3)},
            // Alternate pressure, keep one palm braced while checking the shield.
            new Cue[] {new(0,-1),new(.54f,4,.47f),new(1.38f,-5,.94f,true),new(3.84f,2),
                new(4.58f,6,.42f),new(5.15f,-3,.45f),new(6.08f,1,.85f,true),new(8.14f,-6),
                new(9.01f,-4,.41f),new(9.6f,5),new(11.62f,-2,.84f,true),new(12.85f,3),new(14.49f,6)},
            // Sweep the scanner, then mark a return.
            new Cue[] {new(0,-5,.98f,true),new(1.12f,2),new(1.71f,4),new(3.99f,-3),
                new(4.53f,1),new(5.42f,-2,.86f,true),new(7.13f,6),new(7.82f,-6),
                new(8.67f,-4),new(10.8f,3),new(11.56f,-1,.92f,true),new(13.02f,5),new(14.74f,2)},
            // Set the power level in two steps.
            new Cue[] {new(0,1),new(.58f,-4),new(1.67f,5,.91f,true),new(3.12f,-2),
                new(3.83f,-3),new(5.87f,3,.74f,true),new(6.72f,6),new(7.54f,-6),
                new(9.26f,2),new(10.04f,4),new(10.7f,-1,.84f,true),new(12.89f,6),new(14.03f,-5)},
            // Follow the target on the glass and tap to register.
            new Cue[] {new(0,-5),new(.67f,-3),new(1.52f,6,.81f,true),new(2.49f,4),
                new(4.59f,-2),new(5.27f,2),new(5.94f,2,.30f),new(7.35f,-6,.77f,true),
                new(8.24f,5),new(9.09f,-4),new(11.23f,1,.95f,true),new(12.46f,-1),new(14.62f,3)}
        };

        static float LocalTime(in CrewPost post,float seconds)
        {
            // The two hands share one clock. The small tempo change is continuous
            // through a repeat and does not accumulate error when the game pauses.
            float phase=post.Member.Motion.Phase;
            float t=seconds*(.94f+.019f*(int)post.Console)+phase;
            return Mathf.Repeat(t+.23f*Mathf.Sin(.63f*t)+.11f*Mathf.Sin(.93f*t+phase),Period);
        }

        static int At(Cue[] track,float time)
        {
            int i=track.Length-1;
            while (i>0 && time<track[i].Start) --i;
            return i;
        }

        static Vector2 Key(int button,bool shield)
        {
            int i=Mathf.Abs(button)-1;
            float x=shield ? .19f+.037f*(i%2) : .113f+.083f*(i%2);
            return new Vector2(button<0 ? -x : x,(i/2-1)*(shield ? .023f : .061f));
        }

        // Pick the upcoming point of contact before the wrist lifts. Keep the
        // target fixed while pressing instead of tracking the moving fingertip.
        public static Vector2 Focus(in CrewPost post,float seconds,out float read)
        {
            var track=tasks[(int)post.Console];
            float time=LocalTime(post,seconds)+.21f;
            if (time>=Period) time-=Period;
            int i=At(track,time);
            var cue=track[i];
            float elapsed=time-cue.Start;
            float until=(i+1<track.Length ? track[i+1].Start : Period)-time;
            // Keep reading the same bank across a quick cluster of keys.
            float gap=elapsed+until-cue.Duration;
            read=Ease((gap-.45f)/.50f)*Ease((elapsed-cue.Duration-.20f)/.32f)*Ease(until/.29f);
            return Key(cue.Button,post.Standing);
        }

        public static CrewStroke Hand(in CrewPost post,bool left,float seconds,float hold)
        {
            var track=tasks[(int)post.Console];
            float time=LocalTime(post,seconds);
            int i=At(track,time);
            while ((track[i].Button<0)!=left) i=i==0 ? track.Length-1 : i-1;
            Cue cue=track[i];
            int previous=i;
            do { previous=previous==0 ? track.Length-1 : previous-1; }
            while ((track[previous].Button<0)!=left);

            Vector2 a=Key(track[previous].Button,post.Standing),b=Key(cue.Button,post.Standing);
            float age=time-cue.Start;
            if (age<0) age+=Period;
            float t=Mathf.Clamp01(age/cue.Duration);
            float s=Ease(t), arc=4*s*(1-s);
            float side=left ? -1 : 1;
            Vector2 key=Vector2.Lerp(a,b,s);
            // The fingertip describes a curved path. Short confirmations barely
            // leave the glass. A sustained adjustment keeps contact throughout.
            float lift=0;
            float load=.56f;
            if (cue.Slide)
            {
                if (post.Console==CrewConsole.Scanner) key.x-=side*.035f*arc;
                if (post.Console==CrewConsole.Weapons) key.y*=1-arc;
                load+=.38f*arc;
            }
            else
            {
                float clearance=a==b ? .016f : .035f+.14f*(a-b).magnitude;
                if (post.Standing) clearance*=1.16f;
                float path=Ease(t+.35f*t*(1-t));
                lift=clearance*4*path*(1-path);
                if (!post.Standing) key.x+=side*arc*(b.y-a.y)*.11f;
                load*=1-Ease(t/.32f);
                load+=.56f*Ease((t-.74f)/.26f);
            }
            // A soft squeeze at arrival, then let the wrist settle. End the
            // pulse before the next action by this hand, including the wrap.
            int next=i;
            do { next=(next+1)%track.Length; } while ((track[next].Button<0)!=left);
            float interval=track[next].Start-cue.Start;
            if (interval<0) interval+=Period;
            float relax=Mathf.Clamp(interval-cue.Duration,.001f,.32f);
            load+=.44f*Ease((t-.86f)/.14f)*(1-Ease((age-cue.Duration)/relax));
            if (post.Standing)
            {
                key=Vector2.Lerp(key,new Vector2(side*.21f,0),hold);
                lift*=1-hold;
                load=Mathf.Lerp(load,1,hold);
            }
            return new CrewStroke(key,lift,load);
        }

        public static float Blink(float time,in CrewPost post,float lag)
        {
            var motion = post.Member.Motion;
            return FamilyMotion.Lid(motion.BlinkAge(time) - lag);
        }
    }
}

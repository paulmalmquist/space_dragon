using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Metres in the measured service deck. A seated operator faces -Z.
    internal readonly struct CrewPost
    {
        public const float PadTop=.101f;
        public readonly string Id;
        public readonly Vector3 Hip;
        public readonly float Scale, Step, DeskHeight, DeskReach;
        public bool Standing => Id=="maria";
        public bool Pilot => Id=="paul";
        public Quaternion Facing => Quaternion.Euler(0,Standing ? 90 : 180,0);
        public Vector3 Forward => Facing*Vector3.forward;
        public Vector3 Across => Facing*Vector3.right;
        public Vector3 Centre => Hip+Vector3.up*(DeskHeight-Hip.y)+Forward*DeskReach;
        public Vector3 Slope => Facing*Quaternion.Euler(Standing ? 0 : -17,0,0)*Vector3.forward;
        public Vector3 Normal => Vector3.Cross(Slope,Across);
        public Vector3 Touch(Vector2 button) =>
            Centre + (Across*button.x+Slope*button.y)*Scale;

        CrewPost(string id,Vector3 hip,float unit,float shoe,float keys,float reach)
        {
            Id=id;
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
            new CrewPost("paul", new Vector3(0,.598f,1.706f),1,.092f,.893f,.409f),
            new CrewPost("maria",new Vector3(.987f,.879f,.91f),1,0,.763f+PadTop,.343f),
            new CrewPost("lyla", new Vector3(-1.05f,.644f,3.716f),.519f,.402f,.798f,.198f),
            new CrewPost("luna", new Vector3(1.05f,.644f,3.716f),.519f,.402f,.798f,.198f),
            new CrewPost("luke", new Vector3(-1.05f,.59f,5.884f),.715f,.259f,.792f,.294f)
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

        static readonly int[] sequence={ 0,4,2,2,5,3,1,1,4,0,3,5,5,0,1,3,2,4,4 };
        static Vector2 Key(int n,float side,bool shield)
        {
            int i=sequence[(n+sequence.Length)%sequence.Length];
            float x=shield ? .19f+.037f*(i%2) : .113f+.083f*(i%2);
            return new Vector2(side*x,(i/2-1)*(shield ? .023f : .061f));
        }

        public static CrewStroke Hand(int member,bool left,float seconds,float hold)
        {
            // Stagger non-dominant checks. The intervals differ so the hands
            // pass each other in phase, with pauses to read between strokes.
            float rate=(left ? .691f : .922f)+.041f*((member*3+(left ? 1 : 0))%5);
            float phase=seconds*rate+member*3.47f+(left ? 5.87f : .15f);
            int n=Mathf.FloorToInt(phase);
            float f=phase-n;
            float sign=left ? -1 : 1;
            bool maria=member==1;
            Vector2 a=Key(n,sign,maria),b=Key(n+1,sign,maria);
            float start=(n%3)*.066f+.08f;
            float t=(f-start)/(a==b ? .30f : .56f);
            Vector2 key=Vector2.Lerp(a,b,Ease(t));
            float lift=Ease(t/.43f)*(1-Ease((t-.46f)/.54f))*(a==b ? .025f : .071f);
            float pressure=1-Ease(t/.22f)+Ease((t-.83f)/.17f);
            if (!maria)
            {
                // A longer adjustment breaks up the discrete key strikes.
                // Track on a scope, slide a power row or trim the flight axis.
                int cycle=(n+member*2+(left ? 2 : 0))%6;
                if (cycle==2)
                {
                    float s=Ease((f-.08f)/.81f);
                    float bow=s*(1-s)*4;
                    key=Vector2.Lerp(a,b,s);
                    if (member==2) key.x-=sign*.045f*bow;
                    if (member==3) key.y=Mathf.Lerp(a.y,b.y,Ease((f-.31f)/.48f));
                    if (member==4) key.y*=1-bow;
                    lift=0;
                    pressure=1;
                }
                if (cycle==4 && a!=b)
                {
                    // Short second reading at the old key before moving.
                    float dwell=Ease((f-.32f)/.62f);
                    key=Vector2.Lerp(a,b,dwell);
                    lift=.056f*Ease((f-.32f)/.27f)*(1-Ease((f-.65f)/.29f));
                    pressure=1-Ease((f-.32f)/.11f)+Ease((f-.85f)/.09f);
                }
            }
            if (maria)
            {
                key=Vector2.Lerp(key,new Vector2(sign*.21f,0),hold);
                lift*=1-hold;
                pressure=Mathf.Lerp(pressure,1,hold);
            }
            return new CrewStroke(key,lift,pressure);
        }

        public static float Blink(float time,int member,float lag)
        {
            float interval=3.12f+member*.37f;
            float t=Mathf.Repeat(time+member*1.83f+.9f-lag,interval*2);
            // Unequal pairs of intervals, quick lid closure, slower recovery.
            t=Mathf.Min(t,Mathf.Repeat(t-interval*1.09f,interval*2));
            return Ease(t/.069f)*(1-Ease((t-.085f)/.128f));
        }
    }
}

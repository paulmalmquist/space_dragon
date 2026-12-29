using UnityEngine;

namespace SpaceDragon.Dogfight
{
    internal static class ShieldLayout
    {
        internal static readonly Rect Augment = new Rect(33,50,333,77);
        internal static readonly Vector2 Center = new Vector2(192,-100);

        public static Vector2 Vertex(int i)
        {
            float angle = (i*60-90)*Mathf.Deg2Rad;
            return Center + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*107;
        }

        public static int VertexAt(Vector2 point)
        {
            for (int i=0;i<6;i++) if ((point-Vertex(i)).sqrMagnitude<32*32) return i;
            return -1;
        }
    }

    public sealed partial class DogfightHud
    {
        static readonly string[] ArcLabels = {"FRONT","BACK","LEFT","RIGHT"};
        static readonly float[] ArcAngles = {-90,90,180,0};
        static readonly Color Lilac = new Color(.85f,.70f,1);
        ShieldState Dome => encounter.Shield;

        void DrawWalkHint()
        {
            int station=encounter.NearbyStation;
            if (encounter.Roaming)
            {
                Arc(Vector2.zero,5,0,360,Ice,2,14);
                if (station!=0)
                {
                    Panel(new Rect(-137,42,274,47),CabinLayout.Accent(station),1);
                    Text(new Rect(-137,42,274,47),(UsingController ? "A    " : "E    ")+CabinLayout.Names[station],
                        Color.white,cabKey);
                }
            }
            if (!encounter.ShowWalkHelp) return;
            string tip = UsingController ? "Left stick   Walk      Right stick   Look      A   Use" :
                "WASD   Walk      Arrows or right drag   Look      E   Use";
            Fill(new Rect(-303,295,606,47),new Color(.01f,.033f,.06f,.94f));
            Text(new Rect(-301,295,602,47),tip,Ice,cabCenter);
        }

        void ShieldCompass(Vector2 centerPoint,float radius,bool large)
        {
            float thickness=large ? 13 : 4;
            for (int i=0;i<4;i++)
            {
                var arc=(ShieldArc)i;
                float pct=Dome.Health(arc)/Dome.Capacity(arc);
                float angle=ArcAngles[i], start=angle-40;
                var tint=Dome.Augmented ? Lilac : Cyan;
                if (pct<.35f) tint=Amber;
                if (Dome.Focused==arc)
                {
                    tint=Signal;
                    Arc(centerPoint,radius+thickness*.89f,start,80,Signal,large ? 3 : 1.5f,12);
                }
                if (encounter.LastShieldHit==arc) tint=Color.Lerp(tint,Color.white,encounter.ShieldPulse);
                Arc(centerPoint,radius,start,80,pct<=0 ? Red : Hairline,thickness,large ? 20 : 8);
                if (pct>0) Arc(centerPoint,radius,angle-40*pct,80*pct,tint,thickness,large ? 20 : 8);
                if (!large) continue;
                float a=angle*Mathf.Deg2Rad;
                Vector2 at=centerPoint+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(radius+(i>=2 ? 65 : 51));
                Text(new Rect(at.x-43,at.y-22,86,20),ArcLabels[i],Ice,cabSmall);
                Text(new Rect(at.x-50,at.y-3,100,26),Mathf.CeilToInt(Dome.Health(arc))+
                    " / "+Mathf.RoundToInt(Dome.Capacity(arc)),pct<=0 ? Red : tint,cabKey);
            }
            float u=large ? 26 : 7;
            Line(centerPoint+new Vector2(-u*.6f,u*.6f),centerPoint-Vector2.up*u,Ice,large ? 4 : 2);
            Line(centerPoint+new Vector2(u*.6f,u*.6f),centerPoint-Vector2.up*u,Ice,large ? 4 : 2);
            Line(centerPoint+new Vector2(-u*.6f,u*.6f),centerPoint,Ice,large ? 4 : 2);
            Line(centerPoint+new Vector2(u*.6f,u*.6f),centerPoint,Ice,large ? 4 : 2);
        }

        void DrawShieldGauge()
        {
            if (Event.current.type!=EventType.Repaint) return;
            float y=encounter.InstrumentsVisible || encounter.FollowingMember ? 32 :
                Compact ? height-173 : height-332;
            Color tint=Dome.Augmented ? Lilac : Cyan;
            var rect=new Rect(28,y,235,68);
            Fill(rect,new Color(.01f,.032f,.061f,.89f));
            Fill(new Rect(rect.x,rect.y,3,rect.height),tint);
            ShieldCompass(new Vector2(rect.x+37,y+33),23,false);
            string main=Dome.Augmented ? "AUGMENT  "+Dome.AugmentLeft.ToString("0.0")+" s" :
                Dome.Focused.HasValue ? ArcLabels[(int)Dome.Focused.Value]+"   FOCUS" : "SHIELDS";
            string hint=Dome.MendArc.HasValue ? (Dome.Role==MariaRole.Sidekick ? "Maria mending" : "G then 6   Mend") :
                UsingController ? "LT + D-pad   Focus" : ",   Front     .   Back";
            if (Dome.Augmented) hint=encounter.FlyerProtected ? "Flyer covered" : "Reflected   "+Dome.Reflections;
            else if (Dome.Role==MariaRole.Sidekick && Dome.Charged && Dome.Cooldown<=0 && !Dome.MendArc.HasValue)
                hint=UsingController ? "LT + down   Augment" : "H    Call Maria";
            Text(new Rect(98,y+7,162,26),main,tint,title);
            Text(new Rect(98,y+33,162,26),hint,Ice,label);
        }

        void DrawMariaStation()
        {
            Fill(new Rect(-404,-349,808,515),new Color(.032f,.045f,.104f));
            Fill(new Rect(-404,-349,808,5),Lilac);
            Fill(new Rect(-372,-316,49,39),Lilac);
            Text(new Rect(-372,-316,49,39),"06",Slate,cabKey);
            bool available=Dome.Role!=MariaRole.Absent;
            Text(new Rect(-304,-325,395,55),available ? "Maria’s shield" : "Shield array", Color.white,cabHeading);
            Text(new Rect(54,-319,318,43),Dome.Role==MariaRole.Sidekick ? "MARIA   /   SIDEKICK" :
                available ? "GAUNTLETS   /   LINKED" : "PASSIVE RECHARGE",Lilac,cabSmall);
            Fill(new Rect(-370,-256,740,1),Hairline);
            Fill(new Rect(-2,-229,1,350),Hairline);
            ShieldCompass(new Vector2(-192,-70),84,true);
            Text(new Rect(-365,94,339,38),Board.Power==3 ? "Power boost    /    +50% recharge" :
                Dome.Focused.HasValue ? ArcLabels[(int)Dome.Focused.Value]+"   FOCUS" : "Balanced coverage",Ice,cabCenter);
            if (Dome.MendArc.HasValue) DrawMend();
            else
            {
                float pulse=Dome.Augmented ? 1 : 0;
                Color light=encounter.MendGlow>0 || Dome.Augmented ? Signal : Lilac;
                Vector2 p=ShieldLayout.Center;
                for (int i=0;i<3;i++)
                    Arc(p,120-i*13,-90,360,i==0 ? light : Hairline, i==0 ? 4 : 2,6);
                if (Dome.Augmented) Arc(p,133,-90,360*Dome.AugmentLeft/6,Signal,6,60);
                string value=!available ? "OFFLINE" : encounter.MendGlow>0 && !Dome.Augmented ? "MENDED" :
                    Dome.Augmented ? Dome.AugmentLeft.ToString("0.0")+" s" :
                    Dome.Cooldown>0 ? Mathf.CeilToInt(Dome.Cooldown)+" s" : Dome.Charged ? "READY" : "EMPTY";
                Text(new Rect(p.x-99,p.y-27,198,38),value,light,overlayTitle);
                Text(new Rect(p.x-112,p.y+9,224,29),!available ? "MARIA AWAY" : pulse>0 ? "AUGMENT" :
                    Dome.Cooldown>0 ? "COOLDOWN" : "SUIT CHARGE",Ice,cabSmall);
            }
            bool ready=available && Dome.Charged && Dome.Cooldown<=0;
            Rect b=ShieldLayout.Augment;
            Fill(b,ready ? new Color(.31f,.20f,.51f) : Slate);
            if (ready) Brackets(b,Lilac);
            string action=!available ? "Maria required" : Dome.Augmented ? "Dome active" :
                Dome.Cooldown>0 ? "Recharge    "+Mathf.CeilToInt(Dome.Cooldown)+" s" :
                !Dome.Charged ? "Return to cabin to charge" :
                (UsingController ? "A    " : "SPACE    ")+(Dome.Role==MariaRole.Sidekick ? "Call Maria" : "Augment");
            Text(b,action,ready ? Color.white : Ice,cabKey);
        }

        void DrawMend()
        {
            int next=Dome.NextVertex;
            Color glow=encounter.Rejection>0 ? Amber : Lilac;
            for (int i=0;i<6;i++)
            {
                var p=ShieldLayout.Vertex(i);
                int behind=(next+6-i)%6;
                bool sewn=behind>0 && behind<=Dome.Progress;
                Line(p,ShieldLayout.Vertex((i+1)%6),sewn ? Signal : Hairline,sewn ? 5 : 3);
            }
            for (int i=0;i<6;i++)
            {
                var p=ShieldLayout.Vertex(i);
                int behind=(next+6-i)%6;
                bool sewn=behind>0 && behind<=Dome.Progress;
                var c=i==next ? glow : sewn ? Signal : Muted;
                Fill(new Rect(p.x-20,p.y-20,40,40),i==next ? glow : Slate);
                if (i==next) Brackets(new Rect(p.x-25,p.y-25,50,50),glow);
                Text(new Rect(p.x-20,p.y-20,40,40),(i+1).ToString(),i==next ? Slate : c,cabKey);
            }
            Vector2 at=ShieldLayout.Center;
            Text(new Rect(at.x-78,at.y-40,156,26),ArcLabels[(int)Dome.MendArc.Value],Lilac,cabSmall);
            Text(new Rect(at.x-71,at.y-15,142,31),Dome.Progress+" / 5",Color.white,overlayTitle);
            Text(new Rect(at.x-83,at.y+14,166,34),Dome.Role==MariaRole.Sidekick ? "MENDING" :
                UsingController ? "D-PAD" : "TRACE",Ice,cabSmall);
        }
    }
}

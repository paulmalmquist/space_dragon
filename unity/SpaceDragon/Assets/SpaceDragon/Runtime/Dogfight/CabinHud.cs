using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // One design coordinate space for both the mouse and the display.
    internal static class CabinLayout
    {
        public static float Scale => Mathf.Min(Screen.height/900f,Screen.width/1320f);
        public static readonly Vector2 Drive = new Vector2(-177,20);
        public static readonly string[] Names = { "Walk", "Hull bay", "Engine", "Weapons", "Power", "Hyperspace", "Shield", "Pilot seat" };
        public static readonly string[] Keys = { "0", "1", "2", "3", "4", "5", "6", "G" };
        static readonly Color[] Colors = { new Color(.67f,.89f,1),new Color(1,.69f,.36f),
            new Color(.26f,.86f,1),new Color(.78f,.69f,1),new Color(.54f,.94f,.77f),
            new Color(.36f,.89f,1),new Color(.84f,.63f,1),new Color(1,.8f,.55f) };
        public static Color Accent(int station) => Colors[station];
        public static Rect Nav(int n) => new Rect((n-3.5f)*158-77,367,154,54);
        public static int Navigation(Vector2 p)
        {
            for (int i=0;i<=7;i++) if (Nav(i).Contains(p)) return i;
            return -1;
        }

        public static Rect Cell(int station,int i)
        {
            switch (station)
            {
                case 1: return new Rect((i%3-1)*244-103,i/3*176-132,206,138);
                case 2: return new Rect((i%4-2)*94,(i/4-2)*94+19,94,94);
                case 3: return new Rect((i-1)*272-122,-102,244,247);
                case 4: return new Rect(-385,-136+107*i,770,88);
                case 5: return i==3 ? new Rect(91,100,308,72) : new Rect(91,-134+71*i,308,60);
                default: return default;
            }
        }

        public static int Hit(int station,Vector2 p)
        {
            int count = station==1 ? 6 : station==2 ? 16 : station==5 ? 4 : 3;
            for (int i=0;i<count;i++) if (Cell(station,i).Contains(p)) return i;
            if (station==5)
            {
                float r = Vector2.Distance(p,Drive);
                if (r>=33 && r<204) return r<90 ? 2 : r<145 ? 1 : 0;
            }
            return -1;
        }
    }

    public sealed partial class DogfightHud
    {
        static readonly Color Ice = new Color(.82f,.94f,1,1);
        static readonly Color Signal = new Color(.34f,1,.76f);
        static readonly Color Slate = new Color(.046f,.119f,.159f);
        static readonly Color Hairline = new Color(.18f,.31f,.36f);
        static readonly string[] Hints = {"", "Match each plate to its socket", "Connect the Core to the engine",
            "Turn each needle to the diamond", "Route six power cells", "Line up all three diamonds at the top"};
        static readonly string[] Circuit = {"ENGINES","WEAPONS","SHIELDS"};
        static readonly string[] Gains = {"+25% speed","+40% fire rate","+50% recharge"};
        static readonly string[] Rings = {"OUTER","MIDDLE","INNER"};
        static readonly string[] Health = {"HULL","ENGINE","WEAPONS"};
        GUIStyle cabKey, cabCenter, cabHeading, cabSmall;
        CabinState Board => encounter.Cabin;
        Color Accent => CabinLayout.Accent(Board.Station);

        void DrawCabin()
        {
            if (Event.current.type!=EventType.Repaint) return;
            if (cabKey==null)
            {
                cabKey = new GUIStyle(center) {fontStyle=FontStyle.Bold,fontSize=18};
                cabCenter = new GUIStyle(center) {fontSize=19};
                cabHeading = new GUIStyle(overlayTitle) {fontSize=31,alignment=TextAnchor.MiddleLeft};
                cabSmall = new GUIStyle(center) {fontStyle=FontStyle.Bold,fontSize=16};
            }
            var previous=GUI.matrix;
            float unit=CabinLayout.Scale;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),Quaternion.identity,
                new Vector3(unit,unit,1));
            if (encounter.AtStation)
            {
                if (Board.Station==6) DrawMariaStation();
                else DrawConsole();
            }
            else if (Board.Station==0) DrawWalkHint();
            DrawCabinStatus();
            int n=Board.Station;
            for (int i=0;i<=7;i++)
            {
                Rect b=CabinLayout.Nav(i);
                var color=CabinLayout.Accent(i);
                bool selected=i==n;
                Fill(b,selected ? new Color(.11f,.24f,.29f,.98f) : new Color(.013f,.046f,.073f,.95f));
                Fill(new Rect(b.x,b.y,b.width,selected ? 4 : 1),selected ? color : Hairline);
                bool urgent = i>0 && i<=3 && encounter.Tactics.GetHealth((DragonSystem)(i-1))<40;
                if (i==6 && encounter.Shield.MendArc.HasValue) urgent=true;
                if (urgent) Fill(new Rect(b.x,b.y,b.width,4),Red);
                Text(new Rect(b.x+6,b.y+9,33,36),UsingController ? (i==7 ? "L3" : i==0 ? "B" : "0"+i) :
                    CabinLayout.Keys[i],color,cabKey);
                Text(new Rect(b.x+37,b.y+8,b.width-41,37),CabinLayout.Names[i],selected ? Color.white : Ice,cabSmall);
            }
            GUI.matrix=previous;
            if (encounter.CabinHit>0)
            {
                Color glow=Red; glow.a=encounter.CabinHit*.67f;
                Fill(new Rect(0,0,width,8),glow); Fill(new Rect(0,height-8,width,8),glow);
            }
            if (encounter.Spool>0 && !encounter.ReducedMotion)
            {
                float charge=1-encounter.Spool/.8f;
                Fill(new Rect(0,0,width,height),new Color(.4f,.93f,1,.55f*charge*charge*charge));
            }
            if (encounter.CabinFade>0)
                Fill(new Rect(0,0,width,height),new Color(.003f,.01f,.02f,encounter.CabinFade));
        }

        void DrawCabinStatus()
        {
            Rect band=new Rect(-553,-427,1106,62);
            Fill(band,new Color(.01f,.034f,.06f,.97f));
            Text(new Rect(-551,-419,244,27),"EVENFALL  /  AUTOPILOT",Cyan,cabSmall);
            Text(new Rect(-532,-396,208,21),Mathf.RoundToInt(encounter.Flight.Speed)+" m/s",Ice,center);
            Fill(new Rect(-305,-413,1,34),Hairline);
            for (int i=0; i<3; ++i)
            {
                float hp=encounter.Tactics.GetHealth((DragonSystem)i);
                float x=-272+i*177;
                var color=hp<40 ? Red : CabinLayout.Accent(i+1);
                Text(new Rect(x,-419,92,27),Health[i],Cyan,cabSmall);
                Text(new Rect(x+95,-419,46,27),Mathf.CeilToInt(hp).ToString(),color,cabKey);
                Bar(new Rect(x+7,-384,130,5),hp/encounter.Tuning.MaxSystemHealth,color);
            }
            Fill(new Rect(270,-413,1,34),Hairline);
            bool warning=encounter.Tactics.IncomingLockedMissile;
            string label=warning ? "MISSILE LOCK" : Board.Power==0 ? "BALANCED" : Circuit[Board.Power-1]+"  +";
            Text(new Rect(279,-420,264,26),label,warning ? Red : Signal,cabSmall);
            Text(new Rect(279,-397,264,25),UsingController ? "LB / RB   Stations" :
                Board.Station==0 ? "Click or press 1–6" : "0   Walk      G   Pilot seat",Cyan,center);
        }

        void DrawConsole()
        {
            int n=Board.Station;
            Color accent=Accent;
            Fill(new Rect(-522,-333,1044,666),new Color(.018f,.058f,.084f));
            for (int i=-11;i<=11;i++) Fill(new Rect(i*44,-184,1,412),new Color(.13f,.31f,.35f,.10f));
            for (int i=-4;i<=5;i++) Fill(new Rect(-484,i*44,968,1),new Color(.13f,.31f,.35f,.10f));
            Fill(new Rect(-520,-332,1040,4),accent);
            Fill(new Rect(-474,-297,48,38),accent);
            Text(new Rect(-474,-297,48,38),"0"+n,Slate,cabKey);
            Text(new Rect(-405,-303,442,51),CabinLayout.Names[n],Color.white,cabHeading);
            Text(new Rect(55,-297,422,40),Hints[n],Color.Lerp(accent,Color.white,.37f),cabCenter);
            Fill(new Rect(-475,-230,950,1),Hairline);
            Fill(new Rect(-475,242,950,1),Hairline);
            switch(n)
            {
                case 1: DrawPlates(); break;
                case 2: DrawFlow(); break;
                case 3: DrawTuning(); break;
                case 4: DrawRouting(); break;
                case 5: DrawRings(); break;
            }
            bool wrong=encounter.Rejection>0 || n==5 && Board.Disruption>0;
            string tip=UsingController ? "D-pad   Select       A   Use       X   Reverse       B   Back" :
                "Click or use arrows and Space     /     Right click to reverse";
            if (n==1) tip=UsingController ? "D-pad   Select       A   Pick up or place" : "Drag a plate or select a pair with clicks or arrows and Space";
            if (Board.Complete)
            {
                int plus=encounter.RepairGain;
                tip=(plus>0 ? Health[n-1]+"   +"+plus : Health[n-1]+"   AT FULL STRENGTH")+
                    (n==2 ? "       /       BOOST REFILLED" : n==3 ? "       /       LASERS READY" : "");
            }
            if (n==4) tip="Select a system to boost it. Select it again to balance power.";
            if (wrong) tip=n==1 ? "Try a different shape" : Board.Disruption>0 ? "Impact displaced a ring" : "Align the three rings before jumping";
            if (encounter.Spool>0) tip="DRIVE ENGAGED";
            Text(new Rect(-462,257,924,55),tip,wrong ? Amber : Board.Complete ? Signal : Ice,cabCenter);
        }

        void Surface(Rect r,int cell,bool done=false)
        {
            bool focus=cell==Board.Cursor && !Board.Complete;
            var c=done ? Signal : Accent;
            Fill(r,done ? new Color(.04f,.23f,.205f) : focus ? Color.Lerp(Slate,c,.18f) : Slate);
            if (focus) Brackets(r,c);
        }

        static Vector2 PointOnDial(int step) => new Vector2(Mathf.Sin(step*Mathf.PI/4),-Mathf.Cos(step*Mathf.PI/4));

        void DrawPlates()
        {
            for (int i=0;i<6;i++)
            {
                var r=CabinLayout.Cell(1,i);
                int shape=Board.Shape(i);
                bool placed=Board.Placed(i), held=Board.Held==i;
                var tint=placed ? Signal : shape==0 ? Amber : shape==1 ? Cyan : CabinLayout.Accent(3);
                Surface(r,i,placed && i>=3);
                var p=r.center;
                if (placed && i<3)
                {
                    Line(p+new Vector2(-20,0),p+new Vector2(-5,14),Signal,5);
                    Line(p+new Vector2(-5,14),p+new Vector2(22,-15),Signal,5);
                    continue;
                }
                int sides=shape==0 ? 3 : shape==1 ? 4 : 6;
                float angle=shape==1 ? -45 : -90;
                if (held) { Fill(new Rect(r.x,r.yMax-5,r.width,5),tint); p.y+=9; }
                Arc(p,49,angle,360,tint,i<3 || placed ? 9 : 3,sides);
                if (i<3 || placed) Arc(p,32,angle,360,tint,2,sides);
                Diamond(p,6,tint,3);
            }
            if (encounter.Dragging)
            {
                int shape=Board.Shape(Board.Held);
                var p=encounter.DragPosition;
                var tint=shape==0 ? Amber : shape==1 ? Cyan : CabinLayout.Accent(3);
                int sides=shape==0 ? 3 : shape==1 ? 4 : 6;
                float angle=shape==1 ? -45 : -90;
                Arc(p,49,angle,360,Ink,16,sides);
                Arc(p,49,angle,360,tint,9,sides);
                Arc(p,32,angle,360,tint,2,sides);
            }
        }

        void DrawFlow()
        {
            Text(new Rect(-400,-150,136,52),"CORE",Accent,cabKey);
            Text(new Rect(263,133,148,52),"ENGINE",Board.Complete ? Signal : Muted,cabKey);
            Line(new Vector2(-258,-122),new Vector2(-184,-122),Accent,10);
            Line(new Vector2(186,160),new Vector2(258,160),Board.Complete ? Signal : Hairline,10);
            for (int i=0;i<16;i++)
            {
                Rect r=CabinLayout.Cell(2,i);
                var p=r.center;
                r.x+=2; r.y+=2; r.width-=4; r.height-=4;
                Surface(r,i);
                var c=Board.Lit(i) ? Board.Complete ? Signal : Accent : Muted;
                int pipe=Board.Pipe(i);
                for (int j=0;j<4;j++) if ((pipe & (1<<j))!=0)
                {
                    var end=p+PointOnDial(j*2)*47;
                    Line(p,end,c,14);
                    Line(p,end,Slate,4);
                }
                Fill(new Rect(p.x-9,p.y-9,18,18),c);
            }
        }

        void DrawTuning()
        {
            for (int i=0;i<3;i++)
            {
                var r=CabinLayout.Cell(3,i);
                int target=Board.Target(i),now=Board.Dial(i);
                bool done=target==now;
                Surface(r,i,done);
                var p=r.center;
                var c=done ? Signal : Accent;
                Arc(p,86,0,360,done ? Signal : Hairline,4,44);
                for (int j=0;j<8;j++) Line(p+PointOnDial(j)*72,p+PointOnDial(j)*84,Muted,3);
                Diamond(p+PointOnDial(target)*86,13,done ? Signal : Amber,5);
                Line(p,p+PointOnDial(now)*68,c,7);
                Arc(p,11,0,360,c,6,12);
                for (int k=0;k<8;k++) Fill(new Rect(p.x-67+k*17,175,12,k<=now ? 14 : 5),k<=now ? c : Hairline);
            }
        }

        void DrawRouting()
        {
            for (int i=0;i<3;i++)
            {
                Rect r=CabinLayout.Cell(4,i);
                bool hot=Board.Power==i+1;
                Surface(r,i,hot);
                Text(new Rect(r.x+12,r.y+21,170,46),Circuit[i],Color.white,cabKey);
                for (int j=0;j<4;j++) Fill(new Rect(-177+j*77,r.y+27,69,34),j<Board.Pips(i) ? Signal : Hairline);
                Text(new Rect(157,r.y+21,220,46),Gains[i],hot ? Signal : Ice,cabCenter);
            }
        }

        void DrawRings()
        {
            var p=CabinLayout.Drive;
            if (Board.Cooldown>0 && encounter.Spool<=0)
            {
                Arc(p,130,0,360,Hairline,7,64);
                Arc(p,130,-90,360*(1-Board.Cooldown/60),Accent,7,64);
                Text(new Rect(p.x-90,p.y-36,180,72),Mathf.CeilToInt(Board.Cooldown)+" s",Accent,overlayTitle);
                Text(new Rect(45,-20,370,80),"DRIVE RECHARGING",Cyan,overlayTitle);
                return;
            }
            bool ready=Board.Aligned || encounter.Spool>0;
            Line(p,p+new Vector2(0,-202),ready ? Signal : Amber,4);
            for (int i=0;i<3;i++)
            {
                var r=CabinLayout.Cell(5,i);
                int step=encounter.Spool>0 ? 0 : Board.Ring(i);
                bool done=step==0;
                float radius=172-i*55;
                var c=done ? Signal : i==Board.Cursor ? Color.white : Accent;
                Arc(p,radius,0,360,c,i==Board.Cursor ? 7 : 3,52);
                for (int j=0;j<8;j++) Line(p+PointOnDial(j)*(radius-7),p+PointOnDial(j)*(radius+7),c,3);
                var at=p+PointOnDial(step)*radius;
                Diamond(at,14,c,6);
                Surface(r,i,done);
                Text(new Rect(r.x+18,r.y,152,r.height),Rings[i],c,cabKey);
                Diamond(r.center+new Vector2(90,0),11,c,done ? 8 : 2);
            }
            Diamond(p,18,ready ? Signal : Cyan,7);
            if (encounter.Spool>0)
            {
                float charge=1-encounter.Spool/.8f;
                Arc(p,194,-90,360*charge,Color.white,6,60);
                if (!encounter.ReducedMotion)
                    Arc(p,182*encounter.Spool/.8f,0,360,Cyan,9,48);
            }
            var jump=CabinLayout.Cell(5,3);
            Surface(jump,3,ready);
            Text(jump,encounter.Spool>0 ? "FOLDING" : "JUMP    /    2.4 km",ready ? Signal : Ice,cabKey);
        }

        void DrawFoldWake()
        {
            float remaining=encounter.FoldWake;
            if (!encounter.ReducedMotion)
            {
                var mid=new Vector2(width/2,height/2);
                for (int k=0;k<68;k++)
                {
                    float a=k*2.39996f;
                    var dir=new Vector2(Mathf.Cos(a)*1.6f,Mathf.Sin(a));
                    float d=76+Mathf.Repeat(k*137+(1-remaining)*1000,490);
                    var tint=k%3==0 ? Signal : Cyan;
                    tint.a*=remaining;
                    Line(mid+dir*d,mid+dir*(d+remaining*(51+k*2)),tint,k%4==0 ? 3 : 1.5f);
                }
                Fill(new Rect(0,0,width,height),new Color(.4f,.93f,1,.52f*remaining*remaining*remaining));
            }
            Text(new Rect(width/2-210,154,420,39),"FOLD COMPLETE    /    LOCKS BROKEN",Signal,center);
        }
    }
}

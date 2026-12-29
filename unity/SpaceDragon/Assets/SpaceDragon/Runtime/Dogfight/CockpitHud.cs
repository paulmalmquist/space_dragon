using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightHud
    {
        static readonly Color Mint = new Color(.48f,1,.69f);
        static readonly Color Legend = new Color(.81f,.87f,.9f,.98f);
        static readonly string[] Callsigns = { "FIGHTER","RACER","GRAPPLER","GUNSHIP" };

        void DrawCockpit()
        {
            if (Event.current.type != EventType.Repaint) return;
            var pick = encounter.CockpitPick;
            foreach (var enemy in encounter.Enemies)
            {
                if (enemy.Dead) continue;
                int tag = encounter.CockpitTagNumber(enemy);
                bool selected = enemy == pick;
                bool lockOn = encounter.Tactics.LockedTargetId == enemy.Id;
                bool track = selected || tag > 0 || lockOn;
                var v = encounter.GameCamera.WorldToViewportPoint(enemy.Position);
                Color c = lockOn ? Mint : selected ? Amber : tag > 0 ? Cyan : Muted;
                if (v.z <= 0 || v.x < .11f || v.x > .89f || v.y < .31f || v.y > .94f)
                {
                    // Pin the chevron to the glass, clear of the lower sill even
                    // when looking across a wide monitor or at a target behind us.
                    Vector2 d = new Vector2(v.x-.5f,.5f-v.y);
                    if (v.z <= 0) d = -d;
                    if (d.sqrMagnitude < .0001f) d = Vector2.down;
                    float f = Mathf.Max(Mathf.Abs(d.x)/.37f, Mathf.Abs(d.y)/(d.y>0?.17f:.42f));
                    var edge = new Vector2(width*(.5f+d.x/f),height*(.5f+d.y/f));
                    var dir = new Vector2(d.x*width,d.y*height).normalized;
                    var side = new Vector2(dir.y,-dir.x);
                    Line(edge-dir*10+side*6,edge,c,2); Line(edge,edge-dir*10-side*6,c,2);
                    if (tag != 0) Text(new Rect(edge.x-10-dir.x*21,edge.y-11-dir.y*21,20,22),tag.ToString(),c,center);
                    continue;
                }
                var p = new Vector2(v.x*width,(1-v.y)*height);
                if (!track)
                {
                    Line(p+new Vector2(-6,-18),p+new Vector2(0,-14),Muted,1.5f);
                    Line(p+new Vector2(0,-14),p+new Vector2(6,-18),Muted,1.5f);
                    continue;
                }
                float r = selected ? 26 : 19;
                Brackets(new Rect(p.x-r,p.y-r,r*2,r*2),c);
                if (enemy.Locked) Fill(new Rect(p.x-9,p.y-r-6,18,3),Red);
                if (tag != 0) Text(new Rect(p.x+r+4,p.y-r-5,22,22),tag.ToString(),Cyan,center);
                if (selected && encounter.CockpitLead is Vector3 ahead)
                {
                    var lead = encounter.GameCamera.WorldToViewportPoint(ahead);
                    var tip = new Vector2(lead.x*width,(1-lead.y)*height);
                    if (lead.z>0 && lead.y>.30f && (tip-p).sqrMagnitude>144)
                    {
                        Arc(tip,6,0,360,Mint,1.6f,12);
                        if ((tip-p).magnitude > r+14)
                            Line(p+(tip-p).normalized*(r+3),tip-(tip-p).normalized*9,new Color(.5f,1,.72f,.5f),1);
                    }
                }
            }
            DrawLargeCraft();
            DrawGasAndSalvage(false);
            DrawAim();
            DrawWarning();
            float m = encounter.InstrumentScale;

            // Keep the projected numbers registered to the actual wells in the
            // mesh at any window size. World cues above always use camera pixels.
            Matrix4x4 previous = GUI.matrix;
            Vector2 shift = encounter.InstrumentShift;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width/1600f,Screen.height/900f,1)) *
                Matrix4x4.TRS(new Vector3(shift.x+800*(1-m),shift.y+450*(1-m),0), Quaternion.identity, new Vector3(m,m,1));
            if (!string.IsNullOrEmpty(encounter.Toast) && encounter.Toast.Length<=36)
                Text(new Rect(646,667,308,24),encounter.Toast,Legend,center);
            DrawFlightDial();
            DrawScope(pick);
            DrawFirePanel();
            GUI.matrix = previous;
        }

        void DrawFlightDial()
        {
            var f = encounter.Flight;
            Vector2 hub = new Vector2(364,817);
            float full = Mathf.Clamp01(f.Speed/f.Tuning.BoostSpeed);
            for(int i=0;i<=24;i++)
            {
                float theta = (135+i*11.25f)*Mathf.Deg2Rad;
                var ray = new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
                Line(hub+ray*(i%4==0?42:47),hub+ray*54,i<=24*full ? Amber : Muted,i%4==0 ? 3 : 1.5f);
            }
            Arc(hub,39,135,270*full,Amber,3,18);
            Text(new Rect(322,795,84,36),Mathf.RoundToInt(f.Speed).ToString(),Amber,overlayTitle);
            Text(new Rect(331,830,66,24),"m/s",Muted,center);
            var t = encounter.Tactics;
            void Level(int row,string name,float fraction,Color color)
            {
                float y = 754+row*34;
                Text(new Rect(445,y,89,21),name,color,small);
                Bar(new Rect(445,y+22,79,4),fraction,color);
            }
            void System(int row,string name,float health) =>
                Level(row,name,health/encounter.Tuning.MaxSystemHealth,health<=encounter.Tuning.CriticalHealth?Red:
                    health<=encounter.Tuning.CautionHealth?Amber:Mint);
            System(0,"HULL",t.Hull);System(1,"DRIVE",t.Propulsion);System(2,"WEAPONS",t.Weapons);
            Level(3,"BOOST",f.BoostEnergy/f.Tuning.BoostCapacity,f.BoostLocked?Red:Amber);
        }

        void DrawScope(EnemyView pick)
        {
            var f = encounter.Flight;
            var tags = encounter.CockpitTags;
            Text(new Rect(599,721,159,25),pick == null ? "CLEAR" : Callsigns[(int)pick.Combat.Role],Amber,center);
            if (pick != null)
            {
                Text(new Rect(598,847,165,25),Mathf.RoundToInt(Vector3.Distance(pick.Position,f.Position))+" m",Cyan,center);
                var scope = new Vector2(685,800);
                Color grid = new Color(.31f,.84f,.87f,.45f);
                for (int quadrant=0;quadrant<4;quadrant++) Arc(scope,55,quadrant*90+14,62,grid,1,7);
                if (pick.Combat.ShieldIntact) Arc(new Vector2(685,800),51,211,118,Cyan,3,18);
                Bar(new Rect(625,877,115,4),pick.Health/pick.Combat.MaximumHealth,pick.Locked?Red:Mint);
            }
            Text(new Rect(766,719,243,26),"TRACKS   "+tags.Count+" / 3",Cyan,title);
            for(int i=0;i<3;i++)
            {
                float y = 750+i*34;
                bool tagged = i<tags.Count;
                Text(new Rect(765,y,24,24),(i+1).ToString(),tagged?Amber:Muted,center);
                if (!tagged)
                {
                    Fill(new Rect(797,y+12,190,1),new Color(.24f,.49f,.54f,.55f));
                    continue;
                }
                EnemyView e = tags[i];
                Color c = e==pick ? Amber : Cyan;
                Text(new Rect(796,y,102,23),Callsigns[(int)e.Combat.Role],c,label);
                Text(new Rect(897,y,56,23),Mathf.CeilToInt(100*e.Health/e.Combat.MaximumHealth)+"%",Mint,small);
                if (e.Combat.ShieldIntact) Arc(new Vector2(939,y+15),8,190,160,Cyan,2,10);
                if (e.Locked) Text(new Rect(949,y,50,23),"LOCK",Red,small);
                else if (e.TargetProgress>.05f) Bar(new Rect(953,y+11,35,3),e.TargetProgress,Amber);
                Bar(new Rect(796,y+25,191,2),e.Health/e.Combat.MaximumHealth,c);
            }
            string hint = UsingController ? "L2 + L1/R1     /     L2 + TRIANGLE" :
                encounter.LargeCraft != null ? "Y  TAG     ALT + [ ]  PARTS" : "WHEEL  PICK       Y  TAG";
            Text(new Rect(753,860,254,25),hint,Legend,center);
        }

        void DrawFirePanel()
        {
            var t = encounter.Tactics;
            var b = encounter.Breath;
            float x = 1078;
            Text(new Rect(x,753,138,24),"MISSILES   "+t.MissileCharges,Cyan,label);
            string fire = t.IsRepairing ? "REPAIR" : t.MissileCharges == 0 ? "RELOAD" :
                encounter.CockpitRippleRemaining>0 ? "RIPPLE" : t.HasConfirmedLock ? (UsingController?"SQUARE":"ENTER") : "SEEK";
            Text(new Rect(1218,753,82,24),fire,t.HasConfirmedLock?Mint:Legend,center);
            Bar(new Rect(x,781,220,4),t.LockProgress,t.HasConfirmedLock?Mint:Cyan);
            Text(new Rect(x,793,130,23),PrimaryLabel,Cyan,label);
            Bar(new Rect(1202,802,96,6),1-encounter.LaserRecovery,encounter.LaserRecovery>0?Amber:Mint);
            if (b.Phase == BreathPhase.Charging)
            {
                Text(new Rect(x,825,101,26),"BEAM",Amber,title);
                for(int i=0;i<4;i++)
                {
                    Text(new Rect(1160+i*35,819,32,34),i<b.LetterIndex ? b.Word[i].ToString() :
                        i==b.LetterIndex ? b.ExpectedLetter.ToString() : "",i==b.LetterIndex ? Amber : Mint,overlayTitle);
                    Fill(new Rect(1166+i*35,853,20,2),i<=b.LetterIndex ? Amber : Muted);
                }
                Text(new Rect(x,861,225,24),UsingController?"DPAD UP  /  ASSIST":"F1  /  CHARGE TOGETHER",Legend,small);
            }
            else
            {
                Text(new Rect(x,826,225,27),b.Phase == BreathPhase.Burst ? "BEAM ACTIVE" :
                    b.LockedIds.Length==0 ? "BEAM READY" : UsingController?"TRIANGLE   FIRE":"SPACE   FIRE",Amber,title);
                Text(new Rect(x,859,225,24),"BEAM LOCKS   "+b.LockedIds.Length,Muted,label);
            }
        }
    }
}

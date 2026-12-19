using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace SpaceDragon.TownDrive.Runtime
{
    // Build in millimetres at the imported car's original pivots. Emit metres.
    // The two batches share a small paint palette and never rebuild while driving.
    internal sealed class TownDriveCockpitGeometry
    {
        internal readonly List<V> Points = new List<V>();
        internal readonly List<int> Indices = new List<int>();
        internal readonly List<int> Paint = new List<int>();
        const int Graphite = 0x282b30, Black = 0x12151a, Satin = 0xadb5b9, White = 0xf1efe7,
            Pewter = 0x686e74, Red = 0xe41438, Lime = 0xc5cc21, Amber = 0xfa9d31, Sky = 0x41b9d4;
        const float Circle = 2 * MathF.PI;
        static V P(float x, float y, float z) => new V(x,y,z);

        int Point(V p, int paint)
        {
            Paint.Add(paint);
            Points.Add(p * .001f);
            return Points.Count - 1;
        }

        void Face(int a, int b, int c)
        {
            Indices.Add(a); Indices.Add(b); Indices.Add(c);
        }

        // A zero-radius end uses a single pole, never a row of collapsed faces.
        void Join(int low, int high, int sides, bool bottomPole, bool topPole)
        {
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (!bottomPole) Face(low + i, topPole ? high : high + i, low + j);
                if (!topPole) Face(bottomPole ? low : low + j, high + i, high + j);
            }
        }

        void Turn(V center, int paint, V scale, int sides, params (float radius, float y)[] profile)
        {
            int previous = 0;
            for (int k = 0; k < profile.Length; k++)
            {
                var (r,y) = profile[k];
                int start = Points.Count;
                for (int i = 0; i < (r == 0 ? 1 : sides); i++)
                {
                    float a = Circle * i / sides;
                    Point(center + scale * P(MathF.Cos(a)*r,y,MathF.Sin(a)*r), paint);
                }
                if (k > 0) Join(previous, start, sides, profile[k-1].radius == 0, r == 0);
                previous = start;
            }
        }

        void Oval(V center, V radii, int paint, int sides = 12)
        {
            Turn(center, paint, radii, sides, (0,-1),(.5f,-.866f),(.866f,-.5f),(1,0),
                (.866f,.5f),(.5f,.866f),(0,1));
        }

        void Bead(int paint, float radius, params V[] path)
        {
            const int sides = 7;
            V normal = V.UnitZ;
            for (int i = 0; i < path.Length; i++)
            {
                var tangent = V.Normalize(path[Math.Min(i+1,path.Length-1)] - path[Math.Max(i-1,0)]);
                if (i == 0 && Math.Abs(V.Dot(normal,tangent)) > .92f) normal = V.UnitX;
                var across = V.Normalize(V.Cross(normal,tangent));
                normal = V.Cross(tangent,across);
                int start = Points.Count;
                for (int j = 0; j < sides; j++)
                {
                    float a = Circle * j / sides;
                    Point(path[i] + radius * (MathF.Cos(a)*normal + MathF.Sin(a)*across),paint);
                }
                if (i > 0) Join(start-sides,start,sides,false,false);
            }
        }

        void Ring(V center, float radius, float width, int paint)
        {
            var path = new V[25];
            for (int i=0; i<path.Length; i++)
            {
                float a = Circle*i/24;
                path[i] = center + radius*P(MathF.Cos(a),MathF.Sin(a),0);
            }
            Bead(paint,width,path);
        }

        void Panel(V center, V half, int paint)
        {
            for (int i=0; i<3; i++)
            {
                var a = i == 0 ? V.UnitX : i == 1 ? V.UnitY : V.UnitZ;
                var b = i == 0 ? V.UnitY : i == 1 ? V.UnitZ : V.UnitX;
                foreach (int sign in new[]{-1,1})
                {
                    var p = center + sign * V.Cross(a,b) * half;
                    var u = sign * a * half;
                    var v = b * half;
                    int start = Point(p-u-v,paint);
                    Point(p+u-v,paint); Point(p+u+v,paint); Point(p-u+v,paint);
                    Face(start,start+1,start+2); Face(start,start+2,start+3);
                }
            }
        }

        // The far cup well has a 47 mm inside radius. Keep the flipped lid
        // on the passenger side and leave the second cup well clear.
        void Bottle()
        {
            var foot = P(0,848.5f,420);
            Turn(foot, White, V.One, 32, (0,0),(32,0),(36,2),(37,6),(39,128),(38,136),(0,136));
            Turn(foot, Lime, V.One, 32, (37,131),(39,132),(40,137),(39,158),(36,161));
            Turn(foot, Red, V.One, 32, (36,158),(40,159),(41,163),(41,179),(38,184),(30,188),(0,188));
            Turn(foot+P(-9,187,0), Red, V.One, 20, (11,0),(10,18),(9,20),(7,20),(7,2));
            Turn(foot+P(-9,189,0), 0x7f1826, V.One, 20, (7,0),(0,0));
            var hinge = foot+P(38,178,0);
            Oval(hinge,P(12,8,18),Red);
            Oval(hinge+P(25,7,0),P(30,11,26),Red,20);
            Oval(hinge+P(25,13,0),P(24,6,20),0xf49399,20);
            Bead(Lime,3.4f,foot+P(15,174,-36),foot+P(22,152,-42),foot+P(39,136,-36),
                foot+P(60,140,-28),foot+P(69,157,-22),foot+P(67,179,-18));
            // Small two-tone spots and four-point stars wrapped round the thermos.
            for (int row=0; row<4; row++) for (int i=0;i<9;i++)
            {
                float a = (i+.5f*(row%2))*Circle/9;
                float h = 22+28*row;
                var n = P(MathF.Cos(a),0,MathF.Sin(a));
                var p = foot + (37.5f+.016f*h)*n + h*V.UnitY;
                if ((row+i)%3 == 0)
                {
                    var u = V.Cross(n,V.UnitY);
                    int mid = Point(p+.35f*n,Amber);
                    for (int j = 0; j<8; j++)
                    {
                        float b = j*Circle/8;
                        Point(p+(j%2==0 ? 6 : 2)*(MathF.Cos(b)*V.UnitY + MathF.Sin(b)*u),Amber);
                        if(j>0) Face(mid,mid+j,mid+j+1);
                    }
                    Face(mid,mid+8,mid+1);
                }
                else Oval(p-3*n,P(5,7,5),(row+i)%3==1 ? Sky : Red,8);
            }
        }

        // Soft toy lying in the gap between the instrument hood and tablet.
        void Keepsake()
        {
            var basePoint = P(-82,1156.5f,1300);
            Oval(basePoint+P(0,26,0),P(42,26,36),Graphite,20);
            Oval(basePoint+P(3,37,0),P(38,33,33),White,20);
            for (int side=-1; side<=1; side+=2)
            {
                Oval(basePoint+P(side*36,20,-12),P(15,15,23),Graphite);
                Oval(basePoint+P(side*16-4,43,-29),P(4,4.8f,3),Black);
                Oval(basePoint+P(side*16-5,45,-31),P(1.1f,1.1f,1),White,8);
                var horn = basePoint+P(side*19,61,0);
                Turn(horn,Amber,V.One,12,(9,0),(8,6),(5,8),(6,10),(3,14),(0,17));
            }
            Oval(basePoint+P(-5,36,-32),P(5,3,3),Graphite);
            Oval(basePoint+P(31,54,2),P(10,6,8),Red);
            Bead(Graphite,5,basePoint+P(29,9,9),basePoint+P(68,5,5),basePoint+P(113,6,15));
        }

        // A raked control panel in front of the old vertical selector. The
        // shell includes the outer bevel and a dark return to the existing dash.
        static V Stack(float x,float y,float depth) => P(x,y,898+(y-758)*.216f-depth);

        void Fascia(float x,float bottom,float top,float narrow,float wide,float depth,float back,int paint)
        {
            int first=Points.Count;
            float edge=MathF.Min(6,(top-bottom)*.18f);
            foreach (var (inset,d) in new[]{(0f,back),(0f,depth-2),(2f,depth)})
            {
                float l=bottom+inset, h=top-inset, a=narrow-inset, b=wide-inset;
                Point(Stack(x-a+edge,l,d),paint); Point(Stack(x-a,l+edge,d),paint);
                Point(Stack(x-b,h-edge,d),paint); Point(Stack(x-b+edge,h,d),paint);
                Point(Stack(x+b-edge,h,d),paint); Point(Stack(x+b,h-edge,d),paint);
                Point(Stack(x+a,l+edge,d),paint); Point(Stack(x+a-edge,l,d),paint);
            }
            for (int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                for(int row=0;row<16;row+=8)
                {
                    int a=first+row+i, b=first+row+j;
                    Face(a,b,b+8); Face(a,b+8,a+8);
                }
                if (i>0 && i<7) Face(first+16,first+16+i,first+16+j);
            }
        }

        void Console()
        {
            // Close the open footwell below the existing glovebox and pedals.
            Panel(P(0,595,1185),P(872,201,17),Graphite);
            for (int s=-1; s<=1; s+=2)
                Panel(P(s*872,596,1010),P(12,200,175),Graphite);

            // Retain the original switch faces, vents, tablet and dial textures.
            Ring(P(-225,982,999),17,2.2f,Satin);
            Oval(P(-225,982,999),P(14,14,2),Black,20);
            Ring(P(-225,982,996),8,1,Pewter);
            Bead(White,1,P(-225,985,995),P(-225,993,995));
            // Keep the knob on the 20 mm border, outside the map pixels.
            Oval(P(-80,1205,1084),P(7,7,6),Graphite,16);
            Ring(P(-80,1205,1080),6,1,Satin);
            Fascia(42,758,967,169,199,0,-105,Black);
            Fascia(42,767,958,154,185,4,-1,Graphite);
            Fascia(42,778,951,45,60,14,3,Satin);
            Fascia(42,787,951,36,46,17,12,Black);
            for (int i=0;i<4;i++)
            {
                float y=929-i*40;
                Fascia(42,y-16,y+16,29,31,i==1 ? 20 : 24,16,i==3 ? Pewter : Graphite);
                var c=Stack(42,y,i==1 ? 23 : 27);
                int ink=White;
                if (i<2)
                {
                    Bead(ink,.9f,c+P(-3,-5,0),c+P(-3,5,0),c+P(2,5,0),c+P(4,3,0),c+P(3,0,0),c+P(-3,0,0));
                    if(i==1) Bead(ink,.9f,c,c+P(4,-5,0));
                }
                else if(i==2) Bead(ink,.9f,c+P(-3,-5,0),c+P(-3,5,0),c+P(3,-5,0),c+P(3,5,0));
                else Bead(ink,.9f,c+P(-3,-5,0),c+P(-3,5,0),c+P(1,5,0),c+P(4,2,0),c+P(4,-2,0),c+P(1,-5,0),c+P(-3,-5,0));
            }
            for (int i=0; i<3; i++)
            {
                float y=904-43*i, x=-64+6*i;
                Fascia(x,y-18,y+18,34,36,11,3,Black);
                Bead(i==2 ? 0x74cc8a : Pewter,1,Stack(x-9,y,13),Stack(x+9,y,13));
            }
            Fascia(151,860,906,32,36,11,3,Black);
            Bead(Red,1.7f,Stack(139,875,14),Stack(151,893,14),Stack(163,875,14),Stack(139,875,14));
            Fascia(138,795,854,27,31,8,3,Black);
            // Long brushed inlays, stopping either side of the centre stack.
            Panel(P(515,1036,1072),P(276,10,4),Satin);
            Panel(P(-767,1036,1072),P(83,10,4),Satin);
            // Charging lead drops below the USB port and loops around the tray lip.
            Panel(P(0,738,985),P(63,20,16),Black);
            Panel(P(-23,738,956),P(7,4,13),White);
            var cable = new V[33];
            for (int i=0;i<=32;i++)
            {
                float t=i/32f, u=1-t;
                cable[i] = u*u*u*P(-23,738,943) + 3*u*u*t*P(-40,713,862)
                    + 3*u*t*t*P(-188,506,883) + t*t*t*P(-165,727,761);
            }
            Bead(White,2,cable);
            Bead(White,2,cable[32],P(-161,809,735),P(-146,851,711),P(-115,860,679),P(-51,860,626));
            Panel(P(-42,860,621),P(10,3,5),White);
        }

        internal static TownDriveCockpitGeometry Cabin()
        {
            var g = new TownDriveCockpitGeometry();
            g.Console(); g.Bottle(); g.Keepsake();
            return g;
        }

        internal static TownDriveCockpitGeometry Wheel()
        {
            var g = new TownDriveCockpitGeometry();
            // Two nested swept wings on the airbag. Keep every trim piece
            // local to the rotating hub, including the volume rocker.
            for (int s=-1;s<=1;s+=2)
            {
                g.Bead(Satin,2,P(s*23,0,-35),P(s*12,-11,-36),P(0,-15,-36));
                g.Bead(Satin,1.5f,P(s*16,-12,-36),P(s*9,-19,-36),P(0,-22,-36));
                g.Bead(Satin,1.8f,P(s*72,1,-29),P(s*82,-5,-30),P(s*132,5,-30),P(s*143,16,-25));
                g.Panel(P(s*109,25,-32),P(7,3,1.5f),Pewter);
                g.Bead(White,.7f,P(s*109-4,25,-34),P(s*109+4,25,-34));
                if (s<0) g.Bead(White,.7f,P(-109,21,-34),P(-109,29,-34));
            }
            return g;
        }
    }
}

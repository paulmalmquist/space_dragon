using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    internal sealed partial class CabinRoom
    {
        readonly List<Mesh> fittings = new List<Mesh>();
        readonly Transform[] scales = new Transform[3], wheels = new Transform[3];
        CockpitRail setter;

        Transform Fit(Batch batch, string name, Transform station, Vector3 at, Material finish)
        {
            var mesh = batch.Bake(name);
            fittings.Add(mesh);
            var part = Mount(mesh, finish);
            part.SetParent(station, false);
            part.localPosition = at;
            return part;
        }

        public void Outfit(Transform hull, Transform drive)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-bareStations") >= 0) return;
#endif
            // The two ribs flanking the hull glass sit 16 cm behind it.
            var bench = new Shipyard(4200);
            bench.Bench();
            Fit(bench.Frame, "Hull / scale press dock", hull, Vector3.zero, alloy);
            Fit(bench.Guides, "Hull / charging contacts", hull, Vector3.zero, pulse);
            setter = new CockpitRail(hull, setter:true);

            var lockCase = new Shipyard(2600);
            lockCase.Escapement();
            var centre = new Vector3(.862f, .04f, .042f);
            Fit(lockCase.Frame, "Drive / bearing", drive, centre, alloy);
            Fit(lockCase.Guides, "Drive / index beam", drive, centre, pulse);
            for (int i = 0; i < 3; i++)
            {
                var scale = new Shipyard(480);
                scale.Scale(i);
                scales[i] = Fit(scale.Frame, "Hull / spare " + i, hull, Shipyard.Socket(i), alloy);
                var wheel = new Shipyard(1200);
                wheel.Wheel(i);
                wheels[i] = Fit(wheel.Frame, "Drive / lock " + i, drive, centre, alloy);
            }
        }

        public void Indicate(CabinState state, bool spooling)
        {
            if (!scales[0]) return;
            for (int i = 0; i < 3; i++)
            {
                bool fitted = !state.Placed(i);
                if (scales[i].gameObject.activeSelf != fitted) scales[i].gameObject.SetActive(fitted);
                scales[i].localPosition = Shipyard.Socket(i) - Vector3.forward * (state.Held == i ? .024f : 0);
                wheels[i].localRotation = Quaternion.AngleAxis(spooling ? 0 : -45 * state.Ring(i), Vector3.forward);
            }
        }

        void RemoveHardware()
        {
            setter?.Dispose();
            foreach (var mesh in fittings) Release(mesh);
        }

        sealed partial class Shipyard
        {
            // Viewed down station +Z. Sweep a closed brass channel or a polygonal key.
            static Vector3 Radial(float angle) => X*Mathf.Sin(angle) + Y*Mathf.Cos(angle);

            void Hoop(Vector3 p, int count, float radius, float width, float depth, Coat top, float phase = 0)
            {
                for (int i = 0; i < count; i++)
                {
                    var a = Radial(phase + 2*Mathf.PI*i/count);
                    var b = Radial(phase + 2*Mathf.PI*(i+1)/count);
                    var u = p+a*radius;
                    var v = p+b*radius;
                    var l = u-a*width;
                    var r = v-b*width;
                    Frame.Face(top, l, u, v, r);
                    Frame.Face(Coat.Bronze, u, u+Z*depth, v+Z*depth, v);
                    Frame.Face(Coat.Steel, l, r, r+Z*depth, l+Z*depth);
                }
            }

            public static Vector3 Socket(int i) => P(.805f,.213f-.183f*i,.029f);

            public void Bench()
            {
                var dock = P(-.82f,.03f,.146f);
                Panel(dock,X,Y,.296f,.702f,.062f,.065f,Coat.Blue,Coat.Silver);
                Panel(dock-Z*.01f,X,Y,.264f,.664f,.03f,.056f,Coat.Gap,Coat.Bronze);
                for (int s=-1; s<=1; s+=2)
                {
                    for (int t=-1; t<=1; t+=2)
                        Hoop(dock+X*(s*.102f)+Y*(t*.277f)-Z*.017f,6,.012f,.008f,.009f,Coat.Silver);
                    Panel(dock+X*(s*.085f)+Y*.092f-Z*.059f,X,Y,.053f,.134f,.063f,.019f,Coat.Bronze,Coat.Brass);
                    for (int j=0;j<5;j++)
                        Box(Coat.Pulse,dock+X*(s*.104f)-Y*(.091f+j*.024f)-Z*.014f,.018f,.008f,.01f);
                }
                Panel(dock-Y*.257f-Z*.079f,X,Y,.158f,.071f,.09f,.022f,Coat.Iron,Coat.Brass);
                Panel(dock-Y*.247f-Z*.084f,X,Y,.097f,.015f,.012f,.005f,Coat.Gold,Coat.Bronze);
                Panel(P(.805f,.03f,.076f),X,Y,.241f,.681f,.115f,.056f,Coat.Blue,Coat.Silver);
                for (int i=0;i<3;i++)
                {
                    var p = Socket(i);
                    Panel(p+Z*.031f,X,Y,.186f,.178f,.052f,.044f,Coat.Gap,Coat.Bronze);
                    Hoop(p+Z*.026f,16,.038f,.009f,.008f,Coat.Steel);
                    Box(Coat.Pulse,p+Z*.024f,.038f,.006f,.008f);
                }
            }

            public void Scale(int i)
            {
                int sides = i==0 ? 3 : i==1 ? 4 : 6;
                float phase = i==1 ? Mathf.PI/4 : 0;
                var p = i==0 ? -Y*.015f : Vector3.zero;
                float r = i==0 ? .087f : .077f;
                Hoop(p,sides,r,.016f,.036f,i==0 ? Coat.Gold : i==1 ? Coat.Shell : Coat.Rust,phase);
                Hoop(p+Z*.005f,sides,r-.016f,.043f,.027f,Coat.Blue,phase);
                Hoop(p-Z*.004f,6,.019f,.012f,.034f,Coat.Brass);
            }

            public void Escapement()
            {
                Panel(Z*.018f,X,Y,.396f,.534f,.268f,.104f,Coat.Blue,Coat.Silver);
                Panel(Z*.01f,X,Y,.363f,.491f,.035f,.106f,Coat.Gap,Coat.Bronze);
                Hoop(Vector3.zero,48,.181f,.012f,.016f,Coat.Brass);
                Hoop(-Z*.025f,16,.036f,.019f,.04f,Coat.Silver);
                Box(Coat.Pulse,-Z*.018f,.034f,.034f,.05f);
                for(int i=0;i<8;i++)
                {
                    var a = Radial(i*Mathf.PI/4);
                    var b = Vector3.Cross(a,Z);
                    Bar(Coat.Shell,a*.175f-Z*.002f,b*.004f,a*.01f,Z*.004f);
                }
                Panel(Y*.21f-Z*.019f,X,Y,.073f,.054f,.04f,.015f,Coat.Bronze,Coat.Brass);
                Box(Coat.Pulse,Y*.205f-Z*.024f,.013f,.047f,.012f);
                for(int i=-2;i<=2;i++)
                    Panel(P(.028f*i,-.212f,.004f),X,Y,.017f,.026f,.014f,.005f,Coat.Brass,Coat.Bronze);
            }

            public void Wheel(int i)
            {
                float r = .16f-i*.042f;
                var p = -Z*(.011f+.006f*i);
                Hoop(p,40,r,.032f,.036f,Coat.Iron);
                Hoop(p-Z*.002f,40,r,.005f,.008f,Coat.Silver);
                for (int j=1;j<24;j++)
                {
                    var a=Radial(j*Mathf.PI/12);
                    Bar(j%3==0 ? Coat.Brass : Coat.Steel,p+a*(r-.018f)-Z*.002f,
                        Vector3.Cross(a,Z)*.002f,a*(j%3==0 ? .011f : .005f),Z*.003f);
                }
                var tooth = p+Y*(r-.016f);
                Panel(tooth-Z*.017f,X,Y,.036f,.039f,.023f,.01f,Coat.Gold,Coat.Brass);
                Box(Coat.White,tooth-Z*.019f,.007f,.031f,.005f);
            }
        }
    }
}

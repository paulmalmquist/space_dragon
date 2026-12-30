using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Dual of a subdivided icosahedron. Only the edge and fill intensities
    // change at runtime. Only the independent flyer uses the spherical mesh.
    internal sealed class ShieldDome : System.IDisposable
    {
        readonly Mesh mesh;
        readonly Material field;
        readonly ShieldGlow dragon;
        readonly GameObject suit;
        readonly List<Vector3> centres = new List<Vector3>();
        readonly List<int> offsets = new List<int>();
        readonly Vector2[] uv;
        Vector3 impact;
        bool bounced, nearSuit;

        public ShieldDome(Transform parent, Transform model, Camera camera)
        {
            mesh = Build();
            uv = new Vector2[mesh.vertexCount];
            mesh.MarkDynamic();
            field = new Material(Shader.Find("SpaceDragon/Dogfight/Weapon Energy"));
            field.SetFloat("_Flame",0);
            dragon = new ShieldGlow(parent,model,camera);
            suit = Shell(parent,"Maria / flyer cover",Vector3.one*2.35f);
        }

        GameObject Shell(Transform parent,string name,Vector3 scale)
        {
            var shell = new GameObject(name);
            shell.SetActive(false);
            shell.transform.SetParent(parent,false);
            shell.transform.localScale=scale;
            shell.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=shell.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=field;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            return shell;
        }

        public void Hide()
        {
            dragon.Hide();
            if (suit.activeSelf) suit.SetActive(false);
        }

        public void Impact(Vector3 local,bool reflected,bool flyer)
        {
            impact=local.normalized;
            bounced=reflected;
            nearSuit=flyer;
        }

        public void Draw(FlightState flight,ShieldState shield,float pulse,float clock,bool reduced,
            bool cabin,bool cover,Vector3 flyer,bool cockpit)
        {
            if (cabin || (!shield.Augmented && pulse<=0)) { Hide(); return; }
            if (cockpit) dragon.Hide();
            if (suit.activeSelf!=cover) suit.SetActive(cover);

            if (cover) suit.transform.SetPositionAndRotation(flyer,flight.Rotation);
            float boost=Mathf.Clamp01(shield.AugmentLeft*2);
            float wave=reduced ? 0 : Mathf.Sin(clock*3);
            field.SetColor("_Tint",Color.Lerp(new Color(.5f,.24f,1.14f,1),
                new Color(.12f,1,.94f,1),bounced ? pulse : 0));
            if (!cockpit) dragon.Draw(flight,shield,impact,boost,pulse,bounced,reduced,wave);
            if (!cover) return;
            for (int i=0;i<centres.Count;i++)
            {
                var normal=centres[i];
                float facing=Mathf.Abs(normal.z-.28f*normal.y);
                float rim=Mathf.Clamp01(1-facing);
                float distance=1-Vector3.Dot(normal,impact);
                float ring=reduced ? 0 : Mathf.Clamp01(1-5*Mathf.Abs(distance-(1-pulse)*.85f));
                float hit=pulse*Mathf.Max(ring*.55f,Mathf.Clamp01(1-distance*2.4f));
                if (nearSuit && cover) hit=Mathf.Max(hit,pulse*.28f);
                float strength=shield.Health(ShieldState.Direction(normal))>0 ? boost : 0;
                float edge=strength*(.087f+.124f*rim*rim+.009f*wave)+hit*.26f;
                float fill=strength*(.015f+.05f*rim*rim)+.12f*hit;
                float fade=(cover ? .67f : cockpit ? .49f : 1)*(reduced ? .74f : 1);
                int start=offsets[i];
                uv[start].y=fill*fade;
                for (int j=start+1;j<offsets[i+1];j+=2)
                {
                    uv[j].y=fill*fade*1.25f;
                    uv[j+1].y=edge*fade;
                }
            }
            mesh.uv=uv;
        }

        Mesh Build()
        {
            var fans = new List<List<Vector3>>();
            int Point(Vector3 v)
            {
                v.Normalize();
                for (int i=0;i<centres.Count;i++)
                    if ((centres[i]-v).sqrMagnitude<.000001f) return i;
                centres.Add(v);
                fans.Add(new List<Vector3>(6));
                return centres.Count-1;
            }
            void Face(int a,int b,int c,int depth)
            {
                if (depth==0)
                {
                    var p=(centres[a]+centres[b]+centres[c]).normalized;
                    fans[a].Add(p); fans[b].Add(p); fans[c].Add(p);
                    return;
                }
                int d=Point(centres[a]+centres[b]),e=Point(centres[b]+centres[c]),f=Point(centres[c]+centres[a]);
                Face(a,d,f,depth-1); Face(d,b,e,depth-1); Face(f,e,c,depth-1); Face(d,e,f,depth-1);
            }
            const float phi=1.618034f;
            for (int i=-1;i<=1;i+=2)
                for (int j=-1;j<=1;j+=2)
                {
                    Point(new Vector3(0,i,j*phi));
                    Point(new Vector3(i,j*phi,0));
                    Point(new Vector3(j*phi,0,i));
                }
            bool Adjacent(int a,int b) => Vector3.Dot(centres[a],centres[b])>.4f;
            for (int i=0;i<12;i++)
                for (int j=i+1;j<12;j++)
                    for (int k=j+1;k<12;k++)
                        if (Adjacent(i,j) && Adjacent(j,k) && Adjacent(k,i)) Face(i,j,k,2);
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            void Triangle(int a,int b,int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
            for (int i=0;i<centres.Count;i++)
            {
                var n=centres[i];
                var x=Vector3.Cross(n,Mathf.Abs(n.y)>.95f ? Vector3.right : Vector3.up).normalized;
                var y=Vector3.Cross(n,x);
                float Angle(Vector3 v) => Mathf.Atan2(Vector3.Dot(y,v),Vector3.Dot(x,v));
                var fan=fans[i];
                fan.Sort((a,b)=>Angle(a).CompareTo(Angle(b)));
                int start=vertices.Count;
                offsets.Add(start);
                vertices.Add(n);
                for (int j=0;j<fan.Count;j++)
                {
                    int a=vertices.Count,b=start+1+2*((j+1)%fan.Count);
                    vertices.Add(Vector3.Lerp(n,fan[j],.85f).normalized);
                    vertices.Add(Vector3.Lerp(n,fan[j],.974f).normalized);
                    Triangle(start,a,b); Triangle(a,a+1,b); Triangle(b,a+1,b+1);
                }
            }
            offsets.Add(vertices.Count);
            return new Mesh { name="Maria / field cells", vertices=vertices.ToArray(), triangles=indices.ToArray() };
        }

        public void Dispose()
        {
            dragon.Dispose(); Object.Destroy(suit);
            Object.Destroy(field); Object.Destroy(mesh);
        }
    }
}

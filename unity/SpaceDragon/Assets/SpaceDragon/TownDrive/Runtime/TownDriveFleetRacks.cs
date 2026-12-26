using System;
using System.Collections.Generic;
using UnityEngine;
using Fit = SpaceDragon.TownDrive.Runtime.TownDriveFleet.Fitting;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>One shared mesh per fitment, one material for all of them.
    /// Dimensions reference the imported NPC templates in local metres, +Z forward.
    /// The fittings stay inside each body's plan view and have no physics components.</summary>
    internal sealed class TownDriveFleetRacks : IDisposable
    {
        private readonly Dictionary<(Fit, bool), Mesh> parts = new();
        private Material finish;
        private Texture2D atlas;
        private bool initialized;

        public Renderer Attach(Transform body, Fit fitting, bool revisedSuv = false)
        {
            if (fitting == Fit.Stock) return null;
            if (!initialized)
            {
                initialized = true;
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader != null && shader.isSupported)
                {
                    atlas = new Texture2D(Swatches.Length, 1, TextureFormat.RGBA32, false)
                    {
                        name = "Traffic · rack finishes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                    };
                    atlas.SetPixels32(Swatches);
                    atlas.Apply(false, true);
                    finish = new Material(shader) { name = "Traffic · roof hardware" };
                    finish.SetTexture("_BaseMap", atlas);
                    finish.SetFloat("_Smoothness", .37f);
                }
            }
            if (finish == null) return null;
            if (!parts.TryGetValue((fitting, revisedSuv), out var mesh))
            {
                mesh = new Builder().Build(fitting, revisedSuv);
                parts.Add((fitting, revisedSuv), mesh);
            }
            var child = new GameObject("Traffic." + fitting) { layer = body.gameObject.layer };
            child.transform.SetParent(body, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            return renderer;
        }

        public void Dispose()
        {
            foreach (var mesh in parts.Values) Object.Destroy(mesh);
            parts.Clear();
            if (finish != null) Object.Destroy(finish);
            if (atlas != null) Object.Destroy(atlas);
        }

        private const int Rubber = 0, Metal = 1, Orange = 2, Cream = 3, Foam = 4, Teal = 5, Strap = 6, Shell = 7;
        private static readonly Color32[] Swatches =
        {
            new Color32(29,34,40,255), new Color32(169,177,181,255),
            new Color32(224,102,27,255), new Color32(242,231,206,255),
            new Color32(55,66,72,255), new Color32(48,164,164,255),
            new Color32(236,184,47,255), new Color32(74,90,107,255)
        };

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            public Mesh Build(Fit type, bool revisedSuv)
            {
                if (type == Fit.SedanLip)
                {
                    // Short uprights land on the trunk without masking the third brake light.
                    for (int s = -1; s <= 1; s += 2)
                        Box(Rubber, s*.47f,.947f,-2.08f,.055f,.13f,.145f);
                    Box(Foam, 0,1.022f,-2.09f,1.53f,.046f,.157f);
                    Box(Rubber, 0,1.046f,-2.16f,1.53f,.03f,.026f);
                }
                else
                {
                    bool van = type == Fit.VanLadder || type == Fit.VanRails || type == Fit.VanBox;
                    float top = van ? 2.151f : 1.951f;
                    float span = van ? .81f : .61f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float z = -.55f + s * span;
                        float x = van ? .755f : .665f;
                        Box(Metal, 0,top-.028f,z,x*2+.24f,.056f,.075f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            // The revised SUV's far roof drops to 1.783 m at a rear foot.
                            // Extend only the rubber pad down 10 mm. Bar height is unchanged.
                            float extra = revisedSuv ? .01f : 0;
                            Box(Rubber, side*x,top-.102f-extra*.5f,z,.094f,.127f+extra,.14f);
                            Box(Rubber, side*(x+.105f),top-.027f,z,.055f,.067f,.09f);
                        }
                    }
                    if (type == Fit.VanLadder) Contractor(top, span);
                    if (type == Fit.SuvBoard) Board(top, span);
                    if (type == Fit.VanBox || type == Fit.SuvBox) TravelBox(top);
                }
                var mesh = new Mesh { name = "Traffic." + type };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }

            private void Contractor(float top, float span)
            {
                // Fiberglass extension ladder, telescoping section and steel conduit carrier.
                for (int section = 0; section < 2; section++)
                {
                    float center = -.22f - .17f*section, y = top + .047f + section*.093f;
                    float length = 3.59f - section*.41f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = -.32f + side*(.258f-.047f*section);
                        Box(Orange, x,y,center,.05f,.092f,length);
                        for (int end = -1; end <= 1; end += 2)
                            Box(Rubber, x,y,center + end*length*.5f,.067f,.108f,.078f);
                    }
                    for (float z = -.5f*length+.18f; z < length*.5f; z += .30f)
                        Box(Metal, -.32f,y,z+center,.49f-.094f*section,.035f,.04f);
                }
                Tube(Metal, .39f,top+.088f,-2.03f,1.56f,.087f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = -.55f + span*s;
                    Tie(-.32f,top,z,.295f,.192f,Strap);
                    Tube(Rubber,.39f,top+.088f,z-.033f,z+.033f,.1f);
                }
                Tube(Foam,.39f,top+.088f,-2.06f,-1.965f,.099f);
                Tube(Foam,.39f,top+.088f,1.49f,1.59f,.099f);
            }

            private void Board(float top, float span)
            {
                // Deck down, upturned nose, fin on the tail. Straps wrap the padded bars.
                float y = top+.105f;
                Hull(y,Teal,Cream,new[] {
                    (-1.98f,.071f,.021f,.06f),(-1.8f,.22f,.052f,.018f),
                    (-1.16f,.352f,.07f,0f),(.16f,.364f,.07f,0f),
                    (.84f,.318f,.06f,.012f),(1.33f,.188f,.049f,.065f),(1.60f,.022f,.018f,.126f)
                });
                Box(Teal,0,y+.083f,-1.55f,.026f,.14f,.15f);
                Box(Teal,0,y+.172f,-1.6f,.025f,.077f,.086f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = -.55f + span*s;
                    Box(Foam, 0,top+.018f,z,.87f,.04f,.11f);
                    Tie(0,top,z,.37f,.18f,Rubber);
                }
            }

            private void TravelBox(float top)
            {
                float y = top+.124f;
                Hull(y, Shell, Rubber, new[] {
                    (-1.71f,.27f,.046f,.016f),(-1.59f,.42f,.157f,.073f),
                    (-1.25f,.498f,.212f,.089f),(-.56f,.503f,.219f,.094f),
                    (.18f,.475f,.184f,.066f),(.46f,.394f,.12f,.045f),(.69f,.19f,.035f,.04f)
                });
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(Foam, s*.265f,top+.027f,-.55f,.085f,.063f,1.75f);
                    Box(Metal, s*.501f,y+.09f,-.65f,.016f,.036f,.093f);
                }
            }

            private void Tie(float x, float y, float z, float halfWidth, float height, int color)
            {
                Box(color,x,y+height,z,2*halfWidth+.022f,.018f,.052f);
                for (int s = -1; s <= 1; s += 2)
                    Box(color,x+s*halfWidth,y+height*.5f,z,.019f,height+.008f,.052f);
            }

            // Loft closed profiles toward +Z. Duplicate faces along color seams for exact palette sampling.
            private void Hull(float y, int lid, int baseColor, (float z, float width, float height, float lift)[] sections)
            {
                var last = new Vector3[12];
                var ring = new Vector3[12];
                for (int j = 0; j < sections.Length; j++)
                {
                    var section = sections[j];
                    var center = new Vector3(0,y+section.lift,section.z);
                    for (int k = 0; k < ring.Length; k++)
                    {
                        float angle = k*2*Mathf.PI / ring.Length;
                        ring[k] = center + new Vector3(Mathf.Cos(angle)*section.width,Mathf.Sin(angle)*section.height,0);
                    }
                    for (int k = 0; k < ring.Length; k++)
                    {
                        int next = (k+1)%ring.Length;
                        int c = k < ring.Length/2 ? lid : baseColor;
                        if (j == 0) Triangle(c,center,ring[next],ring[k]);
                        else Quad(c,last[k],last[next],ring[next],ring[k]);
                        if (j == sections.Length-1) Triangle(c,center,ring[k],ring[next]);
                    }
                    var swap = last; last = ring; ring = swap;
                }
            }

            private void Tube(int color, float x, float y, float from, float to, float radius)
            {
                var start = new Vector3(x,y,from);
                var end = new Vector3(x,y,to);
                Vector3 Rim(int k) => new Vector3(Mathf.Cos(k * Mathf.PI/4),Mathf.Sin(k * Mathf.PI/4),0)*radius;
                for (int k = 0; k < 8; k++)
                {
                    var a = Rim(k);
                    var b = Rim((k+1)%8);
                    Quad(color,start+a,start+b,end+b,end+a);
                    Triangle(color,start,start+b,start+a);
                    Triangle(color,end,end+a,end+b);
                }
            }

            private void Box(int color, float x, float y, float z, float sx, float sy, float sz)
            {
                var center = new Vector3(x,y,z);
                var u = Vector3.right*(sx*.5f);
                var v = Vector3.up*(sy*.5f);
                var w = Vector3.forward*(sz*.5f);
                void Face(Vector3 p, Vector3 a, Vector3 b) => Quad(color,p-a-b,p+a-b,p+a+b,p-a+b);
                Face(center+w,u,v); Face(center-w,v,u);
                Face(center+u,v,w); Face(center-u,w,v);
                Face(center+v,w,u); Face(center-v,u,w);
            }

            private void Triangle(int c, Vector3 a, Vector3 b, Vector3 d)
            {
                int i = vertices.Count;
                var uv = new Vector2((c+.5f)/Swatches.Length,.5f);
                vertices.Add(a); vertices.Add(b); vertices.Add(d);
                uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            }

            private void Quad(int c, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
            {
                Triangle(c,a,b,d);
                Triangle(c,a,d,e);
            }
        }
    }
}

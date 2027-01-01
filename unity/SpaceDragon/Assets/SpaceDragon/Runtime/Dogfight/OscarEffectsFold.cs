using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        sealed partial class OscarOptics
        {
            // Two draws beyond the windscreen. One turbulent sheet is bent
            // by a travelling lens, the other carries the glancing starlight.
            // No readback, screen grab, camera cut or post-process change.
            const int WarpX = 48, WarpY = 28, Trails = 344;
            Mesh lens, starTrails;
            Transform veilSpace, traces;
            Material wake, needles;
            readonly Vector2[] refraction = new Vector2[(WarpX+1)*(WarpY+1)];
            readonly Vector3[] beam = new Vector3[Trails*4];
            readonly Vector4[] star = new Vector4[Trails];

            void InitFold()
            {
                veilSpace = Node("Oscar / folding light",eye);
                var points = new Vector3[refraction.Length];
                var faces = new List<int>();
                for(int y=0;y<=WarpY;++y) for(int x=0;x<=WarpX;++x)
                {
                    int j = y*(WarpX+1)+x;
                    points[j] = new Vector3(2*x/(float)WarpX-1,2*y/(float)WarpY-1,1);
                    if (x == WarpX || y == WarpY) continue;
                    faces.Add(j); faces.Add(j+1); faces.Add(j+WarpX+1);
                    faces.Add(j+1); faces.Add(j+WarpX+2); faces.Add(j+WarpX+1);
                }
                lens = Own(new Mesh {name="Wavefront"});
                lens.MarkDynamic();
                lens.vertices = points; lens.uv = refraction; lens.SetTriangles(faces,0);
                wake = Paint("Warped sky",Color.white,Aurora(),3005);
                Part("Fold horizon",veilSpace,lens,wake);

                faces.Clear();
                var atlas = new Vector2[beam.Length];
                var random = new System.Random(3307);
                float Sample() => (float)random.NextDouble();
                for (int i=0;i<Trails;++i)
                {
                    float angle = Sample()*2*Mathf.PI;
                    star[i] = new Vector4(Mathf.Cos(angle),Mathf.Sin(angle),Sample(),Sample());
                    int t = i*4;
                    // A few strong amber threads run through mostly blue ice.
                    float stripe = i%7 == 0 ? .5f : 0;
                    atlas[t] = new Vector2(.01f,stripe);
                    atlas[t+1] = new Vector2(.99f,stripe);
                    atlas[t+2] = new Vector2(.99f,stripe+.5f);
                    atlas[t+3] = new Vector2(.01f,stripe+.5f);
                    Quad(faces,t);
                }
                starTrails = Own(new Mesh {name="Differential starlight"});
                starTrails.MarkDynamic(); starTrails.vertices = beam; starTrails.uv = atlas;
                starTrails.SetTriangles(faces,0,false);
                starTrails.bounds = new Bounds(Vector3.forward,new Vector3(6,6,.2f));
                needles = Paint("Trailing rays",Color.white,TrailMap(),3006,true);
                traces = Part("Acceleration",veilSpace,starTrails,needles).transform;
                Show(veilSpace,false);
            }

            Texture2D Aurora()
            {
                // Two interlaced banks of cloud. The long top edge catches
                // fire before the more deeply folded cyan underside.
                const int width = 256, height = 128;
                var data = new Color32[width*height];
                for(int y=0;y<height;++y) for(int x=0;x<width;++x)
                {
                    float u = x/(float)width, v = y/(float)height;
                    float a = Mathf.PerlinNoise(12+u*6,9+v*8);
                    float b = Mathf.PerlinNoise(10+u*17+a,14+v*28+a*2.6f);
                    float c = Mathf.PerlinNoise(19+u*48+b,11+v*83+2*b);
                    float dusk = .24f*a+.48f*b+.28f*c;
                    float line = v-.435f-.41f*(u-.5f)-.094f*Mathf.Sin(u*12+2*a);
                    float amber = Mathf.Abs(line-.19f+.072f*(dusk-.5f));
                    float blue = Mathf.Abs(line+.067f+.125f*(dusk-.5f));
                    float mist = .65f*Mathf.Exp(-12*blue)+.27f*Mathf.Exp(-26*amber);
                    float wind = Mathf.Exp(-56*blue)+.51f*Mathf.Exp(-33*(blue+.027f));
                    float rim = Mathf.Exp(-91*amber)+.16f*Mathf.Exp(-13*amber);
                    var color = new Color(.004f,.009f,.027f);
                    color += new Color(.12f,.087f,.48f)*mist*dusk;
                    color += new Color(.053f,.80f,1)*wind*dusk;
                    color += new Color(1,.45f,.109f)*rim*(.33f+dusk);
                    color += new Color(.008f,.056f,.16f)*Ease(.30f,.82f,dusk);
                    color.a = 1;
                    data[y*width+x] = color;
                }
                var map = Texture("Auroral fold",width,height,data);
                map.wrapMode = TextureWrapMode.Clamp;
                return map;
            }

            Texture2D TrailMap()
            {
                const int width = 64, height = 16;
                var pixels = new Color32[width*height*2];
                for (int i=0;i<pixels.Length;++i)
                {
                    float u = (i%width+.5f)/width;
                    float d = Mathf.Abs(((i/width)%height+.5f)/height*2-1);
                    float core = Mathf.Exp(-d*d*17);
                    var color = i<width*height ? new Color(.14f,.57f,1) : new Color(1,.52f,.11f);
                    color = Color.Lerp(color,Color.white,core*u*.82f);
                    color.a = (.11f*(1-d)+.89f*core)*u*Ease(1,.9f,u);
                    pixels[i] = color;
                }
                return Texture("Spectrum",width,2*height,pixels,false);
            }

            void DrawFold(float charge,float transit,float reveal,float drive,float veil,bool reduced)
            {
                bool speed = !reduced && drive > .15f;
                bool lit = !game.CabinActive && (veil > 0 || speed);
                Show(veilSpace,lit);
                if (!lit) return;
                Show(traces,speed);
                // The frame only sizes a distant surface. Both chase and
                // cockpit poses still come from the real flight controller.
                float far = game.InstrumentsVisible ? 16 : 105;
                float half = 1.002f*far*Mathf.Tan(game.gameCamera.fieldOfView*Mathf.Deg2Rad*.5f);
                veilSpace.localScale = new Vector3(half*game.gameCamera.aspect,half,far);
                float fire = reduced ? 0 : Ease(0,.14f,transit)*(1-Ease(.72f,1,transit));
                float glide = reduced ? 0 : transit+.10f*reveal;
                if (veil > 0)
                {
                    float scale = reduced ? .61f : .8f+.33f*fire;
                    wake.SetColor("_BaseColor",new Color(scale,scale,scale,veil));
                    for(int j=0;j<refraction.Length;++j)
                    {
                        float x = (j%(WarpX+1))/(float)WarpX-.5f;
                        float y = (j/(WarpX+1))/(float)WarpY-.5f;
                        float bend = x*x+y*y;
                        // A compression wave leaves the centre at ignition,
                        // followed by a slow, opposing shear of the two edges.
                        float roll = 15*bend-22*glide;
                        float lensing = fire*(.033f*Mathf.Sin(roll)+.25f*bend);
                        float u = .49f+.18f*(.5f-glide)+x*(.69f-lensing);
                        float v = .5f+y*(.71f-lensing)+fire*(x*.13f*Mathf.Sin(11*glide)
                            +.037f*Mathf.Sin(6*x+9*glide+3*bend));
                        refraction[j] = new Vector2(u,v);
                    }
                    lens.SetUVs(0,refraction);
                }
                else wake.SetColor("_BaseColor",Color.clear);
                if (!speed) return;
                float momentum = Ease(.15f,.99f,drive);
                float phase = .31f*charge*charge*charge+3.35f*transit+.98f*reveal*(2-reveal);
                needles.SetColor("_BaseColor",new Color(1.76f,1.76f,1.76f,momentum*.84f));
                for(int i=0;i<Trails;++i)
                {
                    Vector4 s = star[i];
                    float t = Mathf.Repeat(s.z+phase*(.72f+.67f*s.w),1);
                    float radial = .045f+1.19f*t*t;
                    float width = (.00057f+.0027f*s.w*s.w)*Ease(0,.23f,t)*(1-Ease(.89f,1,t));
                    float length = .004f+momentum*(.048f+.32f*fire)*t*(.37f+.88f*s.w);
                    // The leading edge reaches the caustic before the tail.
                    // Sweep the apparent direction as rays pass each bank.
                    float shear = fire*.16f*Mathf.Sin(s.y*2.4f+glide*9+radial*2);
                    var direction = new Vector3(s.x-shear*s.y,s.y+shear*s.x,0);
                    var across = new Vector3(-direction.y,direction.x,0);
                    var end = direction*radial+Vector3.forward*.98f;
                    var start = end-length*(direction+across*(shear*.9f));
                    var span = width*across;
                    int k = i*4;
                    beam[k] = start-span; beam[k+1] = end-span;
                    beam[k+2] = end+span; beam[k+3] = start+span;
                }
                starTrails.SetVertices(beam);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Seat instruments are small repeaters. They do not grant repairs,
    // activate the shield or claim a lock independently of game state.
    internal sealed class CrewDisplay : System.IDisposable
    {
        const int Width=256, Height=100;
        readonly Color32[] cells=new Color32[Width*Height];
        readonly Texture2D image;
        readonly Mesh glass;
        readonly Material ink;
        readonly GameObject panel;
        readonly CrewConsole console;
        readonly Color32 accent, white=new Color32(204,246,255,255);
        int tick=-1;

        public CrewDisplay(Transform parent,CrewPost post)
        {
            console=post.Console;
            accent=console==CrewConsole.Pilot ? new Color32(61,192,247,255) : console==CrewConsole.Scanner ? new Color32(66,255,199,255)
                : console==CrewConsole.Propulsion ? new Color32(255,177,69,255) : new Color32(143,169,255,255);
            image=new Texture2D(Width,Height,TextureFormat.RGBA32,false) { name=post.Id+" / telemetry",wrapMode=TextureWrapMode.Clamp };
            ink=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ink.SetColor("_BaseColor",Color.black);
            ink.EnableKeyword("_EMISSION");
            ink.SetTexture("_EmissionMap",image);
            ink.SetColor("_EmissionColor",Color.white*1.6f);
            ink.SetFloat("_Smoothness",.21f);
            panel=new GameObject(post.Id+" / station glass") { layer=parent.gameObject.layer };
            var tr=panel.transform;
            tr.SetParent(parent,false);
            tr.localPosition=post.Centre;
            tr.localRotation=Quaternion.LookRotation(post.Slope,post.Normal);
            tr.localScale=Vector3.one*post.Scale;
            Vector3 x=Vector3.right*.251f,z=Vector3.forward*.097f;
            glass=new Mesh {
                name="Inlaid glass",
                vertices=new[]{-x-z,-x+z,x+z,x-z},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},
                triangles=new[]{0,1,2,2,3,0}
            };
            glass.RecalculateNormals();
            panel.AddComponent<MeshFilter>().sharedMesh=glass;
            var renderer=panel.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        void Mark(int x,int y,int w,int h,Color32 color)
        {
            for (int j=0;j<h;j++)
                for (int i=0;i<w;i++) cells[(j+y)*Width+x+i]=color;
        }

        void Ring(int radius,int count)
        {
            for (int i=0;i<count;i++)
            {
                float a=2*Mathf.PI*i/count;
                Mark(127+Mathf.RoundToInt(Mathf.Cos(a)*radius),49+Mathf.RoundToInt(Mathf.Sin(a)*radius),2,2,accent);
            }
        }

        public void Tick(float time,CrewStroke left,CrewStroke right,float health)
        {
            int now=Mathf.FloorToInt(time*16);
            if (now==tick) return;
            tick=now;
            Color32 dark=new Color32(5,18,32,255), dim=new Color32(31,75,96,255);
            for (int i=0;i<cells.Length;i++) cells[i]=dark;
            for (int i=0;i<2;i++)
            {
                CrewStroke hand=i==0 ? left : right;
                for (int j=0;j<6;j++)
                {
                    int x=128+(i==0 ? -1 : 1)*(58+j%2*42), y=50+(j/2-1)*31;
                    bool on=hand.Pressure>.7f && Mathf.Abs(y-50-hand.Key.y*512)<9 && Mathf.Abs(x-128-hand.Key.x*512)<10;
                    Mark(x-18,y-13,36,26,on ? accent : dim);
                    if (!on) Mark(x-17,y-12,34,24,dark);
                    Mark(x-9,y-3,18,3,on ? dark : accent);
                    Mark(x-9,y+3,7+j*2,2,on ? dark : white);
                }
            }
            Mark(98,6,60,3,dim);
            Mark(98,6,Mathf.RoundToInt(60*Mathf.Clamp01(health/100)),3,health<35 ? new Color32(255,66,31,255) : accent);
            if (console==CrewConsole.Propulsion)
            {
                for (int i=0;i<9;i++)
                {
                    int h=(int)(34+16*Mathf.Sin(time*2+i*.84f));
                    Mark(102+i*6,23,4,h,accent);
                    Mark(102+i*6,25+h,4,2,white);
                }
            }
            else
            {
                Ring(28,48);
                if (console==CrewConsole.Scanner)
                {
                    Ring(16,27);
                    for (int i=3;i<27;i++)
                        Mark(127+(int)(i*Mathf.Cos(time*1.8f)),49+(int)(i*Mathf.Sin(time*1.8f)),2,2,white);
                }
                else
                {
                    int dy=(int)(Mathf.Sin(time*1.4f)*6);
                    Mark(105,49+dy,46,2,accent);
                    Mark(126,37,4,26,white);
                    if (console==CrewConsole.Weapons) Ring(12,30);
                }
            }
            image.SetPixels32(cells);
            image.Apply(false,false);
        }

        public void Dispose()
        {
            Object.Destroy(panel);
            Object.Destroy(ink);
            Object.Destroy(image);
            Object.Destroy(glass);
        }
    }
}

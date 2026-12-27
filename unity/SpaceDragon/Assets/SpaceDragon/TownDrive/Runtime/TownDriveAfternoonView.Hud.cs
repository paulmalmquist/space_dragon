using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class TownDriveAfternoonView
    {
        readonly Texture2D[] icons = new Texture2D[5];
        Texture2D dot;

        // The same silhouettes appear on the roadside picture signs.
        int Icon(int i, float x, float y)
        {
            bool Box(float cx, float cy, float w, float h) => Mathf.Abs(x-cx) < w && Mathf.Abs(y-cy) < h;
            bool Round(float cx, float cy, float r) => (x-cx)*(x-cx)+(y-cy)*(y-cy) <= r*r;
            if (i == 0)
            {
                if (Round(-15,16,10) || Round(2,17,11)) return 0xAC313A;
                if (Mathf.Abs(x-14-y*.21f)<5 && y>8 && y<34) return Gold;
                if (Box(0,-6,26,16)) return Cream;
                if (Box(0,-3,26,3) || Box(0,-15,26,3)) return Gold;
                if (Round(-15,-27,6) || Round(15,-27,6)) return Ink;
            }
            else if (i == 1)
            {
                if (Box(0,-3,24,5) || (y<0 && y>-29 && Mathf.Abs(x)<21+y*.15f)) return Gold;
                if (Box(0,11,2,14)) return Ink;
                if (Round(20,8,20) && Round(8,24,20)) return Cream;
                if (Round(-20,10,20) && Round(-8,28,20)) return 0xBCF678;
            }
            else if (i == 2 || i == 3)
            {
                int n = i == 2 ? 2 : 1;
                if (n == 1 && (Box(0,18,16,15) || Box(0,-6,21,20))) return Cream;
                for (int k=0; k<n; ++k)
                {
                    float dx = n==1 ? 0 : k==0 ? -17 : 17;
                    if (Box(dx,-12,10,5)) return Gold;
                    if (Box(dx,5,7,2)) return Ink;
                    if (Round(dx,10,14) || Box(dx,-6,14,18) || Box(dx,23,6,5)) return Cream;
                }
            }
            else
            {
                if (Box(0,-16,7,12)) return Gold;
                if (Box(0,-9,23,19)) return Cream;
                if (y>6 && y<35-Mathf.Abs(x)*.86f) return 0xEF7953;
            }
            return colors[i];
        }

        void MakeIcons()
        {
            const int width = 128;
            var pixels = new Color32[width*width];
            for (int i=0; i<=icons.Length; ++i)
            {
                var image = new Texture2D(width,width,TextureFormat.RGBA32,true) { wrapMode = TextureWrapMode.Clamp };
                if (i == icons.Length) dot = image;
                else icons[i] = image;
                for (int j=0; j<pixels.Length; ++j)
                {
                    float x = (j%width-63.5f)*.75f, y = (j/width-63.5f)*.75f;
                    float r = Mathf.Sqrt(x*x+y*y);
                    var c = i == icons.Length ? Color.white : Tint(Icon(i,x,y));
                    c.a = Mathf.Clamp01(47-r);
                    pixels[j] = c;
                }
                image.SetPixels32(pixels);
                image.Apply(true,true);
            }
        }

        void Block(float cx,float cy,float width,float height, int color, float alpha=1, Texture texture=null)
        {
            var tint = Tint(color);
            tint.a = alpha;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(cx-width*.5f, cy-height*.5f, width, height), texture ? texture : Texture2D.whiteTexture);
        }

        void Disc(float x,float y,float size,int color,float alpha=1) => Block(x,y,size,size,color,alpha,dot);

        void Pill(float x,float y,float width,float height,int color,float alpha=1)
        {
            float half = (width-height)*.5f;
            Block(x,y,width-height,height,color,alpha);
            Disc(x-half,y,height*1.031f,color,alpha);
            Disc(x+half,y,height*1.031f,color,alpha);
        }

        public void Draw(TownDriveSession session)
        {
            var run = session.Afternoon;
            var oldColor = GUI.color;
            var oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float width = Screen.width / scale, height = Screen.height / scale;
            int icon = run.Phase == AfternoonPhase.Loading || run.Phase == AfternoonPhase.Boarding ||
                run.Phase == AfternoonPhase.Buckling || run.Phase == AfternoonPhase.Reaction ? run.ParkedAt : run.Stop;
            Pill(133,64,214,80,Ink);
            Disc(68,64,73,Cream);
            Block(68,64,67,67,0xFFFFFF,1,icons[icon]);
            for (int i=0; i<icons.Length; ++i)
            {
                float x = 128+i*22;
                Disc(x,64,i == icon ? 21 : 11,i == icon ? Cream : i<icon ? 0x64EDBB : 0x618094);
                if (i == icon) Disc(x,64,13,colors[i]);
            }
            if (run.AtCourt || run.WaitingForTraffic)
            {
                Disc(width*.5f,height-96,72,Ink);
                Disc(width*.5f,height-96,56,0xED594B);
                Pill(width*.5f,height-96,34,9,Cream);
            }
            if (run.Phase == AfternoonPhase.Buckling || run.Phase == AfternoonPhase.Reaction)
                DrawBuckle(run, width*.5f, height-116);
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        void DrawBuckle(DriveAfternoon run, float x, float y)
        {
            var buckle = run.Belt;
            bool locked = buckle.state == BeltState.Latched;
            float slide = locked ? 0 : (float)(buckle.Tongue-.5)*370;
            bool glowing = locked || Mathf.Abs(slide) <= 370*buckle.HalfWindow;
            float drop = locked ? Mathf.SmoothStep(0,34,(float)run.Seconds*8) : 0;
            int light = glowing ? 0x9FFFA1 : Gold;
            Pill(x,y,518,164,Ink);
            Pill(x,y-16,418,7,0x607685);
            Pill(x,y-16,Mathf.Max(7,(float)buckle.HalfWindow*740),7,light);
            if (glowing)
                for (int i=0; i<4; ++i) Disc(x,y+26,86+i*16,light,.14f);
            // Webbing and brushed-steel tongue travel as a single piece.
            Block(x+slide,y-59+drop,44,45,0x35495D);
            Block(x+slide,y-59+drop,35,45,0x526679);
            Block(x+slide,y-27+drop,57,31,0xAEC7D2);
            Block(x+slide,y-32+drop,42,10,Ink);
            Block(x+slide,y+drop,25,34,0xE7F3FF);
            Block(x+slide,y+3+drop,12,12,Ink);
            Block(x,y+45,86,59,light);
            Block(x,y+46,77,49,0x384D59);
            Block(x,y+30,50,7,0x071E2D);
            Block(x,y+52,58,20,locked ? 0x58CA8D : 0xF36652);
            for (int i=-1; i<=1; ++i) Block(x+i*13,y+52,3,11,Cream,.56f);
            Disc(x-212,y+27,29,shirts[run.Rider]);
        }
    }
}

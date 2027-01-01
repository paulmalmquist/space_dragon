using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class SidewalkTown
    {
        // c2 dimensions are in the source house frame. The plinth rises 16 cm
        // above the lot origin. Negative Z is the street, negative X the west wall.
        void HouseDetails(Transform frame,Vector3 lotScale)
        {
            var item=Node("C2 casing and plaster",frame,Vector3.up*.16f,0,
                new Vector3(lotScale.x,1,lotScale.z));
            var wall=Surface("Painted render",0xe1d2b9,.14f);
            var finish=Keep(new Texture2D(512,256,TextureFormat.RGBA32,true,false){
                wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=4});
            var pixels=new Color32[512*256];
            var rng=new System.Random(7301);
            for(int y=0;y<256;y++)
                for(int x=0;x<512;x++)
                {
                    float h=(y+.5f)/256;
                    float grain=(float)rng.NextDouble();
                    float patch=Mathf.PerlinNoise(.032f*x,.041f*y);
                    float wet=Mathf.Clamp01(1-h/(.046f+.121f*patch+.022f*grain));
                    float tone=.944f+.06f*grain-.063f*patch-wet*(.22f+.21f*grain);
                    if(h<.168f)tone*=.91f;
                    tone*=1-.14f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.85f,1,h));
                    pixels[y*512+x]=new Color(tone,tone-.015f*wet,tone-.057f*wet);
                }
            finish.SetPixels32(pixels);
            finish.Apply(true,true);
            wall.SetTexture("_BaseMap",finish);
            var cream=Surface("Ivory paint",0xede6d8,.29f);
            var bronze=Surface("Window seal",0x514d43,.36f);
            var verts=new List<Vector3>();
            var uv=new List<Vector2>();
            var ix=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            var X=Vector3.right; var Y=Vector3.up; var Z=Vector3.forward;
            void Face(int slot,Vector3 c,Vector3 a,Vector3 b)
            {
                int i=verts.Count;
                verts.Add(c-a-b);verts.Add(c+a-b);verts.Add(c+a+b);verts.Add(c-a+b);
                for(int j=0;j<4;j++)
                {
                    Vector3 p=verts[j+i];
                    uv.Add(slot==0?new Vector2((p.x+p.z)/6.6f,(p.y+.25f)/3.4f):
                        new Vector2(j==1||j==2?1:0,j>=2?1:0));
                }
                ix[slot].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            void Box(int slot,float x,float y,float front,float w,float h,float d)
            {
                var c=new Vector3(x,y,-front);
                var a=X*(w*.5f);var b=Y*(h*.5f);var e=Z*(d*.5f);
                Face(slot,c+a,b,e);Face(slot,c-a,e,b);
                Face(slot,c+b,e,a);Face(slot,c-b,a,e);
                Face(slot,c+e,a,b);Face(slot,c-e,b,a);
            }
            // Preserve the existing back window, front door, shutter and glass openings.
            void Side(float a,float b,float low,float top,float depth)
                => Face(0,new Vector3(-depth,(top+low)*.5f,-(a+b)*.5f),Z*((b-a)*.5f),Y*((top-low)*.5f));
            void Front(float a,float b,float low,float top)
                => Face(0,new Vector3((a+b)*.5f,(top+low)*.5f,-4.236f),-X*((b-a)*.5f),Y*((top-low)*.5f));
            Side(-6.125f,-4.038f,-.25f,3,7.836f);
            Side(-4.038f,-3.038f,-.25f,1.05f,7.836f);
            Side(-4.038f,-3.038f,2.55f,3,7.836f);
            Side(-3.038f,1.32f,-.25f,3,7.836f);
            Side(1.32f,1.72f,-.25f,3,7.895f);
            Side(1.72f,3.48f,-.25f,1.21f,7.895f);
            Side(1.72f,3.48f,2.55f,3,7.895f);
            Side(3.48f,4.236f,-.25f,3,7.895f);
            Box(1,-7.87f,1.37f,1.32f,.095f,3.22f,.071f);
            Front(-7.895f,-5.064f,-.25f,3);
            Front(-5.064f,-4.014f,2.5f,3);
            Front(-4.014f,-2.289f,-.25f,3);
            Front(-2.289f,-.488f,-.25f,1.05f);
            Front(-2.289f,-.488f,2.55f,3);
            Front(-.488f,.875f,-.25f,3);
            // Twin sashes, jamb returns, glazing beads and a projecting drip sill.
            for(int i=0;i<2;i++)
            {
                float f=2.16f+.88f*i;
                Face(3,new Vector3(-7.839f,1.88f,-f),Z*.444f,Y*.68f);
                for(int j=0;j<5;j++)Box(1,-7.853f,2.499f-j*.045f,f,.018f,.025f,.85f);
                Box(2,-7.859f,1.88f,f,.028f,.065f,.88f);
                Box(1,-7.883f,1.88f,f,.037f,.042f,.88f);
                Box(1,-7.865f,1.88f,f,.023f,1.32f,.023f);
            }
            for(int i=0;i<=2;i++)
            {
                float f=1.72f+i*.88f;
                Box(2,-7.862f,1.88f,f,.056f,1.36f,.105f);
                Box(1,-7.892f,1.88f,f,.129f,1.39f,i==1?.061f:.092f);
            }
            Box(1,-7.915f,2.575f,2.6f,.18f,.109f,1.994f);
            Box(1,-7.944f,1.204f,2.6f,.23f,.093f,2.038f);
            Box(1,-7.934f,1.129f,2.6f,.118f,.066f,1.862f);
            // Porch casing, sill and stepped aluminum return down the west eave.
            for(int i=0;i<2;i++)
                Box(1,-5.118f+i*1.158f,1.36f,4.27f,.113f,2.32f,.112f);
            Box(1,-4.539f,2.557f,4.284f,1.378f,.117f,.16f);
            Box(1,-1.389f,1.005f,4.284f,2.074f,.093f,.199f);
            Box(1,-6.534f,.324f,4.26f,2.7f,.042f,.061f);
            Box(1,-7.91f,.324f,2.76f,.057f,.042f,2.91f);
            Box(1,-8.358f,3.107f,-.91f,.112f,.068f,11.43f);
            Box(2,-8.355f,3.053f,-.91f,.077f,.029f,11.43f);
            Box(1,-8.349f,2.98f,-.91f,.072f,.12f,11.43f);
            Box(1,-8.345f,2.923f,-.91f,.103f,.033f,11.43f);
            var mesh=Keep(new Mesh{name="Sidewalk.C2 exterior"});
            mesh.SetVertices(verts);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=4;
            for(int i=0;i<4;i++)mesh.SetTriangles(ix[i],i);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            slots.Add(mesh,new[]{wall,cream,bronze,materials["glass"]});
            var renderer=Draw(item,mesh,true);
            var group=item.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(.129f,new Renderer[]{renderer})});
            group.RecalculateBounds();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class TownDriveWildlife
    {
        // A single rigid-weight skin shared by both pairs. Positions are
        // authored in each joint's own space, hence the identity bind poses.
        private sealed class Plumage
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();
            private readonly List<BoneWeight> weights = new List<BoneWeight>();
            private int bone;

            public static Mesh Build()
            {
                var skin = new Plumage();
                skin.Body();
                skin.Side(-1);
                skin.Side(1);
                var binds = new Matrix4x4[(int)Joint.Count];
                for (int i=0; i<binds.Length; i++) binds[i] = Matrix4x4.identity;
                var mesh = new Mesh { name="Ibis · articulated plumage" };
                mesh.SetVertices(skin.vertices);
                mesh.SetUVs(0,skin.uv);
                mesh.SetTriangles(skin.triangles,0);
                mesh.boneWeights = skin.weights.ToArray();
                mesh.bindposes = binds;
                mesh.RecalculateNormals();
                mesh.bounds = new Bounds(new Vector3(0,.37f,.06f), new Vector3(1.5f,1.3f,1.5f));
                mesh.UploadMeshData(true);
                return mesh;
            }

            private void Body()
            {
                bone = (int)Joint.Body;
                Oval(0,0,0,-.006f,.085f,.092f,.172f,8,12);
                Oval(1,0,.021f,-.152f,.063f,.026f,.110f,4,8);
                Oval(2,0,.039f,-.154f,.055f,.018f,.087f);
                bone = (int)Joint.LowerNeck;
                Oval(0,0,.038f,0,.05f,.095f,.056f);
                Oval(0,0,.104f,0,.035f,.062f,.033f);
                bone = (int)Joint.UpperNeck;
                Oval(0,0,.059f,0,.032f,.088f,.031f);
                Oval(0,0,.107f,0,.028f,.048f,.031f);
                bone = (int)Joint.Head;
                Oval(0,0,0,0,.039f,.041f,.055f,6,10);
                Oval(5,0,-.002f,.031f,.036f,.031f,.034f);
                for (int s=-1; s<=1; s+=2)
                {
                    Oval(7,.035f*s,.005f,.025f,.004f,.008f,.008f);
                    Oval(3,.038f*s,.005f,.025f,.003f,.0048f,.0048f);
                }
                // A slim, recurved bill with a darker tip, in the same space
                // as the skull to keep it aligned through the feeding stroke.
                Oval(5,0,-.005f,.071f,.013f,.011f,.036f,4,7,5);
                Oval(4,0,-.012f,.12f,.009f,.009f,.032f,4,7,16);
                Oval(4,0,-.026f,.155f,.0065f,.007f,.0185f,4,7,31);
                Oval(6,0,-.039f,.173f,.0045f,.0045f,.010f,4,7,47);
            }

            private void Side(int side)
            {
                bone = (int)(side<0 ? Joint.LeftLeg : Joint.RightLeg);
                Oval(0,0,-.022f,0,.021f,.045f,.025f);
                Oval(5,0,-.075f,0,.006f,.069f,.006f);
                bone++;
                Oval(4,0,0,0,.009f,.011f,.009f);
                Oval(5,0,-.059f,0,.005f,.069f,.005f);
                for (int i = -1; i <= 1; i++)
                    Oval(4,i*.012f,-.122f,.019f,.0037f,.0035f,.029f,4,5,0,i*29);
                Oval(4,0,-.122f,-.013f,.0035f,.0035f,.015f);
                bone++;
                Oval(2,side*.091f,0,-.031f,.118f,.031f,.087f,5,10);
                for (int i = 0; i < 6; i++)
                    Oval(1+i%2,side*(.012f+.031f*i),-.003f,-.088f,.025f,.009f,.051f,4,7,0,side*9);
                bone++;
                Oval(0,side*.084f,0,-.036f,.123f,.022f,.075f,5,9);
                // Decreasing chord and separated black-tipped primaries.
                for (int i=0; i<7; i++)
                {
                    float angle = side*(i*4-4);
                    float length = .155f-.0028f*(i-2)*(i-2);
                    Oval(1+i%2,side*.105f,0,.024f-.019f*i,length*.56f,.009f,.02f,4,7,0,angle);
                    float tip = .061f + length*.95f;
                    Oval(3,side*tip,-.003f,.024f-.019f*i-(tip-.105f)*Mathf.Tan(angle*Mathf.Deg2Rad)*side,
                        .052f,.0065f,.013f,4,7,0,angle);
                }
            }

            private void Vertex(int dye, Vector3 point)
            {
                vertices.Add(point);
                uv.Add(new Vector2((dye+.5f)/8,.5f));
                weights.Add(new BoneWeight {boneIndex0=bone, weight0=1});
            }

            private void Face(int a, int b, int c)
            { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

            private void Oval(int dye,float x,float y,float z,float rx,float ry,float rz,
                int bands=5,int sides=8,float pitch=0,float yaw=0)
            {
                var center = new Vector3(x,y,z);
                var rot = Quaternion.Euler(pitch,yaw,0);
                int bottom = vertices.Count;
                Vertex(dye,center + rot*new Vector3(0,-ry,0));
                for (int r=1; r<bands; r++)
                {
                    float a = Mathf.PI*(r/(float)bands-.5f), c = Mathf.Cos(a);
                    int start = vertices.Count;
                    for (int i=0; i<sides; i++)
                    {
                        float b = 2*Mathf.PI*i/sides;
                        Vertex(dye,center+rot*new Vector3(rx*c*Mathf.Cos(b),ry*Mathf.Sin(a),rz*c*Mathf.Sin(b)));
                        int here=start+i, next=start+(i+1)%sides;
                        if (r==1) Face(bottom,here,next);
                        else
                        {
                            Face(here-sides,here,next);
                            Face(here-sides,next,next-sides);
                        }
                    }
                }
                int pole = vertices.Count;
                Vertex(dye,center+rot*new Vector3(0,ry,0));
                for (int i=0; i<sides; i++)
                    Face(pole,pole-sides+(i+1)%sides,pole-sides+i);
            }
        }
    }
}

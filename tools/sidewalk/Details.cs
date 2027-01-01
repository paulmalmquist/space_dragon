using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class TownDriveLawn
    {
        // Same DEW leaf geometry. Distribute by the edges, with the center
        // of the travelled strip relatively clear.
        void EdgeLeaves(Transform host)
        {
            if(!SidewalkStreet.Active||SidewalkStreet.Original)return;
            var brush=new Brush();
            for(int k=0;k<4;k++)
            {
                float s=4+k*9.3f;
                var origin=SidewalkStreet.Spine(s);
                brush.Reset(1837+k);
                for(int j=0;j<11;j++)
                {
                    float at=s+brush.Between(-3.6f,3.6f);
                    float side=j%3==0?-1:1;
                    for(int m=0;m<j%4+1;m++)
                    {
                        var leaf=SidewalkStreet.Ground(at+brush.Between(-.27f,.27f),side*brush.Between(.62f,.97f));
                        brush.Leaf(leaf-origin);
                    }
                }
                for(int j=0;j<24;j++)
                {
                    var p=SidewalkStreet.Ground(s+brush.Between(-4,4),brush.Between(4.22f,4.55f));
                    p.y=.022f;
                    brush.Leaf(p-origin);
                }
                Create(host,brush,origin,Quaternion.identity,"Street leaves");
            }
        }
    }
}

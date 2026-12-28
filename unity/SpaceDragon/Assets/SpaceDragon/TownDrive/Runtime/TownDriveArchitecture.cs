using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Architectural treatment of the mapped footprints left over after the
        // house fit. Keep the existing map tiles, collider-free, in world metres.
        static void MappedFrontage(MapPath building, int index, Vector3 centre, float twiceArea,
            DriveRoute route, RoadTile walls, RoadTile roof, RoadTile panels, RoadTile trim, float tileMetres)
        {
            var outline = building.points;
            int count = outline.Length;
            if (count < 3) return;
            var corners = new Vector3[count];
            var eaves = new Vector3[count];
            for (int i = 0; i < count; i++)
                corners[i] = MapPoint(outline[twiceArea > 0 ? count-1-i : i], 0);

            float area = Mathf.Abs(twiceArea) * .5f;
            bool arcade = area >= 380;
            bool twoStoreys = area >= 760 && index % 3 != 0;
            float height = (twoStoreys ? 7.05f : arcade ? 4.65f : 3.42f) + index % 5 * .14f;
            var up = Vector3.up;
            var top = up * height;
            var nearest = route.Nearest(centre.x, centre.z);
            var street = (new Vector3((float)nearest.x, 0, (float)nearest.z) - centre).normalized;
            float clearance = (float)(nearest.distance - DriveRoute.RoadHalfWidth(route.Data.sections[nearest.sectionIndex]));
            bool hipped = count == 4 && area < 970;
            Vector3 ridge = Vector3.zero;
            float length = 0, width = float.MaxValue, score = -2, radius = 0;
            int entrance = -1;
            for (int i = 0; i < count; i++)
            {
                var a = corners[i];
                var edge = corners[(i+1)%count] - a;
                var previous = (a - corners[(i+count-1)%count]).normalized;
                var normal = Vector3.Cross(edge.normalized, up);
                float cosine = Vector3.Dot(previous, edge.normalized);
                var miter = (normal + Vector3.Cross(previous, up)) / Mathf.Max(.5f, 1 + cosine);
                eaves[i] = a + Vector3.ClampMagnitude(miter, 1.65f) * .46f + top;
                float span = edge.magnitude;
                if (span > length) { length = span; ridge = edge.normalized; }
                width = Mathf.Min(width, span);
                radius = Mathf.Max(radius, (a-centre).magnitude);
                if (Mathf.Abs(cosine) > .15f || span < 3) hipped = false;
                float facing = Vector3.Dot(street, normal) + Mathf.Min(span / 35f, .52f);
                if (span >= 4 && facing > score) { score = facing; entrance = i; }
            }
            var ridgeCentre = centre + top + up * Mathf.Clamp(width * .197f, .95f, 3.15f);
            var extent = ridge * Mathf.Max(1.1f, length * .5f - width * .37f);
            if (!hipped) FlatDeck(roof, corners, top, tileMetres);

            var colour = index % 4 == 0 ? Accent.Pine : index % 4 == 1 ? Accent.Brick :
                index % 4 == 2 ? Accent.Sea : Accent.Bronze;
            for (int i = 0; i < count; ++i)
            {
                int next = (i+1)%count;
                Vector3 a = corners[i], b = corners[next];
                float span = (b-a).magnitude;
                if (span < .05f) continue;
                Vector3 along = (b-a)/span, outward = Vector3.Cross(along,up);
                bool front = i == entrance;
                bool streetSide = front || Vector3.Dot(street,outward) > .24f;
                bool detailed = trim != null && streetSide && span >= 3;
                bool canopy = arcade && streetSide && span >= 6 && clearance > radius + 2.2f;
                Vector3 At(float x, float y, float z = 0) => a + along*x + up*y + outward*z;
                void Strip(RoadTile batch, float left, float right, float y, float h, float depth, Accent tone)
                    => ProjectingTrim(batch, At(left,y), At(right,y), h, outward*depth, Swatch(tone));
                void Wall(float left, float right, float low, float high)
                {
                    if (right-left < .001f || high-low < .001f) return;
                    walls.Quad(At(left,low), At(right,low), At(right,high), At(left,high),
                        new Vector2(left,low)*.5f, new Vector2(right,low)*.5f,
                        new Vector2(right,high)*.5f, new Vector2(left,high)*.5f);
                }

                // Build a hip with a level ridge, or a continuous tiled cornice
                // around a parapet for deep plans and re-entrant corners.
                Vector3 e = eaves[i], f = eaves[next];
                Vector3 capA = a + top + up*.28f, capB = b + top + up*.28f;
                if (hipped)
                {
                    capA = ridgeCentre + (Vector3.Dot(a-centre,ridge) > 0 ? extent : -extent);
                    capB = ridgeCentre + (Vector3.Dot(b-centre,ridge) > 0 ? extent : -extent);
                }
                TileSlope(roof, e, f, capB, capA, tileMetres);
                PlainFace(panels, e-up*.17f, f-up*.17f, f, e, Accent.Linen);
                PlainFace(panels, a+top-up*.17f, b+top-up*.17f, f-up*.17f, e-up*.17f, Accent.Soffit);
                if (!hipped)
                    PlainFace(panels, capA-up*.29f, capB-up*.29f, capB, capA, Accent.Stone);
                if (span < 2.8f) { Wall(0,span,0,height); continue; }

                int bays = Mathf.Clamp(Mathf.RoundToInt(span / (arcade ? 4.4f : 3.8f)), 1, 15);
                float pitch = span / bays;
                int door = front ? bays/2 : -1;
                if (!detailed) Wall(0,span,0,height);
                if (canopy)
                {
                    // Sloped clay valance, a lighter fascia, shaded underside and
                    // widely spaced masonry piers above a paved pedestrian strip.
                    TileSlope(roof, At(0,3.02f,1.88f), At(span,3.02f,1.88f),
                        At(span,3.81f), At(0,3.81f), tileMetres);
                    PlainFace(panels, At(0,2.86f,1.88f),At(span,2.86f,1.88f),
                        At(span,3.02f,1.88f),At(0,3.02f,1.88f),Accent.Linen);
                    PlainFace(panels,At(0,2.86f),At(span,2.86f),At(span,2.86f,1.88f),At(0,2.86f,1.88f),Accent.Soffit);
                    Strip(panels,0,span,.005f,.106f,2.14f,Accent.Paving);
                    for (int k = 0; k <= bays; k++)
                    {
                        if (k%2 != 0 && k != bays && k != door && k != door+1) continue;
                        float x = Mathf.Clamp(k*pitch, .25f, span-.25f);
                        Vector3 L(float half, float y) => At(x-half,y,1.28f);
                        Vector3 R(float half, float y) => At(x+half,y,1.28f);
                        ProjectingTrim(panels,L(.152f,.11f),R(.152f,.11f),2.75f,outward*.32f,Swatch(Accent.Sand));
                        if (!detailed) continue;
                        ProjectingTrim(trim,L(.203f,.11f),R(.203f,.11f),.48f,outward*.39f,Swatch(Accent.Stone));
                        ProjectingTrim(trim,L(.203f,2.62f),R(.203f,2.62f),.23f,outward*.39f,Swatch(Accent.Linen));
                    }
                }

                int floors = twoStoreys ? 2 : 1;
                for (int floor = 0; floor < floors; ++floor)
                {
                    float y0 = floor == 0 ? 0 : 3.83f, y1 = floor == floors-1 ? height : 3.83f;
                    bool display = floor == 0 && arcade && streetSide;
                    for (int k = 0; k < bays; k++)
                    {
                        bool entry = floor == 0 && k == door;
                        float x = (k + .5f) * pitch;
                        float half = Mathf.Min(pitch * .38f, entry ? 1.05f : display ? 1.52f : (k+index)%3==1 ? .83f : 1.04f);
                        float sill = entry ? .095f : y0 + (display ? .4f : 1f);
                        float lintel = y0 + (display || entry ? 2.73f : 2.49f);
                        float left = x-half, right = x+half;
                        float inset = detailed ? (entry ? -.44f : -.135f) : .035f;
                        Vector3 p = At(left,sill), q = At(right,sill);
                        Vector3 rise = up*(lintel-sill), back = outward*inset;
                        if (detailed)
                        {
                            Wall(k*pitch,left,y0,y1); Wall(right,(k+1)*pitch,y0,y1);
                            Wall(left,right,y0,sill); Wall(left,right,lintel,y1);
                            PlainFace(panels,p,p+back,p+back+rise,p+rise,Accent.Soffit);
                            PlainFace(panels,q+back,q,q+rise,q+back+rise,Accent.Soffit);
                            PlainFace(panels,p,q,q+back,p+back,Accent.Sand);
                            PlainFace(panels,p+rise+back,q+rise+back,q+rise,p+rise,Accent.Reveal);
                            if (!entry) Strip(trim,left-.09f,right+.09f,sill-.09f,.095f,.14f,Accent.Linen);
                            if (!canopy || floor > 0)
                                Strip(trim,left-.11f,right+.11f,lintel,.135f,.17f,Accent.Linen);
                        }
                        int style = entry ? 6 : (display ? 3 : 0) + (index+i+k+floor)%3;
                        var pane = FrontagePane(style);
                        panels.Quad(p+back,q+back,q+back+rise,p+back+rise,
                            pane.min,new Vector2(pane.xMax,pane.yMin),pane.max,new Vector2(pane.xMin,pane.yMax));
                        if (entry && detailed && canopy && clearance > radius + 4 && x > 3.45f && span-x > 3.45f)
                        {
                            Strip(trim,x-1.4f,x+1.4f,.005f,.092f,3.89f,Accent.Paving);
                            EntryGardens(trim,At(x,0),along,outward,index);
                        }
                        if (entry && span > 4.5f)
                        {
                            if (!canopy && clearance > radius + 1.4f)
                            {
                                Strip(panels,left-.36f,right+.36f,.005f,.092f,1.18f,Accent.Paving);
                                Strip(panels,left-.33f,right+.33f,2.89f,.165f,1.02f,colour);
                            }
                            if (detailed) EntryLights(trim,p,q,along,outward);
                        }
                        if (!detailed || display || entry || (index+i)%3 == 0) continue;
                        // Painted hurricane shutters flank the upper and residential panes.
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            float edge = x + sign*(half+.2f);
                            Strip(trim,edge-.137f,edge+.137f,sill,.99f*(lintel-sill),.078f,colour);
                        }
                    }
                }
                if (!detailed) continue;
                if (door >= 0)
                {
                    float middle = (door+.5f)*pitch;
                    Strip(trim,0,middle-1.08f,.01f,.245f,.055f,Accent.Stone);
                    Strip(trim,middle+1.08f,span,.01f,.245f,.055f,Accent.Stone);
                }
                else Strip(trim,0,span,.01f,.245f,.055f,Accent.Stone);
                Strip(trim,0,span,height-.37f,.095f,.092f,Accent.Sand);
                if (twoStoreys) Strip(trim,0,span,3.87f,.18f,.125f,Accent.Linen);
                if (arcade && front && !hipped)
                {
                    // Raised stucco entry bay interrupts the flat roof line.
                    float x = (door+.5f)*pitch, half = Mathf.Min(3.7f,span*.42f);
                    Strip(panels,x-half,x+half,height-.04f,.93f,.51f,Accent.Sand);
                    Strip(panels,x-half-.09f,x+half+.09f,height+.89f,.16f,.62f,Accent.Linen);
                    Strip(trim,x-half+.32f,x+half-.32f,height+.39f,.075f,.545f,colour);
                }
            }
        }

        // Raised masonry planters by the pair of entry piers. The split leaves
        // show both the lit face and the shaded underside at driving height.
        static void EntryGardens(RoadTile batch, Vector3 origin, Vector3 side, Vector3 front, int seed)
        {
            var up = Vector3.up;
            void Bed(Vector3 centre, int sign)
            {
                void Rim(float y, float width, float depth, float height, Accent finish)
                {
                    var back = centre + up*y - front*depth;
                    ProjectingTrim(batch,back-side*width,back+side*width,height,front*(2*depth),Swatch(finish));
                }
                Rim(.015f,.78f,.35f,.43f,Accent.Stone);
                Rim(.445f,.84f,.405f,.09f,Accent.Linen);
                Rim(.535f,.73f,.32f,.018f,Accent.Reveal);
                for (int j = -1; j <= 1; ++j)
                {
                    var root = centre + up*.55f + side*(.49f*j);
                    float scale = j == 0 ? 1.35f : .82f;
                    for (int k = 0; k < 9; ++k)
                    {
                        float angle = seed + (j+sign)*.65f + k*2.4f;
                        var outwards = side*Mathf.Cos(angle) + front*Mathf.Sin(angle);
                        var edge = Vector3.Cross(up,outwards) * (.085f*scale);
                        var fold = root + (outwards*.26f + up*(.24f+.042f*k))*scale;
                        var tip = fold + (outwards*.22f - up*(.1f-.026f*k))*scale;
                        var leaf = k%3 == 0 ? Accent.Pine : Accent.Leaf;
                        PlainFace(batch,root,fold+edge,tip,fold-edge,leaf);
                        PlainFace(batch,root,fold-edge,tip,fold+edge,leaf);
                    }
                }
            }
            Bed(origin+front*2.84f-side*2.24f,-1);
            Bed(origin+front*2.84f+side*2.24f,1);
        }

        static void EntryLights(RoadTile batch, Vector3 p, Vector3 q, Vector3 along, Vector3 outward)
        {
            foreach (var side in new[] { p - along*.23f, q + along*.23f })
            {
                var anchor = side + Vector3.up * 1.83f;
                ProjectingTrim(batch, anchor-along*.095f, anchor+along*.095f, .35f, outward*.17f, Swatch(Accent.Bronze));
                var lens = anchor + Vector3.up*.042f + outward*.17f;
                ProjectingTrim(batch, lens-along*.062f, lens+along*.062f, .26f, outward*.035f, Swatch(Accent.Chalk));
            }
        }

        static void PlainFace(RoadTile batch, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Accent tone)
        {
            var uv = Swatch(tone);
            batch.Quad(a,b,c,d,uv,uv,uv,uv);
        }

        static void TileSlope(RoadTile batch, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float metres)
        {
            var across = (b-a).normalized;
            var normal = Vector3.Cross(across, c-a).normalized;
            var slope = Vector3.Cross(normal, across);
            Vector2 UV(Vector3 p) => new Vector2(Vector3.Dot(p-a,across), Vector3.Dot(p-a,slope)) / metres;
            if (c == d) c = (b+c)*.5f;
            batch.Quad(a,b,c,d,UV(a),UV(b),UV(c),UV(d));
        }

        // Clip a simple outline into ears. A fan from the centroid would
        // bridge open courtyards and project roof triangles past concave walls.
        static void FlatDeck(RoadTile roof, Vector3[] corners, Vector3 rise, float metres)
        {
            var ring = new List<Vector3>(corners);
            float Turn(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b-a,c-a).y;
            while (ring.Count >= 3)
            {
                bool removed = false;
                for (int i = 0; i < ring.Count; ++i)
                {
                    var a = ring[(i+ring.Count-1)%ring.Count];
                    var b = ring[i];
                    var c = ring[(i+1)%ring.Count];
                    if (Turn(a,b,c) < .0001f) continue;
                    bool clear = true;
                    foreach (var p in ring)
                    {
                        if (p == a || p == b || p == c) continue;
                        if (Turn(a,b,p) < 0 || Turn(b,c,p) < 0 || Turn(c,a,p) < 0) continue;
                        clear = false;
                        break;
                    }
                    if (!clear) continue;
                    roof.GroundQuad(true,a+rise,b+rise,(b+c)*.5f+rise,c+rise,metres);
                    ring.RemoveAt(i);
                    removed = true;
                    break;
                }
                if (!removed) break;
            }
        }
    }
}

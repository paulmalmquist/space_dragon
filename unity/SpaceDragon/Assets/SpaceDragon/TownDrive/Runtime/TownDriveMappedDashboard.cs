using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        const int MapWidth = 512, MapHeight = 288;
        MappedScenery gpsStreets;
        Vector2 gpsOverview;
        float gpsOverviewScale;
        void DrawMappedDashboard(DriveRoute route, MappedScenery scenery)
        {
            foreach (var screen in playerRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (screen.name != "drive.car.navigation-screen") continue;
                var display = new Material(screen.sharedMaterial) { name = "Navigation · © OpenStreetMap contributors" };
                mapAssets.Add(display);
                gps = new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false)
                {
                    name = "OpenStreetMap · ODbL", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                mapAssets.Add(gps);
                foreach (string slot in new[] { "_BaseMap", "_MainTex", "_EmissionMap", "emissiveTexture", "baseColorTexture" })
                {
                    if (!display.HasProperty(slot)) continue;
                    display.SetTexture(slot,gps);
                    display.SetTextureScale(slot,Vector2.one);
                    display.SetTextureOffset(slot,Vector2.zero);
                }
                screen.sharedMaterial = display;
                gpsStreets = scenery;
                gpsBackdrop = new Color32[MapWidth*MapHeight];
                gpsFrame = new Color32[gpsBackdrop.Length];
                Vector2 min = Vector2.zero, max = Vector2.zero;
                foreach (var p in route.Data.samples)
                {
                    Vector2 xy = new Vector2((float)p.x,(float)p.z);
                    min = Vector2.Min(min,xy); max = Vector2.Max(max,xy);
                }
                gpsOverview = (min+max)/2;
                gpsOverviewScale = Mathf.Min(160/(max.x-min.x),250/(max.y-min.y));
                gpsScale = .65f;
                TickMappedRoad();
                return;
            }
        }

        static void GpsDot(Color32[] pixels, int x, int y, int radius, Color32 colour, int left, int right)
        {
            for (int j = -radius; j <= radius; j++)
            {
                if (y+j < 0 || y+j >= MapHeight) continue;
                for (int i = -radius; i <= radius; i++)
                    if (x+i >= left && x+i < right && i*i + j*j <= radius*radius)
                        pixels[(y+j)*MapWidth+x+i] = colour;
            }
        }

        void GpsLine(double x, double z, double x2, double z2, Color32 ink, int stroke, bool overview)
        {
            var center = overview ? gpsOverview : gpsOrigin;
            float scale = overview ? gpsOverviewScale : gpsScale;
            int start = overview ? 330 : 0, end = overview ? MapWidth : 330;
            int px = (int)((x-center.x)*scale)+(start+end)/2, py = (int)((z-center.y)*scale)+MapHeight/2;
            int qx = (int)((x2-center.x)*scale)+(start+end)/2, qy = (int)((z2-center.y)*scale)+MapHeight/2;
            if (Math.Max(px,qx) < start || Math.Min(px,qx) >= end || Math.Max(py,qy) < 0 || Math.Min(py,qy) >= MapHeight) return;
            int count = Math.Max(1, Math.Max(Math.Abs(qx-px),Math.Abs(qy-py)));
            for (int k=0; k<=count; k++)
                GpsDot(gpsBackdrop,px+(qx-px)*k/count,py+(qy-py)*k/count,stroke,ink,start,end);
        }

        void TickMappedRoad()
        {
            if (!gps) return;
            var pose = session.State;
            var current = new Vector2((float)pose.x,(float)pose.z);
            if (gpsPrevious == -1 || (current-gpsOrigin).sqrMagnitude > 115*115)
            {
                gpsOrigin = current;
                for (int i=0;i<gpsBackdrop.Length;i++)
                    gpsBackdrop[i] = i%MapWidth < 330 ? new Color32(31,66,67,255) : new Color32(13,35,41,255);
                var side = new Color32(87,124,125,255);
                foreach (var way in gpsStreets.roads)
                    for (int j=1;j<way.points.Length;j++)
                    {
                        var a=way.points[j-1]; var b=way.points[j];
                        GpsLine(a.x,a.z,b.x,b.z,side,way.width > 7 ? 2 : 1,false);
                    }
                var data = session.Simulation.Route.Data;
                var gold = new Color32(255,202,103,255);
                for (int j=1;j<data.samples.Length;j++)
                {
                    var a=data.samples[j-1]; var b=data.samples[j];
                    GpsLine(a.x,a.z,b.x,b.z,gold,3,false);
                    GpsLine(a.x,a.z,b.x,b.z,gold,1,true);
                }
                foreach (var stop in data.prologueStops)
                {
                    GpsLine(stop.x,stop.z,stop.x,stop.z,Color.white,6,false);
                    GpsLine(stop.x,stop.z,stop.x,stop.z,Color.white,4,true);
                }
                gpsPrevious = -1;
            }
            Vector2 delta = (current-gpsOrigin)*gpsScale;
            int x = 165+Mathf.RoundToInt(delta.x), y = MapHeight/2+Mathf.RoundToInt(delta.y);
            int key = y*MapWidth+x;
            if (key == gpsPrevious) return;
            gpsPrevious = key;
            Array.Copy(gpsBackdrop,gpsFrame,gpsFrame.Length);
            var blue = new Color32(44,205,255,255);
            GpsDot(gpsFrame,x,y,12,Color.white,0,330);
            GpsDot(gpsFrame,x,y,9,blue,0,330);
            delta = (current-gpsOverview)*gpsOverviewScale;
            GpsDot(gpsFrame,421+(int)delta.x,MapHeight/2+(int)delta.y,5,blue,330,MapWidth);
            gps.SetPixels32(gpsFrame); gps.Apply(false,false);
        }
    }
}

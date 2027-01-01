using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        static readonly Vector3 House4=new Vector3(-59.65285f,0,-51.81491f);
        static readonly Vector3 House3=new Vector3(-103.179253f,0,-61.45709f);
        static readonly Vector3 ReturnLot=new Vector3(-117.797081f,0,-187.3584f);

        RouteSample Lane(double s,int direction)
        {
            var road=session.Simulation.Route;
            var p=road.PointAtDistance(s);
            if(direction<0)p.yaw+=Math.PI;
            double d=DriveRoute.LaneOffset(road.Data.sections[p.sectionIndex]);
            p.x+=Math.Cos(p.yaw)*d;
            p.z-=Math.Sin(p.yaw)*d;
            return p;
        }

        void PlaceVan(double s,int direction=1,double speed=0)
        {
            var p=Lane(s,direction);
            var a=session.State;
            a.x=p.x; a.z=p.z; a.yaw=p.yaw; a.routeS=s;
            a.speed=speed; a.velocityX=speed*Math.Sin(p.yaw); a.velocityZ=speed*Math.Cos(p.yaw);
            a.bonkSeconds=0; a.stuckSeconds=0;
            session.Snap();
            rearView?.RefreshForReview();
        }

        void LookAtLot(Vector3 target)
        {
            var a=session.State;
            double angle=Math.Atan2(target.x-a.x,target.z-a.z)-a.yaw;
            lookInput=Mathf.Clamp((float)(Math.Atan2(Math.Sin(angle),Math.Cos(angle))/DriveChase.LookLimit),-1,1);
        }

        void LogLots()
        {
            var kit=UnityEngine.Object.FindAnyObjectByType<TownDriveHouseKit>();
            var lines=new List<string>();
            foreach(Transform t in kit.lotHouses.transform)
            {
                var p=t.position; var q=t.rotation; var s=t.lossyScale;
                lines.Add(FormattableString.Invariant($"{t.name}\t{p.x:R}\t{p.y:R}\t{p.z:R}\t{q.x:R}\t{q.y:R}\t{q.z:R}\t{q.w:R}\t{s.x:R}\t{s.y:R}\t{s.z:R}\t{t.gameObject.activeInHierarchy}"));
            }
            lines.Sort(StringComparer.Ordinal);
            lines.Insert(0,"name\tx\ty\tz\tqx\tqy\tqz\tqw\tsx\tsy\tsz\tactive");
            File.WriteAllLines(Path.Combine(destination,"lots.tsv"),lines);
            var collisions=new List<string>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                collisions.Add($"{c.name}|{c.GetType().Name}|{c.bounds.ToString("F5")}|{c.enabled}|{c.isTrigger}");
            foreach(var c in sceneObstacles)
                collisions.Add(FormattableString.Invariant($"{c.id}|{c.x:R}|{c.z:R}|{c.radius:R}"));
            collisions.Sort(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(destination,"colliders.tsv"),collisions);
        }

        IEnumerator Matched()
        {
            LogLots();
            var end=new WaitForEndOfFrame();
            using var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            using var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            var table=new StringBuilder("id,s,dir,x,y,z,qx,qy,qz,qw,fov,draws,triangles\n");
            var shots=new List<(string label,int s,int dir,Vector3 eye,Vector3 at)>();
            foreach(int dist in new[]{32,55,65,103,131})
            {
                var rt=session.Simulation.Route;
                var p=rt.PointAtDistance(dist);
                var right=new Vector3((float)Math.Cos(p.yaw),0,-(float)Math.Sin(p.yaw));
                var forward=Vector3.Cross(right,Vector3.up);
                var foot=new Vector3((float)p.x,.12f,(float)p.z)-right*((float)DriveRoute.RoadHalfWidth(rt.Data.sections[p.sectionIndex])+4.2f);
                foreach(float h in new[]{1.02f,1.62f})
                {
                    var eye=foot+Vector3.up*h;
                    shots.Add(((h<1.2f?"Child":"Adult")+dist,12,1,eye,eye+forward*6-right*(dist==55?1:5)+Vector3.up*.25f));
                }
            }
            shots.Add(("Cabin",55,1,default,House4));
            shots.Add(("Cabin103",103,1,default,House3));
            shots.Add(("Chase",58,1,default,default));
            shots.Add(("Chase120",120,1,default,default));
            shots.Add(("Post",308,-1,default,ReturnLot));
            foreach(var shot in shots)
            {
                cabin=!shot.label.StartsWith("Chase");
                ApplyCabinVisibility();
                PlaceVan(shot.s,shot.dir);
                if(shot.eye==default && cabin)LookAtLot(shot.at);else lookInput=0;
                for(int i=0;i<5;i++)
                {
                    Render(0,true);
                    if(shot.eye!=default)Eye(shot.eye,shot.at,60,0);
                    yield return end;
                }
                var tr=driveCamera.transform;var v=tr.position;var q=tr.rotation;
                table.AppendLine(FormattableString.Invariant($"{shot.label},{shot.s},{shot.dir},{v.x:R},{v.y:R},{v.z:R},{q.x:R},{q.y:R},{q.z:R},{q.w:R},{driveCamera.fieldOfView:R},{draws.LastValue},{triangles.LastValue}"));
                Still(shot.label);
            }
            File.WriteAllText(Path.Combine(destination,"views.csv"),table.ToString());
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>The original detailed minivan batches span the sliding and
    /// front doors. Use complementary masks, a common pivot and the existing
    /// glass. No readback of imported meshes, reimports or permanent edits.</summary>
    internal sealed class TownDriveVanHinge : IDisposable
    {
        private readonly Transform pivot;
        private readonly bool authored;
        private readonly Quaternion closed;
        private readonly List<(Renderer source,Material original,Material stationary,Material moving)> pieces =
            new List<(Renderer,Material,Material,Material)>();
        private readonly Transform glass, glassParent;
        private readonly Vector3 glassPosition;
        private readonly Quaternion glassRotation;
        private readonly Vector3 glassScale;
        private bool open;

        internal enum Access { Driver, Slider, Hatch }
        readonly Access opening;

        public TownDriveVanHinge(Transform van, Access opening = Access.Driver)
        {
            this.opening = opening;
            // A newly exported vehicle has an authored jamb and hinge. Keep
            // the older batched asset playable without requiring that refresh.
            foreach(var node in van.GetComponentsInChildren<Transform>(true))
            {
                if(opening != Access.Driver || node.name!="drive.car.driver-hinge"||node.Find("drive.car.driver-door")==null)continue;
                pivot=node;
                authored=true;
                closed=node.localRotation;
                return;
            }
            var shader=Resources.Load<Shader>("TownDriveHinge");
            if(shader==null||!shader.isSupported) throw new InvalidOperationException("Missing driver door shader.");
            pivot = new GameObject(opening + " · hinge").transform;
            pivot.SetParent(van,false);
            pivot.localPosition = opening == Access.Hatch ? new Vector3(0,1.71f,-2.25f)
                : opening == Access.Driver ? new Vector3(-.99f,0,1.34f) : Vector3.zero;
            pivot.gameObject.SetActive(false);
            string window = opening == Access.Slider ? "drive.car.sliding-window.1" :
                opening == Access.Hatch ? "drive.car.rear-window" : "drive.car.front-window.-1";
            foreach (var r in van.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith(window,StringComparison.Ordinal) && !r.name.Contains("wiper"))
                {
                    glass=r.transform;glassParent=glass.parent;
                    glassPosition=glass.localPosition;glassRotation=glass.localRotation;glassScale=glass.localScale;
                    continue;
                }
                if (!r.name.StartsWith("drive.car.batch.drive.car.detailed.",StringComparison.Ordinal) &&
                    !r.name.StartsWith("drive.car.batch.drive.car.cabin-detail.",StringComparison.Ordinal)) continue;
                var source=r.sharedMaterial;
                var filter=r.GetComponent<MeshFilter>();
                if(source==null||filter==null||filter.sharedMesh==null) continue;
                string id=source.name;
                if(!id.Contains("pearl-white")&&!id.Contains("black-trim")&&!id.Contains("panel-gaps")&&
                   !id.Contains("warm-gray-leather")&&!id.Contains("mirror-glass")&&!id.Contains("aluminium")&&
                   !id.Contains("upholstery")&&!id.Contains("daytime-led")&&
                   // The inner armrest shares this batch with the dash. Only the
                   // slider mask intersects it. Keep it out of the open doorway.
                   !(opening == Access.Slider && id.Contains("soft-touch-dashboard"))) continue;
                var local=van.worldToLocalMatrix*r.transform.localToWorldMatrix;
                var tint=source.HasProperty("baseColorFactor") ? source.GetColor("baseColorFactor") :
                    source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
                var still=new Material(shader);
                still.SetFloat("_Access",(float)opening);
                still.SetColor("_BaseColor",tint);
                still.SetVector("_CarX",local.GetRow(0));still.SetVector("_CarY",local.GetRow(1));still.SetVector("_CarZ",local.GetRow(2));
                var moving=new Material(still);
                moving.SetFloat("_Moving",1);
                var piece=new GameObject("Hinge · "+id);
                piece.transform.SetParent(r.transform,false);
                piece.transform.SetParent(pivot,true);
                piece.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var renderer=piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=moving;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                pieces.Add((r,source,still,moving));
            }
        }

        public void Pose(double amount)
        {
            if(authored)
            {
                pivot.localRotation=closed*Quaternion.Euler(0,(float)amount*66,0);
                return;
            }
            bool active=amount>.0001;
            if (open!=active)
            {
                open=active;
                pivot.localRotation=Quaternion.identity;
                foreach(var p in pieces)
                    if (p.source!=null) p.source.sharedMaterial=active?p.stationary:p.original;
                if(glass!=null)
                {
                    glass.SetParent(active?pivot:glassParent,active);
                    if(!active)
                    {
                        glass.localPosition=glassPosition;glass.localRotation=glassRotation;glass.localScale=glassScale;
                    }
                }
                pivot.gameObject.SetActive(active);
            }
            if (opening == Access.Slider)
                pivot.localPosition = new Vector3(.15f * Mathf.Clamp01((float)amount * 4), 0, -1.20f * (float)amount);
            else if(open) pivot.localRotation = opening == Access.Hatch
                ? Quaternion.Euler((float)amount*105,0,0) : Quaternion.Euler(0,(float)amount*66,0);
        }

        public void Dispose()
        {
            if(pivot!=null){ Pose(0); if(!authored)Object.Destroy(pivot.gameObject); }
            foreach(var p in pieces){Object.Destroy(p.stationary);Object.Destroy(p.moving);}
        }
    }
}

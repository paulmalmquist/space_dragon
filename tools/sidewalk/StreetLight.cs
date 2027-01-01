using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // One shot for each part of the bend. Render before the pair arrives.
        // Nothing is read back, stored to disk or refreshed during a walk.
        IEnumerator CaptureStreetLight()
        {
            if(!QualitySettings.realtimeReflectionProbes)
            {
                Debug.Log("SIDEWALK using host reflections");
                yield break;
            }
            var positions=new[]{
                new Vector3(-21.4f,1.83f,-42.7f),
                new Vector3(-58.6f,2.05f,-43.2f),
                new Vector3(-103.4f,2.05f,-50.4f),
                new Vector3(-124.1f,1.92f,-57.8f)
            };
            var widths=new[]{31f,39f,29f,22f};
            int count=0;
            for(int i=0;i<positions.Length;i++)
            {
                var node=new GameObject("SIDEWALK reflected light");
                node.SetActive(false);
                node.transform.SetParent(transform,true);
                node.transform.position=positions[i];
                var probe=node.AddComponent<ReflectionProbe>();
                probe.mode=ReflectionProbeMode.Realtime;
                probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                probe.resolution=128;
                probe.size=new Vector3(widths[i],17,44);
                probe.nearClipPlane=.35f;
                probe.farClipPlane=72;
                probe.hdr=true;
                probe.intensity=.86f;
                probe.importance=3;
                probe.boxProjection=true;
                probe.clearFlags=ReflectionProbeClearFlags.Skybox;
                node.SetActive(true);
                int capture=probe.RenderProbe();
                for(int j=0;j<6 && capture>=0 && !probe.IsFinishedRendering(capture);j++)
                    yield return null;
                if(capture>=0 && probe.IsFinishedRendering(capture) && probe.texture)count++;
                else Destroy(node);
            }
            Debug.Log($"SIDEWALK local reflections ready {count}/{positions.Length}");
        }
    }
}

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.FirstContact
{
    // Run the player's own dressing on the baker's clone. The existing owner
    // supplies any selected Night Shift models. No player Start or save access.
    public sealed class ContactHouseBake : IDisposable
    {
        ContactHome detail;
        readonly GameObject eye;
        readonly List<GameObject> lamps = new();

        ContactHouseBake() => eye = new GameObject("Temporary house view");

        public static ContactHouseBake Dress(Transform owner, GameObject clone)
        {
            if (Application.isPlaying || owner.Find("Home.Detail") != null ||
                clone.name == "FirstContact.Environment" || owner.gameObject.scene != clone.scene)
                throw new InvalidOperationException("Expected an isolated copy of the generated room.");
            var bake = new ContactHouseBake();
            try
            {
                foreach (var root in clone.scene.GetRootGameObjects())
                {
                    if (root.name != "home.light" && root.name != "arrival.light") continue;
                    var lamp = Object.Instantiate(root, clone.transform, true);
                    lamp.name = root.name;
                    bake.lamps.Add(lamp);
                }
                if (bake.lamps.Count != 2) throw new InvalidOperationException("Missing house or arrival light.");

                // Stand in the lounge so the camera cutaway hides no walls. Skip
                // the player's camera-only sky material and never render this view.
                var camera = bake.eye.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.transform.position = new Vector3(-4, 1.4f, 0);
                bake.detail = ContactHome.Install(owner, camera, clone.transform, bake.lamps.ToArray())
                    ?? throw new InvalidOperationException("The generated room could not be dressed for APV.");
                bake.detail.transform.SetParent(clone.transform, true);
                // IndirectOnly keeps direct light dynamic, including the impact flash.
                foreach (var light in clone.GetComponentsInChildren<Light>())
                    light.lightmapBakeType = LightmapBakeType.Mixed;
                return bake;
            }
            catch
            {
                // Install can throw between creating Home.Detail and returning it.
                bake.detail ??= owner.Find("Home.Detail")?.GetComponent<ContactHome>();
                bake.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            if (detail != null) detail.ReleaseBakeData();
            foreach (var lamp in lamps) if (lamp != null) Object.DestroyImmediate(lamp);
            if (eye != null) Object.DestroyImmediate(eye);
        }
    }

    internal sealed partial class ContactHome
    {
        internal void ReleaseBakeData()
        {
            // No play-mode end-of-frame cleanup in batch mode. Detach the
            // transient materials and meshes from the normal OnDestroy path.
            var transient = owned.ToArray();
            owned.Clear();
            RestoreSurfaces();
            DestroyImmediate(gameObject);
            foreach (var item in transient) if (item != null) DestroyImmediate(item);
        }
    }
}
#endif

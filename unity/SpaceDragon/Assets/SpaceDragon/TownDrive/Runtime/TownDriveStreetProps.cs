using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>The asset workshop's mailboxes, bins, street lights and fences. A prop is in the player only while
    /// assets/game/night-shift/street.json has it on, so a missing one means today's shape. On Windows,
    /// -oldStreetProps shows today's shapes for a comparison: all of them, or only the ones named after it.</summary>
    internal static class TownDriveStreetProps
    {
        public const string Mailbox = "street.mailbox", Bin = "street.bin", Pole = "street.pole",
            GateFence = "street.fence", GardenFence = "garden.fence";

        // The neighborhood's gate, as in the exported map. A check compares the two.
        internal const double GateX = -142.85707975229056, GateZ = -219.88577520011688, GateYaw = -3.1073381212417086;
        internal const float Bay = 3, GardenBay = 2.12f;

        // Where the flag turns, from the middle of the mailbox's foot.
        static readonly Vector3 Rivet = new Vector3(0, 1.222f, .0601f);

        internal static bool Wanted(string slot, string[] args)
        {
            int at = Array.IndexOf(args, "-oldStreetProps");
            if (at < 0) return true;
            string named = at + 1 < args.Length && !args[at + 1].StartsWith("-", StringComparison.Ordinal) ? args[at + 1] : "all";
            return named != "all" && Array.IndexOf(named.Split(','), slot) < 0;
        }

        /// <summary>A static model with its front towards `front` and no collider. Null means: draw today's shape.</summary>
        public static GameObject Place(string slot, Transform parent, Vector3 at, Vector3 front)
        {
            var prop = Load(slot, parent, at, front);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Offer(slot, parent, at, front, prop);
#endif
            return prop;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        /// <summary>What a review run photographs: the first prop of the kind it asks for. While the old shape
        /// shows, `place` is an empty stand-in at the same spot, so both pictures have the same camera.</summary>
        internal static (string slot, Transform place, bool replaced) Photo;

        static void Offer(string slot, Transform parent, Vector3 at, Vector3 front, GameObject prop)
        {
            if (Photo.place || !SlotPhoto.Wants(slot)) return;
            var place = prop ? prop.transform : new GameObject(slot + " (old shape)").transform;
            if (!prop)
            {
                place.SetParent(parent, false);
                place.localPosition = at;
                place.localRotation = Quaternion.LookRotation(front, Vector3.up);
            }
            Photo = (slot, place, prop);
        }
#endif

        static GameObject Load(string slot, Transform parent, Vector3 at, Vector3 front)
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            if (!Wanted(slot, Environment.GetCommandLineArgs())) return null;
#endif
            var prefab = Resources.Load<GameObject>("StreetProps/" + slot);
            if (!prefab) return null;
            var prop = Object.Instantiate(prefab, parent, false);
            prop.name = slot;
            prop.transform.localPosition = at;
            prop.transform.localRotation = Quaternion.LookRotation(front, Vector3.up);
            return prop;
        }

        /// <summary>One copy of a material for each color it's painted. The caller owns the copies in `cans`.</summary>
        public static void Paint(GameObject prop, string part, int color, Dictionary<(Material, int), Material> cans)
        {
            foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (!source || !source.name.StartsWith(part, StringComparison.Ordinal)) continue;
                    if (!cans.TryGetValue((source, color), out var paint))
                    {
                        paint = new Material(source) { name = source.name + " " + color.ToString("x6") };
                        Color shade = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
                        // As for the cars: glTFast's own shader converts this one itself.
                        if (paint.HasProperty("baseColorFactor")) paint.SetColor("baseColorFactor", shade);
                        else if (paint.HasProperty("_BaseColor")) paint.SetColor("_BaseColor", shade.linear);
                        cans.Add((source, color), paint);
                    }
                    materials[i] = paint;
                }
                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>The model's flag is up. It's the only part that wears street.flag, so it can turn on its rivet.</summary>
        public static void LowerFlag(GameObject mailbox)
        {
            foreach (var renderer in mailbox.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.sharedMaterial || !renderer.sharedMaterial.name.StartsWith("street.flag", StringComparison.Ordinal)) continue;
                var down = Quaternion.Euler(-90, 0, 0);
                renderer.transform.localRotation = down;
                renderer.transform.localPosition = Rivet - down * Rivet;
            }
        }

        /// <summary>The white fence at the gate, bay by bay. It's part of the imported street, so it can't be left out.
        /// The new bays are a few millimeters bigger all round and stand over it.</summary>
        public static IEnumerable<(Vector3 at, Vector3 front)> GateBays()
        {
            double cos = Math.Cos(GateYaw), sin = Math.Sin(GateYaw);
            foreach (int side in new[] { -1, 1 })
                for (int post = -27; post <= 27; post += 3)
                {
                    if (Math.Abs(post) < 6) continue; // the road goes through here
                    double x = side < 0 ? -15.2 : 9.4, z = post + Bay / 2;
                    yield return (new Vector3((float)(GateX + cos * x + sin * z), 0, (float)(GateZ - sin * x + cos * z)),
                        new Vector3((float)(-side * cos), 0, (float)(side * sin)));
                }
        }
    }
}

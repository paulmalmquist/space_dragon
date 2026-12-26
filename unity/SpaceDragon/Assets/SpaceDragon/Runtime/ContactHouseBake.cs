#if UNITY_EDITOR
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    // The player assembles this wing at Start. Supply the same shell to the
    // editor's light baker without installing the player, story or colliders.
    public static class ContactHouseBake
    {
        public static void AddShell(Transform temporary, Material plaster)
        {
            void Box(Vector3 center, Vector3 size)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(temporary, false);
                box.transform.position = center;
                box.transform.localScale = size;
                Object.DestroyImmediate(box.GetComponent<Collider>());
                box.GetComponent<MeshRenderer>().sharedMaterial = plaster;
            }
            foreach (var p in ContactHousePlan.Parts)
            {
                if (p.Surface == ContactHousePlan.Kind.Prop) continue;
                var min = new Vector3(p.X0, p.Y0, p.Z0);
                var max = new Vector3(p.X1, p.Y1, p.Z1);
                Box((min + max) * .5f, max - min);
            }
            // The generated lounge has low proxy walls until ContactHome.Build.
            Box(new Vector3(-4, 2.642f, 0), new Vector3(7.1f, .11f, 6.13f));
            foreach (float z in new[] { -3f, 3f })
                Box(new Vector3(-4, 1.62f, z), new Vector3(7, 1.94f, .2f));
        }
    }
}
#endif

using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Single-material scans lack the kit's separate garage and door submeshes.
        // XZ measurements from tripo-v1 LOD0 geometry and albedo, in metres after
        // glTFast's X reflection. The street is -Z. MappedYards applies lot scale and yaw.
        static void TripoFrontage(string homeName, ref Bounds garage, ref Bounds door, ref Bounds wall)
        {
            var mesh = wall;
            float width = 15.65f, depth = 12.25f;
            Vector3 Local(float x, float z) => new Vector3(
                mesh.center.x + x / width * mesh.size.x, mesh.min.y,
                mesh.center.z + z / depth * mesh.size.z);

            Bounds Opening(float left, float right, float z)
            {
                var opening = new Bounds(Local(left, z), Vector3.zero);
                opening.Encapsulate(Local(right, z));
                return opening;
            }

            // Use wall faces for ground contact, excluding eaves and vegetation.
            Bounds Shell(float left, float right, float front, float rear)
            {
                var shell = Opening(left, right, front);
                shell.Encapsulate(Local(right, rear) + Vector3.up * mesh.size.y);
                return shell;
            }

            switch (homeName.Substring(homeName.LastIndexOf('.') + 1))
            {
                case "tripo-h03":
                    garage = Opening(3.10f, 6.33f, -2.39f);
                    door = Opening(-1.82f, -.94f, -2.84f);
                    wall = Shell(-5.6f, 6.9f, -3f, 5.5f);
                    break;
                case "tripo-h05":
                    garage = Opening(-.77f, 6.33f, -3.64f);
                    door = Opening(-3.82f, -2.40f, -.61f);
                    wall = Shell(-7.7f, 6.6f, -3.9f, 6f);
                    break;
                case "tripo-h06":
                    garage = Opening(.83f, 6.03f, -3.49f);
                    door = Opening(-1.97f, -.55f, -1.60f);
                    wall = Shell(-6.9f, 6.8f, -3.8f, 5.5f);
                    break;
                case "tripo-h09":
                    width = 18.5f;
                    depth = 14f;
                    garage = Opening(5.10f, 8.03f, -.88f);
                    door = Opening(-3.50f, -2.40f, -3.75f);
                    wall = Shell(-8.3f, 8.5f, -3.8f, 6.2f);
                    break;
                case "tripo-h10":
                    garage = Opening(1.98f, 6.48f, -3.26f);
                    door = Opening(-3.95f, -2.05f, -1.63f);
                    wall = Shell(-7.2f, 7.2f, -4f, 5.3f);
                    break;
            }
        }
    }
}

using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    // Same default for Story, standalone and WebGL. Desktop comparisons can
    // independently restore the previous lighting, pavement or buildings.
    internal readonly struct TownDriveRoadLook
    {
        internal readonly bool Ground, Facades, Contrast;

        internal TownDriveRoadLook(string ground, string facades, string lighting)
        {
            Ground = ground != "0";
            Facades = facades != "0";
            Contrast = lighting != "0";
        }

        internal static TownDriveRoadLook Read()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new TownDriveRoadLook(null, null, null);
#else
            return new TownDriveRoadLook(System.Environment.GetEnvironmentVariable("SD_TOWN_GROUND"),
                System.Environment.GetEnvironmentVariable("SD_TOWN_FACADES"),
                System.Environment.GetEnvironmentVariable("SD_TOWN_ROAD_LIGHTING"));
#endif
        }
    }

    public sealed partial class TownDriveExperience
    {
        private TownDriveRoadLook roadLook;
        const float MappedAsphaltMetres = 2.08f, MappedTurfMetres = 2.51f;

        // Called once during map installation, after the original road has
        // received its rain finish. Its scans are still loaded when hidden.
        void SelectMappedGround(ref Material asphalt, ref Material lawn)
        {
            Material road = null, turf = null;
            int roadRank = 0, turfRank = 0;
            foreach (var source in Resources.FindObjectsOfTypeAll<Material>())
            {
                switch (source.name)
                {
                    case "drive.pbr.asphalt.surface-art.after-rain": Prefer(source, 3, ref road, ref roadRank); break;
                    case "drive.pbr.asphalt.surface-art": Prefer(source, 2, ref road, ref roadRank); break;
                    case "drive.pbr.asphalt": Prefer(source, 1, ref road, ref roadRank); break;
                    case "drive.pbr.terrain-grass.surface-art": Prefer(source, 3, ref turf, ref turfRank); break;
                    case "drive.pbr.grass.surface-art": Prefer(source, 2, ref turf, ref turfRank); break;
                    case "drive.pbr.grass": Prefer(source, 1, ref turf, ref turfRank); break;
                }
                if (roadRank == 3 && turfRank == 3) break;
            }

            // Match TownDriveProject.SurfaceTileMetres and the authored tint
            // of the open terrain. Keep each plain finish if its scan is absent.
            if (road)
            {
                asphalt = MappedScan(road);
                if (roadLook.Contrast && roadRank < 3) TownDriveAfterRain.MatteAsphalt(asphalt);
            }
            if (turf) lawn = MappedScan(turf);
            Debug.Log($"Town Drive mapped ground | asphalt={asphalt.name} grass={lawn.name}", this);

            static void Prefer(Material source, int rank, ref Material selected, ref int best)
            {
                if (rank <= best || !source.HasProperty("baseColorTexture") || !source.GetTexture("baseColorTexture") ||
                    !source.HasProperty("normalTexture") || !source.GetTexture("normalTexture") ||
                    !source.HasProperty("metallicRoughnessTexture") || !source.GetTexture("metallicRoughnessTexture")) return;
                selected = source;
                best = rank;
            }
        }

        Material MappedScan(Material source)
        {
            // One copy per surface across all tiles. Keep the source name so
            // TownDriveSurfaces can add its road wear at close range.
            var copy = new Material(source) { name = source.name };
            mapAssets.Add(copy);
            // Put physical scale directly in UV0 like the authored road. Some
            // glTF variants compile without the texture transform keyword.
            foreach (string property in copy.GetTexturePropertyNames())
            {
                if (!copy.GetTexture(property)) continue;
                copy.SetTextureScale(property, Vector2.one);
                copy.SetTextureOffset(property, Vector2.zero);
                if (copy.HasProperty(property + "_Rotation")) copy.SetVector(property + "_Rotation", Vector4.zero);
                if (copy.HasProperty(property + "_texCoord")) copy.SetFloat(property + "_texCoord", 0);
            }
            return copy;
        }
    }
}

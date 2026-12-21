using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        private readonly TownDriveFleetRacks fleet = new TownDriveFleetRacks();

        private sealed class TrafficAppearance
        {
            public readonly List<Renderer> brakes = new List<Renderer>();
            public Renderer equipment;

            public void Present(bool braking, double distanceSquared)
            {
                foreach (var brake in brakes)
                    if (brake.enabled != braking) brake.enabled = braking;
                if (equipment == null) return;
                // Hysteresis prevents flicker near the detail cutoff.
                double range = equipment.enabled ? 165 : 150;
                bool visible = distanceSquared < range * range;
                if (equipment.enabled != visible) equipment.enabled = visible;
            }
        }

        // Called once when the existing traffic pool instantiates this vehicle.
        // Both imported LODs use the same finish without cloning their materials.
        private TrafficAppearance BindTrafficAppearance(GameObject model, DriveTrafficVehicle vehicle)
        {
            var look = TownDriveFleet.Select(vehicle);
            var appearance = new TrafficAppearance();
            ColorUtility.TryParseHtmlString(look.Paint, out var paint);
            ColorUtility.TryParseHtmlString(look.Alloy, out var alloy);
            var block = new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (material == null) continue;
                    string label = material.name;
                    // Only toggle the dedicated brake emitter, leaving the fixed lenses intact.
                    if (materials.Length == 1 && label.StartsWith("drive.traffic.brake", StringComparison.Ordinal))
                        appearance.brakes.Add(renderer);
                    bool body = label.StartsWith("drive.traffic.paint", StringComparison.Ordinal);
                    if (!body && !label.StartsWith("drive.traffic.alloy", StringComparison.Ordinal)) continue;
                    Color finish = (body ? paint : alloy).linear;
                    renderer.GetPropertyBlock(block, i);
                    foreach (string property in BaseColors)
                        block.SetColor(property, BaseColorForProperty(property, finish));
                    renderer.SetPropertyBlock(block, i);
                }
            }
            appearance.equipment = fleet.Attach(model.transform, look.Equipment);
            return appearance;
        }
    }
}

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using SpaceDragon.FirstContact;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        private sealed class ModelViewStore : ITownDrivePreferences
        {
            private readonly Dictionary<string, string> values = new Dictionary<string, string>();
            public string Read(string key) => values.TryGetValue(key, out var value) ? value : null;
            public void Write(string key, string value) => values[key] = value;
            public void Flush() { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void PrepareModelViews()
        {
            var scene = NightShiftViews.Requested<TownDriveExperience>();
            if (scene == null) return;
            scene.UseStorySlot(new ModelViewStore(), false, () => false, null);
            NightShiftViews.Schedule(scene, scene.driveCamera, () => scene.ready, scene.TrafficViews, eye =>
            {
                scene.streetscape?.Tick(eye);
                scene.planting?.Tick(eye, false, 0);
            });
        }

        private void TrafficViews(NightShiftViews shots)
        {
            // The three fitted NPCs already occupy this stretch of Hypoluxo at
            // time zero. Centre the normal population culling pass on them once.
            // No vehicle, course, simulation clock or saved player pose is edited.
            var vehicles = session.Traffic.Vehicles;
            var centre = session.Traffic.Pose(vehicles[5]);
            var before = renderedPose;
            renderedPose = new DrivePose { x = centre.x, z = centre.z, yaw = centre.yaw };
            try { RenderPopulation(); }
            finally { renderedPose = before; }

            void Car(int index, string kind, TownDriveFleet.Fitting equipment, float height, int side)
            {
                var vehicle = vehicles[index];
                if (vehicle.kind != kind || TownDriveFleet.Select(vehicle).Equipment != equipment ||
                    !trafficModels.TryGetValue(vehicle.id, out var model) ||
                    !trafficAppearance.TryGetValue(vehicle.id, out var appearance))
                    throw new InvalidOperationException("Expected the original fleet position and fitting for " + vehicle.id);

                var fitting = FittingForBody((appearance.bodySwap?.Model ?? model).transform, equipment);
                bool bare = fitting == TownDriveFleet.Fitting.Stock;
                if (bare ? appearance.equipment != null : appearance.equipment == null || !appearance.equipment.enabled)
                    throw new InvalidOperationException("Unexpected body accessory for " + vehicle.id);

                var body = model.transform;
                var target = body.position + Vector3.up * height;
                string label = vehicle.id + " " + (bare ? "Tripo" : fitting.ToString()) + " braking=" + vehicle.braking;
                shots.Add("traffic." + kind, "near", body, body.TransformPoint(side * 3.48f, 1.46f, 4.51f),
                    target, 42, label);
                shots.Add("traffic." + kind, "rear", body, body.TransformPoint(side * 3.85f, 2.43f, -5.05f),
                    target, 39, label);
                shots.Add("traffic." + kind, "street", body, body.TransformPoint(side * 4.3f, 1.61f, 8.45f),
                    target, 39, label);
            }
            Car(3, "suv", TownDriveFleet.Fitting.SuvBox, 1.13f, -1);
            Car(5, "sedan", TownDriveFleet.Fitting.SedanLip, .80f, -1);
            Car(7, "van", TownDriveFleet.Fitting.VanLadder, 1.19f, 1);
        }
    }
}
#endif

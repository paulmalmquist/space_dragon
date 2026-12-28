using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        private readonly TownDriveTrafficContacts trafficContacts = new TownDriveTrafficContacts();
        private readonly TownDriveFleetRacks fleet = new TownDriveFleetRacks();

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private (string slot, Transform model, bool replaced) photoSubject;

        private void LateUpdate()
        {
            var (kind, place, swapped) = TownDriveStreetProps.Photo;
            if (place && ready && SlotPhoto.Wants(kind))
            {
                streetscape?.Tick(place.position);
                planting?.Tick(place.position, false);
                if (kind == TownDriveStreetProps.GardenFence) storefront?.Show(true);
                SlotPhoto.Subject(kind, kind, place, driveCamera, swapped);
                return;
            }
            // RenderPopulation has assigned the traffic ID, pose, paint, rack and brake state.
            var (slot, model, replaced) = photoSubject;
            if (model == null || !ready || !model.gameObject.activeInHierarchy) return;
            photoSubject.model = null; // Keep the slot claimed for this scene.
            // The close-up is on this NPC, not the usual view from the driveway.
            var equipment = trafficAppearance[model.name].equipment;
            if (equipment != null) equipment.enabled = true;
            streetscape?.Tick(model.position);
            planting?.Tick(model.position, false);
            SlotPhoto.Subject(slot, model.name, model, driveCamera, replaced);
        }
#endif

        internal sealed class TrafficAppearance
        {
            public readonly List<Renderer> brakes = new List<Renderer>();
            public Renderer contact;
            public Renderer equipment;

            public void Present(bool braking, double distanceSquared)
            {
                foreach (var brake in brakes)
                    if (brake.enabled != braking) brake.enabled = braking;
                if (contact != null)
                {
                    double radius = contact.enabled ? 95 : 85;
                    bool near = distanceSquared < radius * radius;
                    if (contact.enabled != near) contact.enabled = near;
                }
                if (equipment == null) return;
                // Hysteresis prevents flicker near the detail cutoff.
                double range = equipment.enabled ? 165 : 150;
                bool visible = distanceSquared < range * range;
                if (equipment.enabled != visible) equipment.enabled = visible;
            }
        }

        // The original template is left intact. Only the optional shell moves to its
        // floor pivot; pose, roof hardware and spoiler stay in vehicle coordinates.
        private GameObject CreateTrafficModel(GameObject template, string kind)
        {
            var (slot, forward) = TownDriveFleet.ReviewBody(kind);
            bool replaced = NightShiftReview.TryCreate(slot, transform, out var shell);
            GameObject vehicle;
            if (replaced)
            {
                vehicle = new GameObject(slot) { layer = shell.layer };
                vehicle.transform.SetParent(transform, false);
                shell.transform.SetParent(vehicle.transform, false);
                shell.transform.localPosition = Vector3.forward * forward;
            }
            else vehicle = Instantiate(template, transform);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (photoSubject.slot == null && slot != null && SlotPhoto.Wants(slot))
                photoSubject = (slot, vehicle.transform, replaced);
#endif
            return vehicle;
        }

        // The same property blocks and independent brake emitters work across
        // every LOD of either model, once per traffic ID, without cloning materials.
        internal TrafficAppearance BindTrafficAppearance(GameObject model, DriveTrafficVehicle vehicle)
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

using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        BoardingHatch bay;
        BoardingLine line;
        int dressedRun;
        float prone, thrust, braking, bank, railReach, deckStrain;
        Vector3 priorCourse;
        float priorSpeed;
        bool caughtLine, wasInBay;
        bool bayCharged;
        bool PullingPlate => bay != null && CraftRun && boarding.Phase == BoardingPhase.Dismantling &&
            SabotageStyle.For(boarding.Member) == SabotageStyle.Luke && craftWeakPlate != null;

        void ResetSuitMotion()
        {
            bay?.Present(0, 0);
            line?.Hide();
            dressedRun = 0;
            priorCourse = Vector3.zero;
            priorSpeed = prone = thrust = braking = bank = railReach = deckStrain = boardingLean = 0;
            caughtLine = wasInBay = bayCharged = false;
            sound?.Combat?.FlyerThrust(-1);
        }

        // Use measured changes in speed and heading. Steady inertial travel
        // needs no sustained acceleration. Only the suit leans into a turn.
        void PresentBay(float dt, ref Vector3 shown, ref Quaternion turn, ref Vector3? seat)
        {
            if (!boarding.Outside)
            {
                if (dressedRun > 0)
                {
                    if (bayCharged) sound?.Combat?.RepairClick();
                    ResetSuitMotion();
                }
                return;
            }

            var b = boarding;
            // A second pull is mechanical work, driven by held progress rather
            // than by an animation clock. Pausing work holds the tension.
            float load = PullingPlate || b.Tethered && b.Phase == BoardingPhase.Dismantling && deckWeight == 1
                ? BoardingState.LineStroke(b.Progress) : 0;
            if (deckStrain < .85f && load >= .85f) Rumble(RumbleState.Cue.TetherCatch, .6f);
            deckStrain = load;
            if (PullingPlate)
            {
                // Push off against the housing. Carry the hips out under load,
                // leaving the lock and the game latch in the moving hull frame.
                float brace = ReducedMotion ? .035f : .13f;
                shown -= craftWeakPlate.up * (brace * load);
            }
            float h = boardingFigure?.height ?? 1.2f;
            Transform port = bay.Root;
            Vector3 centre = playerRoot.position + playerRoot.rotation * b.Tuning.HatchOffset;
            float transfer = b.InBay ? 1 : b.Cradle;
            Vector3 portLocal = Quaternion.Inverse(playerRoot.rotation) * (shown - centre);
            shown = Vector3.Lerp(shown, port.TransformPoint(portLocal), transfer);
            turn = Quaternion.Slerp(turn, port.rotation, transfer);

            float gripY = portLocal.y + Mathf.Clamp(.48f * h, .33f, .91f);
            // Approach the bars with open hands. Let the fingers close only
            // after the returning shoulders have centred between both rails.
            float miss = new Vector3(portLocal.x, Mathf.Min(gripY - BoardingHatch.GripY, 0), portLocal.z).magnitude;
            railReach = BoardingState.Ramp(.48f, .08f, gripY) * BoardingState.Ramp(.28f, .005f, miss);
            bay.Present(b.Door, b.Reception, b.Extension, b.InBay && gripY <= .48f ? gripY : (float?)null);

            // First and last view from an aft quarter, clear of the keel. Let
            // the same rate-limited orbit track onto the spine as the jets fire.
            if (b.InBay || b.Phase == BoardingPhase.Boarding || b.Phase == BoardingPhase.Deploying && b.PhaseTime < .14f)
                seat = port.rotation * new Vector3(1.05f, -.91f, -2.1f) * Mathf.Max(1, h * .92f);

            float speed = b.Velocity.magnitude;
            bool flight = b.Phase == BoardingPhase.Flying || b.Phase == BoardingPhase.Returning ||
                          b.Phase == BoardingPhase.Deploying && !b.InBay;
            float dtSafe = Mathf.Max(.0001f, dt);
            float acceleration = priorCourse == Vector3.zero ? 0 : (speed - priorSpeed) / dtSafe;
            float yaw = Vector3.Cross(priorCourse, b.Facing).y / dtSafe;
            priorCourse = b.Facing;
            priorSpeed = speed;

            float drive = flight ? Mathf.Clamp01(acceleration / 66f) : 0;
            if (b.Phase == BoardingPhase.Deploying && !b.InBay) drive = BoardingState.Ramp(.06f, .32f, b.PhaseTime);
            if (b.Phase == BoardingPhase.Flying && boardingInput.Piloting) drive = Mathf.Max(drive, boardingInput.Throttle);
            float stop = Mathf.Clamp01(-acceleration / 85);
            if (b.Phase == BoardingPhase.Flying && boardingInput.Piloting) stop = Mathf.Max(stop, -boardingInput.Throttle);
            float roll = Mathf.Clamp(.42f * yaw + b.Yank * .65f, -1, 1);
            thrust = Mathf.Lerp(thrust, drive, 1 - Mathf.Exp(-10 * dt));
            braking = Mathf.Lerp(braking, flight || b.Phase == BoardingPhase.Docking ? stop : 0, 1 - Mathf.Exp(-12 * dt));
            bank = Mathf.Lerp(bank, flight && !ReducedMotion ? roll : 0, 1 - Mathf.Exp(-9 * dt));
            float travel = flight ? 1 : 0;
            if (b.Phase == BoardingPhase.Docking) travel = 1 - BoardingState.Ramp(.07f, .40f, b.PhaseTime);
            if (b.Phase == BoardingPhase.Boarding) travel = 1 - BoardingState.Ramp(8, 3, portLocal.magnitude);
            if (b.Phase == BoardingPhase.Returning) travel *= BoardingState.Ramp(.06f, .43f, b.PhaseTime);
            if (b.Phase == BoardingPhase.Deploying) travel *= BoardingState.Ramp(.04f, .33f, b.PhaseTime);
            prone = Mathf.MoveTowards(prone, travel, 5 * dt);
            prone = Mathf.Min(prone, 1 - Mathf.Max(b.Cradle, Mathf.Max(deckWeight, overheadReach)));
            if (b.InBay) prone = 0;

            if (!bayCharged && b.Door > .1f) { sound?.Combat?.RepairClick(); bayCharged = true; }
            if (wasInBay && !b.InBay && b.Phase == BoardingPhase.Deploying) sound?.Combat?.FlyerDash();
            if (!wasInBay && b.Captured) sound?.Combat?.RepairClick();
            wasInBay = b.InBay;
            if (!caughtLine && b.Yank > .18f)
            {
                caughtLine = true;
                Rumble(RumbleState.Cue.TetherCatch);
                sound?.Combat?.FlyerDash();
            }
            float jet = Mathf.Max(thrust, braking) * prone;
            sound?.Combat?.FlyerThrust(jet > .06f ? jet : -1);
        }

        void PresentLine()
        {
            if (line == null) return;
            var b = boarding;
            if (boardingFigure != null && (PullingPlate ||
                b.Tethered && b.Phase == BoardingPhase.Dismantling && deckWeight == 1))
            {
                var left = boardingFigure.LeftGrip;
                var right = boardingFigure.TetherAnchor;
                Vector3 pin = PullingPlate ? craftWorkCue.position : (left + right) * .5f
                    + boardingSuit.forward * (.24f - .10f * deckStrain) + boardingSuit.up * (.1f + .18f * deckStrain);
                line.Pry(left, right, pin, deckStrain, b.Progress);
            }
            else if (boardingFigure != null && b.Tethered &&
                (b.Phase == BoardingPhase.Flying || b.Phase == BoardingPhase.Docking) &&
                MemberDestination is Vector3 end)
            {
                float fade = b.Phase == BoardingPhase.Docking ? 1 - BoardingState.Ramp(0, .25f, b.PhaseTime) : 1;
                line.Draw(boardingFigure.TetherAnchor, end, b.Pull, b.Yank, fade);
            }
            else line.Hide();
        }
    }

    // A short wave of slack straightens into the load-bearing line. Both
    // renderers use the player's existing additive weapon shader and depth test.
    sealed class BoardingLine
    {
        const int Points = 17;
        readonly Vector3[] points = new Vector3[Points];
        readonly LineRenderer cable, halo;
        readonly Material coreMaterial, bloomMaterial;
        readonly GameObject rig;

        public BoardingLine(Transform parent)
        {
            rig = new GameObject("Boarding tether");
            rig.transform.SetParent(parent, false);
            var shader = Shader.Find("SpaceDragon/Dogfight/Weapon Energy");
            coreMaterial = new Material(shader) { name = "Tether core" };
            bloomMaterial = new Material(shader) { name = "Tether sheath" };
            cable = Strand("Core", coreMaterial);
            halo = Strand("Halo", bloomMaterial);
            Hide();
        }

        LineRenderer Strand(string name, Material material)
        {
            material.SetFloat("_Flame", 0);
            var beam = new GameObject(name).AddComponent<LineRenderer>();
            beam.transform.SetParent(rig.transform, false);
            beam.useWorldSpace = true;
            beam.sharedMaterial = material;
            beam.receiveShadows = false;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.positionCount = Points;
            beam.numCapVertices = 2;
            return beam;
        }

        public void Draw(Vector3 grip, Vector3 end, float pull, float yank, float fade)
        {
            if (fade <= 0 || (grip - end).sqrMagnitude < .1f) { Hide(); return; }
            Vector3 along = (end - grip).normalized;
            Vector3 transverse = Vector3.Cross(along, Vector3.up).normalized;
            float slack = 1 - BoardingState.Ramp(.03f, .46f, pull);
            float span = Mathf.Min(1, (end - grip).magnitude / 12);
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                float wave = Mathf.Sin(Mathf.PI * t) * span;
                Vector3 offset = (Vector3.up * .88f + transverse * Mathf.Cos(5 * t - 4 * pull)) * slack;
                offset += transverse * (.09f * yank * Mathf.Sin(10 * t - 16 * pull));
                points[i] = Vector3.Lerp(grip, end, t) + wave * offset;
            }
            float width = .017f + .014f * yank;
            float far = Mathf.Clamp(.003f * Vector3.Distance(grip, end), width, .15f);
            cable.startWidth = width; cable.endWidth = far;
            halo.startWidth = width * 3.4f; halo.endWidth = far * 3.4f;
            coreMaterial.SetColor("_Tint", new Color(1.35f, 1.58f, 1.86f, fade));
            bloomMaterial.SetColor("_Tint", new Color(.03f, .68f, 1.25f, (.36f + .42f * yank) * fade));
            cable.SetPositions(points); halo.SetPositions(points);
            cable.enabled = halo.enabled = true;
        }

        // Both wrist lines cinch into a raised V and recoil when the fitting gives.
        public void Pry(Vector3 left, Vector3 right, Vector3 lip, float strain, float progress)
        {
            float fade = BoardingState.Ramp(.01f, .11f, progress) * (1 - BoardingState.Ramp(.95f, 1, progress));
            if (fade <= 0) { Hide(); return; }
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                points[i] = t <= .5f ? Vector3.Lerp(left, lip, t * 2) : Vector3.Lerp(lip, right, 2 * t - 1);
            }
            cable.startWidth = cable.endWidth = .013f + strain * .008f;
            halo.startWidth = halo.endWidth = .052f + strain * .032f;
            coreMaterial.SetColor("_Tint", new Color(1.2f, 1.45f, 1.75f, fade));
            bloomMaterial.SetColor("_Tint", new Color(.1f + strain, .7f, 1.25f - strain, .65f * fade));
            cable.SetPositions(points); halo.SetPositions(points);
            cable.enabled = halo.enabled = true;
        }

        public void Hide() { cable.enabled = halo.enabled = false; }
        public void Release()
        {
            Release(rig); Release(coreMaterial); Release(bloomMaterial);
        }
        static void Release(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }
    }
}

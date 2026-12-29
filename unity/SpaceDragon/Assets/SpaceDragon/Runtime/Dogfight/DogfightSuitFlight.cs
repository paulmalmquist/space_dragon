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
            railReach = BoardingState.Ramp(.48f, .08f, gripY) * BoardingState.Ramp(.20f, .001f, miss);
            bay.Present(b.Door, b.Reception, b.Extension, b.InBay && gripY <= .48f ? gripY : (float?)null);

            // First and last view from an aft quarter, clear of the keel. Let
            // the same rate-limited orbit track onto the spine as the jets fire.
            if (b.ShowTransfer) seat = port.rotation * BoardingState.TransferSeat(h);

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
            if (boardingFigure == null || !b.Visible) { line.Hide(); return; }
            Vector3 right = boardingFigure.TetherAnchor;
            if (b.Phase == BoardingPhase.Dismantling && (PullingPlate || b.Tethered && deckWeight == 1))
            {
                // The crossbar follows the moving plate. Wait for it to come out
                // of the seam before lashing it, including on repeat attempts.
                if (PullingPlate && !craftWorkCue.gameObject.activeSelf) { line.Hide(); return; }
                Vector3 left = boardingFigure.LeftGrip;
                Vector3 pin = PullingPlate ? craftWorkCue.position : (left + right) * .5f
                    + boardingSuit.forward * (.24f - .10f * deckStrain) + boardingSuit.up * (.025f + .18f * deckStrain);
                Vector3 spread = PullingPlate ? craftWorkCue.right * .11f : boardingSuit.right * .046f;
                line.Pry(left, right, pin, spread, deckStrain, b.Progress, ReducedMotion);
                return;
            }

            if (b.Phase == BoardingPhase.Returning)
            {
                line.Recall(right, b.PhaseTime, ReducedMotion);
                return;
            }
            if (!CraftRun && (b.Phase == BoardingPhase.Flying || b.Phase == BoardingPhase.Docking))
            {
                var racer = BoardingEnemy(b.TargetId);
                if (racer != null && !racer.Dead && AgilePull(racer))
                {
                    Quaternion hull = racer.RolePilot.Rotation;
                    Vector3 latch = racer.Position + hull * b.Tuning.LatchOffset;
                    Vector3 delta = latch - b.Position;
                    float closing = Vector3.Dot(delta.normalized, b.Velocity - racer.RolePilot.Velocity);
                    // Feed cable before engagement. The flight rules alone decide
                    // if the cast connects and when the acceleration starts.
                    float paid = b.Tethered ? 1 : BoardingLine.Cast(delta.magnitude - b.Tuning.PullRange, closing);
                    float reel = b.Phase == BoardingPhase.Docking ? BoardingState.Ramp(.03f, .34f, b.PhaseTime) : 0;
                    // The latch is the hips target. Put the hook on the panel
                    // between the two eventual hand contacts, below that point.
                    Vector3 contact = latch + hull * new Vector3(0, -.31f, .48f);
                    line.CastTo(right, contact, paid, b.Pull, b.Yank, reel, ReducedMotion);
                    return;
                }
            }
            line.Hide();
        }
    }
}

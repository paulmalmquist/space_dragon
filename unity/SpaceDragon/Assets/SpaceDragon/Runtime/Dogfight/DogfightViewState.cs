using System;

namespace SpaceDragon.Dogfight
{
    public enum DogfightView { Chase, Cockpit, Inside, Flyer }

    [Serializable]
    public sealed class ViewSwitchTuning
    {
        // PROPOSED seconds. The hatch motion remains BoardingCameraState's responsibility.
        public float SwitchLock = .25f, SeatSeconds = .35f, EnterSeconds = .6f, ExitSeconds = .5f;
    }

    /// <summary>DF-27. One input guard and four rig weights. No camera pose, roll or input polling.</summary>
    public sealed class DogfightViewState
    {
        readonly ViewSwitchTuning tuning;
        readonly ViewSpring seat = new ViewSpring(), cabin = new ViewSpring();
        float guard;

        public DogfightView Selected { get; private set; }
        public bool Locked => guard > .000001f;
        public float Flyer { get; private set; }
        public float Inside => (1 - Flyer) * cabin.Blend;
        public float Cockpit => (1 - Flyer) * (1 - cabin.Blend) * seat.Blend;
        public float Chase => (1 - Flyer) * (1 - cabin.Blend) * (1 - seat.Blend);

        public DogfightViewState(ViewSwitchTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            if (!Valid(tuning.SwitchLock) || !Valid(tuning.SeatSeconds) ||
                !Valid(tuning.EnterSeconds) || !Valid(tuning.ExitSeconds))
                throw new ArgumentException("Invalid camera switch times.", nameof(tuning));
        }

        static bool Valid(float seconds) => seconds > 0 && !float.IsInfinity(seconds);
        public bool CanDeploy => !Locked && Selected != DogfightView.Flyer;

        public void Reset(bool cockpit)
        {
            seat.Reset(cockpit);
            cabin.Reset(false);
            Selected = cockpit ? DogfightView.Cockpit : DogfightView.Chase;
            guard = Flyer = 0;
        }

        public bool TogglePilot()
        {
            if (!CanDeploy || cabin.Active) return false;
            seat.Begin(!seat.Active, tuning.SeatSeconds);
            return SelectPilot();
        }

        public bool ToggleInside()
        {
            if (!CanDeploy) return false;
            // The underlying seat keeps settling, so exiting returns to the view we left.
            cabin.Begin(!cabin.Active, cabin.Active ? tuning.ExitSeconds : tuning.EnterSeconds);
            return SelectPilot();
        }

        bool SelectPilot()
        {
            Selected = cabin.Active ? DogfightView.Inside : seat.Active ? DogfightView.Cockpit : DogfightView.Chase;
            guard = tuning.SwitchLock;
            return true;
        }

        public bool TryDeploy()
        {
            if (!CanDeploy) return false;
            Selected = DogfightView.Flyer;
            guard = tuning.SwitchLock;
            seat.Begin(false, tuning.SeatSeconds);
            cabin.Begin(false, tuning.ExitSeconds);
            return true;
        }

        // Recovery is a simulation event, never reject it on account of the input guard.
        public void ArriveHome()
        {
            if (Selected == DogfightView.Flyer) SelectPilot();
        }

        /// <summary>Pass BoardingCameraState.Weight through the entire hatch handoff, including after return.</summary>
        public void Step(float dt, float boardingWeight, bool reducedMotion = false)
        {
            if (!FlightState.Finite(dt) || dt < 0 || !FlightState.Finite(boardingWeight)) return;
            guard = Math.Max(0, guard - dt);
            seat.Step(dt, reducedMotion);
            cabin.Step(dt, reducedMotion);
            Flyer = Math.Max(0, Math.Min(1, boardingWeight));
        }
    }
}

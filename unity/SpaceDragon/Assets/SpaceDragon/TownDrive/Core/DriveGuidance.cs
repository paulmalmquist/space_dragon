using System;

namespace SpaceDragon.TownDrive
{
    /// <summary>Read-only cues from the ordered route and the traffic clock. The
    /// shared outbound and homeward pavement cannot be distinguished by x,z.</summary>
    public readonly struct DriveGuidance
    {
        public readonly string TurnId, Direction, Destination, SignalPhase;
        public readonly double Metres, SignalMetres, Progress;
        public readonly bool Turning, SlowDown, WrongWay, ToStore, Guided;
        public readonly string HoldPrompt;

        public static bool GuideActive(DriveState state, DriveJourneyGuide guide) =>
            guide?.Enabled == true && state.routeS <= guide.ArrivalS + 8;

        public DriveGuidance(DriveRoute route, DriveState state, DriveTraffic traffic, DriveJourneyGuide guide = null)
        {
            double s = DriveMath.Wrap(state.routeS, route.Length);
            double speed = Math.Abs(state.speed);
            Guided = GuideActive(state, guide);
            HoldPrompt = !Guided ? "" : guide.WaitingForTraffic ? "Wait for traffic" : guide.AtStop ? "Stop sign" : "";
            Progress = Guided ? Math.Min(1, s / guide.ArrivalS) : state.completed ? 1 : s / route.Length;
            TurnId = Direction = SignalPhase = "";
            Destination = state.completed ? "Home again" : "Home driveway";
            Metres = state.completed ? 0 : route.Length - s;
            SignalMetres = -1;
            ToStore = Turning = SlowDown = WrongWay = false;
            if (state.completed && !Guided) return;

            var center = route.PointAtDistance(s);
            WrongWay = state.speed > 1 && Math.Abs(DriveMath.AngleDelta(state.yaw, center.yaw)) > 2.25;
            foreach (var turn in route.Data.turns)
            {
                if (s >= turn.exitS) continue;
                // The garden stop comes before the Lantana turn. Point to
                // that stop until the visit ends or the driver goes manual.
                if (Guided && turn.approachS > guide.ArrivalS)
                {
                    ToStore = true;
                    Destination = "Home Depot  ·  Garden center";
                    Metres = Math.Max(0, guide.ArrivalS - s);
                    break;
                }
                TurnId = turn.id;
                Direction = turn.direction;
                // Use the street beyond the whole curve. The arterial centre and
                // the label change can be separated by several car lengths.
                Destination = turn.approachS >= route.Data.bulbStartS ? "Home turnaround" : route.LabelAt(turn.exitS + .1);
                Metres = Math.Max(0, turn.approachS - s);
                Turning = Metres <= Math.Max(1.5, speed * .4);
                break;
            }
            // A comfort hint only. The same speed profile drives assist and no
            // signalling or navigation data changes the car, clock or checkpoint.
            double ahead = Math.Min(route.Length - .01, s + speed * 2.4);
            double target = Math.Min(route.RecommendedSpeedAt(s), route.RecommendedSpeedAt(ahead));
            SlowDown = state.speed > target + 1.5;
            if (traffic == null || WrongWay || state.speed < -.05) return;
            foreach (var signal in traffic.Signals)
            {
                double distance = signal.s - s;
                if (distance < 0 || distance > Math.Max(40, speed * 4.5) ||
                    (SignalMetres >= 0 && distance >= SignalMetres)) continue;
                SignalMetres = distance;
                SignalPhase = DriveTraffic.Phase(signal, traffic.ElapsedSeconds);
            }
        }
    }
}

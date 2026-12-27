using System;

namespace SpaceDragon.TownDrive
{
    /// <summary>
    /// A walk from the parked van to the low shelf in aisle 55 and back.
    /// Coordinates are metres from the garden entrance. Only an explicit interaction
    /// in reach can recover the piece, even during an assisted walk or replay.
    /// </summary>
    public sealed class DriveGarden
    {
        public const double FragmentX = 1.96, FragmentY = 1.27, FragmentZ = 32;
        public const double StartZ = -13, AisleHalfWidth = 1.36, EndZ = 37.4;
        private const double Reach = 3.35;
        private double turnStarted;
        public double X { get; private set; }
        public double Z { get; private set; } = StartZ;
        public double Time { get; private set; }
        public double Stride { get; private set; }
        public bool Walking { get; private set; }
        public bool Automatic { get; private set; }
        public bool Collected { get; private set; }
        public double FoundAt { get; private set; }
        public bool PreviouslyFound { get; }
        public bool Returning { get; private set; }
        public double DelayBeforeReturn => turnStarted - FoundAt;
        public bool CanBeginReturn => Collected && !Returning && Time - FoundAt >= 1 - 1e-9;
        public double ReturnTurn { get; private set; }
        public bool AtVan => Returning && ReturnTurn == 1 && Z == StartZ && X == 0;
        public double Distance => DriveMath.Hypot(FragmentX - X, FragmentZ - Z);
        public bool Close => !Collected && Distance <= Reach;
        public double Signal => Collected ? 0 : SignalAt(Distance);

        public DriveGarden(bool previouslyFound = false) => PreviouslyFound = previouslyFound;

        public static double SignalAt(double distance) =>
            DriveMath.Clean((FragmentZ - StartZ - distance) / (FragmentZ - StartZ - Reach), 0, 1);

        public double Focus
        {
            get
            {
                double t = DriveMath.Clamp((Z - 24) / 6, 0, 1);
                return t * t * (3 - 2 * t);
            }
        }

        public string Hint
        {
            get
            {
                if (AtVan) return "Get in van";
                if (Returning || CanBeginReturn) return Automatic ? "Stop walking" : "Walk to van";
                if (Collected) return "Dragon piece recovered";
                if (Close) return "Pick up the dragon piece";
                if (Automatic) return "Stop walking";
                if (Z < 0) return "Cross to the garden center";
                if (Z < 9) return "Follow the signal past the flowers";
                if (Z < 20) return "Go through the covered entrance";
                return "Find the yellow bags on the right";
            }
        }

        // Jog Road on approach or the first stretch of Lantana after the turn.
        // Also check the physical van against the road so stale progress cannot
        // trigger a visit after respawning elsewhere.
        public static bool Nearby(DriveRoute route, DriveState state)
        {
            if (route == null || state == null || !DriveMath.Finite(state.routeS)) return false;
            foreach (var point in route.Data.checkpoints)
            {
                if (point == null || point.id != "leg-3") continue;
                if (!DriveMath.Finite(point.s) || state.routeS < point.s - 155 || state.routeS > point.s + 95)
                    return false;
                var road = route.PointAtDistance(state.routeS);
                double margin = DriveRoute.RoadHalfWidth(route.Data.sections[road.sectionIndex]) + 2;
                return DriveMath.Hypot(state.x - road.x, state.z - road.z) <= margin;
            }
            return false;
        }

        public static bool CanEnter(DriveRoute route, DriveState state) =>
            state != null && Math.Abs(state.speed) <= .15 && Nearby(route, state);

        public void StopWalking()
        {
            Automatic = Walking = false;
        }

        public bool BeginReturn()
        {
            if (!CanBeginReturn) return false;
            turnStarted = Time;
            Walking = false;
            Returning = Automatic = true;
            return true;
        }

        public void ToggleReturnAssist()
        {
            if (!Returning || AtVan) return;
            if (Automatic) StopWalking();
            else Automatic = true;
        }

        /// <summary>Returns true exactly once per visit, on the pickup itself.</summary>
        public bool Use()
        {
            if (Collected) return false;
            if (!Close)
            {
                Automatic = !Automatic;
                return false;
            }
            StopWalking();
            Collected = true;
            FoundAt = Time;
            return true;
        }

        public void Step(DriveInput input)
        {
            if (input.paused)
            {
                StopWalking();
                return;
            }
            Time += DriveSimulation.StepSeconds;
            double forward = DriveMath.Clean(input.throttle, 0, 1) - DriveMath.Clean(input.brake, 0, 1);
            double side = DriveMath.Clean(input.steer, -1, 1);
            if (input.throttle > .05 || input.brake > .05 || (Returning && Math.Abs(side) > .05))
                Automatic = false;
            if (Returning && ReturnTurn < 1)
            {
                // Finish turning in place, even if the player cancels the walk.
                double t = (Time - turnStarted) / 1.5;
                ReturnTurn = t >= 1 - 1e-9 ? 1 : t * t * (3 - 2 * t);
                if (AtVan) StopWalking();
                return;
            }
            if (Automatic) forward = 1;
            double speed = Z > 26 ? 1.57 : 2.04;
            double step = speed * DriveSimulation.StepSeconds;
            double oldX = X, oldZ = Z;
            if (Returning && forward > 0 && (Automatic || Z - StartZ <= 3))
            {
                // Aim a few metres ahead on the centre line. The same short
                // approach from either edge meets the door animation exactly.
                double ahead = Math.Min(3, Z - StartZ);
                double distance = DriveMath.Hypot(X, ahead);
                if (distance <= step * forward)
                {
                    X = 0;
                    Z = StartZ;
                }
                else
                {
                    double fraction = step * forward / distance;
                    X -= X * fraction;
                    Z -= ahead * fraction;
                }
            }
            else
            {
                step *= (Returning ? -1 : 1) / Math.Max(1, DriveMath.Hypot(forward, side));
                X = DriveMath.Clamp(X + side * step, -AisleHalfWidth, AisleHalfWidth);
                // Keep the shelf in sight until a deliberate pickup. From the
                // far edge of the aisle even a player holding forward is in reach.
                Z = DriveMath.Clamp(Z + forward * step, StartZ, Collected ? EndZ : FragmentZ - .06);
            }
            double travel = DriveMath.Hypot(X - oldX, Z - oldZ);
            Walking = travel > .0001;
            Stride += travel / .76;
            if (AtVan) StopWalking();
            else if (Automatic && (Close || !Walking)) Automatic = false;
        }
    }

    /// <summary>
    /// One local practice marker. A replay cannot create another item, touch
    /// campaign or road saves, or overwrite a marker this build cannot read.
    /// </summary>
    public sealed class DriveGardenSave
    {
        public const string Key = "space-dragon.unity.drive.garden.v1";
        private const string Marker = "garden-fragment";
        private readonly Func<string, string> read;
        private readonly Action<string, string> write;
        private readonly Action flush;
        public bool Found { get; private set; }
        public bool Saved { get; private set; }
        private bool retry, needsFlush;

        public DriveGardenSave(Func<string, string> read, Action<string, string> write, Action flush)
        {
            this.read = read;
            this.write = write;
            this.flush = flush;
            try { Found = Saved = read?.Invoke(Key) == Marker; }
            catch (Exception) { /* Storage may be unavailable. The visit can still proceed. */ }
        }

        public bool Record()
        {
            if (Found) return Saved;
            Found = true;
            retry = true;
            return RetryPending();
        }

        public bool RetryPending()
        {
            if (!retry || read == null || write == null || flush == null) return false;
            try
            {
                string current = read(Key);
                if (current != null && current != Marker)
                {
                    retry = false;
                    return false;
                }
                if (current == null)
                {
                    needsFlush = true;
                    write(Key, Marker);
                }
                // A previous flush may have failed with the marker still in memory.
                if (needsFlush)
                {
                    flush();
                    needsFlush = false;
                    current = read(Key);
                }
                Saved = current == Marker;
                retry = current == null;
            }
            catch (Exception) { Saved = false; }
            return Saved;
        }
    }
}

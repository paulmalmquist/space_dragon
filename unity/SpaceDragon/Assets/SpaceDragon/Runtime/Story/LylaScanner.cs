using System;
using System.Collections.Generic;

namespace SpaceDragon.FirstContact
{
    // One point per object. Three iguanas in the same sweep need independent rings.
    internal enum ScanPoint
    {
        None, Mailbox, Cloud, Rock, BlockBin, ReadingRug, JammedBlock, Tower, Slide, SecretSpot,
        PlaygroundIguana, BluePole, CartGap, RoofDrip, FirstIguana, SecondIguana, ThirdIguana,
        MosquitoDrones, OverturnedIguana, TidyBot
    }

    internal enum ScanKind { None, Place, Route, Mechanism, Machine, Inside }
    internal enum GoldSpot { None, Back, Casing }

    // Cue identifiers only. No captions, dialogue or asset paths in scan answers.
    internal enum ScanPicture
    {
        None, Mailbox, Cloud, Rock, ShimmeringBlocks, AlphabetRug, SidewaysBlock, ClimbingTower,
        SlideShortcut, FenceGap, BluePole, IceMachineShortcut, DrippingRoof, Ring,
        RunsAndHides, PassesWing, Dives, EmptyMachine, CoreSymbol, ReachingHands, SleepingOtter
    }

    internal enum ScanSound { None, NothingHere, Ding, RisingDing, Rattle, Drip, Hum, Skitter, Whine, Chime }

    internal readonly struct ScanCue
    {
        public readonly ScanPicture Picture;
        public readonly ScanSound Sound;

        public bool Complete => Picture != ScanPicture.None && Sound != ScanSound.None && Sound != ScanSound.NothingHere;

        public ScanCue(ScanPicture picture, ScanSound sound)
        {
            Picture = picture;
            Sound = sound;
        }
    }

    internal readonly struct ScanReading
    {
        public readonly ScanPoint Point;
        public readonly ScanKind Kind;
        public readonly GoldSpot Spot;
        public readonly ScanCue Main, Tell, Inside;

        public ScanReading(ScanPoint point, ScanKind kind, ScanPicture picture, ScanSound sound = ScanSound.Ding)
        {
            Point = point;
            Kind = kind;
            Spot = GoldSpot.None;
            Main = new ScanCue(picture, sound);
            Tell = Inside = default;
        }

        public ScanReading(ScanPoint point, GoldSpot spot, ScanCue tell, ScanCue inside)
        {
            Point = point;
            Kind = ScanKind.Machine;
            Spot = spot;
            Main = new ScanCue(ScanPicture.Ring, ScanSound.RisingDing);
            Tell = tell;
            Inside = inside;
        }
    }

    // One scanner per encounter. The chapter supplies the point under the visor
    // or the current guided point. It owns visibility, aiming and story timing.
    internal sealed class LylaScanner
    {
        private readonly Dictionary<ScanPoint, ScanReading> active = new Dictionary<ScanPoint, ScanReading>();
        private readonly HashSet<ScanPoint> found = new HashSet<ScanPoint>();
        private StoryAssist assist;

        public LylaScanner(params ScanReading[] targets)
        {
            foreach (var target in targets)
            {
                if (target.Point == ScanPoint.None || target.Kind == ScanKind.None || !target.Main.Complete)
                    throw new ArgumentException("A scan point needs a picture and sound.", nameof(targets));
                if (target.Kind == ScanKind.Machine &&
                    (target.Spot == GoldSpot.None || !target.Tell.Complete || !target.Inside.Complete))
                    throw new ArgumentException("A machine needs a gold spot, tell and inside cue.", nameof(targets));
                active.Add(target.Point, target);
            }
        }

        public IEnumerable<ScanPoint> Points => active.Keys;

        public ScanReading Scan(ScanPoint point)
        {
            if (!active.TryGetValue(point, out var result))
                return new ScanReading(ScanPoint.None, ScanKind.None, ScanPicture.None, ScanSound.NothingHere);
            if (found.Add(point)) assist.NextTarget();
            return result;
        }

        // The Hum's ten idle seconds, fourteen steering and four after a helped find.
        // A sustained hint must not keep sounding the same answer every frame.
        public ScanReading Help(float seconds, bool steering, ScanPoint guide)
        {
            if (!active.ContainsKey(guide) || found.Contains(guide)) return default;
            return assist.Step(seconds, steering, 10, 4) ? Scan(guide) : default;
        }

        public bool IsMarked(ScanPoint point) =>
            found.Contains(point) && active.TryGetValue(point, out var target) && target.Spot != GoldSpot.None;

        public bool Hit(ScanPoint point, GoldSpot spot) =>
            IsMarked(point) && active[point].Spot == spot && active.Remove(point);

        public bool Free(ScanPoint point) =>
            active.TryGetValue(point, out var target) && target.Kind == ScanKind.Machine && active.Remove(point);
    }

    // Storybook CH03 and CH06. These are authored rule inputs, not scene bindings.
    internal static class LylaScans
    {
        // SD-147: the neighbor builds empty robots. The ring goes on the gold,
        // never on a real animal or a sleeper. Luna still discovers Unplug herself.
        private static readonly ScanCue Empty = new ScanCue(ScanPicture.EmptyMachine, ScanSound.Ding);

        public static LylaScanner Walk() => new LylaScanner(
            new ScanReading(ScanPoint.Mailbox, ScanKind.Place, ScanPicture.Mailbox),
            new ScanReading(ScanPoint.Cloud, ScanKind.Place, ScanPicture.Cloud),
            new ScanReading(ScanPoint.Rock, ScanKind.Place, ScanPicture.Rock));

        public static LylaScanner Classroom() => new LylaScanner(
            new ScanReading(ScanPoint.BlockBin, ScanKind.Mechanism, ScanPicture.ShimmeringBlocks),
            new ScanReading(ScanPoint.ReadingRug, ScanKind.Place, ScanPicture.AlphabetRug),
            new ScanReading(ScanPoint.JammedBlock, ScanKind.Mechanism, ScanPicture.SidewaysBlock, ScanSound.Rattle));

        public static LylaScanner Playground() => new LylaScanner(
            new ScanReading(ScanPoint.Tower, ScanKind.Place, ScanPicture.ClimbingTower),
            new ScanReading(ScanPoint.Slide, ScanKind.Route, ScanPicture.SlideShortcut),
            new ScanReading(ScanPoint.SecretSpot, ScanKind.Place, ScanPicture.FenceGap),
            new ScanReading(ScanPoint.PlaygroundIguana, GoldSpot.Back,
                new ScanCue(ScanPicture.RunsAndHides, ScanSound.Skitter), Empty));

        private static ScanReading Chase(ScanPoint point) => new ScanReading(point, GoldSpot.Back,
            new ScanCue(ScanPicture.PassesWing, ScanSound.Skitter), Empty);

        public static LylaScanner ParkingLot() => new LylaScanner(
            new ScanReading(ScanPoint.BluePole, ScanKind.Place, ScanPicture.BluePole),
            new ScanReading(ScanPoint.CartGap, ScanKind.Route, ScanPicture.IceMachineShortcut, ScanSound.Hum),
            new ScanReading(ScanPoint.RoofDrip, ScanKind.Place, ScanPicture.DrippingRoof, ScanSound.Drip),
            Chase(ScanPoint.FirstIguana), Chase(ScanPoint.SecondIguana), Chase(ScanPoint.ThirdIguana),
            new ScanReading(ScanPoint.MosquitoDrones, GoldSpot.Casing,
                new ScanCue(ScanPicture.Dives, ScanSound.Whine), Empty));

        // One pass at the hedge rings the three robots independently.
        public static ScanReading[] HedgeSweep(LylaScanner lot) => new[]
        {
            lot.Scan(ScanPoint.FirstIguana), lot.Scan(ScanPoint.SecondIguana), lot.Scan(ScanPoint.ThirdIguana)
        };

        // The deeper look is a separate beat under the cart corral, after the wing.
        public static LylaScanner AfterWing() => new LylaScanner(
            new ScanReading(ScanPoint.OverturnedIguana, ScanKind.Inside, ScanPicture.CoreSymbol, ScanSound.Chime));
    }
}

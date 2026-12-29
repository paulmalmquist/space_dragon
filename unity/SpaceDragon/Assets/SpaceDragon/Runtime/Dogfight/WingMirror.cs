using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>Applies <see cref="WingMirrorMath"/> to the dragon's wing chain after each animated pose.
    /// On by default. <c>-wingMirror left</c> makes the left wing the master, <c>-wingMirror off</c> shows the clips as authored.</summary>
    public sealed class WingMirror
    {
        public enum Master { Right, Left, Off }
        public static Master Requested
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                var args = Environment.GetCommandLineArgs();
#else
                var args = new string[0]; // the web player has no command line
#endif
                int i = Array.IndexOf(args, "-wingMirror");
                if (i < 0 || i + 1 >= args.Length) return Master.Right;
                return args[i + 1] == "off" ? Master.Off : args[i + 1] == "left" ? Master.Left : Master.Right;
            }
        }

        readonly List<(Transform master, Transform follower)> pairs = new List<(Transform, Transform)>();
        public int PairCount => pairs.Count;
        public int SkippedPairs { get; }

        /// <summary>Call while the model is at its imported rest pose.</summary>
        public WingMirror(Transform model, Master master)
        {
            if (model == null || master == Master.Off) return;
            var byName = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName.Add(t.name, t);
            string from = master == Master.Right ? ".r" : ".l", to = master == Master.Right ? ".l" : ".r";
            foreach (var pair in byName)
            {
                if (!pair.Key.EndsWith(from, StringComparison.Ordinal) || !WingMirrorMath.IsWingBone(pair.Key)) continue;
                if (!byName.TryGetValue(pair.Key.Substring(0, pair.Key.Length - 2) + to, out var follower)) continue;
                var m = pair.Value;
                if (WingMirrorMath.RestPositionGap(m.localPosition, follower.localPosition) > WingMirrorMath.RestPositionTolerance ||
                    WingMirrorMath.RestRotationGap(m.localRotation, follower.localRotation) > WingMirrorMath.RestRotationToleranceDegrees)
                { SkippedPairs++; continue; }
                pairs.Add((m, follower));
            }
        }

        /// <summary>Run after the clip pose, before anything reads the wing sockets.</summary>
        public void Apply()
        {
            foreach (var (master, follower) in pairs)
            {
                follower.localPosition = WingMirrorMath.Mirror(master.localPosition);
                follower.localRotation = WingMirrorMath.Mirror(master.localRotation);
                follower.localScale = master.localScale;
            }
        }
    }
}

using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Paul, December 28: "the left burner on the dragon is asymmetrical with the one on the right."
    /// The cause is the Oscar flight clips, not the burners: the rest rig is an exact mirror (62 of 62
    /// .l/.r bone pairs), but the Flight, Glide and Boost clips swing the two wings differently (the left
    /// hand turns up to 116° from rest, the right 78°; in Glide the right wingtip sits 0.6 m off the left's
    /// mirror). The burners hang from the wingtip sockets, so they inherit it.
    /// Fix: after the clip is applied, the follower wing takes the master wing's pose, mirrored across the
    /// dragon's centre plane. For a bone pair whose rest poses are mirror images, the mirror of a local pose
    /// is position (-x, y, z) and rotation (x, -y, -z, w). The same formula holds before and after glTFast's
    /// X flip, because that flip is the same reflection. Pure math, testable outside Unity.
    /// </summary>
    public static class WingMirrorMath
    {
        public static Vector3 Mirror(Vector3 local) => new Vector3(-local.x, local.y, local.z);
        public static Quaternion Mirror(Quaternion local) => new Quaternion(local.x, -local.y, -local.z, local.w);

        /// <summary>Angle in degrees between a follower's rest rotation and the mirror of its master's.</summary>
        public static float RestRotationGap(Quaternion master, Quaternion follower)
        {
            var m = Mirror(master);
            float dot = Mathf.Abs(m.x * follower.x + m.y * follower.y + m.z * follower.z + m.w * follower.w);
            float a = Mathf.Sqrt(m.x * m.x + m.y * m.y + m.z * m.z + m.w * m.w), b = Mathf.Sqrt(follower.x * follower.x + follower.y * follower.y + follower.z * follower.z + follower.w * follower.w);
            if (a < 1e-6f || b < 1e-6f) return 180;
            return 2 * Mathf.Acos(Mathf.Min(1, dot / (a * b))) * Mathf.Rad2Deg;
        }

        public static float RestPositionGap(Vector3 master, Vector3 follower) => Vector3.Distance(Mirror(master), follower);

        /// <summary>A rig pair is mirrored only when both rests already match within these limits.</summary>
        public const float RestPositionTolerance = .002f, RestRotationToleranceDegrees = .5f;

        /// <summary>The wing chain: arm, forearm, hand, shoulder, feather and wing bones (not legs, tail or sockets).</summary>
        public static bool IsWingBone(string name)
        {
            if (string.IsNullOrEmpty(name) || name.StartsWith("socket_", System.StringComparison.Ordinal)) return false;
            string n = name.ToLowerInvariant();
            if (!(n.EndsWith(".l") || n.EndsWith(".r"))) return false;
            return n.Contains("arm") || n.Contains("hand") || n.Contains("shoulder") || n.Contains("feather") || n.Contains("wing");
        }
    }
}

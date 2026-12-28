using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// How chapter one is filmed: nobody's head is cut off and the camera never whips round. And three looks that wait,
    /// switched off, for a Windows comparison: the palms' soft shade, the pink puddle and the flames under the boots.
    /// Every limit comes with a proof that the old way breaks it. The limits were set on December 28, 2026.
    /// </summary>
    public sealed class ShotTests
    {
        private const int WalkOut = 2, Puddle = 6, Unfold = 7, Fly = 8;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Dictionary<string, Framing> filmed = new Dictionary<string, Framing>();

        [TearDown] public void AsShipped() { StoryEye.Old(null); StoryEye.New(null); OfflineFilm.Taking = false; }

        /// <summary>Each stretch is filmed once, however many tests look at it. The take is the one Windows records.</summary>
        private static Framing Film(string old, bool take, int first = 0, int last = 10)
        {
            string key = $"{(old == null ? "new" : "old " + old)} camera, {(take ? "recorded take" : "played by itself")}, {first}-{last}";
            if (!filmed.TryGetValue(key, out var framing))
            {
                StoryMoves.Old(null); StoryEye.Old(old);
                var chapter = new Chapter(first, take); filmed[key] = framing = new Framing(chapter); int frame = 0;
                while (!chapter.Over && !OfflineFilm.Done && chapter.Beat <= last && frame++ < 60 * 420) { chapter.Frame(1 / 60f); if (!chapter.Over) framing.Watch(); }
            }
            var worst = framing.looks.OrderByDescending(l => l.headless).First();
            TestContext.WriteLine($"{key} at 60: {framing.shots.Count} shots, {framing.Faults(.5f).Select(l => l.shot).Distinct().Count()} with somebody's eyes cut off for half a second or more, longest {worst.headless:F2} s, fastest turn {framing.swings.Max(s => s.fastest):F0} degrees a second");
            return framing;
        }

        // ---- the camera ---------------------------------------------------------------------------------

        [TestCase(true, 50, Category = "shots1"), TestCase(false, 70, Category = "shots2")]
        public void NobodysHeadIsCutOff(bool take, int shots)
        {
            var film = Film(null, take);
            Assert.That(film.shots.Count, Is.GreaterThan(shots), "shots in the chapter");
            Assert.That(film.Faults(.5f).Select(l => l.ToString()), Is.Empty, "somebody's chest is in the picture and their eyes aren't");
        }

        [TestCase(true, Category = "shots1"), TestCase(false, Category = "shots2")]
        public void TheCameraNeverWhipsRound(bool take)
        {
            var fast = Film(null, take).swings.OrderByDescending(s => s.fastest).First();
            Assert.That(fast.fastest, Is.LessThan(110f), $"degrees a second within one shot: {fast}");
        }

        [Test, Category("shots3")]
        public void TheOldCameraCutHeadsOffAndWhippedRound()
        {
            var film = Film("heads", true, WalkOut, Unfold);
            Assert.That(film.Faults(.5f).Select(l => l.shot).Distinct().Count(), Is.GreaterThanOrEqualTo(5), "the check must catch the old camera, or it proves nothing");
            Assert.That(film.swings.Max(s => s.fastest), Is.GreaterThan(140f), "and its swing through the family");
        }

        private static (float tilt, float wider) Fit(float half, params (float top, float low)[] people)
        {
            StoryEye.Fit(people.Select(p => new StoryEye.Head { top = p.top, low = p.low }).ToList(), half, out float tilt, out float wider);
            return (tilt, wider);
        }

        [Test]
        public void TheCameraMovesNoMoreThanItHasTo()
        {
            Assert.That(Fit(12), Is.EqualTo((0f, 0f)), "nobody in the shot");
            Assert.That(Fit(12, (11.9f, 2)), Is.EqualTo((0f, 0f)), "everybody already fits");
            var (tilt, wider) = Fit(12, (15, 5)); Assert.That(tilt, Is.EqualTo(3).Within(.001)); Assert.That(wider, Is.Zero, "a tilt is enough");
            (tilt, wider) = Fit(12, (16, 4), (-4, -11)); Assert.That(12 + wider + tilt, Is.EqualTo(16).Within(.001), "the tall one's head is in"); Assert.That(tilt - 12 - wider, Is.LessThanOrEqualTo(-11 + .001), "and the small one stays in");
            Assert.That(Fit(12, (60, 30)), Is.EqualTo((0f, 0f)), "somebody too near to fit is left out");
            var alone = Fit(12, (15, 5)); Assert.That(Fit(12, (15, 5), (60, 30)), Is.EqualTo(alone), "and doesn't spoil it for the others");
        }

        // ---- the palms' shade ------------------------------------------------------------------------------

        private static T Read<T>(object from, string name)
        {
            for (var type = from.GetType(); type != null; type = type.BaseType) { var field = type.GetField(name, Hidden); if (field != null) return (T)field.GetValue(from); }
            throw new MissingFieldException(from.GetType().Name, name);
        }

        private static Chapter Start(int scene, string looks) { StoryMoves.Old(null); StoryEye.New(looks); return new Chapter(scene); }
        private static StorySet Yard(string looks) => Read<StorySet>(Start(WalkOut, looks).Stage, "yard");
        private static int Faces(MeshRenderer piece) { var mesh = piece.GetComponent<MeshFilter>().sharedMesh; return Enumerable.Range(0, mesh.subMeshCount).Sum(s => mesh.GetTriangles(s).Length / 3); }

        /// <summary>
        /// The real moon is half a degree wide. Rays to points spread over its disc say how much of it each place sees, and
        /// the soft shade has to agree. The live shadow, which knows one point only, doesn't.
        /// </summary>
        [Test, Category("shade")]
        public void ThePalmsShadeMatchesTheRealMoon()
        {
            var yard = Yard(null); var leaves = yard["leaves"].GetComponent<MeshFilter>().sharedMesh; var points = leaves.vertices;
            var high = new List<int>(); var all = leaves.triangles;
            for (int i = 0; i < all.Length; i += 3) if (points[all[i]].y > StoryShade.Crown && points[all[i + 1]].y > StoryShade.Crown && points[all[i + 2]].y > StoryShade.Crown) { high.Add(all[i]); high.Add(all[i + 1]); high.Add(all[i + 2]); }
            var light = Quaternion.LookRotation((Vector3)typeof(StoryNight).GetField("Moon", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)); var back = Quaternion.Inverse(light);
            var past = StoryShade.Past(points, high.ToArray(), light); var seen = points.Select(p => back * (p - StoryShade.Middle)).ToArray();
            // Three meters by one and a half, facing the moon, where the family stands.
            Vector3 stand = back * (new Vector3(3.7f, 1.1f, 2.2f) - StoryShade.Middle); var soft = new List<float>(); var real = new List<float>(); var hard = new List<float>();
            for (float y = -.75f; y <= .751f; y += .125f) for (float x = -1.5f; x <= 1.51f; x += .125f)
            {
                var at = stand + new Vector3(x, y, 0); real.Add(Moonlight(seen, high, at, 40)); hard.Add(Moonlight(seen, high, at, 1));
                float px = (at.x / StoryShade.Size + .5f) * StoryShade.Pixels - .5f, py = (at.y / StoryShade.Size + .5f) * StoryShade.Pixels - .5f; int l = Mathf.FloorToInt(px), t = Mathf.FloorToInt(py); float r = px - l, u = py - t;
                float P(int dx, int dy) => past[(t + dy) * StoryShade.Pixels + l + dx];
                soft.Add((P(0, 0) * (1 - r) + P(1, 0) * r) * (1 - u) + (P(0, 1) * (1 - r) + P(1, 1) * r) * u);
            }
            (float off, float like) Against(List<float> a)
            {
                float ma = a.Average(), mr = real.Average(); double ar = 0, aa = 0, rr = 0; for (int i = 0; i < a.Count; i++) { ar += (a[i] - ma) * (real[i] - mr); aa += (a[i] - ma) * (a[i] - ma); rr += (real[i] - mr) * (real[i] - mr); }
                return (a.Zip(real, (x, y) => Mathf.Abs(x - y)).Average(), (float)(ar / Math.Sqrt(aa * rr)));
            }
            var now = Against(soft); var old = Against(hard);
            TestContext.WriteLine($"new shade at {real.Count} places: {now.off:F3} off the real moon on average, alike {now.like:F3}; live shadows {old.off:F3} off, alike {old.like:F3}; {high.Count / 3} leaf triangles");
            Assert.That(real.Max() - real.Min(), Is.GreaterThan(.3f), "light and shade have to meet here, or it proves nothing");
            Assert.That(now.off, Is.LessThan(.08f), "of the moon's light"); Assert.That(now.like, Is.GreaterThan(.93f), "in the same places");
            Assert.That(old.off, Is.GreaterThan(2.5f * now.off), "the check must catch the hard stripes, or it proves nothing");
        }

        /// <summary>The part of the moon a place sees between the leaves. Everything is seen from the moon, which is at -z.</summary>
        private static float Moonlight(Vector3[] seen, List<int> faces, Vector3 at, int rays)
        {
            const float wide = .00465f; int free = 0; float reach = 20 * wide;
            var near = new List<int>();
            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 a = seen[faces[i]], b = seen[faces[i + 1]], c = seen[faces[i + 2]];
                if (Mathf.Min(a.x, Mathf.Min(b.x, c.x)) < at.x + reach && Mathf.Max(a.x, Mathf.Max(b.x, c.x)) > at.x - reach && Mathf.Min(a.y, Mathf.Min(b.y, c.y)) < at.y + reach && Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > at.y - reach && a.z < at.z) near.Add(i);
            }
            for (int k = 0; k < rays; k++)
            {
                float r = rays == 1 ? 0 : wide * Mathf.Sqrt((k + .5f) / rays), turn = k * 2.39996f, sx = r * Mathf.Cos(turn), sy = r * Mathf.Sin(turn); bool open = true;
                foreach (int i in near)
                {
                    float X(int c) => seen[faces[i + c]].x - at.x - (at.z - seen[faces[i + c]].z) * sx;
                    float Y(int c) => seen[faces[i + c]].y - at.y - (at.z - seen[faces[i + c]].z) * sy;
                    float ax = X(0), ay = Y(0), bx = X(1), by = Y(1), cx = X(2), cy = Y(2), e = ax * by - ay * bx, f = bx * cy - by * cx, g = cx * ay - cy * ax;
                    if (e >= 0 && f >= 0 && g >= 0 || e <= 0 && f <= 0 && g <= 0) { open = false; break; }
                }
                if (open) free++;
            }
            return free / (float)rays;
        }

        [Test, Category("shade")]
        public void OnlyThePalmCrownsLeaveTheLiveShadows()
        {
            var old = Yard(null); var now = Yard("moon");
            Assert.That(old["leaves"].shadowCastingMode, Is.EqualTo(ShadowCastingMode.On), "as shipped"); Assert.Throws<KeyNotFoundException>(() => _ = old["leaves.crowns"]);
            Assert.That(now["leaves"].shadowCastingMode, Is.EqualTo(ShadowCastingMode.On), "bushes keep their shadows"); Assert.That(now["leaves.crowns"].shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(Faces(now["leaves"]) + Faces(now["leaves.crowns"]), Is.EqualTo(Faces(old["leaves"])), "no leaf is lost"); Assert.That(Faces(now["leaves.crowns"]), Is.GreaterThan(20000));
            Assert.That(now["leaves"].GetComponent<MeshFilter>().sharedMesh.GetTriangles(0).Length + now["leaves"].GetComponent<MeshFilter>().sharedMesh.GetTriangles(1).Length, Is.GreaterThan(0), "and the bushes are still there");
        }

        [Test, Category("shade")]
        public void TheShadeStaysInTheYard()
        {
            bool Shaded(Chapter chapter) => Read<StoryLook>(chapter.Stage, "look").key.cookie != null;
            var ground = Start(WalkOut, "moon"); ground.Frame(1 / 60f); Assert.That(Shaded(ground), "in the yard");
            var plain = Start(WalkOut, null); plain.Frame(1 / 60f); Assert.That(!Shaded(plain), "as shipped");
            var sky = Start(Fly, "moon"); int over = 0, shaded = 0;
            for (int frame = 0; frame < 60 * 45 && sky.Beat <= Fly; frame++) { sky.Frame(1 / 60f); if (sky.Lens.position.magnitude < 60) continue; over++; if (Shaded(sky)) shaded++; }
            Assert.That(over, Is.GreaterThan(300), "frames far from home"); Assert.That(shaded, Is.Zero, "over the town, the yard's palms shade nobody");
            var look = Read<StoryLook>(ground.Stage, "look"); look.Restore(); Assert.That(look.key.cookie, Is.Null, "the light goes back the way it came");
        }

        // ---- the puddle ----------------------------------------------------------------------------------------

        /// <summary>The outline of a flat shape, as closed loops of places seen from above.</summary>
        private static List<List<Vector2>> Outline(Vector3[] points, int[] faces)
        {
            var place = new Dictionary<(int, int), int>(); var at = new List<Vector2>();
            int Point(int i) { var key = (Mathf.RoundToInt(points[i].x * 5000), Mathf.RoundToInt(points[i].z * 5000)); if (!place.TryGetValue(key, out int n)) { place[key] = n = at.Count; at.Add(new Vector2(points[i].x, points[i].z)); } return n; }
            var edges = new Dictionary<(int, int), int>();
            for (int i = 0; i + 2 < faces.Length; i += 3)
            {
                int a = Point(faces[i]), b = Point(faces[i + 1]), c = Point(faces[i + 2]); if (a == b || b == c || c == a) continue;
                foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) }) { var key = p < q ? (p, q) : (q, p); edges.TryGetValue(key, out int n); edges[key] = n + 1; }
            }
            var next = new Dictionary<int, List<int>>();
            foreach (var edge in edges.Where(e => e.Value == 1).Select(e => e.Key)) foreach (var (p, q) in new[] { (edge.Item1, edge.Item2), (edge.Item2, edge.Item1) }) { if (!next.TryGetValue(p, out var to)) next[p] = to = new List<int>(); to.Add(q); }
            var loops = new List<List<Vector2>>(); var used = new HashSet<int>();
            foreach (int start in next.Keys)
            {
                if (!used.Add(start)) continue; var loop = new List<Vector2> { at[start] }; int now = start;
                while (true) { int on = next[now].FirstOrDefault(n => !used.Contains(n), -1); if (on < 0) break; used.Add(now = on); loop.Add(at[now]); }
                if (loop.Count > 2) loops.Add(loop);
            }
            return loops;
        }

        /// <summary>The sharpest corner in degrees, walked in steps of two centimeters, away from places that are covered.</summary>
        private static float Sharpest(List<Vector2> loop, Func<Vector2, bool> hidden)
        {
            var walk = new List<Vector2>(); float left = 0; const float step = .02f;
            for (int i = 0; i < loop.Count; i++) { Vector2 a = loop[i], b = loop[(i + 1) % loop.Count]; float far = (b - a).magnitude; while (left < far) { walk.Add(a + (b - a) * (left / far)); left += step; } left -= far; }
            float worst = 0; int n = walk.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = walk[(i + n - 1) % n], b = walk[i], c = walk[(i + 1) % n]; if (hidden(b)) continue;
                worst = Mathf.Max(worst, Vector3.Angle(b - a, c - b));
            }
            return worst;
        }

        private static (float pool, float trail, Mesh slick) Spill(string looks)
        {
            var stage = Start(Puddle, looks).Stage; Mesh Of(string field) => Read<MeshRenderer>(stage, field).GetComponent<MeshFilter>().sharedMesh;
            Mesh pool = Of("puddle"), slick = Of("slick"); var middle = new Vector2(pool.vertices[0].x, pool.vertices[0].z);
            float round = Outline(pool.vertices, pool.Drawn(0)).Max(l => Sharpest(l, p => false)), along = Outline(slick.vertices, slick.triangles).Max(l => Sharpest(l, p => (p - middle).magnitude < .42f));
            TestContext.WriteLine($"{(looks == null ? "old" : "new")} puddle: sharpest corner {round:F0} degrees at 2 cm steps, its trail {along:F0}");
            return (round, along, slick);
        }

        [Test, Category("shade")]
        public void TheSpillHasASmoothOutline()
        {
            var now = Spill("puddle"); var old = Spill(null);
            Assert.That(now.pool, Is.LessThan(16f)); Assert.That(now.trail, Is.LessThan(24f), "degrees at the sharpest corner of the trail");
            Assert.That(old.trail, Is.GreaterThan(2 * now.trail), "the check must catch the old zigzag, or it proves nothing");
        }

        /// <summary>The trail follows a child who slides, so every length on the way has to look finished.</summary>
        [Test, Category("shade")]
        public void TheTrailGrowsWithARoundFront()
        {
            var way = (Func<float, (Vector3, Vector3)>)(s => (new Vector3(0, 0, s), new Vector3(1, 0, 0))); Vector3[] was = null; float before = 0;
            for (float length = .3f; length < 2.2f; length += .19f)
            {
                var v = new List<Vector3>(); var f = new List<int>(); StoryGoo.Trail(way, length, (x, z) => 0, v, f);
                Assert.That(v.Max(p => p.z), Is.EqualTo(length).Within(.001), "how far it reaches"); Assert.That(v.Max(p => p.y), Is.InRange(.010f, .024f), "how thick it is");
                Assert.That(Outline(v.ToArray(), f.ToArray()).Max(l => Sharpest(l, p => p.y < .06f)), Is.LessThan(28f), $"degrees at the sharpest corner of a trail {length:F2} meters long");
                if (was != null) for (int i = 0; i < StoryGoo.Across * 6; i++) Assert.That((v[i] - was[i]).magnitude, Is.LessThan(1e-5f), $"what's already on the ground stays put between {before:F2} and {length:F2} meters");
                was = v.ToArray(); before = length;
            }
        }

        // ---- the flames -------------------------------------------------------------------------------------------

        [Test, Category("shade")]
        public void AFlameNarrowsToNothingAndDoesntDependOnTheFrameRate()
        {
            var fx = Read<StoryFx>(Start(WalkOut, "flames").Stage, "fx"); var tint = new Color(1, .3f, .1f);
            (Vector3 at, Color color, float wide)[] Draw(Action what)
            {
                fx.Begin(); what(); var ink = (Array)typeof(StoryFx).GetField("ink", Hidden).GetValue(fx); int count = (int)typeof(StoryFx).GetField("inks", Hidden).GetValue(fx); var type = ink.GetType().GetElementType();
                return Enumerable.Range(0, count).Select(i => ink.GetValue(i)).Select(one => ((Vector3)type.GetField("at").GetValue(one), (Color)type.GetField("color").GetValue(one), ((Vector2)type.GetField("uv").GetValue(one)).y)).ToArray();
            }
            void Flame(float time) => fx.Flame(Vector3.zero, Vector3.down, .5f, .06f, tint, time, 3);
            var one_ = Draw(() => Flame(4.25f)); var again = Draw(() => { Flame(1); Flame(2.6f); }); var same = Draw(() => Flame(4.25f)); var sheath = one_.Take(16).ToArray(); var core = one_.Skip(16).Take(16).ToArray();
            Assert.That(same, Is.EqualTo(one_), "the same moment looks the same, whatever came before"); Assert.That(again, Has.Length.EqualTo(2 * one_.Length));
            foreach (var layer in new[] { sheath, core }) { Assert.That(layer[15].wide, Is.LessThan(.001f), "wide at the tip"); Assert.That(layer[15].color.r + layer[15].color.g + layer[15].color.b, Is.LessThan(.001f), "bright at the tip"); Assert.That(layer[0].wide, Is.GreaterThan(.015f)); }
            Assert.That(core[0].wide, Is.LessThan(.75f * sheath[0].wide), "the core is thinner"); Assert.That(core[0].color.g, Is.GreaterThan(1.5f * sheath[0].color.g), "and hotter");
            Assert.That(sheath.Max(p => new Vector2(p.at.x, p.at.z).magnitude), Is.InRange(0, .06f), "the tail wanders no further than it is wide");
            var strip = Draw(() => fx.Line(Vector3.zero, Vector3.down * .5f, .04f, tint)); Assert.That(strip[3].wide, Is.EqualTo(strip[0].wide), "the old strips were as wide at the end as at the start");
        }

        // ---- the switches -------------------------------------------------------------------------------------------

        [Test]
        public void TheCameraIsOnAndTheNewLooksWait()
        {
            string Now() => string.Concat(new[] { StoryEye.KeepHeads, StoryEye.SoftMoon, StoryEye.RoundPuddle, StoryEye.RealFlames }.Select(on => on ? 1 : 0));
            StoryEye.Old(null); StoryEye.New(null); Assert.That(Now(), Is.EqualTo("1000"), "as shipped");
            foreach (var (looks, now) in new[] { ("all", "1111"), ("moon", "1100"), ("puddle", "1010"), ("flames", "1001"), ("moon,flames", "1101") }) { StoryEye.New(looks); Assert.That(Now(), Is.EqualTo(now), "-storyNewLooks " + looks); }
            StoryEye.New(null); foreach (string old in new[] { "heads", "all" }) { StoryEye.Old(old); Assert.That(Now(), Is.EqualTo("0000"), "-storyOldShots " + old); }
        }
    }
}

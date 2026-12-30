using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Everybody's first time off the ground, all the way around town and home again.</summary>
    internal sealed partial class StoryNight
    {

        private static readonly Vector3 LiftSpot = new Vector3(5.0f, 0, 1.15f);
        private readonly Way sky1 = new Way(new Vector3(5.0f, 2.5f, 1.15f), new Vector3(4.2f, 11, 9), new Vector3(-12, 17, 42), new Vector3(-46, 14, 74), new Vector3(-54, 8, 96), new Vector3(-24, 3.7f, 104), new Vector3(14, 3.2f, 84), new Vector3(42, 3.2f, 52), new Vector3(64, 3.6f, 18), new Vector3(90, 7.5f, -5),
            new Vector3(118, 17, -31), new Vector3(140, 21, -78), new Vector3(152, 22, -122), new Vector3(170, 22, -180), new Vector3(184, 19, -236), new Vector3(160, 13, -274), new Vector3(112, 11, -281), new Vector3(62, 12, -288), new Vector3(18, 17, -290), new Vector3(-28, 23, -250), new Vector3(-54, 26, -188), new Vector3(-46, 29, -120), new Vector3(-18, 29, -60), new Vector3(2, 21, -20), new Vector3(5.2f, 9, -4), new Vector3(5.0f, 2.2f, 1.6f));

        private readonly float[] seat = { -1.98f, -.92f, 0, .86f, 1.72f };                 // Luke, Paul, Lyla, Maria, Luna
        // As the feet reach one plane the children's shoulders drop below the
        // adults'. Close the horizontal gap before that consumes the elbow bend.
        private static readonly float[] Touchdown = { -1.45f, -.64f, 0, .62f, 1.24f };
        private Vector3 flockAt; private float flockBank, flockPitch, thrust, wobble = 1;
        private StoryRig[] line;
        private readonly float[] ignition = new float[5];

        // Offsets halfway from the arc around the pod to the line facing the fence.
        // Luke clears the middle first. Lyla passes in front of Maria, Luna behind.
        private static readonly Vector3[] Gathering = {
            new Vector3(0, .06f, -.39f), new Vector3(-.31f, .05f, 0),
            new Vector3(-.15f, .04f, -.29f), new Vector3(.03f, .03f, .18f),
            new Vector3(.18f, .08f, .25f)
        };
        private static readonly float[] GatheringDelay = { 0, .025f, 0, .035f, .125f };

        private Vector3 Seat(int i, out Quaternion frame)
        {
            float t = (float)clock;
            float N(float k, float speed) => Mathf.PerlinNoise(i * 7.7f + k, t * speed) * 2 - 1;
            frame = Quaternion.LookRotation(flockWay, Vector3.up) * Quaternion.Euler(0, 0, -flockBank);
            // Keep the outside wrists within reach of the shorter arms.
            float x = seat[i] * Mathf.Lerp(1, .94f, flockTilt);
            if (i == 0) x += .065f;
            x = Mathf.Lerp(x, Touchdown[i], Mathf.SmoothStep(0, 1, landed / .82f));
            float back = -.115f * Mathf.Abs(x);
            return flockAt + frame * new Vector3(x + .05f * N(1, .4f) * wobble, (.13f * N(3, .55f) + .05f * Mathf.Sin(t * 1.7f + i * 1.4f)) * wobble, back + .10f * N(5, .35f) * wobble);
        }

        /// <summary>Feet come down under everybody, and they all face the yard again, a little at a time.</summary>
        private void Level(float t)
        {
            landed = Ease(t);
            if (!StoryMoves.SoftChanges) { flockTilt = 0; flockBank *= .9f; wobble = 1 - t; flockWay = Vector3.Slerp(flockWay, Vector3.forward, .1f); return; }
            if (t <= 0) { tiltBefore = flockTilt; bankBefore = flockBank; wobbleBefore = wobble; wayBefore = flockWay; }
            float e = Ease(Mathf.Clamp01(t * 1.25f));
            wobble = wobbleBefore * (1 - e); flockTilt = tiltBefore * (1 - e); flockBank = bankBefore * (1 - e); flockWay = Vector3.Slerp(wayBefore, Vector3.forward, e).normalized;
        }
        private float tiltBefore, bankBefore, wobbleBefore, landed; private Vector3 wayBefore;

        // The torso tips into the acceleration before the full flying pose.
        // The younger riders tuck a little more while they find their balance.
        private void LoadJets(float load)
        {
            for (int i = 0; i < line.Length; i++)
            {
                var who = line[i];
                float bend = load * (who == paul || who == maria ? .66f : 1);
                who.hipOffset = new Vector3(0, -.028f, -.012f) * (bend * who.height);
                who.lean = new Vector3(7 * bend, 0, 0);
            }
        }

        private void Flock()
        {
            float t = (float)clock;
            var near = (lens.transform.position - flockAt).normalized;       // from the side we see them from
            look.Lamp("flock", flockAt + near * 2.7f + Vector3.up * 1.7f + lens.transform.right * -1.1f, new Color(.88f, .89f, 1), 5.7f, 10, true);
            // Catch the shadow cheek with softer warm light from below.
            look.Lamp("flightBounce", flockAt + near * 1.6f - Vector3.up * 1.25f + lens.transform.right * 1.8f,
                new Color(1, .72f, .52f), 1.28f, 5.8f, true);
            for (int i = 0; i < 5; i++)
            {
                var who = line[i]; float hip = who.leg;
                var at = Seat(i, out var frame);
                float roll = (Mathf.PerlinNoise(i * 3.1f + 40, t * .5f) * 2 - 1) * 9 * wobble, tip = (Mathf.PerlinNoise(i * 5.3f + 80, t * .45f) * 2 - 1) * 7 * wobble;
                var turn = frame * Quaternion.Euler(flockTilt * 74 + flockPitch + tip, 0, roll);
                var foot = at - turn * new Vector3(0, hip, 0);
                if (landed > 0)
                {
                    foot.y = Mathf.Lerp(foot.y, Floor(foot.x, foot.z), landed);
                    // Parents begin bending before the boots settle. Let the
                    // smaller bodies descend the last few centimetres in their grip.
                    float brace = Mathf.SmoothStep(0, 1, (landed - .52f) / .46f);
                    if (who == paul || who == maria)
                    {
                        who.hipOffset = Vector3.down * (.032f * who.height * brace);
                        who.lean = new Vector3(5 * brace, 0, 0);
                    }
                }
                who.root.SetPositionAndRotation(foot, turn);
            }
        }

        /// <summary>Little flames from ten boots.</summary>
        private void Boots()
        {
            if (thrust <= .01f) return;
            float t = (float)clock;
            // A single short-range light traces the first boot against the grass.
            // Once the formation rises the nozzle glow carries the effect on its own.
            var bootsAt = (luke.Bone("L Foot").position + luke.Bone("R Foot").position) * .5f;
            float gap = bootsAt.y - Floor(bootsAt.x, bootsAt.z);
            float spill = ignition[0] * thrust * Mathf.InverseLerp(.85f, .05f, gap);
            if (spill > .01f)
                look.Lamp("launch", bootsAt + Vector3.up * .085f, Color.Lerp(suits[luke].light, Color.white, .28f), .34f * spill, 1.14f);
            else look.Out("launch");
            for (int i = 0; i < 5; i++)
            {
                float power = thrust * ignition[i];
                if (power <= .01f) continue;
                var who = line[i]; var tint = suits[who].light; float size = who.height / 1.8f;
                foreach (string side in new[] { "L", "R" })
                {
                    var foot = who.Bone(side + " Foot").position; var way = (foot - who.Bone(side + " Calf").position).normalized; foot += way * .05f * size;
                    int nozzle = i * 2 + (side == "L" ? 0 : 1);
                    float flick = .83f + .25f * Mathf.PerlinNoise(t * 14, nozzle + .4f);
                    float far = (.16f + .42f * flockTilt) * size * flick * power;
                    // Follow the boot at the nozzle. Cut the plume off at the lawn instead of
                    // letting the whole exhaust pass through the soil as the heel lifts.
                    float floor = foot.y < 1.5f ? Floor(foot.x, foot.z) : float.NegativeInfinity;
                    float clearance = foot.y - floor;
                    if (way.y < -.1f) far = Mathf.Min(far, Mathf.Max(0, clearance) / -way.y);
                    fx.Glow(foot, .12f * size, tint * (.5f * power));
                    if (clearance < .46f)
                    {
                        float wash = Mathf.InverseLerp(.46f, .02f, clearance) * power;
                        fx.Glow(new Vector3(foot.x, floor + .018f, foot.z), .18f * size, tint * (.28f * wash));
                    }
                    if (far < .016f) continue;
                    if (StoryEye.RealFlames) fx.Flame(foot, way, far, .055f * size * Mathf.Min(1, far / .10f), tint * power, t, nozzle);
                    else
                    {
                        fx.Line(foot, foot + way * far, .040f * size, Color.Lerp(tint, Color.white, .15f) * power);
                        fx.Line(foot, foot + way * far * .55f, .018f * size, Color.white * (1.3f * power));
                    }
                    if (fx.Chance() < 1 - Mathf.Exp(-7.5f * step * power))
                        fx.sparks.Add(new StoryFx.Spark { at = foot + way * far, speed = way * 1.4f + fx.Scatter() * .35f + flockWay * (flockTilt * 5), color = tint * .55f, size = fx.Chance(.006f, .016f) * size, life = fx.Chance(.5f, 1.1f), drag = 2.2f, floor = floor });
                }
            }
        }

        // ---- the town underneath ------------------------------------------------------------------

        private float marksUp;
        private readonly Vector3[] cars = new Vector3[34];
        private void TownLights()
        {
            var eye = lens.transform.position; var look_ = lens.transform.forward; float t = (float)clock;
            foreach (var one in map.lamps)
            {
                var p = new Vector3(one.x, one.y, one.z); var way = p - eye; float far = way.magnitude;
                if (far > 420 || Vector3.Dot(way, look_) < 0) continue;
                bool big = one.w > .5f && one.w < 1.5f; var tint = big ? new Color(1, .70f, .38f) : new Color(1, .82f, .58f);
                fx.Glow(p, (big ? .9f : .6f) + far * .0032f, tint * .34f, 8); fx.Glow(p, .16f + far * .0010f, new Color(1.4f, 1.1f, .8f), 6);
            }
            // A few people still out, on the big road.
            for (int i = 0; i < cars.Length; i++)
            {
                bool west = i % 2 == 0; float lane = west ? -258.5f - i % 4 * 1.7f : -266 + i % 4 * 1.2f, speed = 13 + i % 5 * 1.4f;
                float x = Mathf.Repeat(i * 71.3f + (west ? -1 : 1) * t * speed, 900) - 380;
                var p = new Vector3(x, .7f, lane); var way = new Vector3(west ? -1 : 1, 0, 0); float far = (p - eye).magnitude;
                if (far > 520) continue;
                bool toward = Vector3.Dot(way, eye - p) > 0; var tint = toward ? new Color(1.2f, 1.15f, 1.0f) : new Color(1.1f, .08f, .05f);
                foreach (int s in new[] { -1, 1 }) { var q = p + way * (toward ? 2 : -2) + Vector3.forward * (s * .7f); fx.Glow(q, .22f + far * .0022f, tint * .9f, 6); }
                if (toward) fx.Glow(p + way * 4, 1.8f, tint * .10f, 8);
            }
            if (marksUp <= .01f) return;
            for (int i = 0; i < Places.Length; i++)
            {
                // Where each piece came down, a thread of light still stands.
                var p = Places[i]; float beat_ = .75f + .25f * Mathf.Sin(t * 2.4f + i), far = (p - eye).magnitude;
                float wide = .22f + far * .0019f;
                fx.Ribbon(new[] { p, p + Vector3.up * 16, p + Vector3.up * 46 }, u => wide * (1 - .4f * u), u => Ice * (.8f * (1 - u) * marksUp * beat_));
                fx.Glow(p + Vector3.up * 1.0f, 2.2f + far * .010f, Ice * (.28f * marksUp * beat_)); 
            }
        }

        // ---- rings to fly through --------------------------------------------------------------------

        private sealed class Gate { public float s; public Vector3 at; public Vector3 way; public bool done; public float pop; public int note; }
        private readonly List<Gate> gates = new List<Gate>();
        private void Gates()
        {
            float t = (float)clock;
            foreach (var one in gates)
            {
                if (one.done) { one.pop += step; if (one.pop > .8f) continue; }
                var side = Vector3.Cross(Vector3.up, one.way).normalized; var up = Vector3.Cross(one.way, side);
                float r = one.done ? 3.6f + one.pop * 9 : 3.6f + .10f * Mathf.Sin(t * 2 + one.note), fade = one.done ? 1 - one.pop / .8f : Mathf.Clamp01(1.25f - (one.at - lens.transform.position).magnitude / 190);
                if (fade <= 0) continue;
                fx.Ring(one.at, side * r, up * r, .075f, Color.Lerp(Ice, Gold, one.note / 6f) * (.85f * fade), 48);
                for (int i = 0; i < 6; i++) { float a = t * .7f + i * Mathf.PI / 3; fx.Glow(one.at + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r, .30f, Color.Lerp(Ice, Gold, one.note / 6f) * (.8f * fade), 8); }
            }
        }

        private void SkyLight()
        {
            look.Air(420, 3800, new Color(.030f, .044f, .075f), 5200);
            room["walls+hall"].enabled = false;
            look.Key(Moon, new Color(.60f, .76f, 1), .95f);
            look.key.cullingMask = ~(1 << Indoors);
            look.ShadowReach(14);
            look.Ambient(new Color(.12f, .16f, .26f), new Color(.10f, .115f, .16f), new Color(.075f, .065f, .06f));
            look.grade.postExposure.value = .95f; look.bloom.intensity.value = .48f;
            foreach (string lamp in new[] { "porch", "door", "string", "string2", "play" }) look.Out(lamp);
            faces = 1.1f;
        }

        // ---- the scene -----------------------------------------------------------------------------------

        private IEnumerator Fly()
        {
            line = new[] { luke, paul, lyla, maria, luna };
            foreach (var one in cast.all) { one.Calm(); one.Feel("smile", .3f); }
            Bars(false);
            Go(Over(.8f, t => mapShow = 1 - t));
            thrust = 0; flying = false; wobble = .44f; landed = 0; flockPitch = 0;
            Array.Clear(ignition, 0, ignition.Length);
            light.Add(Boots);
            voice.Hold("podsing", 0, 2); voice.Hold("m_wonder", .35f, 2);
            // Luke first. He looks down. His boots are the subject, from the knee down as they light and leave the grass.
            var from_ = luke.root.position;
            if (StoryEye.KeepHeads) Push(new View(from_ + new Vector3(.62f, .16f, .84f), from_ + new Vector3(0, .15f, 0), 28), new View(from_ + new Vector3(.62f, .24f, .90f), from_ + new Vector3(0, .32f, 0), 30), 2.4f);
            else Push(new View(luke.root.position + new Vector3(.95f, .28f, -1.05f), luke.root.position + new Vector3(0, .22f, 0), 40), new View(luke.root.position + new Vector3(.95f, .34f, -1.15f), luke.root.position + new Vector3(0, .42f, 0), 42), 2.4f);
            Watch(luke, () => luke.root.position + luke.root.forward * .4f);
            voice.Play("thruston", .8f); voice.Hold("thrust", .16f, .5f);
            luke.Feel("wide", 1);
            float[] rise = new float[5];
            Vector3[] ground = new Vector3[5]; Quaternion[] facing = new Quaternion[5];
            for (int i = 0; i < 5; i++) { ground[i] = line[i].root.position; facing[i] = line[i].root.rotation; }
            void Hover(int i, float phase)
            {
                if (phase <= 0) return;
                var who = line[i];
                float t = (float)clock, k = who.height;
                float brace = Ease(phase / .23f) * (1 - Ease((phase - .23f) / .29f));
                float lift = Ease((phase - .25f) / .59f);
                float settle = Ease((phase - .71f) / .29f);
                ignition[i] = Ease(phase / .33f) * (1.22f - .22f * settle);
                // Fold at the hips and knees over planted shoes before the suit takes weight.
                who.hipOffset = new Vector3(0, -.044f, -.018f) * (brace * k);
                who.lean = new Vector3(12 * brace, 0, 0);
                if (lift <= 0) return;
                free.Add(who);
                var p = ground[i];
                float sway = Mathf.Sin(t * 2.1f + i * 2.4f);
                p.y += (rise[i] * (1.12f - .12f * settle) + .016f * sway) * lift;
                float catchUp = lift * (1 - settle);
                var lean = Quaternion.Euler(-6 * catchUp + 2 * sway * lift, 0, ((i % 2 == 0 ? 5 : -5) * catchUp - 2 * sway * lift));
                who.root.SetPositionAndRotation(p, facing[i] * lean);
                if (Holding(who)) return;
                var c = who.Bone("Spine2").position;
                var spread = who.root.right * (k * (.21f + .06f * catchUp));
                var forward = who.root.forward * (.08f * k);
                float balance = .035f * sway + .055f * catchUp;
                who.left.To(c - spread + forward + Vector3.up * (k * (balance - .08f)), lift * .9f);
                who.right.To(c + spread + forward - Vector3.up * (k * (balance + .08f)), lift * .9f);
            }
            float up = 0; thrust = 1; bool all = false; float others = 0;
            rise[0] = .24f; rise[1] = .20f; rise[2] = .17f; rise[3] = .22f; rise[4] = .30f;
            var hover = Go(Hovering());
            IEnumerator Hovering()
            {
                while (true)
                {
                    up = Mathf.MoveTowards(up, 1, step * 1.3f); Hover(0, up);
                    if (all) { others = Mathf.MoveTowards(others, 1, step * .9f); for (int i = 1; i < 5; i++) Hover(i, Mathf.Clamp01(others * 1.6f - i * .12f)); }
                    yield return null;
                }
            }
            yield return Wait(.35f);
            // Let the first call play over the boots. On the second, see him
            // glance up to Dad. Hold both shots inside the recorded line.
            float call = Talk("l11"); bool lukeTurned = false;
            yield return Over(call, t =>
            {
                if (t < .35f || lukeTurned) return;
                lukeTurned = true;
                Watch(luke, paul);
                Cut(() =>
                {
                    var face = luke.root.position + Vector3.up * (luke.height * .85f);
                    return new View(face + new Vector3(.28f, .025f, .86f), face, 42);
                }, .28f);
            });
            AllWatch(luke); Watch(luke, paul);
            all = true; voice.Play("thruston", .7f, .85f); voice.Hold("thrust", .30f, 1);
            Cut(Slide(new View(new Vector3(7.05f, 1.20f, 4.55f), new Vector3(4.60f, 1.08f, 2.85f), 50), new View(new Vector3(7.25f, 1.10f, 4.45f), new Vector3(4.70f, 1.15f, 2.55f), 52), 8), .6f);
            foreach (var one in cast.all) { one.Feel("wide", .9f); one.Feel("browUp", .7f); }
            Watch(paul, () => paul.root.position + paul.root.forward * .5f); Watch(luna, maria); Watch(maria, luna); Watch(lyla, paul);
            yield return Wait(.55f);
            Watch(paul, maria);
            yield return Say("p10", .1f);
            Watch(maria, paul);
            yield return Say("m09", .1f);
            // Hands. Every hand has to have another hand in it.
            hover.Stop();
            // A missing or shortened recording can end the hover before it settles.
            // Everyone still needs a free root and power when joining the line.
            for (int i = 0; i < line.Length; i++)
            {
                free.Add(line[i]);
                ignition[i] = 1;
            }
            LoadJets(0);
            flying = true; flockWay = Vector3.forward; flockTilt = 0; flockBank = 0;
            var begin = new Vector3[5]; var was = new Quaternion[5];
            for (int i = 0; i < 5; i++) { begin[i] = line[i].root.position; was[i] = line[i].root.rotation; line[i].left.Rest(); line[i].right.Rest(); if (line[i].Playing != "m.breathe" && line[i].Playing != "f.idle") line[i].Play(i < 2 ? "m.breathe" : "f.idle", .5f); }
            float base_ = Floor(LiftSpot.x, LiftSpot.z) + .95f;
            flockAt = LiftSpot + Vector3.up * (base_ + .25f);
            // Reach when within arm's length. Clasping across the pod makes arms
            // cross other bodies before the five have found their places.
            bool joined = false;
            yield return Over(1.5f, t =>
            {
                Flock();
                for (int i = 0; i < line.Length; i++)
                {
                    float e = Ease(Mathf.InverseLerp(GatheringDelay[i], 1, t));
                    var root = line[i].root;
                    var at = Vector3.Lerp(begin[i], root.position, e) + Gathering[i] * (4 * e * (1 - e));
                    root.SetPositionAndRotation(at, Quaternion.Slerp(was[i], root.rotation, e));
                }
                if (!joined && t >= .74f)
                {
                    for (int i = 1; i < line.Length; i++) Hold(line[i - 1], false, line[i], true);
                    joined = true;
                }
            });
            // Follow the handhold in one shot through the launch, then crane
            // up to catch the family in profile as they clear the fence.
            Cut(() =>
            {
                float crane = Ease(Mathf.InverseLerp(1.4f, 8, flockAt.y));
                return new View(new Vector3(3.96f - 2.9f * crane, 1.14f + 2.65f * crane, 4.47f - 1.15f * crane),
                    flockAt + Vector3.up * .18f, 52 + 4 * crane);
            }, .32f);
            AllWatch(() => lens.transform.position + Vector3.up * .6f);
            Watch(luna, maria); Watch(maria, luna);
            Go(Say("u08"));
            luna.Feel("smile", .86f); luna.Feel("wide", .3f);
            maria.Feel("smile", .53f); maria.Feel("browUp", .28f);
            lyla.Feel("wide", .64f); lyla.Feel("jaw", .17f);
            paul.Feel("browDown", .25f); paul.Feel("smile", .27f);
            luke.Feel("wide", .44f); luke.Feel("browUp", .42f);
            After(.32f, () => luke.Feel("smile", .78f));
            After(.65f, () => { lyla.Feel("jaw", 0); lyla.Feel("smile", .6f); });
            // Two rounded hops on "Boing! Boing!", the second smaller. Both
            // ends of each arc settle to zero vertical speed through the handhold.
            yield return Over(1.1f, t =>
            {
                float hop = Mathf.Sin(2 * Mathf.PI * t);
                Flock();
                luna.root.position += Vector3.up * (hop * hop * (.16f - .10f * t));
            });
            // Hold on, and up.
            voice.Hold("m_fly", .75f, 1.2f, 1, false); voice.Hold("m_wonder", 0, 1.5f);
            // Look along the route. Stagger the glances and keep the chin below full extension.
            Watch(luke, () => flockAt + new Vector3(-2, 3, 8));
            Watch(paul, () => flockAt + new Vector3(-1, 2, 9));
            After(.18f, () => Watch(maria, () => flockAt + new Vector3(1, 2, 8)));
            After(.36f, () => Watch(luna, () => flockAt + new Vector3(2, 3, 8)));
            After(.5f, () => Watch(lyla, () => flockAt + new Vector3(0, 3, 9)));
            var start = flockAt;
            float high = start.y;
            const float duration = 2, launchSpeed = 2.2f;
            var departure = (sky1.At(.04f) - sky1.At(0)).normalized * launchSpeed;
            // Hermite join to the first few centimetres of the actual flight path.
            // Start at rest, lean back to load the jets and leave at flying speed.
            // Everything follows the hold fraction so releasing the key reverses it.
            yield return Holding(() => flockAt + Vector3.up * .95f, duration, t =>
            {
                flockAt = Vector3.Lerp(start, sky1.At(0), Ease(t)) + departure * (duration * t * t * (t - 1));
                high = flockAt.y;
                thrust = 1 + .8f * t;
                LoadJets(Ease(t / .55f) * (1 - Ease((t - .55f) / .45f)));
                flockPitch = 9 * Ease((t - .42f) / .58f);
                voice.Hold("thrust", .30f + .35f * t, .2f, 1 + .25f * t);
                Flock();
            }, null, .5f, 5);
            Recorded("takeoff", flying && high >= 2.49f);
            yield return Aloft(launchSpeed);
        }

        private IEnumerator Aloft(float launchSpeed)
        {
            voice.Play("streak", .6f, .8f); voice.Hold("wind", .35f, 2); voice.Hold("amb_night", .2f, 3); shake = .3f;
            fx.Burst(new Vector3(LiftSpot.x, .1f, LiftSpot.z), 60, new Color(.5f, .6f, .75f), 4, .03f, .9f, 0, 2.5f);
            Shore(false); town.Show(true); water.gameObject.SetActive(true); if (!light.Contains(Water)) light.Add(Water); light.Add(TownLights); light.Add(Gates);
            if (mirror != null) mirror.enabled = false;
            shade = 0; marksUp = 1;
            gates.Clear();
            // One ring for each piece, a little to one side of the easy way.
            int[] near = { 4, 6, 9, 11, 14, 17, 20 }; float[] aside = { 1.6f, -2.2f, 2.0f, -2.4f, 2.2f, -2.0f, 1.8f }, above = { .5f, .8f, -.6f, 1.2f, .6f, 1.4f, -.8f };
            for (int i = 0; i < 7; i++) { float s0 = sky1.Point(near[i]); var toward = sky1.Toward(s0); gates.Add(new Gate { s = s0, at = sky1.At(s0) + Vector3.Cross(Vector3.up, toward).normalized * aside[i] + Vector3.up * above[i], way = toward, note = i }); }
            float s = 0, speed = launchSpeed; Vector2 off = Vector2.zero, pushing = Vector2.zero; flockTilt = 0;
            Vector3 smooth = flockWay, bearing = flockWay; float tipping = 0; int next = 0;
            Vector3 cam = Vector3.zero, camWay = Vector3.forward;
            Func<View> chase = () =>
            {
                var side = Vector3.Cross(Vector3.up, camWay).normalized;
                return new View(cam - camWay * 3.9f + Vector3.up * 1.25f, cam + camWay * 9 + Vector3.up * .15f, 58);
            };
            var cues = new List<(float at, Action what)>
            {
                (sky1.Point(1) - 1, () => { SkyLight(); }),
                (sky1.Point(1) + 2, () => { cam = flockAt; camWay = smooth; Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam + camWay * 3.9f + side * 1.7f + Vector3.up * .15f, cam + side * -.1f + Vector3.up * .05f, 52); }, .7f); AllWatch(() => lens.transform.position + smooth * 2 + Vector3.up * .5f); Talk("l12"); }),
                (sky1.Point(2) + 4, () => { Watch(lyla, new Vector3(0, 2, 0)); Cut(() => { var b = lyla.Bone("Spine2").position; var home = new Vector3(-3, 1, 0); var w = (home - b).normalized; return new View(b - w * 1.9f + Vector3.up * .75f, b + w * 6 - Vector3.up * .3f, 50); }, .6f); }),
                (sky1.Point(2) + 9, () => Talk("y07")),
                (sky1.Point(3) + 4, () => { AllWatch(() => flockAt + smooth * 30 + Vector3.up * 2); Cut(chase, .8f); Ask("arrows"); }),
                (sky1.Point(5) + 14, () => { AllWatch(() => new Vector3(400, 60, -200)); Watch(maria, () => flockAt + smooth * 18 - Vector3.up * 4); Talk("m10"); }),
                (sky1.Point(6) + 26, () => { Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam - side * 4.4f + camWay * 1.3f - Vector3.up * 1.7f, cam + camWay * .5f + Vector3.up * .25f, 52); }, .7f); Watch(luna, () => luna.root.position - Vector3.up * 3 + smooth * 3); }),
                (sky1.Point(7) + 26, () => { AllWatch(() => flockAt + smooth * 30); Cut(chase, .8f); }),
                (sky1.Point(11) - 6, () => { Watch(luke, () => Places[1] + Vector3.up * 4); Talk("l13"); }),
                (sky1.Point(12) + 10, () => { Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam + camWay * 3.4f - side * 2.6f + Vector3.up * .5f, cam - side * .35f, 50); }, .7f); luke.Feel("wide", .1f); luke.Feel("smile", .92f); paul.Feel("browDown", 0);
                    After(.22f, () => { paul.Feel("smile", .63f); maria.Feel("smile", .8f); }); }),
                (sky1.Point(13) + 14, () => { Cut(chase, .8f); AllWatch(() => flockAt + smooth * 30); }),
                (sky1.Point(18) + 20, () => { Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; // Frame the speaker and the joined hands instead of tracking the centre of the turn.
                    var focus = luke.Eyes + side * .22f - Vector3.up * .045f;
                    return new View(focus + camWay * 2.18f - side * .20f + Vector3.up * .08f, focus, 42); }, .6f); luke.Feel("smile", .19f); luke.Feel("wide", .56f); luke.Feel("browUp", .63f);
                    Watch(luke, () => flockAt + Vector3.up * 40 + smooth * 20); }),
                (sky1.Point(18) + 26, () => { Talk("l14"); After(1.25f, () => { Watch(paul, luke); paul.Feel("browUp", .32f);
                    After(.16f, () => { Watch(luke, paul); luke.Feel("wide", 0); luke.Feel("browUp", .13f); luke.Feel("smile", .56f); });
                    Talk("p11"); }); }),
                (sky1.Point(19) + 16, () => { Cut(chase, .8f); AllWatch(() => flockAt + smooth * 30 - Vector3.up * 6); }),
                (sky1.Point(23) + 12, () => { Cut(() => new View(new Vector3(8.75f, 1.05f, 2.55f), flockAt * .8f + new Vector3(5, 1.2f, 1.4f) * .2f, 56), .7f); YardLight(); town.Show(true); }),
            };
            float total = sky1.Total;
            while (s < total - .4f)
            {
                float t = s / total;
                float want = s < 10 ? 5.5f : s < 26 ? 11 : s > total - 9 ? 2.4f : s > total - 34 ? 7.5f : flockAt.y < 5 ? 16.5f : 15;
                speed = Mathf.MoveTowards(speed, want, step * (want > speed ? 5 : 7));
                s += speed * step;
                var way = sky1.Toward(s); var line_ = sky1.At(s);
                while (next < cues.Count && s >= cues[next].at) cues[next++].what();
                // Steering slides them off the easy way and lets them drift back.
                bool can = s > 30 && s < total - 45;
                var gate = gates.Find(g => !g.done);
                if (gate != null) { var side0 = Vector3.Cross(Vector3.up, gate.way).normalized; var d = gate.at - sky1.At(gate.s); float near_ = gate.s - s; wish = near_ < 45 ? Vector2.ClampMagnitude((new Vector2(Vector3.Dot(d, side0), d.y) - off) * .8f, 1) : Vector2.zero; }
                var stick = can ? Steer : Vector2.zero;
                if (stick.magnitude > .2f && ask != null && ask.age > 1.5f || ask != null && ask.age > 6) Asked();
                pushing = Vector2.Lerp(pushing, new Vector2(stick.x * 6.2f, stick.y * 4.2f), 1 - Mathf.Exp(-3.2f * step));
                off += pushing * step; off -= off * ((can ? .22f : 1.1f) * step);
                float lowest = flockAt.y < 6 ? -1.6f : -4; off = new Vector2(Mathf.Clamp(off.x, -8, 8), Mathf.Clamp(off.y, lowest, 6));
                var side = Vector3.Cross(Vector3.up, way).normalized;
                flockAt = line_ + side * off.x + Vector3.up * off.y;
                // They lean into a bend and out of it again. The path itself has corners.
                if (StoryMoves.SoftChanges) { bearing = Vector3.Slerp(bearing, way, 1 - Mathf.Exp(-10 * step)).normalized; smooth = Vector3.Slerp(smooth, bearing, 1 - Mathf.Exp(-10 * step)).normalized; }
                else smooth = Vector3.Slerp(smooth, way, 1 - Mathf.Exp(-5 * step)).normalized;
                var flat_ = new Vector3(smooth.x, 0, smooth.z); if (flat_.sqrMagnitude < .02f) flat_ = Vector3.forward;
                var ahead = sky1.Toward(s + 9); float turn = Vector3.SignedAngle(new Vector3(way.x, 0, way.z), new Vector3(ahead.x, 0, ahead.z), Vector3.up);
                flockBank = Mathf.Lerp(flockBank, Mathf.Clamp(turn * 1.1f + pushing.x * 4.2f, -38, 38), 1 - Mathf.Exp(-2.6f * step));
                float lying = s < 12 || s > total - 11 ? 0 : 1, over = s > total - 40 ? .75f : .55f;
                flockTilt = StoryMoves.SoftChanges ? Mathf.SmoothDamp(flockTilt, lying, ref tipping, .25f, over * 1.3f, step) : Mathf.MoveTowards(flockTilt, lying, step * over);
                flockWay = Vector3.Slerp(flat_.normalized, new Vector3(smooth.x, Mathf.Clamp(smooth.y, -.5f, .5f), smooth.z).normalized, flockTilt).normalized;
                flockPitch = 9 * (1 - Ease(s / 14));
                wobble = Mathf.Lerp(wobble, can ? .75f : .45f, step); thrust = Mathf.MoveTowards(thrust, s > total - 14 ? .8f : 1.35f, step);
                Flock();
                cam = Vector3.Lerp(cam, flockAt, 1 - Mathf.Exp(-7 * step)); if ((cam - flockAt).magnitude > 6) cam = flockAt; camWay = Vector3.Slerp(camWay, smooth, 1 - Mathf.Exp(-3.0f * step)).normalized;
                float leaving = 1 - Ease(s / 7);
                voice.Hold("thrust", Mathf.Lerp(.30f + .08f * pushing.magnitude * .2f, .65f, leaving), .3f,
                    Mathf.Lerp(1 + .02f * (speed - 12), 1.25f, leaving));
                foreach (var one in gates)
                    if (!one.done && s >= one.s)
                    {
                        one.done = true; bool through = (flockAt - one.at).magnitude < 4.2f;
                        Recorded("ring-" + (one.note + 1), through);
                        voice.Play("note" + one.note, through ? .85f : .35f); if (through) { voice.Play("ding", .35f, .8f + .06f * one.note); fx.Burst(flockAt + smooth * 3, 90, Color.Lerp(Ice, Gold, one.note / 6f) * .8f, 7, .075f, 1.2f, .6f, 1.5f); }
                    }
                // Low over the lake, ten boots leave ten lines in the water.
                if (flockAt.y < 5.2f && s > 60 && s < total * .5f && map.Wet(flockAt.x, flockAt.z))
                    for (int k = 0; k < 3; k++)
                    {
                        var who = line[(int)(fx.Chance() * 4.99f)]; var p = who.Bone("L Foot").position; p.y = -.1f;
                        fx.sparks.Add(new StoryFx.Spark { at = p, speed = new Vector3(fx.Chance(-.8f, .8f), fx.Chance(1.0f, 2.8f), fx.Chance(-.8f, .8f)) + smooth * 3, color = new Color(.45f, .60f, .85f) * .35f, size = fx.Chance(.02f, .06f), life = .9f, fall = 6, drag = 1.2f, floor = -.1f });
                    }
                yield return null;
            }
            Asked(); wish = Vector2.zero;
            // Down, softly, more or less together.
            var land = flockAt; float ground = Floor(land.x, land.z) + .95f;
            Shore(true); town.Show(false); water.gameObject.SetActive(false); light.Remove(Water); light.Remove(TownLights); light.Remove(Gates); marksUp = 0; YardLight(); if (mirror != null) mirror.enabled = true;
            shade = 1;
            voice.Hold("wind", 0, 1); voice.Hold("amb_night", .55f, 2); voice.Hold("m_fly", 0, 4); voice.Hold("m_yard", .4f, 4);
            yield return Over(1.3f, t => { flockAt = new Vector3(land.x, Mathf.Lerp(land.y, ground, Ease(t)), land.z); Level(t); thrust = 1.2f * (1 - t * t); voice.Hold("thrust", .3f * (1 - t), .1f); Flock(); });
            voice.Hold("thrust", 0, .2f);
            for (int i = 0; i < 5; i++) { voice.Play("grass" + i % 4, .4f, fx.Chance(.9f, 1.1f)); free.Remove(line[i]); var p = line[i].root.position; line[i].root.rotation = Quaternion.Euler(0, line[i].root.eulerAngles.y, 0); }
            thrust = 0; light.Remove(Boots); look.Out("launch"); flying = false; look.Out("flock"); look.Out("flightBounce");
            Recorded("landed", gates.Count == 7 && gates.TrueForAll(gate => gate.done));
            foreach (var one in cast.all) { one.Feel("smile", 1); one.Stand(.4f); }
            AllWatch(maria); Watch(maria, paul); Watch(paul, luna);
            // Absorb the arrival in the hips before straightening, with a slightly
            // different recovery time for each member of the line.
            yield return Over(1.3f, t =>
            {
                for (int i = 0; i < line.Length; ++i)
                {
                    var who = line[i];
                    float preloaded = who == paul || who == maria ? .74f : 0;
                    float settle = Mathf.Lerp(preloaded, 1, Ease(t / .13f)) * (1 - Ease((t - .13f) / (.39f + .045f * i)));
                    who.hipOffset = Vector3.down * (who.height * .043f * settle);
                    who.lean = new Vector3(9 * settle, 0, 0);
                }
            });
            LetGo();
            yield return Fading(1, .8f);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Getting somewhere on two feet. The recording says when a foot carries weight, and from then
    /// until it lifts, that foot stays where it was put down, whatever the body above it does. A
    /// standing foot that is left too far behind picks itself up and steps after the body.
    /// Each part has its own switch in <see cref="StoryMoves"/>.
    /// </summary>
    internal sealed partial class StoryRig
    {
        /// <summary>The ground here, in the world. Nothing means it is level with the root.</summary>
        public Func<float, float, float> Ground;
        /// <summary>How far above the ground this one stands on purpose, and whether the scene carries them itself.</summary>
        public float raised; public bool aloft;
        /// <summary>The way this one is going now, in metres a second.</summary>
        public Vector3 Going => drive;

        private float Size => leg / .8f;                       // against a grown-up
        private Vector3[] home;                                // each bone's own place at rest
        private bool cut = true, cutNow, wasAloft;

        /// <summary>A cut, or set down somewhere else. Nothing eases from how it was before.</summary>
        public void Cut() => cut = true;

        private static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        private static Vector3 Flat(Vector3 way) { way.y = 0; return way; }
        private static Quaternion Spun(float degrees) => Quaternion.AngleAxis(degrees, Vector3.up);

        // ---- turning and setting off ---------------------------------------------------------

        private Vector3 drive;
        private float spin; private bool facing, driven; private Quaternion mine = Quaternion.identity;

        private void Spin(float by) { root.rotation = Spun(by) * root.rotation; mine = root.rotation; turned += by; }

        /// <summary>Turns the body all the way to here, over feet that stay and step after it.</summary>
        public void Swivel(Quaternion to) { turned += Mathf.DeltaAngle(Yaw(root.forward), Yaw(to * Vector3.forward)); root.rotation = to; }

        /// <summary>Turns toward something, at most this many degrees a second. A turn starts and ends gently.</summary>
        public void Face(Vector3 way, float seconds, float most, float ease = .13f)
        {
            way.y = 0;
            if (way.sqrMagnitude < 1e-6f || seconds <= 0) return;
            float by = Mathf.DeltaAngle(Yaw(root.forward), Yaw(way));
            if (!StoryMoves.EasyTurns)
            {
                turned += Mathf.Clamp(by, -most * seconds, most * seconds);
                root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(way), most * seconds);
                return;
            }
            if (root.rotation != mine) spin = 0;                                                  // somebody else turned it meanwhile
            if (Mathf.Abs(by) > 140 && by * spin < 0) by += 360 * Mathf.Sign(spin);               // straight behind: keep going round the way it began
            facing = true;
            Spin(Mathf.SmoothDamp(0, by, ref spin, ease, most, seconds));
        }

        /// <summary>Nobody is turning it or driving it any more. A body doesn't stop dead, and doesn't walk on the spot either.</summary>
        private void Coast(float seconds)
        {
            if (!driven && speed > 0 && gait != null && gait != gaitIdle) Head(Vector3.zero, seconds, false);
            driven = false;
            if (!facing && spin != 0)
            {
                if (cut || root.rotation != mine || Mathf.Abs(spin) < 1) spin = 0;
                else { float left = Mathf.Exp(-seconds / .05f), by = spin * .05f * (1 - left); spin *= left; Spin(by); }
            }
            facing = false;
        }

        /// <summary>Turns the way ahead, and hurries only once it nearly faces that way.</summary>
        private void Head(Vector3 wanted, float seconds, bool face)
        {
            float goal = wanted.magnitude; driven = true;
            if (goal > .01f)
            {
                if (face) Face(wanted, seconds, Mathf.Min(turnSpeed, 300));
                wanted *= Mathf.Lerp(1, Mathf.Min(1, .35f * Size / goal), Mathf.InverseLerp(45, 110, Vector3.Angle(root.forward, wanted)));
            }
            drive = Vector3.MoveTowards(drive, wanted, seconds * (wanted.magnitude > speed ? 4.5f : 7f));
            speed = drive.magnitude; root.position += drive * seconds; walked += drive * seconds;
            Step();
        }

        // ---- one stride ------------------------------------------------------------------------

        /// <summary>When one walking recording has each foot on the floor, worked out once on this body.</summary>
        private sealed class Steps
        {
            private const int Samples = 128;
            private readonly bool[][] down = { new bool[Samples], new bool[Samples] };
            private readonly float[] lands = new float[2], stays = new float[2];                    // parts of one stride
            /// <summary>How long one stride takes, and how far it goes on this body.</summary>
            public readonly float seconds, length;

            public Steps(StoryRig rig, StoryMotion.Clip clip)
            {
                float scale = rig.leg / clip.leg, each = clip.Seconds / Samples, natural = clip.drift.magnitude * scale;
                seconds = clip.Seconds; length = natural * seconds;
                var last = new[] { new Vector3[4], new Vector3[4] };
                for (int i = -1; i < Samples; i++)
                {
                    rig.motion.Sample(clip, Mathf.Repeat(i, Samples) * each, true, rig.pose, out var seat);
                    for (int side = 0; side < 2; side++)
                    {
                        var foot = rig.feet[side]; rig.Read(foot, seat * scale, rig.pose);
                        float still = float.MaxValue;
                        for (int k = 0; k < 4; k++)
                        {
                            var by = Flat(foot.at[k] - last[side][k]) + Flat(clip.drift) * (scale * each);
                            if (foot.at[k].y < foot.low + .015f * rig.Size) still = Mathf.Min(still, by.magnitude / each);
                            last[side][k] = foot.at[k];
                        }
                        if (i >= 0) down[side][i] = foot.low < .035f * rig.Size && still < Mathf.Max(.35f * natural, .12f);
                    }
                }
                for (int side = 0; side < 2; side++) Tidy(side);
            }

            /// <summary>A foot comes down once in a stride. Anything shorter is noise.</summary>
            private void Tidy(int side)
            {
                var all = down[side]; int best = 0, from = 0, gap = Samples / 20;
                bool At(int i) => all[i % Samples];
                for (int i = 0; i < Samples; i++)
                {
                    if (!At(i) || At(i + Samples - 1)) continue;
                    int end = i, off = 0;
                    for (int j = i; j - i < Samples && off <= gap; j++) if (At(j)) { end = j + 1; off = 0; } else off++;
                    if (end - i > best) { best = end - i; from = i; }
                }
                lands[side] = from / (float)Samples; stays[side] = best / (float)Samples;
            }

            private float Since(int side, float time) => Mathf.Repeat(time / seconds - lands[side], 1);
            public bool Down(int side, float time) => Since(side, time) < stays[side];
            public bool Late(int side, float time) => Since(side, time) > stays[side] * .6f;
            /// <summary>Whether this foot is low and still at this very moment. A heel can touch a little before the foot carries weight.</summary>
            public bool Touches(int side, float time) => down[side][(int)(Mathf.Repeat(time / seconds, 1) * Samples) % Samples];
            /// <summary>What part of a stride is left until this foot comes down again.</summary>
            public float Landing(int side, float time) => 1 - Since(side, time);
            /// <summary>What part of a stride is left until this foot, which is down, lifts.</summary>
            public float Lifting(int side, float time) => stays[side] - Since(side, time);
            /// <summary>The moment this foot leaves the ground.</summary>
            public float Leaves(int side) => Mathf.Repeat(lands[side] + stays[side], 1) * seconds;

            /// <summary>Where in the stride this is: zero when the left foot lands, a half when the right one does.</summary>
            public float Phase(float time)
            {
                float at = Since(0, time), half = Mathf.Repeat(lands[1] - lands[0], 1);
                return at < half ? .5f * at / half : .5f + .5f * (at - half) / (1 - half);
            }
            public float Time(float phase)
            {
                float half = Mathf.Repeat(lands[1] - lands[0], 1); phase = Mathf.Repeat(phase, 1);
                return Mathf.Repeat((phase < .5f ? phase * 2 * half : half + (phase * 2 - 1) * (1 - half)) + lands[0], 1) * seconds;
            }
        }

        private readonly Dictionary<string, Steps> strides = new Dictionary<string, Steps>();
        private Steps StrideOf(string clip) => strides.TryGetValue(clip, out var found) ? found : strides[clip] = new Steps(this, motion[clip]);

        private int level;                                     // standing, strolling, walking or running
        private float phase, cadence, stride = 1, aside;       // where in the stride, strides a second, how long against the recording, and how far off straight ahead

        /// <summary>Picks the recording for this speed, and keeps it until the speed has clearly left it.</summary>
        private void StepEvenly()
        {
            // Everybody breaks into a run at a speed that goes with the square root of their legs.
            float scale = leg / motion[gaitWalk].leg; if (StoryMoves.FitGaits) scale = Mathf.Sqrt(scale);
            int was = gait == null || gait == gaitIdle ? 0 : level, next = 0;
            float Past(int which, float limit) => limit * (was >= which ? .90f : 1.08f);
            float setOff = StoryMoves.HeldFeet ? (was > 0 ? .10f : .24f) * Size : .06f;               // less than that is a step or two
            if (speed > setOff) next = speed > Past(3, 2.1f * scale) ? 3 : speed > Past(2, 1.02f * scale) ? 2 : 1;
            string clip = next == 0 ? gaitIdle : next == 1 ? gaitSlow : next == 2 ? gaitWalk : gaitRun;
            level = next;
            if (clip == gait) return;
            gait = clip;
            if (next == 0) { Blend(clip, .3f, 1, true, (float)dice.NextDouble() * motion[clip].Seconds, ArmsTake); return; }
            var steps = StrideOf(clip); bool walking = false;
            foreach (var track in stack) walking |= track.steps != null && track.share > .05f;
            // The foot that is further behind goes first.
            if (!walking) { phase = steps.Phase(steps.Leaves(First(drive))); stride = 0; }
            Blend(clip, walking ? .3f : .2f, 1, true, steps.Time(phase), ArmsTake).steps = steps;
        }

        /// <summary>Moves every walking recording to the same point of the same stride. Slower means shorter steps as much as fewer.</summary>
        private void Stride(float seconds)
        {
            float share = 0, length = 0, often = 0;
            foreach (var track in stack)
            {
                if (track.steps == null) continue;
                float part = Mathf.Max(track.share, .001f);
                share += part; length += part * track.steps.length; often += part / track.steps.seconds;
            }
            if (share <= 0) return;
            length /= share; often /= share;
            // Short legs swing quicker, also by the square root. Children take shorter, quicker steps than the grown-ups who were recorded.
            if (StoryMoves.FitGaits) often /= Mathf.Sqrt(Mathf.Min(1, Size));
            float goal = StoryMoves.HeldFeet ? Mathf.Clamp(Mathf.Sqrt(speed / (length * often)), .35f, 1.2f) : 1;
            stride = stride <= 0 ? goal : Mathf.Lerp(stride, goal, 1 - Mathf.Exp(-9 * seconds));
            // A walk that is ending holds still while it fades. Each foot finishes on its own.
            cadence = StoryMoves.HeldFeet && level == 0 && gait == gaitIdle ? cadence * Mathf.Exp(-seconds / .05f) : Mathf.Clamp(speed / (length * stride), .55f * often, 2.2f * often);
            phase = Mathf.Repeat(phase + cadence * seconds, 1);
            foreach (var track in stack) if (track.steps != null) track.time = track.steps.Time(phase);
        }

        // ---- feet --------------------------------------------------------------------------------

        private sealed class Foot
        {
            public int side, thigh, calf, foot, toe;
            public readonly Vector3[] sole = new Vector3[4];       // heel and ball on the foot bone, toe and tip on the toes
            // Where the recording has this leg now, seen from the root.
            public Vector3 hip, knee, bare, ankle, stands; public float standing; public Quaternion thighTurn, calfTurn, turn;    // stands: where it will be once the newest recording is all there is
            public readonly Vector3[] at = new Vector3[4]; public float low, heading; public readonly float[] edge = new float[4];    // edge: how much higher each part of the sole is than on a level floor
            // What the foot itself does, in the world.
            public bool down, pushingOff; public int point; public Vector3 pivot; public float yaw, age, firm;
            public Vector3 slip, slipSpeed; public float twist, twistSpeed, height, heightSpeed, rise, gap, gapSpeed;   // how far that is from the recording
            public float slope, slopeSpeed; public Vector3 feltHeel, feltTip;                           // how steeply the ground climbs from heel to ball, and where the sole last felt for it
            public float treads;                                                                       // how much of a walk has it on the ground, and so moves it back under the body already
            public float step = -1, take, lift; public Vector3 from, pace; public float fromYaw;       // a step of its own, and how fast the foot was going when it began
            public Vector3 seen, speed; public float seenYaw;                                          // where it was last frame, and how fast it moves
            public Vector3 goal, bend; public float swing; public Quaternion goalTurn;                 // where the leg puts it, and which way the knee points
            public float heel, heelSpeed, behind, lacks; public Quaternion flat;                       // how far the heel is up because the leg is behind, in degrees, how sure that is, how much too short the leg still is, and how the foot would lie
        }

        private readonly Foot[] feet = { new Foot(), new Foot { side = 1 } };
        private Vector3 walked, lastPlace; private Quaternion lastTurn = Quaternion.identity; private float turned;
        private float drop, dropSpeed; private Track newestWas;

        private void FindFeet()
        {
            int Find(string part) => Array.IndexOf(names, "Bip01 " + part);
            var mesh = skin.sharedMesh; var all = mesh.vertices; var weights = mesh.boneWeights;
            foreach (var foot in feet)
            {
                string label = foot.side == 0 ? "L " : "R ";
                foot.thigh = Find(label + "Thigh"); foot.calf = Find(label + "Calf"); foot.foot = Find(label + "Foot"); foot.toe = Find(label + "Toe0");
                for (int part = 0; part < 2; part++)
                {
                    int b = part == 0 ? foot.foot : foot.toe; var back = Quaternion.Inverse(stand[b]);
                    float rear = float.MaxValue, front = float.MinValue, low = float.MaxValue, middle = 0; int count = 0;
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (weights[i].boneIndex0 != b || weights[i].weight0 < .6f || all[i].y > .02f) continue;
                        rear = Mathf.Min(rear, all[i].z); front = Mathf.Max(front, all[i].z); low = Mathf.Min(low, all[i].y); middle += all[i].x; count++;
                    }
                    if (count == 0) { rear = front = place[b].z; low = 0; middle = place[b].x; count = 1; }
                    foot.sole[part * 2] = back * (new Vector3(middle / count, low, part == 0 ? rear + .01f : place[b].z) - place[b]);
                    foot.sole[part * 2 + 1] = back * (new Vector3(middle / count, low, front - .01f) - place[b]);
                }
            }
        }

        /// <summary>Follows the recording down one leg, before anything the story adds to the body above it.</summary>
        private void Read(Foot foot, Vector3 seat, Quaternion[] pose)
        {
            Quaternion Turn(int b) => fromClip[b] < 0 ? rest[b] : pose[fromClip[b]];
            var turn = Turn(hips); var at = seat + turn * home[spine]; turn = turn * Turn(spine);
            foot.hip = at += turn * home[foot.thigh]; foot.thighTurn = turn = turn * Turn(foot.thigh);
            foot.knee = at += turn * home[foot.calf]; foot.calfTurn = turn = turn * Turn(foot.calf);
            foot.bare = foot.ankle = at += turn * home[foot.foot]; foot.turn = turn = turn * Turn(foot.foot);
            foot.at[0] = at + turn * foot.sole[0]; foot.at[1] = at + turn * foot.sole[1];
            at += turn * home[foot.toe]; turn = turn * Turn(foot.toe);
            foot.at[2] = at + turn * foot.sole[2]; foot.at[3] = at + turn * foot.sole[3];
            foot.low = Mathf.Min(Mathf.Min(foot.at[0].y, foot.at[1].y), Mathf.Min(foot.at[2].y, foot.at[3].y));
            foot.heading = Yaw(foot.at[1] - foot.at[0]);
        }

        private Vector3 Spot(Foot foot) => root.position + root.rotation * foot.ankle + foot.slip;
        private int First(Vector3 way) => Vector3.Dot(Spot(feet[0]) - Spot(feet[1]), way) <= 0 ? 0 : 1;

        /// <summary>Decides where both feet go. The bones follow in <see cref="Legs"/>.</summary>
        private void Plan(Vector3 seat, Vector3 top, Quaternion[] newest, float seconds)
        {
            Vector3 here = root.position; var ahead = root.rotation; float yaw = Yaw(ahead * Vector3.forward);
            float straightUp = (ahead * Vector3.up).y, standing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.90f, .97f, straightUp));
            bool upright = straightUp > .97f;

            // Walking and turning leave the feet behind. Whatever else moves a body takes them along: a hop, a ladder, the air.
            var before = here - walked; var was = Spun(-turned) * ahead;
            var carry = was * Quaternion.Inverse(lastTurn); float carried = Mathf.DeltaAngle(Yaw(lastTurn * Vector3.forward), Yaw(was * Vector3.forward));
            foreach (var foot in feet)
            {
                foot.pivot = before + carry * (foot.pivot - lastPlace); foot.from = before + carry * (foot.from - lastPlace); foot.seen = before + carry * (foot.seen - lastPlace);
                foot.seenYaw += carried; foot.yaw += carried; foot.fromYaw += carried; foot.slip = Flat(carry * foot.slip);
            }
            var going = seconds > 0 ? walked / seconds : Vector3.zero; float turning = seconds > 0 ? turned / seconds : 0;
            float heightChange = here.y - lastPlace.y;
            lastPlace = here; lastTurn = ahead; walked = Vector3.zero; turned = 0;

            // How much of the pose is walking, and how soon its feet come round again.
            float walking = 0, often = 0; Track lead = null;
            foreach (var track in stack) if (track.steps != null) { walking += track.share; often += track.share * (StoryMoves.EvenSteps ? cadence : track.speed / track.steps.seconds); lead = track; }
            bool ends = level == 0 && gait == gaitIdle && walking > 0;      // a walk that is ending lifts nothing any more
            float off = walking > .01f && speed > .15f * Size ? Mathf.Clamp(Mathf.DeltaAngle(yaw, Yaw(drive)), -80, 80) : 0;
            aside = cut ? off : Mathf.Lerp(aside, off, 1 - Mathf.Exp(-10 * seconds));

            var last = stack[stack.Count - 1]; bool changed = last != newestWas && last.steps == null; newestWas = last;
            bool soften = StoryMoves.SoftLandings;
            foreach (var foot in feet)
            {
                Read(foot, top, newest); foot.stands = foot.ankle; foot.standing = foot.heading;
                Read(foot, seat, pose);
                if (last.steps != null) { foot.stands = foot.ankle; foot.standing = foot.heading; }
                if (walking > 0)
                {
                    // Feet swing the way the body goes, even when it faces a little aside, and only as far as it goes.
                    float swing = foot.ankle.z - foot.hip.z, far = StoryMoves.EvenSteps ? stride : 1;
                    var shift = (Spun(aside) * new Vector3(0, -Mathf.Max(0, foot.low) * .5f * Mathf.Max(0, 1 - far), swing * far) - new Vector3(0, 0, swing)) * walking;
                    foot.ankle += shift; foot.low += shift.y; for (int k = 0; k < 4; k++) foot.at[k] += shift;
                }
                var reach = foot.side == 0 ? leftFoot : rightFoot;
                // Two walks don't agree to the moment on when a foot lifts. One that has lifted comes down again on its next step, not at the end of this one.
                float weight = 0; foot.treads = 0; bool flies = !cut && !foot.down && foot.step < 0;
                foreach (var track in stack)
                {
                    if (track.steps != null)
                    {
                        // A sole already skimming the ground can take weight a
                        // little before the recorded stride reaches its mark.
                        bool contact = track.steps.Down(foot.side, track.time) && !(flies && track.steps.Late(foot.side, track.time));
                        float landing = track.steps.Landing(foot.side, track.time);
                        bool arriving = soften && foot.low < .023f * Size && (landing < .025f * cadence || StoryMoves.SurePivots && landing < .08f && (foot.down || track.steps.Touches(foot.side, track.time)));
                        if (!contact && !arriving) continue;
                        foot.treads += track.share;
                    }
                    else if (!(track.clip.drift.sqrMagnitude < .04f && (walking > 0 || foot.low < .025f * Size))) continue;
                    weight += track.share;
                }
                // As a guided pose lets go, plant the support for the incoming
                // stance while the last of the reach is still fading out.
                bool releasing = soften && reach.goal <= 0 && reach.weight <= .5f;
                bool free = upright && (reach.weight <= .0001f || releasing), stays = foot.down && ends;
                bool bears = free && (weight > (foot.down ? .4f : .6f) || stays) && foot.low < (foot.down ? .05f : .03f) * Size;

                var ankle = here + ahead * foot.ankle; float natural = yaw + foot.heading;
                foot.age += seconds;
                float soon = lead != null ? lead.steps.Landing(foot.side, lead.time) * walking / Mathf.Max(.2f, often) : .3f;
                if (soften && flies && !ends && lead != null && walking > .5f && !aloft)
                {
                    // Slow horizontal travel as the heel comes down. Bound the
                    // adjustment by leg length even on a long frame.
                    float brake = .84f * Mathf.SmoothStep(0, 1, 1 - (bears ? 0 : soon) / .037f);
                    if (StoryMoves.SurePivots) brake = 1 - Mathf.Pow(1 - brake, Mathf.Max(1, seconds * 60));      // a long frame has more of the way to take back
                    foot.slip += Vector3.ClampMagnitude(Flat(foot.seen - ankle - foot.slip), .10f * Size) * brake;
                }
                if (cut) { foot.slip = foot.slipSpeed = Vector3.zero; foot.twist = foot.twistSpeed = foot.lift = 0; foot.step = -1; foot.down = false; }
                if (foot.step >= 0 && (!upright || reach.weight > .0001f || walking > .6f && !bears && !ends)) { foot.step = -1; foot.age = 0; }
                // The walk ended with this foot in the air. It finishes its step, to where it is going to stand. So does one that has to go somewhere else now.
                if (!cut && (ends && free && foot.step < 0 && !foot.down && !bears && walking > .05f || changed && foot.step >= 0))
                    Begin(foot, soften ? .26f : .20f, foot.seen, foot.seenYaw, foot.speed);

                if (foot.step >= 0) StepOver(foot, ankle, natural, ahead, going, turning, seconds);
                else if (bears)
                {
                    if (!foot.down) Land(foot, ankle, natural, ahead);
                    Hold(foot, ankle, natural, ahead, seconds);
                }
                else
                {
                    if (foot.down) { foot.down = false; foot.age = 0; }
                    // On its way through the air a foot finds its way back to the recording, before it lands.
                    float ease = Mathf.Clamp(soon * .38f, .035f, .13f);
                    foot.slip = Flat(Vector3.SmoothDamp(foot.slip, Vector3.zero, ref foot.slipSpeed, ease, 99, seconds));
                    foot.twist = Mathf.SmoothDamp(foot.twist, 0, ref foot.twistSpeed, ease, 9999, seconds);
                    // A foot that swings past clears the ground, also where two recordings meet and neither quite does.
                    float clear = walking > .01f ? .028f * Size * Mathf.SmoothStep(0, 1, soon / .12f) : 0;
                    foot.lift = Mathf.MoveTowards(foot.lift, Mathf.Max(0, clear - Mathf.Max(0, foot.low)), seconds * .6f);
                }
            }
            if (upright) StepAfter(walking, ends ? null : lead, often, here, ahead, yaw, turning);

            foreach (var foot in feet)
            {
                var at = here + ahead * foot.ankle + foot.slip;
                float ground = 0, slope = 0;
                float Under(Vector3 p) { float up = Ground(p.x, p.z) + raised - here.y; return aloft && up <= 0 ? up : up * Mathf.InverseLerp(.40f, .28f, Mathf.Abs(up)); }     // a wall or a drop is not a step
                if (standing > 0 && Ground != null)
                {
                    // A foot lies along the ground, from the heel to the ball.
                    Vector3 heel = Touch(foot, 0, here + ahead * foot.ankle, ahead), tip = Touch(foot, 3, here + ahead * foot.ankle, ahead);
                    // A foot that stays put stays on the ground it was put on. Felt anew on every frame, the edge of a rug comes and goes with a millimetre of tilt, and the foot trembles.
                    if (StoryMoves.SurePivots && foot.down && !cut && Flat(heel - foot.feltHeel).magnitude < .01f * Size && Flat(tip - foot.feltTip).magnitude < .01f * Size) { heel = foot.feltHeel; tip = foot.feltTip; }
                    else { foot.feltHeel = heel; foot.feltTip = tip; }
                    var along = Flat(tip - heel); float length = along.magnitude;
                    if (aloft || length < .02f) ground = Under(at);
                    else
                    {
                        float back = Under(heel), front = Under(heel + along);
                        slope = Mathf.Clamp((front - back) / length, -.4f, .4f);
                        ground = Mathf.Max(Mathf.Max(back, front - slope * length), Mathf.Max(Under(heel + along * .33f) - slope * length * .33f, Under(heel + along * .67f) - slope * length * .67f));
                        ground += slope * Vector3.Dot(Flat(at - heel), along) / length;
                    }
                }
                // As the body steps down, keep a planted foot at its world
                // height if that leaves it nearer the ground beneath it.
                if (soften && !cut && !aloft && foot.down && Ground != null && Mathf.Abs(heightChange) < .08f)
                {
                    float prior = foot.height - heightChange;
                    if (Mathf.Abs(ground - prior) < Mathf.Abs(ground - foot.height)) foot.height = prior;
                }
                foot.height = cut || aloft ? ground : Mathf.SmoothDamp(foot.height, ground, ref foot.heightSpeed, .05f, 99, seconds);
                float previousSlope = foot.slope;
                foot.slope = cut ? slope : Mathf.SmoothDamp(foot.slope, slope, ref foot.slopeSpeed, .05f, 99, seconds);
                foot.firm = Mathf.MoveTowards(cut ? 1 : foot.firm, foot.down || foot.step >= 0 ? 1 : 0, seconds * 10);
                // A sole that carries weight is on the ground. No sole is ever under it.
                float rise = aloft ? Mathf.Max(0, foot.height - foot.low) : foot.height + Mathf.Lerp(Mathf.Max(0, -foot.low), -foot.low, Mathf.SmoothStep(0, 1, foot.firm));
                // Setting off into the air, and coming down again.
                if (aloft != wasAloft) foot.gap += foot.rise - rise;
                foot.gap = cut ? 0 : Mathf.SmoothDamp(foot.gap, 0, ref foot.gapSpeed, .08f, 99, seconds);
                foot.rise = rise + foot.gap;
                // On a steep edge roll about the part of the sole carrying
                // the weight. Ease in as the foot takes the load.
                var axis = Spun(yaw + foot.heading + foot.twist) * Vector3.right;
                Quaternion Tilt(float incline) => Quaternion.AngleAxis(-Mathf.Atan(incline) * Mathf.Rad2Deg * standing, axis);
                var tilt = Tilt(foot.slope);
                if (soften && foot.down && !cut && !aloft && previousSlope != foot.slope)
                {
                    var offset = Spun(foot.twist) * (ahead * (foot.at[foot.point] - foot.ankle));
                    float steep = Mathf.InverseLerp(0, .12f, Mathf.Max(Mathf.Abs(previousSlope), Mathf.Abs(foot.slope)));
                    var shift = Flat(Tilt(previousSlope) * offset - tilt * offset) * (StoryMoves.SurePivots ? 1 : Mathf.SmoothStep(0, 1, 2 * foot.firm) * steep);
                    if (!StoryMoves.SurePivots) foot.pivot += shift;
                    foot.slip += shift; at += shift;
                }
                // Across an edge, the part of the sole that touches isn't always the lowest one in the recording.
                bool across = StoryMoves.SurePivots && standing > 0 && Ground != null && !aloft && foot.slope > .01f;
                for (int k = 0; k < 4; k++)
                {
                    foot.edge[k] = 0; if (!across) continue;
                    var part = Spun(foot.twist) * (ahead * (foot.at[k] - foot.ankle)); var lies = tilt * part;
                    foot.edge[k] = lies.y - part.y - Under(at + lies);
                }
                if (seconds > 0) foot.speed = cut ? Vector3.zero : Flat(at - foot.seen) / seconds;
                foot.seen = at; foot.seenYaw = yaw + foot.heading + foot.twist;
                foot.goal = at + Vector3.up * (foot.rise * standing + foot.lift);
                foot.goalTurn = tilt * Spun(foot.twist) * ahead * foot.turn;
            }
            wasAloft = aloft;
        }

        private static int Lowest(Foot foot) { int best = 0; for (int k = 1; k < 4; k++) if (High(foot, k) < High(foot, best)) best = k; return best; }
        /// <summary>How high one part of the sole is over the ground that is really under it, against the other parts.</summary>
        private static float High(Foot foot, int k) => foot.at[k].y + foot.edge[k];

        /// <summary>Where one part of the sole really is.</summary>
        private static Vector3 Touch(Foot foot, int k, Vector3 ankle, Quaternion ahead) => ankle + foot.slip + Spun(foot.twist) * (ahead * (foot.at[k] - foot.ankle));

        /// <summary>The same with the foot lying along the slope it is on.</summary>
        private static Vector3 Press(Foot foot, int k, Vector3 ankle, Quaternion ahead) => !StoryMoves.SurePivots ? Touch(foot, k, ankle, ahead)
            : ankle + foot.slip + Lying(foot, ahead) * (Spun(foot.twist) * (ahead * (foot.at[k] - foot.ankle)));
        private static Quaternion Lying(Foot foot, Quaternion ahead) => !StoryMoves.SurePivots || foot.slope == 0 ? Quaternion.identity
            : Quaternion.AngleAxis(-Mathf.Atan(foot.slope) * Mathf.Rad2Deg, Spun(Yaw(ahead * Vector3.forward) + foot.heading + foot.twist) * Vector3.right);

        private void Land(Foot foot, Vector3 ankle, float natural, Quaternion ahead)
        {
            foot.down = true; foot.age = 0; foot.gap += foot.lift; foot.lift = 0; foot.step = -1;
            foot.point = Lowest(foot); foot.pivot = Press(foot, foot.point, ankle, ahead); foot.yaw = natural + foot.twist;
        }

        private void Hold(Foot foot, Vector3 ankle, float natural, Quaternion ahead, float seconds)
        {
            var slip = foot.slip; float twist = foot.twist;
            // An ankle only turns so far. Past that, the foot turns on its ball.
            float round = Mathf.DeltaAngle(natural, foot.yaw);
            foot.twist = Mathf.Clamp(round, -45, 45); foot.yaw = natural + foot.twist;
            foot.slip = Flat(foot.pivot - (ankle + Lying(foot, ahead) * (Spun(foot.twist) * (ahead * (foot.at[foot.point] - foot.ankle)))));
            // Weight rolls from the heel to the ball to the toes.
            int low = Lowest(foot), next = foot.point;
            if (Mathf.Abs(round) > 45 && High(foot, 1) < High(foot, low) + .012f * Size) next = 1;
            else if (High(foot, foot.point) > High(foot, low) + .008f * Size) next = low;
            if (foot.heel > .5f && next < 2) next = 2;                                                   // with the heel up, the foot is on its toes
            if (next != foot.point) { foot.point = next; foot.pivot = Press(foot, next, ankle, ahead); }
            if (seconds > 0) { foot.slipSpeed = Vector3.ClampMagnitude((foot.slip - slip) / seconds, 3); foot.twistSpeed = Mathf.Clamp((foot.twist - twist) / seconds, -400, 400); }
        }

        /// <summary>One foot at a time, the one left further behind picks itself up.</summary>
        private void StepAfter(float walking, Track lead, float often, Vector3 here, Quaternion ahead, float yaw, float turning)
        {
            // A quick turn starts with a quick foot. As walking ends, bring the trailing foot in sooner.
            float quick = Mathf.InverseLerp(60, 220, Mathf.Abs(turning)), turn = Mathf.Lerp(Mathf.Lerp(27, 12, quick), 60, walking);
            float far = Mathf.Lerp(.10f, .26f, StoryMoves.SoftLandings && lead == null ? walking * .5f : walking) * Size;
            // The walk is about to lift this one anyway.
            bool Lifting(Foot foot) => walking > .5f && lead != null && lead.steps.Lifting(foot.side, lead.time) * walking < .14f * Mathf.Max(.2f, often);
            // A leg that can't reach its foot any more doesn't wait for the walk to lift it.
            float Short(Foot foot)
            {
                if (!StoryMoves.RollingHeels || foot.behind < .5f) return 0;
                foreach (var track in stack) if (track.steps != null && track.share > .2f && track.steps.Lifting(foot.side, track.time) < .05f * cadence) return 0;      // too late for that
                return foot.lacks / (.03f * Size);
            }
            float Behind(Foot foot) => !foot.down ? 0 : Mathf.Max(Short(foot), Lifting(foot) ? 0 : Mathf.Max(foot.slip.magnitude / far, Mathf.Abs(foot.twist) / turn));
            float left = Behind(feet[0]), right = Behind(feet[1]);
            var one = left >= right ? feet[0] : feet[1]; var other = feet[1 - one.side];
            if (Mathf.Max(left, right) <= 1 || !other.down || other.age < Mathf.Lerp(.05f, .01f, Mathf.Max(quick, Short(one) > 1 ? 1 : 0))) return;
            Begin(one, Mathf.Lerp(.30f, .20f, Mathf.Max(walking, quick)), here + ahead * one.ankle + one.slip, yaw + one.heading + one.twist, Vector3.zero);
        }

        private void Begin(Foot foot, float take, Vector3 from, float yaw, Vector3 pace)
        {
            // Short legs are quick, and a long way takes longer.
            float far = Flat(root.position + root.rotation * foot.stands - from).magnitude;
            foot.pushingOff = foot.down; foot.down = false; foot.age = 0; foot.step = 0;
            float duration = take * Mathf.Lerp(.72f, 1, Mathf.InverseLerp(.45f, 1, Size));
            foot.take = StoryMoves.SoftLandings ? Mathf.Max(Mathf.Max(duration, .19f), .75f * far) : Mathf.Max(duration, .6f * far);
            foot.from = from; foot.fromYaw = yaw; foot.pace = Vector3.ClampMagnitude(pace, 3); foot.gap += foot.lift; foot.lift = 0;
        }

        /// <summary>A step of its own: up, over to where the body will be, and down.</summary>
        private void StepOver(Foot foot, Vector3 ankle, float natural, Quaternion ahead, Vector3 going, float turning, float seconds)
        {
            foot.step += seconds; var slip = foot.slip; float twist = foot.twist;
            // Finish the swing sooner and leave more of it clear of the ground.
            bool soften = StoryMoves.SoftLandings;
            float part = Mathf.Clamp01(foot.step / foot.take);
            float over = Mathf.Clamp01(soften ? (part - .15f) / .68f : (part - .16f) / .74f);
            over *= over * over * (10 + over * (6 * over - 15));
            // It aims a little past the body, so the foot is still in a good place for a while after it lands.
            float soon = Mathf.Max(0, foot.take - foot.step) + .12f;
            var by = going * (1 - foot.treads) + Vector3.Cross(Vector3.up * (turning * Mathf.Deg2Rad), Flat(ankle - root.position));
            var goal = Flat(root.position + ahead * foot.stands) + Vector3.ClampMagnitude(by * soon, .30f * Size);
            float goalYaw = natural - foot.heading + foot.standing + Mathf.Clamp(turning * soon, -55, 55);
            foot.slip = Flat(Vector3.Lerp(Flat(foot.from), goal, over) + foot.pace * (foot.take * part * (1 - part) * (1 - part) * (1 - part)) - ankle);
            foot.twist = Mathf.DeltaAngle(natural, foot.fromYaw + Mathf.DeltaAngle(foot.fromYaw, goalYaw) * over);
            if (soften)
            {
                // Keep the pivot until push-off. Settle the incoming point
                // of contact as the body continues to turn above it.
                float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.60f, .82f, part));
                if (foot.pushingOff && part < .34f) settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .14f, part));
                if (settle > 0 && (foot.pushingOff || foot.step > seconds))
                {
                    foot.twist += Mathf.DeltaAngle(natural + foot.twist, foot.seenYaw) * settle;
                    foot.slip += Flat(foot.pivot - Press(foot, foot.point, ankle, ahead)) * settle;
                }
                else foot.point = Lowest(foot);
                foot.pivot = Press(foot, foot.point, ankle, ahead);
            }
            // The knee bends before the foot leaves the ground, and a straight leg bends a lot for a little height.
            float bends = Mathf.SmoothStep(0, 1, part / (soften ? .36f : .45f)) * Mathf.SmoothStep(0, 1, (1 - part) / (soften ? .30f : .40f));
            foot.lift = (.035f + .14f * Flat(goal - foot.from).magnitude) * Mathf.Min(1, Size + .15f) * bends * bends;
            foot.slipSpeed = Vector3.zero; foot.twistSpeed = 0;
            // The walk may take over in the middle of the step. The foot keeps its speed then.
            if (StoryMoves.RollingHeels && seconds > 0) { foot.slipSpeed = Vector3.ClampMagnitude((foot.slip - slip) / seconds, 6); foot.twistSpeed = Mathf.Clamp((foot.twist - twist) / seconds, -600, 600); }
            if (part >= 1) Land(foot, ankle, natural, ahead);
        }

        /// <summary>
        /// A leg that is left behind comes up on the ball of its foot, as anybody's does. The toes stay where
        /// they are, and the hips don't have to sink to keep them there.
        /// </summary>
        private void Roll(Foot foot, float most, float seconds)
        {
            var way = Spun(foot.seenYaw); var axis = way * Vector3.right;
            Vector3 toe = foot.goal + foot.goalTurn * home[foot.toe], hip = bone[foot.thigh].position, up = hip - toe, back = foot.goal - toe;
            float aside = Vector3.Dot(up - back, axis); up = Vector3.ProjectOnPlane(up, axis); back = Vector3.ProjectOnPlane(back, axis);
            // The ankle goes round the toes. This is how far round it has to be for the leg to reach it.
            float far = up.magnitude, near = back.magnitude, reach = (far * far + near * near + aside * aside - most * most) / (2 * far * near);
            float need = Vector3.SignedAngle(back, up, axis) - Mathf.Acos(Mathf.Clamp(reach, -1, 1)) * Mathf.Rad2Deg;
            // Only a foot behind the body does this. One in front lands on its heel.
            foot.behind = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .12f * Size, Vector3.Dot(hip - foot.goal, (drive + root.forward * (.2f * Size)).normalized)));
            need = Mathf.Max(0, need) * foot.behind;
            var sole = foot.goalTurn * (foot.sole[1] - foot.sole[0]); float already = Mathf.Asin(Mathf.Clamp(-sole.normalized.y, -1, 1)) * Mathf.Rad2Deg;
            need = Mathf.Min(need, Mathf.Max(0, 60 - already));
            if (cut) foot.heelSpeed = 0;
            foot.heel = cut ? need : Mathf.SmoothDamp(foot.heel, need, ref foot.heelSpeed, foot.down || need > foot.heel ? .03f : .08f, 9999, seconds);
            foot.flat = foot.goalTurn;
            if (foot.heel < .01f) { foot.heel = 0; return; }
            var turn = Quaternion.AngleAxis(foot.heel, axis);
            foot.goal = toe + turn * (foot.goal - toe); foot.goalTurn = turn * foot.goalTurn;
        }

        /// <summary>Puts the leg bones where the feet need them, with the knees bent the way the recording bends them.</summary>
        private void Legs(float seconds)
        {
            var ahead = root.rotation;
            // Hips come down when a foot would be out of reach.
            float need = 0;
            foreach (var foot in feet)
            {
                float most = Mathf.Max((foot.bare - foot.hip).magnitude, leg * .985f);
                if (StoryMoves.RollingHeels) Roll(foot, most, seconds);
                var to = foot.goal - bone[foot.thigh].position; float flat = Flat(to).magnitude;
                foot.lacks = -to.y - Mathf.Sqrt(Mathf.Max(0, most * most - flat * flat));
                // A foot in the air doesn't pull the hips down, and one that pushes off lets them up again.
                float holds = !StoryMoves.RollingHeels || foot.down ? 1 : foot.step >= 0 && foot.pushingOff ? 1 - Mathf.SmoothStep(0, 1, foot.step / (.2f * foot.take)) : 0;
                need = Mathf.Max(need, foot.lacks * holds);
            }
            need = Mathf.Min(need, .16f * Size) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.90f, .97f, (ahead * Vector3.up).y));
            drop = cut ? need : Mathf.SmoothDamp(drop, need, ref dropSpeed, .06f, 99, seconds);
            if (drop > 1e-5f) bone[hips].position -= Vector3.up * drop;

            foreach (var foot in feet)
            {
                Transform a = bone[foot.thigh], b = bone[foot.calf], c = bone[foot.foot];
                var to = foot.goal - a.position;
                float upperLength = home[foot.calf].magnitude, lower = home[foot.foot].magnitude;
                float far = Mathf.Clamp(Stretch(to.magnitude, upperLength + lower, .012f), Mathf.Abs(upperLength - lower) + .01f, (upperLength + lower) * .9995f);
                var along = to.normalized;
                // How the recording holds this leg, turned to point the new way.
                Vector3 straight = ahead * (foot.bare - foot.hip).normalized, thigh = ahead * (foot.knee - foot.hip);
                var knee = (Vector3.ProjectOnPlane(thigh, straight) + Vector3.ProjectOnPlane(ahead * Vector3.forward, straight) * .01f).normalized;
                var bend = Vector3.ProjectOnPlane(Spun(foot.twist * .5f) * (Quaternion.FromToRotation(straight, along) * knee), along).normalized;
                // A leg that is almost straight in the recording hardly says which way its knee goes. Knees don't jump sideways.
                var held = Vector3.ProjectOnPlane(ahead * foot.bend, along);
                if (!cut && held.sqrMagnitude > .01f) bend = Quaternion.AngleAxis(Mathf.SmoothDamp(0, Vector3.SignedAngle(held, bend, along), ref foot.swing, .04f, 900, seconds), along) * held.normalized;
                else foot.swing = 0;
                foot.bend = Quaternion.Inverse(ahead) * bend;
                float cos = Mathf.Clamp((upperLength * upperLength + far * far - lower * lower) / (2 * upperLength * far), -1, 1);
                var bent = along * (cos * upperLength) + bend * (Mathf.Sqrt(1 - cos * cos) * upperLength);
                a.rotation = Quaternion.LookRotation(bent, bend) * Quaternion.Inverse(Quaternion.LookRotation(thigh, knee)) * (ahead * foot.thighTurn);
                b.rotation = Quaternion.LookRotation(along * far - bent, bend) * Quaternion.Inverse(Quaternion.LookRotation(ahead * (foot.bare - foot.knee), knee)) * (ahead * foot.calfTurn);
                c.rotation = foot.goalTurn;
                if (StoryMoves.RollingHeels && foot.heel > 0) bone[foot.toe].rotation = foot.flat * bone[foot.toe].localRotation;    // the toes stay flat
            }
        }
    }
}

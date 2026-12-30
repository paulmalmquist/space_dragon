using System;
using System.Collections.Generic;
using System.Linq;
using SpaceDragon.Traversal;
using UnityEngine;
using HeroEvent = SpaceDragon.Traversal.HeroEvent;

namespace SpaceDragon.Playground.Tests
{
    /// <summary>
    /// The minute the Lenovo films: Phase0LukeReview's MotionTour, run on the game's own hero, with
    /// PlaygroundGame's chase camera. Thirty moments a second. The film itself starts 0.6 s in.
    /// </summary>
    internal sealed class Film
    {
        private const float Frame = 1 / 30f, Start = .6f;
        public sealed class Moment { public double t; public string part, mode; public float[] eye, aim, hero; public float fov, turn, speed; public string[] got; }

        private readonly TraversalWorld world;
        private readonly PlaygroundSession game;
        private readonly List<Moment> all = new List<Moment>();
        private double time;
        private string part = "house";
        // The view.
        private Vector3 focus;
        private float yaw, distance = 3.8f, boom = 3.8f, manual, dip, fov = 59;
        private bool ready;
        // What the pad shows next frame.
        private Vector2 stick;
        private float turn;
        private bool jump, held, power;

        private Film(TraversalWorld world) { this.world = world; game = new PlaygroundSession(world); yaw = (float)game.Hero.yaw; }

        public static List<Moment> Of(TraversalWorld world, double seconds)
        {
            var film = new Film(world);
            film.Look(new Vector3((float)film.game.Hero.x, (float)film.game.Hero.y, (float)film.game.Hero.z), true);
            while (film.time < Start) film.Step();
            film.Tour(seconds);
            return film.all;
        }

        private void Tour(double seconds)
        {
            double start = time;
            foreach (var (x, z) in new[] { (-2d, 0d), (1d, 0d), (1d, 2d), (6d, 2d) }) Lawn(x, z);
            part = "kerb";
            foreach (double z in new[] { 4, .85, 4 }) Lawn(6, z);
            Face(0, -1);
            part = "swing";
            bool nearPalm = false, farPalm = false;
            for (double launch = time; time - launch < 4;)
            {
                double t = time - launch;
                Way(t >= 3.25 ? -1 : 0, t < 3.25 ? -1 : 0, 1);
                jump = t >= .75 && t < 1; power = t < .65 || (t >= .95 && t < 3.25);
                Step();
                nearPalm |= game.Hero.tetherId == "palm-shore-south";
                farPalm |= nearPalm && game.Hero.tetherId == "palm-shore-far-south";
            }
            if (!farPalm) throw new InvalidOperationException("The night tour missed the two south palms.");
            part = "shore"; Toward(15, -10, 6); Toward(14, .35, 6);
            part = "dock";
            for (int lap = 0; time - start < seconds; lap++) { int way = lap % 2 == 0 ? 1 : -1; Face(way, 0); Toward(way == 1 ? 38 : 13, .35, 9, lap % 3 == 0); }
        }

        private void Lawn(double x, double z)
        {
            for (double stop = time + 6; time < stop;) { double gap = Gap(x, z, out double dx, out double dz); if (gap < .05) break; Way(dx, dz, Math.Min(.72, .22 + gap * .45)); Step(); }
            for (double until = time + .4; time < until;) Step();
        }
        private void Toward(double x, double z, double limit, bool run = false)
        {
            for (double end = time + limit; time < end;)
            {
                double gap = Gap(x, z, out double dx, out double dz); if (gap < .26) return;
                Way(dx, dz, Math.Min(1, .2 + gap * .6)); power = run && gap > 1.8 && game.Hero.mode == HeroMode.Ground; Step();
            }
        }
        private void Face(double x, double z)
        {
            for (double end = time + 3; time < end;)
            {
                double fx = Math.Sin(yaw), fz = Math.Cos(yaw), error = Math.Atan2(x * fz - z * fx, x * fx + z * fz);
                if (Math.Abs(error) < .035) return;
                turn = (float)(Math.Sign(error) * Math.Min(.78, .15 + Math.Abs(error))); Step();
            }
        }
        private double Gap(double x, double z, out double dx, out double dz) { dx = x - game.Hero.x; dz = z - game.Hero.z; return Math.Sqrt(dx * dx + dz * dz); }
        private void Way(double x, double z, double pace) { var v = new Vector2((float)x, (float)z); stick = v / Mathf.Max(1e-5f, v.magnitude) * (float)pace; }

        private void Step()
        {
            time += Frame;
            if (turn != 0) { float t = Mathf.Sign(turn) * Mathf.Clamp01((Mathf.Abs(turn) - .125f) / .8f); yaw = Around(yaw + t * 130 * Frame * Mathf.Deg2Rad); manual = 1.6f; }
            float lean = stick.magnitude; var go = lean < .125f ? Vector2.zero : stick / lean * Mathf.Min(1, (lean - .125f) / .8f);
            if (jump && !held) game.PressJump();
            held = jump;
            game.Advance(Frame, go.x, go.y, jump, power);
            game.Shown(out float x, out float y, out float z);
            Look(new Vector3(x, y, z), false);
            stick = Vector2.zero; turn = 0; jump = power = false;
        }

        private static float Around(float angle) => Mathf.Repeat(angle + Mathf.PI, Mathf.PI * 2) - Mathf.PI;

        /// <summary>PlaygroundGame.UpdateCamera, line for line but for the player's own wheel and mouse.</summary>
        private void Look(Vector3 subject, bool snap)
        {
            var hero = game.Hero; snap |= !ready;
            float flat = Mathf.Sqrt((float)(hero.vx * hero.vx + hero.vz * hero.vz)), speed = Mathf.Sqrt(flat * flat + (float)(hero.vy * hero.vy)), fast = Mathf.Clamp01((flat - 5) / 9);
            manual = Mathf.Max(0, manual - Frame);
            if ((hero.mode != HeroMode.Ground || hero.powerHeld) && manual <= 0 && flat > 5.6f && !snap)
            {
                float follow = (1.1f + fast * 1.5f) * (hero.mode == HeroMode.Swing ? 1.25f : 1), heading = Mathf.Atan2((float)hero.vx, (float)hero.vz);
                yaw = Around(yaw + Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, heading * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-follow * Frame)));
            }
            if ((game.FrameEvents & HeroEvent.Land) != 0) dip = Mathf.Min(.4f, (float)hero.impact * .02f);
            dip = Mathf.Max(0, dip - Frame * 1.9f);
            float lead = Mathf.Min(1.5f, flat * .1f);
            var target = new Vector3(subject.x + (flat > .01f ? (float)hero.vx / flat * lead : 0), subject.y + 1.18f - dip, subject.z + (flat > .01f ? (float)hero.vz / flat * lead : 0));
            if (snap) focus = target;
            else { float side = 1 - Mathf.Exp(-12 * Frame), rise = 1 - Mathf.Exp(-(hero.mode == HeroMode.Ground ? 14 : 8) * Frame); focus.x += (target.x - focus.x) * side; focus.z += (target.z - focus.z) * side; focus.y += (target.y - focus.y) * rise; }
            float want = 3.8f + fast * 1.6f + (hero.mode == HeroMode.Swing ? .9f : 0); distance = snap ? want : distance + (want - distance) * (1 - Mathf.Exp(-3 * Frame));
            float angle = Mathf.Clamp(.39f + Mathf.Clamp(-(float)hero.vy * .008f, -.14f, .2f), .1f, 1.1f), back = Mathf.Cos(angle) * distance;
            var desired = new Vector3(focus.x - Mathf.Sin(yaw) * back, focus.y + Mathf.Sin(angle) * distance, focus.z - Mathf.Cos(yaw) * back);
            float allowed = Mathf.Max(.35f, distance * (float)TraversalGeometry.ClipBoom(world, focus.x, focus.y, focus.z, desired.x, desired.y, desired.z, false));
            boom = snap || allowed < boom ? allowed : boom + (allowed - boom) * (1 - Mathf.Exp(-5 * Frame));
            var eye = focus + (desired - focus) * (boom / distance);
            float wide = 59 + Mathf.Min(13.5f, Mathf.Max(0, speed - 5.5f) * 1.26f); fov = snap ? wide : fov + (wide - fov) * (1 - Mathf.Exp(-4 * Frame));
            ready = true;
            all.Add(new Moment
            {
                t = Math.Round(time - Start, 3), part = part, mode = hero.mode.ToString(), eye = new[] { eye.x, eye.y, eye.z }, aim = new[] { focus.x, focus.y, focus.z }, fov = fov,
                hero = new[] { subject.x, subject.y, subject.z }, turn = (float)hero.yaw, speed = flat, got = world.sparks.Where(one => game.IsCollected(one.id)).Select(one => "Spark." + one.id).ToArray(),
            });
        }
    }
}

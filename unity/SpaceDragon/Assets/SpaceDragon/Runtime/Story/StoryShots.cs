using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// A photographer for the story, used only from the command line:
    /// SpaceDragon.exe -storyShots shots.txt
    /// Each line names a picture, then where the camera stands and looks:
    /// name x y z tx ty tz [fov]
    /// </summary>
    internal sealed class StoryShots : MonoBehaviour
    {
        public static string Argument(string flag)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return null;
#else
            var all = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(all, flag);
            return at >= 0 && at + 1 < all.Length ? all[at + 1] : null;
#endif
        }

        public static IEnumerator Take(Camera lens, string list, Transform hero)
        {
            string folder = Path.GetDirectoryName(list);
            QualitySettings.skinWeights = SkinWeights.FourBones;
            Transform environment = null;
            foreach (var root in hero.gameObject.scene.GetRootGameObjects()) if (root.name == "FirstContact.Environment") environment = root.transform;
            var paint = new StoryPaint(hero, environment);
            var stage = new GameObject("Story").transform;
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) renderer.enabled = false;
            var cast = new StoryCast(stage, paint);
            foreach (var one in cast.all) foreach (var part in one.root.GetComponentsInChildren<Transform>()) part.gameObject.layer = StoryLook.Actors;
            var look = new StoryLook(stage, lens);
            foreach (var lamp in look.house) lamp.enabled = false;
            var sky = new StorySky(lens, paint);
            if (Argument("-storyTown") != null)
            {
                var town = new StorySet("town", stage, paint, false, .35f);
                look.Air(400, 3800, new Color(.030f, .044f, .075f), 5000);
                look.Key(new Vector3(-.78f, -.50f, .36f), new Color(.60f, .76f, 1), .55f);
                look.Ambient(new Color(.05f, .07f, .12f), new Color(.04f, .05f, .08f), new Color(.02f, .02f, .03f));
            }
            else
            {
            var room = new StorySet("room", stage, paint, false, .8f);
            look.Air(60, 400, new Color(.02f, .03f, .05f), 600);
            look.Key(new Vector3(-.5f, -.7f, .3f), new Color(1, .78f, .55f), .35f);
            look.Ambient(new Color(.40f, .33f, .27f), new Color(.34f, .26f, .20f), new Color(.26f, .17f, .11f));
            look.Lamp("floor", new Vector3(-2.8f, 1.62f, -2.02f), new Color(1, .70f, .42f), 5.2f, 6, true);
            look.Lamp("side", new Vector3(-6.46f, 1.1f, -2.06f), new Color(1, .70f, .42f), 2.4f, 5, true);
            look.Lamp("desk", new Vector3(-5.25f, 1.10f, 2.68f), new Color(1, .72f, .45f), 2.0f, 4, true);
            look.Lamp("screen", new Vector3(-1.12f, 1.40f, 1.96f), new Color(.5f, .72f, 1), 1.6f, 5.2f, true);
            }
            for (int i = 0; i < 5; i++) cast.all[i].root.SetPositionAndRotation(new Vector3(-5.4f + i * .62f, .097f, -.35f), Quaternion.Euler(0, 20, 0));
            var suits = new[]
            {
                new StorySuit(cast.paul, "paul.suit", paint, new Color(.022f, .023f, .027f), new Color(1, .10f, .04f), new Color(.05f, .05f, .06f)),
                new StorySuit(cast.maria, "maria.suit", paint, new Color(.16f, .055f, .36f), new Color(.72f, .45f, 1), new Color(.10f, .05f, .18f)),
                new StorySuit(cast.luke, "luke.suit", paint, new Color(.02f, .10f, .36f), new Color(1, .55f, .10f), new Color(.05f, .07f, .11f)),
                new StorySuit(cast.luna, "luna.suit", paint, new Color(.80f, .17f, .36f), new Color(1, .55f, .78f), new Color(.30f, .07f, .16f)),
                new StorySuit(cast.lyla, "lyla.suit", paint, new Color(.62f, .65f, .69f), new Color(.55f, .85f, 1), new Color(.16f, .18f, .21f))
            };
            string grow = Argument("-storySuits");
            if (grow != null) { float g = float.Parse(grow, CultureInfo.InvariantCulture); foreach (var suit in suits) { suit.Show(g > 5 ? suit.reach : g); suit.Tick(.03f, false); } }
            foreach (var one in cast.all) foreach (var part in one.root.GetComponentsInChildren<Transform>()) part.gameObject.layer = StoryLook.Actors;
            cast.luke.Play("m.excited", 0); cast.maria.Play("f.talk", 0); cast.luna.Play("f.cheer2", 0); cast.lyla.Play("f.crouch", 0);
            for (int i = 0; i < 90; i++) { foreach (var one in cast.all) { one.gaze = lens.transform.position; one.Feel("smile", .5f); } cast.Tick(1 / 30f); }
            foreach (string raw in File.ReadAllLines(list))
            {
                var bits = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (bits.Length < 7 || raw.StartsWith("#")) continue;
                float N(int i) => float.Parse(bits[i], CultureInfo.InvariantCulture);
                var eye = new Vector3(N(1), N(2), N(3));
                lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(N(4), N(5), N(6)) - eye));
                if (bits.Length > 7) lens.fieldOfView = N(7);
                for (int i = 0; i < 40; i++) { foreach (var one in cast.all) one.gaze = eye; cast.Tick(1 / 30f); }
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, bits[0] + ".png"));
                yield return null;
                yield return null;
            }
            Application.Quit();
        }
    }
}

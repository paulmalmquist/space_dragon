using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// What every chapter shares: the five of them, their suits, the light, the
    /// sound and the few flat pictures. Made once, and handed from chapter to chapter.
    /// </summary>
    internal sealed class StoryCompany
    {
        public Camera lens;
        public Transform hero, stage;
        public StoryPaint paint;
        public StoryCast cast;
        public StoryLook look;
        public StorySky sky;
        public StoryFx fx;
        public StoryVoice voice;
        public StoryProps props;
        public ReflectionProbe mirror;
        public StreamWriter notes;
        public bool gathered;
        public readonly Dictionary<StoryRig, StorySuit> suits = new Dictionary<StoryRig, StorySuit>();
        public readonly Dictionary<string, Texture2D> flat = new Dictionary<string, Texture2D>();
        public readonly Dictionary<string, string> captions = new Dictionary<string, string>();

        /// <summary>The loading mark needs these before anything else.</summary>
        public void Pictures()
        {
            Flat("title", "chapter", "next", "space", "arrows", "forward", "a", "stick", "dot", "plate", "mark");
            Words("lines.txt");
        }

        public void Flat(params string[] names)
        {
            foreach (string name in names)
            {
                var picture = StoryFiles.Picture("ui_" + name + ".png", false, true);
                picture.wrapMode = TextureWrapMode.Clamp; picture.filterMode = FilterMode.Trilinear;
                flat[name] = picture;
            }
        }

        public void Words(string file)
        {
            if (!StoryFiles.Has(file)) return;
            using var input = new StreamReader(new MemoryStream(StoryFiles.Bytes(file)));
            string line;
            while ((line = input.ReadLine()) != null)
            {
                int tab = line.IndexOf('\t');
                if (tab > 0) captions[line.Substring(0, tab)] = line.Substring(tab + 1);
            }
        }

        /// <summary>Everybody and everything that every chapter needs, a little at a time.</summary>
        public IEnumerator Gather()
        {
            Transform environment = null;
            var roots = hero.gameObject.scene.GetRootGameObjects();
            foreach (var root in roots) if (root.name == "FirstContact.Environment") environment = root.transform;
            paint = new StoryPaint(hero, environment);
            stage = new GameObject("Story").transform;
            // Only replace the First Contact room. The title, its music and
            // other persistent objects outlive this scene.
            foreach (var root in roots)
            {
                foreach (var renderer in root.transform.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                foreach (var wall in root.transform.GetComponentsInChildren<Collider>(true)) wall.enabled = false;
                foreach (var source in root.transform.GetComponentsInChildren<AudioSource>(true)) source.mute = true;
                foreach (var probe in root.transform.GetComponentsInChildren<ReflectionProbe>(true))
                    if (mirror == null) mirror = probe;
            }
            yield return null;
            voice = StoryNight.OpeningVoice ?? new StoryVoice(stage);
            yield return null;
            sky = new StorySky(lens, paint);
            yield return null;
            cast = new StoryCast(stage, paint);
            yield return null;
            suits[cast.paul] = new StorySuit(cast.paul, "paul.suit", paint, new Color(.030f, .031f, .036f), new Color(1, .045f, .03f), new Color(.045f, .045f, .052f));
            suits[cast.maria] = new StorySuit(cast.maria, "maria.suit", paint, new Color(.52f, .13f, .66f), new Color(.80f, .45f, 1), new Color(.20f, .07f, .27f));
            suits[cast.luke] = new StorySuit(cast.luke, "luke.suit", paint, new Color(.045f, .25f, .74f), new Color(1, .55f, .10f), new Color(.075f, .11f, .19f));
            suits[cast.luna] = new StorySuit(cast.luna, "luna.suit", paint, new Color(1, .33f, .58f), new Color(1, .55f, .78f), new Color(.46f, .12f, .26f));
            suits[cast.lyla] = new StorySuit(cast.lyla, "lyla.suit", paint, new Color(.72f, .75f, .80f), new Color(.55f, .85f, 1), new Color(.19f, .21f, .25f));
            yield return null;
            look = new StoryLook(stage, lens);
            foreach (var lamp in look.house) lamp.enabled = false;
            fx = new StoryFx(stage, lens, paint);
            props = new StoryProps(paint);
            yield return null;
            // Everyone who moves takes light from the scene's own lamps.
            foreach (var part in stage.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = StoryLook.Actors;
            Mirror();
            gathered = true;
        }

        private void Mirror()
        {
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            StoryEngine.Reflect(sky.map);
            RenderSettings.reflectionIntensity = 1;
            if (mirror == null) return;
            mirror.enabled = true; mirror.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            mirror.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            mirror.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            mirror.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            mirror.cullingMask = ~(1 << StoryLook.Actors);
            mirror.importance = 100; mirror.boxProjection = false; mirror.nearClipPlane = .1f; mirror.farClipPlane = 900;
        }

        public void Release()
        {
            notes?.Dispose(); notes = null;
            look?.Restore(); voice?.Release(); paint?.Release(); StoryFiles.Forget();
        }
    }
}

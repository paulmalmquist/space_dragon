using System;
using System.IO;
using SpaceDragon.Campaign.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon.FrontDoor
{
    public sealed partial class FrontDoorHost
    {
        int step;
        float settled;
        bool finished;

        bool PrepareRehearsal(string[] args)
        {
            int index = Array.IndexOf(args, "-frontDoorRehearsal");
            if (index < 0) return true;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            string output = Environment.GetEnvironmentVariable("SD_FRONT_DOOR_OUTPUT");
            if (index + 1 < args.Length && int.TryParse(args[index + 1], out rehearsal) &&
                rehearsal >= 1 && rehearsal <= 3 && !string.IsNullOrEmpty(output) &&
                Path.IsPathFullyQualified(output) && Directory.Exists(output))
            {
                root = Path.Combine(output, "disposable-rehearsal");
                if ((rehearsal == 1) == !Directory.Exists(root))
                {
                    Debug.Log("[FrontDoor] BUILD " + Application.buildGUID);
                    Application.runInBackground = true;
                    return true;
                }
            }
#endif
            Fail("expected a disposable Windows run directory");
            return false;
        }

        void Fail(string reason)
        {
            if (finished) return;
            enabled = false;
            finished = true;
            Debug.LogError("[FrontDoor] FAIL " + reason);
            Application.Quit(1);
        }

        void Tap(DoorAction action)
        {
            foreach (var target in DoorMenu.Buttons(panel, inGame))
            {
                if (target.Action != action) continue;
                var hit = DoorMenu.Hit(panel, inGame, target.X, target.Y);
                if (hit != action) break;
                step++;
                settled = Time.unscaledTime + .45f;
                Select(hit);
                return;
            }
            Fail("missing picture " + action);
        }

        void Rehearse()
        {
            if (finished || Time.unscaledTime < settled || Time.frameCount < 10) return;
            if (words || !PicturesReady || campaign == null || campaign.NeedsRecovery || problem != null)
            {
                Fail("title, pictures or save");
                return;
            }
            var title = campaign.Title;
            bool tomorrow = title.Started && title.Day == 2 && title.Pieces == 1 &&
                title.Notes == 1 && title.Next == FrontDoorRoute.Blocks;
            bool home = panel == DoorPanel.Title && !inGame && SceneManager.GetActiveScene().name == TitleScene;
            bool contact = panel == DoorPanel.Playing && StoryBridge.Ready &&
                SceneManager.GetActiveScene().name == "FirstContact";

            if (step == 0)
            {
                if (!home || (rehearsal == 1 ? title.Started : !tomorrow || title.DayCard != (rehearsal == 2)))
                { Fail("unexpected cold start"); return; }
                Tap(DoorAction.Play);
                return;
            }
            if (rehearsal == 1)
            {
                // Rehearse The Hum with its normal prompts and idle help through
                // the flight and bedtime. A map reveal alone cannot return home.
                if (!home) return;
                if (!tomorrow || !title.DayCard) { Fail("first return"); return; }
            }
            else
            {
                if (!tomorrow) { Fail("incorrect reward"); return; }
                if (rehearsal == 2 && step == 1)
                {
                    if (panel != DoorPanel.Morning) { Fail("missing sunrise"); return; }
                    Tap(DoorAction.Play);
                    return;
                }
                if (step == (rehearsal == 2 ? 2 : 1))
                {
                    if (!contact) return;
                    if (title.DayCard || route != FrontDoorRoute.Blocks || !StoryBridge.AtMap ||
                        StoryBridge.Installed) { Fail("wrong scene checkpoint"); return; }
                    if (!StoryBridge.PlayableMap) return;
                    if (rehearsal == 3) { Tap(DoorAction.Pause); return; }
                    // Second process exits mid-scene. The next cold start must
                    // restore the same map without a second sunrise or note.
                }
                else if (rehearsal == 3 && step == 2)
                {
                    if (panel != DoorPanel.Paused || Time.timeScale != 0) { Fail("pause"); return; }
                    Tap(DoorAction.Home);
                    return;
                }
                else if (!home || title.DayCard || Time.timeScale != 1) { Fail("manual return"); return; }
            }
            finished = true;
            Debug.Log("[FrontDoor] PASS " + rehearsal);
            Application.Quit(0);
        }
    }
}

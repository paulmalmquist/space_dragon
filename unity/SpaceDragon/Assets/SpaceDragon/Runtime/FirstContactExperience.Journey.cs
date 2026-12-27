#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon.FirstContact
{
    public sealed partial class FirstContactExperience
    {
        // -phase0Journey drives the same semantic input that ReadControls produces.
        // Keep the real save adapter and serialization, but never use a player's key.
        private sealed class JourneyStore : IContactPreferenceStore
        {
            private static readonly string Prefix = "phase0." + Guid.NewGuid().ToString("N") + ".";
            private readonly ContactPlayerPrefsStore device = new ContactPlayerPrefsStore();
            public bool HasKey(string key) => device.HasKey(Prefix + key);
            public string Read(string key) => device.Read(Prefix + key);
            public void Write(string key, string value) => device.Write(Prefix + key, value);
            public void Flush() => device.Flush();
            public static void Cleanup()
            {
                PlayerPrefs.DeleteKey(Prefix + FirstContactStorage.SaveKey);
                PlayerPrefs.Save();
            }
        }

        private IEnumerator<Controls> journey;
        private float journeySeconds;
        private bool journeyDone;
        private static int reloadStep;
        private static readonly Controls ActionKey = new Controls { interact = true, interactHeld = true };

        private Controls JourneyControls(float seconds)
        {
            if (journeyDone) return default;
            journeySeconds += seconds;
            try
            {
                if (journey.MoveNext()) return journey.Current;
                if (storyStore == null) Debug.Log("[Phase0Contact] PASS journey");
                else Debug.Log("[FrontDoor] Opening reached the saved map.");
            }
            catch (Exception error)
            {
                Debug.LogError($"[Phase0Contact] FAIL t={journeySeconds:F2} stage={progress.Stage} position={player.transform.position} {error}");
                if (StoryRehearsing) Application.Quit(1);
            }
            journeyDone = true;
            if (storyStore == null) Debug.Log("[P0] DONE");
            return default;
        }

        private static void RequireJourney(bool valid, string detail)
        {
            if (!valid) throw new InvalidOperationException(detail);
        }

        private IEnumerable<Controls> Rest(float seconds)
        {
            float until = journeySeconds + seconds;
            while (journeySeconds < until) yield return default;
        }

        private IEnumerable<Controls> ForwardTo(Func<bool> reached, float limit)
        {
            float until = journeySeconds + limit;
            while (!reached() && journeySeconds < until)
                yield return new Controls { movement = Vector2.up * .83f };
        }

        // The cutaway uses feet and camera-relative movement. Walk through the
        // actual openings, including the narrow garage door and both landings.
        private IEnumerable<Controls> WalkPlan(params Vector2[] points)
        {
            foreach (var point in points)
            {
                float until = journeySeconds + 6;
                while (true)
                {
                    Vector2 offset = point - new Vector2(walk.Feet.x, walk.Feet.d);
                    if (offset.magnitude < .24f) break;
                    if (journeySeconds >= until)
                        throw new InvalidOperationException($"Blocked walking to {point} from {walk.Feet.x},{walk.Feet.d}");
                    var stick = Quaternion.Euler(0, -walkYaw, 0) * new Vector3(offset.x, 0, -offset.y).normalized;
                    yield return new Controls { movement = new Vector2(stick.x, stick.z) * .75f };
                }
            }
        }

        private void CheckSave(BlocksStage stage)
        {
            var saved = FirstContactProgress.Restore(new FirstContactStorage(storyStore ?? new JourneyStore()).Load());
            RequireJourney(saved.PodRewardCount == 1 && saved.ScanStored && saved.MapOnline && saved.Stage == stage &&
                saved.InstallCount == progress.InstallCount && saved.SosNotesRestored == progress.SosNotesRestored &&
                saved.HelpedShapes == progress.HelpedShapes && saved.FittedShapes == progress.FittedShapes, "Checkpoint changed on reload");
            Debug.Log($"[Phase0Contact] PASS restored {stage} pod={saved.PodRewardCount} installed={saved.InstallCount} notes={saved.SosNotesRestored}");
        }

        // Reload rehearsal only. Walk back by hand after requesting directions.
        private IEnumerable<Controls> RevisitBin()
        {
            CloseBoard();
            foreach (var input in Rest(.2f)) yield return input;
            float until = journeySeconds + 3;
            while (AtMissionTarget() && journeySeconds < until)
                yield return new Controls { movement = Vector2.down * .6f };
            RequireJourney(!AtMissionTarget(), "Could not step back from the bin");
            yield return ActionKey;
            RequireJourney(guideOffered && !AtMissionTarget(), "First press should only face the bin");
            foreach (var input in Rest(.2f)) yield return input;
            foreach (var input in ForwardTo(AtMissionTarget, 3)) yield return input;
            RequireJourney(AtMissionTarget(), "Could not return to the bin on foot");
            yield return ActionKey;
            RequireJourney(board != null && !guideOffered && hintTime <= 0, "Stale directions after reopening the puzzle");
            RequireJourney(!progress.BlocksPutAway && progress.FittedShapes == 0 && progress.HelpedShapes == 0,
                "Reopening the puzzle changed progress");
        }

        private IEnumerable<Controls> ReviewContact()
        {
            bool reloadScene = storyStore == null && Array.IndexOf(Environment.GetCommandLineArgs(), "-phase0Reload") >= 0;
            if (reloadStep == 0)
            {
                Debug.Log("[P0] READY");
                Debug.Log("[P0] SEGMENT transition");
                yield return new Controls { toggleSound = storyStore == null };
                foreach (var input in Rest(.25f)) yield return input;
                Debug.Log("[P0] SEGMENT launch");
                if (reloadScene)
                {
                    // Separate validation run also tries skipping early, then replays from the desk.
                    foreach (var input in Rest(.4f)) yield return input;
                    yield return ActionKey;
                    RequireJourney(progress.Phase == ContactPhase.Play && !progress.PodOpened, "Early skip changed the reward");
                    foreach (var input in Rest(.4f)) yield return input;
                    ReplayReveal();
                }
                while (progress.Phase == ContactPhase.Reveal && journeySeconds < 10) yield return default;
                RequireJourney(NearDesk && signalHeard && impactHeard, "Incomplete opening");
                foreach (var input in Rest(1)) yield return input;
                Debug.Log("[P0] SEGMENT patio");
                foreach (var input in ForwardTo(NearPod, 8)) yield return input;
                RequireJourney(NearPod(), "Could not reach the pod");
                foreach (var input in Rest(.6f)) yield return input;
                yield return ActionKey;
                RequireJourney(InScanner && progress.PodRewardCount == 1, "Pod did not open");
                Debug.Log("[P0] SEGMENT scan");
                // Carry a held action into the scanner. Direction input must wait for release.
                foreach (var _ in Rest(.3f))
                    yield return new Controls { movement = Vector2.right, interactHeld = true };
                RequireJourney(panel == 0 && suppressInputUntilNeutral, "Pod input changed the scan choice");
                foreach (var input in Rest(1.8f)) yield return input;
                yield return ActionKey;
                RequireJourney(!progress.ScanStored && missedPulses == 1, "Wrong scan advanced");
                foreach (var input in Rest(1.5f)) yield return input;
                // Select once and keep holding right through confirmation and the camera turn.
                foreach (var _ in Rest(1.2f)) yield return new Controls { movement = Vector2.right };
                yield return new Controls { movement = Vector2.right, interact = true, interactHeld = true };
                RequireJourney(progress.ScanStored, "Diamond did not register");
                foreach (var _ in Rest(1.5f)) yield return new Controls { movement = Vector2.right };
                RequireJourney(!turningHome && suppressInputUntilNeutral, "Scan direction leaked into walking");
                foreach (var input in Rest(.5f)) yield return input;
                RequireJourney(!suppressInputUntilNeutral, "Walking stayed blocked after release");
                Debug.Log("[P0] SEGMENT computer");
                foreach (var input in ForwardTo(() => NearDesk, 8)) yield return input;
                RequireJourney(NearDesk, "Could not return to the computer");
                foreach (var input in Rest(.6f)) yield return input;
                yield return ActionKey;
                CheckSave(BlocksStage.Map);
                if (StoryRehearsing)
                {
                    StoryRehearsing = false;
                    yield break;
                }
                foreach (var input in Rest(2.2f)) yield return input;
                if (reloadScene)
                {
                    reloadStep = 1;
                    Debug.Log("[P0] SEGMENT transition");
                    SceneManager.LoadScene(gameObject.scene.buildIndex);
                    while (true) yield return default;
                }
            }
            else
            {
                yield return new Controls { toggleSound = true };
                foreach (var input in Rest(.8f)) yield return input;
                CheckSave(reloadStep == 1 ? BlocksStage.Map : BlocksStage.Complete);
                RequireJourney(progress.Phase == ContactPhase.Play && progress.PodRewardCount == 1, "Reload replayed the arrival");
                if (reloadStep == 2)
                {
                    RequireJourney(progress.InstallCount == 1 && progress.SosNotesRestored == 1, "Reload lost the note");
                    yield break;
                }
            }

            Debug.Log("[P0] SEGMENT transition");
            yield return ActionKey;
            RequireJourney(progress.Stage == BlocksStage.Arrive, "Preschool unavailable");
            foreach (var input in Rest(.25f)) yield return input;
            Debug.Log("[P0] SEGMENT classroom");
            foreach (var input in Rest(1.2f)) yield return input;
            foreach (var input in ForwardTo(AtMissionTarget, 5)) yield return input;
            yield return ActionKey;
            RequireJourney(board != null, "Puzzle unavailable");
            if (reloadScene)
                foreach (var input in RevisitBin()) yield return input;
            Debug.Log("[P0] SEGMENT blocks");
            foreach (var input in Rest(1.2f)) yield return input;
            // First try a mismatch and one hint. Match the remaining outlines independently.
            yield return ActionKey;
            foreach (var input in Rest(.7f)) yield return input;
            yield return ActionKey;
            RequireJourney(board.Mask == 0 && board.HintLevel == 1, "Mismatch did not return the shape");
            foreach (var input in Rest(.7f)) yield return input;
            yield return new Controls { recenter = true };
            float puzzleDeadline = journeySeconds + 25;
            while (board != null)
            {
                RequireJourney(journeySeconds < puzzleDeadline, "Puzzle selection stalled");
                foreach (var input in Rest(.8f)) yield return input;
                yield return !board.ChoosingSlot || board.Focus == board.Selected
                    ? ActionKey : new Controls { movement = Vector2.right };
            }
            RequireJourney(progress.Stage == BlocksStage.Cubby && progress.HelpedShapes == 1, "Shape or assistance state changed");
            CheckSave(BlocksStage.Cubby);
            Debug.Log("[P0] SEGMENT cubby");
            foreach (var input in Rest(1.4f)) yield return input;
            yield return ActionKey;
            foreach (var input in Rest(1.2f)) yield return input;
            RequireJourney(guideOffered, "Missing together prompt");
            yield return ActionKey;
            foreach (var input in Rest(.8f)) yield return input;
            RequireJourney(AtMissionTarget(), "Together did not reach the cubby");
            yield return ActionKey;
            foreach (var input in Rest(1.2f)) yield return input;
            Debug.Log("[P0] SEGMENT transition");
            foreach (var input in Rest(.6f)) yield return input;
            RequireJourney(progress.Stage == BlocksStage.Ramp, "Could not reach playground");
            while (progress.AtSchool)
            {
                var step = progress.Stage;
                Debug.Log("[P0] SEGMENT " + step);
                foreach (var input in Rest(1.4f)) yield return input;
                foreach (var input in ForwardTo(AtMissionTarget, 3.5f)) yield return input;
                if (!AtMissionTarget())
                {
                    yield return ActionKey;
                    foreach (var input in Rest(.8f)) yield return input;
                    yield return ActionKey;
                }
                foreach (var input in Rest(.8f)) yield return input;
                yield return ActionKey;
                RequireJourney(progress.Stage > step, "Action did not advance " + step);
            }
            RequireJourney(progress.CarryingAssembly && progress.Stage == BlocksStage.Install, "No Assembly return");
            Debug.Log("[P0] SEGMENT transition");
            foreach (var input in Rest(1.2f)) yield return input;
            BeginWalk(); // "Walk through home" is a GUI button on the return.
            RequireJourney(walk != null, "Missing two-floor walk");
            foreach (var input in Rest(.8f)) yield return input;
            Debug.Log("[P0] SEGMENT house");
            yield return new Controls { recenter = true };
            foreach (var input in WalkPlan(new Vector2(11.5f, 40), new Vector2(11.7f, 43), new Vector2(18, 50))) yield return input;
            RequireJourney(walk.Room == "Garage", "Garage unreachable");
            foreach (var input in Rest(.7f)) yield return input;
            foreach (var input in WalkPlan(new Vector2(11.7f, 43), new Vector2(11.5f, 40), new Vector2(15.5f, 36))) yield return input;
            yield return ActionKey;
            RequireJourney(walk.Level == 1, "Missed upstairs landing");
            Debug.Log("[P0] SEGMENT upstairs");
            foreach (var input in Rest(.8f)) yield return input;
            foreach (var input in WalkPlan(new Vector2(14, 28), new Vector2(6, 28), new Vector2(14, 28), new Vector2(15.5f, 36))) yield return input;
            yield return ActionKey;
            RequireJourney(walk.Level == 0, "Missed downstairs landing");
            foreach (var input in WalkPlan(new Vector2(14, 28), new Vector2(14, 15), new Vector2(27, 15))) yield return input;
            RequireJourney(walk.OnPorch && progress.CarryingAssembly, "Did not reach porch with the part");
            yield return ActionKey;
            foreach (var input in Rest(.8f)) yield return input;
            Debug.Log("[P0] SEGMENT install");
            foreach (var input in ForwardTo(NearPod, 8)) yield return input;
            yield return ActionKey;
            RequireJourney(progress.InstallCount == 1 && progress.SosNotesRestored == 1, "Installation missing");
            CheckSave(BlocksStage.Complete);
            foreach (var input in Rest(5.5f)) yield return input;

            Debug.Log("[P0] SEGMENT pause");
            yield return new Controls { pause = true };
            yield return new Controls { recenter = true };
            RequireJourney(tour.Active && tour.Count == 15, "Incomplete tour");
            for (int i = 0; i < tour.Count; i++)
            {
                RequireJourney(tour.Index == i, "Skipped tour view");
                Debug.Log("[Phase0Contact] VIEW " + tour.Current.Id);
                foreach (var input in Rest(.8f)) yield return input;
                if (i + 1 < tour.Count) yield return new Controls { reviewStep = 1 };
            }
            yield return new Controls { pause = true };
            yield return new Controls { pause = true };
            RequireJourney(!tour.Active && !progress.Paused && progress.InstallCount == 1, "Tour changed progress");
            Debug.Log("[P0] SEGMENT resumed");
            foreach (var input in Rest(1.5f)) yield return input;
            if (reloadScene)
            {
                reloadStep = 2;
                Debug.Log("[P0] SEGMENT transition");
                SceneManager.LoadScene(gameObject.scene.buildIndex);
                while (true) yield return default;
            }
        }
    }
}
#endif

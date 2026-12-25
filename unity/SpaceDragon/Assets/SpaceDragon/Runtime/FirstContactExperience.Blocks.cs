using UnityEngine;

namespace SpaceDragon.FirstContact
{
    public sealed partial class FirstContactExperience
    {
        private ContactShapeBoard board;
        private ContactBlockPanel blockPanel;
        private bool guideOffered;
        private float missionAge, unstick;
        private Vector3 launchPoint;
        private bool MissionAvailable => progress.MapOnline && home != null;
        private Vector3 MissionTarget => progress.AtSchool ? ContactHome.SchoolTarget(progress.Stage)
            : progress.Stage == BlocksStage.Map ? Desk : podRoot.position;

        private bool AtMissionTarget()
        {
            if (progress.Stage == BlocksStage.Map) return NearDesk;
            if (progress.Stage == BlocksStage.Scan) return true;
            if (!progress.AtSchool) return NearPod();
            var delta = MissionTarget - player.transform.position;
            delta.y = 0;
            return delta.sqrMagnitude <= 1.9f * 1.9f;
        }

        private void RestoreMission()
        {
            if (!MissionAvailable || progress.Stage == BlocksStage.Map) return;
            home.ShowMission(progress, true, true);
            if (progress.AtSchool)
            {
                movement.RestorePosition(ContactHome.SchoolStart(progress.Stage));
                positionRestoreStatus = "School checkpoint";
            }
            FaceMission();
            if (progress.Stage == BlocksStage.Sort && !progress.BlocksPutAway) OpenBoard(false);
            home.TickMission(progress, player.transform, podRoot.position, 0, reducedMotion);
        }

        private void TryMission()
        {
            if (unstick > 0) { unstick = 0; OnMissionAdvanced(); return; }
            if (board != null) { ConfirmBlock(); return; }
            var step = progress.Stage;
            if (step == BlocksStage.Complete)
            {
                if (NearDesk) OpenBoard(true);
                else if (NearPod()) { sound.FirstNote(); projection.Pulse(); }
                else Hint("Visit the Core or replay Space Blocks at the desk.");
                return;
            }
            if (!AtMissionTarget())
            {
                if (guideOffered) GuideTogether();
                else
                {
                    guideOffered = true;
                    movement.FaceObjective(MissionTarget);
                    Hint("Walk forward or press again to go together.");
                }
                return;
            }
            if (step == BlocksStage.Sort) { OpenBoard(false); return; }
            if (!progress.TryMissionAction(step, true)) return;
            if (step == BlocksStage.Cubby && !reducedMotion)
            {
                movement.FaceObjective(ContactHome.SchoolTarget(BlocksStage.Cubby));
                unstick = 1;
                home.Unstick(0);
                sound.Block(2);
                SaveCheckpoint();
                return;
            }
            OnMissionAdvanced();
        }

        private void FaceMission()
        {
            launchPoint = player.transform.position;
            movement.FaceObjective(progress.Stage == BlocksStage.Scan ? ContactHome.SchoolTarget(BlocksStage.Slip) : MissionTarget);
        }

        private void TickLift(Controls input, float seconds)
        {
            // Keep the same collision body. Lyla rides up the ramp and can remain
            // above it until the player chooses to scan. Gravity resumes on landing.
            var apex = MissionTarget + new Vector3(0, 1.89f, 1.09f);
            float t = reducedMotion ? 1 : Mathf.SmoothStep(0, 1, missionAge / .78f);
            player.Move(Vector3.Lerp(launchPoint, apex, t) - player.transform.position);
            movement.UpdateCamera(seconds, reducedMotion);
            if (input.interact) TryInteract();
        }

        private void TickCubby(Controls input, float seconds)
        {
            unstick = input.interact || reducedMotion ? 0 : Mathf.Max(0, unstick - seconds / 1.35f);
            home.Unstick(1 - unstick);
            movement.UpdateCamera(seconds);
            if (unstick == 0) OnMissionAdvanced();
        }

        private void GuideTogether()
        {
            // Deliberate assistance is a move, never a reward. Use safe approach
            // points rather than placing the controller inside a prop or the Core.
            Vector3 at;
            switch (progress.Stage)
            {
                case BlocksStage.Map: at = new Vector3(-4, .1f, 0); break;
                case BlocksStage.Install: at = podRoot.position + new Vector3(-1.74f, .17f, 0); break;
                case BlocksStage.Cubby: at = MissionTarget + new Vector3(0, 0, -1.3f); break;
                case BlocksStage.Ramp:
                case BlocksStage.Scan: at = MissionTarget + new Vector3(0, 0, -.94f); break;
                case BlocksStage.Carry: at = MissionTarget + new Vector3(0, 0, 1.2f); break;
                default: at = MissionTarget + new Vector3(0, 0, -1.4f); break;
            }
            if (progress.AtSchool) at.y = .14f;
            if (!ContactSpawnValidation.TryPlace(player, at))
            {
                Hint("Follow the marker.");
                return;
            }
            movement.FaceObjective(MissionTarget);
            movement.UpdateCamera(0, true);
            guideOffered = false;
            hintTime = 0;
            suppressInputUntilNeutral = true;
        }

        private void OnMissionAdvanced()
        {
            hintTime = missionAge = 0;
            guideOffered = false;
            board = null;
            home.ShowMission(progress, true, false);
            bool cut = false;
            switch (progress.Stage)
            {
                case BlocksStage.Arrive:
                case BlocksStage.Ramp:
                    movement.RestorePosition(ContactHome.SchoolStart(progress.Stage));
                    cut = true;
                    sound.Open();
                    break;
                case BlocksStage.Sort:
                    sound.Scan();
                    OpenBoard(false);
                    break;
                case BlocksStage.Cubby:
                    Hint("Four fit! One symbol is still missing.");
                    break;
                case BlocksStage.Scan:
                    sound.Block(1);
                    break;
                case BlocksStage.Slip:
                case BlocksStage.Carry:
                    sound.Scan();
                    break;
                case BlocksStage.Catch:
                case BlocksStage.Piece:
                    sound.Block(0);
                    break;
                case BlocksStage.Install:
                    movement.RestorePosition(new Vector3(-4, .1f, 0));
                    cut = true;
                    break;
                case BlocksStage.Complete:
                    projection.Pulse();
                    sound.FirstNote();
                    break;
            }
            FaceMission();
            if (cut) movement.UpdateCamera(0, true);
            home.TickMission(progress, player.transform, podRoot.position, 0, reducedMotion);
            suppressInputUntilNeutral = true;
            SaveCheckpoint();
        }

        private void OpenBoard(bool practice)
        {
            movement.Stop();
            // Reaching the bin on foot ends the approach offer, even on a repeat visit.
            guideOffered = false;
            hintTime = 0;
            if (!practice && progress.SetBlocksPutAway(false)) SaveCheckpoint();
            board = new ContactShapeBoard(progress, practice);
            if (blockPanel == null) blockPanel = new ContactBlockPanel();
            blockPanel.Reset();
            selecting = false;
            suppressInputUntilNeutral = true;
        }

        private void CloseBoard()
        {
            if (!board.Practice && progress.SetBlocksPutAway(true)) SaveCheckpoint();
            board = null;
            suppressInputUntilNeutral = true;
            movement.FaceObjective(MissionTarget);
        }

        private void TickBoard(Controls input, float seconds)
        {
            blockPanel.Tick(seconds);
            bool pointed = Mathf.Abs(input.movement.x) > .48f;
            if (pointed && !selecting)
            {
                blockPanel.CancelReturn();
                board.Move(input.movement.x > 0 ? 1 : -1);
            }
            selecting = pointed;
            if (input.recenter) AskForHelp();
            else if (input.interact) ConfirmBlock();
        }

        private void AskForHelp()
        {
            if (board.RequestHelp() && !board.Practice) SaveCheckpoint();
        }

        private void ConfirmBlock()
        {
            int shape = board.HintShape;
            FinishChoice(board.Confirm(), shape);
        }

        private void FinishChoice(FitResult result, int shape)
        {
            if (result == FitResult.Ignored)
            {
                if (board.ChoosingSlot) blockPanel.CancelReturn();
                return;
            }
            if (result == FitResult.Retry) blockPanel.Return(shape);
            else
            {
                sound.Block(shape);
                blockPanel.Sparkle(shape);
            }
            if (result == FitResult.Finished)
            {
                if (board.Practice) { CloseBoard(); Hint("All four fit together!"); }
                else OnMissionAdvanced();
            }
            else if (!board.Practice) SaveCheckpoint();
        }

        private void DrawMissionPause()
        {
            bool narrow = Screen.width < 440;
            if (board != null && new ContactBoardLayout(Screen.width, Screen.height).Compact)
                GUILayout.Label(ContactBlockPanel.ControlGuide);
            if (progress.Stage == BlocksStage.Sort && GUILayout.Button(narrow ? "Adult help   /   Fit all blocks" : "Adult help   /   Fit all remaining blocks together"))
            {
                SetPaused(false);
                if (progress.FinishTogether()) { sound.Block(3); OnMissionAdvanced(); }
            }
            else if (board != null && GUILayout.Button("Put blocks away")) { SetPaused(false); CloseBoard(); }
            else if (progress.BuilderBugsUnlocked && board == null && GUILayout.Button(narrow ? "Play Space Blocks again" : "Archive   /   Play Space Blocks again"))
            {
                SetPaused(false);
                OpenBoard(true);
            }
        }

        private string MissionTitle()
        {
            if (unstick > 0) return "Pop! A robot iguana!";
            if (hintTime > 0) return message;
            switch (progress.Stage)
            {
                case BlocksStage.Map: return "Closest signal   /   Space Blocks";
                case BlocksStage.Arrive: return "Lyla   /   Scan the glowing block bin";
                case BlocksStage.Sort: return "Lyla   /   Pick up the puzzle";
                case BlocksStage.Cubby: return "Luna   /   Unstick the cubby";
                case BlocksStage.Ramp: return "Luna   /   Make a Goo Ramp";
                case BlocksStage.Scan: return "Lyla   /   Sky Scan the slide";
                case BlocksStage.Slip: return "Luna   /   Splat! Make it slip";
                case BlocksStage.Catch: return "Together   /   Catch the robot";
                case BlocksStage.Piece: return "Lyla   /   Scan and lift the symbol";
                case BlocksStage.Carry: return "Carry the module to the gate";
                case BlocksStage.Install: return "Install the module at the Core";
                default: return missionAge < 5 ? "The first note   /   “Lu… na.”" : "Builder Bugs   /   Assembly online";
            }
        }

        private string MissionDetail()
        {
            switch (progress.Stage)
            {
                case BlocksStage.Map: return "The preschool is closest. Visit on Saturday.";
                case BlocksStage.Arrive: return "Saturday   /   The teacher has left the room ready.";
                case BlocksStage.Cubby: return "The door is stuck. Try pink goo.";
                case BlocksStage.Ramp: return "A robot iguana took our piece! Follow the gold marker.";
                case BlocksStage.Scan: return "Slide and Spy   /   The ramp is ready.";
                case BlocksStage.Slip:
                case BlocksStage.Catch: return "Robot iguana   /   Sparks left  " + progress.Sparks;
                case BlocksStage.Piece: return "The robot dropped the missing piece in the sandbox.";
                case BlocksStage.Carry: return "Archive   /   A tiny garden-gnome badge!";
                case BlocksStage.Install: return "Assembly Module   /   Follow the blue light into the yard.";
                case BlocksStage.Complete: return "1 module   /   1 SOS note   /   Next signal   ·   Rooftop Stars";
                default: return "Return to the bin. Your blocks are still in place.";
            }
        }

        private GUIStyle missionHeading, missionCaption;

        private void DrawMission(float width, ContactPanelLayout layout, float contentHeight)
        {
            if (board != null)
            {
                var choice = blockPanel.Draw(board, reducedMotion);
                switch (choice)
                {
                    case ContactBlockPanel.Help: AskForHelp(); break;
                    case ContactBlockPanel.Confirm: ConfirmBlock(); break;
                    case ContactBlockPanel.Close: CloseBoard(); break;
                    default:
                        if (choice >= 0)
                        {
                            var result = board.Choose(choice % 4, choice >= 4, out int block);
                            FinishChoice(result, block);
                        }
                        break;
                }
                return;
            }
            if (missionHeading == null)
            {
                missionHeading = new GUIStyle(titleStyle) { wordWrap = true, padding = new RectOffset() };
                missionCaption = new GUIStyle(captionStyle) { wordWrap = true, padding = new RectOffset() };
            }
            float x = 28, top = layout.Top;
            Color prev = GUI.color;
            GUI.color = new Color(.016f, .048f, .097f, .95f);
            GUI.DrawTexture(new Rect(16, top, width, layout.Height), Texture2D.whiteTexture);
            GUI.color = prev;
            if (layout.Scroll)
            {
                // Keep the action in the initial viewport and let the guide and stats scroll.
                missionScroll = GUI.BeginScrollView(new Rect(16, top, width, layout.Height),
                    missionScroll, new Rect(0, 0, width - 24, contentHeight), false, true);
                top = 0;
                x = 12;
                width -= 24;
            }
            else missionScroll = Vector2.zero;
            width -= 24;
            FitLabel(new Rect(x, top, width, 18), "S P A C E   B L O C K S     /     " +
                (progress.InClassroom ? "CLASSROOM" : progress.AtSchool ? "PLAYGROUND" : "HOME"), missionCaption, 13);
            FitLabel(new Rect(x, top + 18, width, 32), MissionTitle(), missionHeading, 22);
            FitLabel(new Rect(x, top + 50, width, 30), MissionDetail(), missionCaption, 13);
            bool complete = progress.BuilderBugsUnlocked;
            bool reached = AtMissionTarget();
            string archive = width < 300 ? "Play Space Blocks again" : "Archive   /   Play Space Blocks again";
            string action = unstick > 0 ? "Follow the robot" : complete ? (NearPod() ? "Play the first note again" : archive) :
                reached ? (progress.Stage == BlocksStage.Map ? "Visit the preschool" : "Together   /   Action") :
                guideOffered ? "Go together" : "Face the marker";
            if (GUI.Button(new Rect(x, top + 80, width, 29), action))
            {
                if (complete && !NearPod()) OpenBoard(true);
                else TryInteract();
            }
            bool brief = layout.Height < 137 || width < 360;
            string guide = complete
                ? (brief ? "Pause for Archive · Visit the Core" : "Pause for the archive. Visit the Core to hear its song.")
                : reached ? "Space, Enter or Cross   /   Action"
                : (brief ? "Walk · R to face goal · Space for help" : "Walk forward   /   R to face the goal   /   Space for help");
            FitLabel(new Rect(x, top + 109, width, Mathf.Min(28, layout.Height - 109)), guide, missionCaption, 13);
            if (showMetrics) FitLabel(new Rect(x, top + 137, width, 52), metricLabel, missionCaption, 13);
            if (layout.Scroll) GUI.EndScrollView();
        }
    }
}

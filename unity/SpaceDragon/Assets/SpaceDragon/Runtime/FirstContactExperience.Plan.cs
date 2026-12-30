using UnityEngine;

namespace SpaceDragon.FirstContact
{
    public sealed partial class FirstContactExperience
    {
        private ContactPlan planData;
        private ContactPlanWalk walk;
        private bool walkWasPaused, walkWide, lensOrthographic;
        private bool walkUnfocused, walkSuspended;
        private float walkYaw, walkPitch, walkHeading, lensSize;
        private int walkRoom;
        private CameraClearFlags savedClear;
        private Color savedSky;

        private void ReadPlan()
        {
            var file = Resources.Load<TextAsset>("ContactPlan");
            if (file == null) return;
            try
            {
                var data = JsonUtility.FromJson<ContactPlan>(file.text);
                if (data != null && data.Usable()) planData = data;
            }
            catch (System.ArgumentException)
            {
                Debug.LogWarning("Home walk unavailable. The normal house tour is still available.");
            }
        }

        private void BeginWalk(bool fromBedroom = false)
        {
            if (home == null || planData == null || walk != null || tour.Active || benchmarkMode || nativeBenchmarkRun) return;
            walkWasPaused = progress.Paused;
            SetPaused(true);
            pausedEye = gameplayCamera.transform.position;
            pausedAim = gameplayCamera.transform.rotation;
            lensOrthographic = gameplayCamera.orthographic;
            lensSize = gameplayCamera.orthographicSize;
            savedClear = gameplayCamera.clearFlags;
            savedSky = gameplayCamera.backgroundColor;
            gameplayCamera.orthographic = true;
            gameplayCamera.clearFlags = CameraClearFlags.SolidColor;
            gameplayCamera.backgroundColor = new Color(.033f, .072f, .108f);
            walk = new ContactPlanWalk(planData);
            walkWide = false;
            walkYaw = -21;
            walkHeading = 0;
            walkPitch = 58;
            walkRoom = 0;
            home.OpenPlan(planData, fromBedroom);
            home.FramePlan(walk, walkYaw, walkPitch, walkHeading, walkWide);
            suppressInputUntilNeutral = true;
        }

        private void EndWalk(bool resume)
        {
            if (walk == null) return;
            walk = null;
            home?.ClosePlan();
            if (gameplayCamera == null) return;
            gameplayCamera.orthographic = lensOrthographic;
            gameplayCamera.orthographicSize = lensSize;
            gameplayCamera.clearFlags = savedClear;
            gameplayCamera.backgroundColor = savedSky;
            gameplayCamera.transform.SetPositionAndRotation(pausedEye, pausedAim);
            if (resume && !walkWasPaused) SetPaused(false);
            suppressInputUntilNeutral = true;
        }

        private void TickWalk(Controls input, float seconds)
        {
            if (walkUnfocused || walkSuspended) return;
            if (input.pause) { EndWalk(true); return; }
            if (suppressInputUntilNeutral)
            {
                if (input.Neutral) suppressInputUntilNeutral = false;
                // Pointer shortcuts can change floors while a key is still down.
                // Keep framing the current floor without applying held input.
                input = default;
            }
            walkYaw = Mathf.DeltaAngle(0, walkYaw + input.look.x);
            walkPitch = Mathf.Clamp(walkPitch - input.look.y, 43, 82);
            if (input.recenter) walkWide = !walkWide;
            if (input.interact)
            {
                if (walk.OnStairs) { walk.ChangeFloor(); walkRoom = 0; }
                else if (walk.OnPorch && progress.CarryingAssembly) { EndWalk(true); return; }
                else walkWide = !walkWide;
            }
            var heading = Quaternion.Euler(0, walkYaw, 0) * new Vector3(input.movement.x, 0, input.movement.y);
            if (heading.sqrMagnitude > .001f)
            {
                walkHeading = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
                walk.Move(heading.x * 6.9f * seconds, -heading.z * 6.9f * seconds);
            }
            // FromBedroom runs before the gameplay controller and its LateUpdate exist.
            if (movement == null || !movement.SmoothFollow)
                home.FramePlan(walk, walkYaw, walkPitch, walkHeading, walkWide, strideSeconds: seconds);
        }

        private GUIStyle walkTitle, walkGuide;

        private void DrawWalk()
        {
            var layout = new ContactWalkLayout(Screen.height);
            bool narrow = Screen.width < 440;
            float width = Mathf.Min(484, Screen.width - 24);
            float top = layout.Top;
            Color prev = GUI.color;
            GUI.color = new Color(.016f, .048f, .097f, .93f);
            GUI.DrawTexture(new Rect(12, top, width, layout.Height), Texture2D.whiteTexture);
            GUI.color = prev;
            if (walkTitle == null)
            {
                walkTitle = new GUIStyle(titleStyle) { wordWrap = true, padding = new RectOffset() };
                walkGuide = new GUIStyle(captionStyle) { wordWrap = true, padding = new RectOffset() };
            }
            string floor = walk.Level == 0 ? "Ground floor" : "Upstairs";
            string title = floor + (narrow ? " · " : "   /   ") + walk.Room;
            string guide = walk.OnStairs ? "Space or Cross to use the stairs"
                : progress.CarryingAssembly && walk.OnPorch ? (walkWasPaused ? "Space to return to Pause" : "Space to return to the Core")
                : narrow ? "WASD or stick · Turn Q / E or right stick"
                : "WASD or stick to walk    Q / E or right stick to turn";
            float titleHeight = layout.Compact ? 21 : 27;
            float titleTop = top + (layout.Compact ? 0 : 3);
            FitLabel(new Rect(24, titleTop, width - 24, titleHeight), title, walkTitle, layout.Compact || narrow ? 15 : 22);
            FitLabel(new Rect(24, titleTop + titleHeight, width - 24, layout.Compact ? 17 : 21), guide, walkGuide, 13);
            float col = (width - 32) / 3;
            Rect Button(int i, int row) => new Rect(24 + i * (col + 4), layout.ButtonTop + row * layout.RowStep, col, layout.ButtonHeight);
            string view = narrow ? (walkWide ? "Follow · R" : "Wide · R") : (walkWide ? "Follow   /   R" : "Overview   /   R");
            string stairs = narrow ? "Stairs" : "Find the stairs";
            if (walk.OnStairs)
                stairs = walk.Level == 0 ? (narrow ? "Go up" : "Go upstairs") : (narrow ? "Go down" : "Go downstairs");
            if (GUI.Button(Button(0, 0), view)) walkWide = !walkWide;
            if (GUI.Button(Button(1, 0), stairs))
            {
                if (walk.OnStairs) { walk.ChangeFloor(); walkRoom = 0; }
                else walk.VisitStairs();
            }
            if (GUI.Button(Button(2, 0), narrow ? "Entry" : "Front entry")) { walk.Reset(); walkRoom = 0; }
            if (GUI.Button(Button(0, 1), "Next room"))
            {
                walk.VisitRoom(walkRoom);
                walkRoom = (walkRoom + 1) % walk.Current.rooms.Length;
            }
            if (GUI.Button(Button(1, 1), "Porch")) { walk.VisitPorch(); walkRoom = 0; }
            if (GUI.Button(Button(2, 1), narrow ? "Back · Esc" : "Back   /   Esc")) EndWalk(true);
        }
    }
}

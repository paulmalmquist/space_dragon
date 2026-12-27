using UnityEngine;

namespace SpaceDragon.FirstContact
{
    // Proposed Saturday visit. Both fictional sets are built lazily, away from the
    // original house. The scene, avatar, controller and camera remain the same.
    internal sealed partial class ContactHome
    {
        private static readonly Vector3 School = new Vector3(80, 0, 0);
        private static readonly Vector3 Bin = new Vector3(0, .55f, 1.4f);
        private static readonly Vector3 Cubby = new Vector3(3.2f, .85f, 3.85f);
        private static readonly Vector3 Takeoff = new Vector3(-1.8f, .06f, -.5f);
        private static readonly Vector3 Slide = new Vector3(1.2f, .35f, 1.9f);
        private static readonly Vector3 Sand = new Vector3(3.6f, .2f, -1.6f);
        private static readonly Vector3 Gate = new Vector3(0, .1f, -4.7f);
        private GameObject classroom, playground, goo, puddle, robot, module, bugs, beacon;
        private GameObject cubbyDoor;
        private float actionTime;

        public static Vector3 SchoolTarget(BlocksStage stage)
        {
            switch (stage)
            {
                case BlocksStage.Cubby: return School + Cubby;
                case BlocksStage.Ramp:
                case BlocksStage.Scan: return School + Takeoff;
                case BlocksStage.Slip: return School + Slide;
                case BlocksStage.Catch:
                case BlocksStage.Piece: return School + Sand;
                case BlocksStage.Carry: return School + Gate;
                default: return School + Bin;
            }
        }

        public static Vector3 SchoolStart(BlocksStage stage)
        {
            // Resume by the relevant action, always on an unobstructed patch of floor.
            switch (stage)
            {
                case BlocksStage.Sort:
                case BlocksStage.Cubby: return School + new Vector3(.25f, .08f, 0);
                case BlocksStage.Scan:
                case BlocksStage.Slip: return School + new Vector3(-1.8f, .08f, -1.2f);
                case BlocksStage.Catch:
                case BlocksStage.Piece:
                case BlocksStage.Carry: return School + new Vector3(2.5f, .08f, -.8f);
                default: return School + new Vector3(0, .08f, -3.2f);
            }
        }

        private static void Barrier(GameObject root, float x, float y, float z, float width, float height, float depth)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(x, y, z);
            box.size = new Vector3(width, height, depth);
        }

        private GameObject FinishSchool(Batch set, string label, bool inside)
        {
            set.Box(inside ? Paint.Walnut : Paint.Leaf, 0, -.1f, 0, 12.4f, .2f, 10.4f);
            foreach (var side in Sides)
            {
                if (inside)
                {
                    set.Box(Paint.Plaster, 6.1f * side, 1.8f, 0, .2f, 3.6f, 10.4f);
                    set.Box(Paint.Plaster, 0, 1.8f, 5.1f * side, 12, 3.6f, .2f);
                    set.Box(Paint.Blue, 6 * side, .45f, 0, .1f, .9f, 10);
                    set.Box(Paint.Blue, 0, .45f, 5 * side, 12, .9f, .1f);
                }
                else
                {
                    for (int i = -15; i <= 15; i++)
                    {
                        set.Box(Paint.Turquoise, 6 * side, .68f, i * .33f, .1f, 1.36f, .3f);
                        set.Box(Paint.Turquoise, i * .4f, .68f, 5 * side, .37f, 1.36f, .1f);
                    }
                    set.Palm(side * 6.9f, 4, 5, 20, 6);
                    set.Palm(side * 7, -4, 4, 75, 5);
                }
            }
            var root = set.Finish(this, label);
            root.transform.position = School;
            Barrier(root, 0, -.1f, 0, 12.4f, .2f, 10.4f);
            foreach (var side in Sides)
            {
                Barrier(root, side * 6.1f, 1.8f, 0, .2f, 3.6f, 10.4f);
                Barrier(root, 0, 1.8f, side * 5.1f, 12, 3.6f, .2f);
            }
            var fixture = new GameObject("Soft fill");
            fixture.transform.SetParent(root.transform, false);
            fixture.transform.localPosition = new Vector3(0, 3.2f, -.5f);
            var lamp = fixture.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 11;
            lamp.intensity = 2.9f;
            lamp.color = inside ? new Color(1, .86f, .72f) : new Color(.8f, .92f, 1);
            lamp.shadows = LightShadows.None;
            return root;
        }

        private void BuildClassroom()
        {
            var room = new Batch();
            room.Round(Paint.Rose, new Vector3(0, .008f, .5f), 2.6f, 2.6f, .018f, 40);
            room.Round(Paint.Linen, new Vector3(0, .021f, .5f), 2.35f, 2.35f, .012f, 40);
            room.Round(Paint.Pool, new Vector3(0, .03f, .5f), 2.22f, 2.22f, .01f, 40);
            room.Box(Paint.Gold, 0, .34f, Bin.z, 1.54f, .62f, .98f);
            room.Box(Paint.Sky, 0, .65f, Bin.z, 1.62f, .1f, 1.04f);
            var colors = new[] { Paint.Pool, Paint.Orange, Paint.Rose, Paint.Ivory };
            for (int i = 0; i < 8; i++)
            {
                room.Box(colors[i % 4], -.57f + i % 4 * .37f, .8f, Bin.z - .19f + i / 4 * .4f, .29f, .32f, .29f, i * 11, 17);
                float x = 1.2f + i % 4;
                float y = .48f + i / 4 * .86f;
                room.Box(Paint.Walnut, x, y, 4.44f, 1, .86f, .88f);
                if (i == 6) continue;
                room.Box(colors[(i + i / 4) % 4], x, y, 3.96f, .91f, .77f, .12f);
                room.Box(Paint.Ivory, x, y + .21f, 3.88f, .27f, .065f, .06f);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = -2.6f + 2.4f * i;
                room.Box(Paint.Walnut, -4.5f, .64f, z, 1.6f, .1f, 1.3f);
                room.Box(Paint.Terracotta, -4.5f, .3f, z, .5f, .6f, .6f);
                room.Box(colors[i], -3.48f, .36f, z, .55f, .09f, .55f);
                room.Box(colors[i], -3.21f, .6f, z, .08f, .53f, .55f);
                foreach (int side in Sides)
                    room.Box(Paint.Steel, -3.48f, .16f, z + side * .2f, .43f, .33f, .07f);
                room.Box(Paint.Ivory, -4.4f, .72f, z, .54f, .06f, .4f, 0, 15);
                room.Box(Paint.Sky, -3.7f + i * 1.42f, 2.1f, 4.92f, 1.36f, 2, .1f);
            }
            classroom = FinishSchool(room, "Blocks.ReadingRug", true);
            var door = new Batch();
            door.Box(Paint.Rose, .455f, 0, 0, .91f, .77f, .12f);
            door.Box(Paint.Ivory, .69f, .12f, -.08f, .27f, .065f, .06f);
            cubbyDoor = door.Finish(this, "Luna.StuckDoor");
            cubbyDoor.transform.SetParent(classroom.transform, false);
            cubbyDoor.transform.localPosition = new Vector3(2.745f, 1.34f, 3.96f);
            Barrier(classroom, 0, .43f, Bin.z, 1.61f, .85f, 1);
            Barrier(classroom, 2.7f, .9f, 4.42f, 4, 1.8f, 1);
            for (int i = 0; i < 3; i++) Barrier(classroom, -4.25f, .38f, -2.6f + 2.4f * i, 2.14f, .76f, 1.3f);
        }

        private void BuildPlayground()
        {
            var yard = new Batch();
            const float top = 1.67f;
            yard.Box(Paint.Gold, -1.8f, top, 2, 1.94f, .14f, 1.8f);
            yard.Round(Paint.Orange, new Vector3(-1.8f, 3.6f, 2), 1.59f, .12f, .81f, 6);
            foreach (int side in Sides)
            {
                foreach (int end in Sides)
                    yard.Box(Paint.Steel, -1.8f + side * .8f, 1.62f, 2 + end * .76f, .12f, 3.24f, .12f);
                yard.Box(Paint.Walnut, Sand.x + 1.43f * side, .07f, Sand.z, .12f, .14f, 2.42f);
                yard.Box(Paint.Walnut, Sand.x, .07f, Sand.z + side * 1.15f, 2.8f, .14f, .12f);
                yard.Box(Paint.Gold, .95f * side, 1, -4.86f, .15f, 2, .15f);
                yard.Box(Paint.Ivory, .95f * side, 2, -4.86f, .28f, .2f, .28f);
            }
            yard.Box(Paint.Sand, Sand.x, .043f, Sand.z, 2.8f, .086f, 2.3f);
            yard.Box(Paint.Orange, 0, .65f, -4.9f, 1.83f, 1.3f, .16f);
            yard.Box(Paint.Gold, 0, 1.57f, -4.93f, 1.9f, .13f, .15f);
            yard.Box(Paint.Pool, .18f, .98f, Slide.z, 2.8f, .15f, 1.1f, -35);
            foreach (int side in Sides)
                yard.Box(Paint.Sky, .18f, 1.14f, Slide.z + .5f * side, 2.8f, .27f, .12f, -35);
            playground = FinishSchool(yard, "Blocks.Playground", false);
            Barrier(playground, -1.8f, 1.5f, 2, 1.9f, 3, 1.8f);
            Barrier(playground, .12f, .85f, Slide.z, 2.18f, 1.7f, 1.1f);
            var ramp = new Batch();
            for (int i = 0; i < 12; i++)
                ramp.Box(Paint.Rose, -1.8f, .1f + i * .14f, -.2f + i * .13f, 1.32f, .18f, .19f);
            goo = ramp.Finish(this, "Luna.GooRamp");
            goo.transform.position = School;
            var slick = new Batch();
            slick.Round(Paint.Rose, new Vector3(0, 0, 0), .98f, .98f, .03f);
            puddle = slick.Finish(this, "Luna.Splat");
            puddle.transform.position = School + Sand - Vector3.up * .09f;

        }

        private void BuildIguana()
        {
            var bot = new Batch();
            bot.Cushion(Paint.Turquoise, Vector3.zero, new Vector3(.39f, .22f, .22f));
            bot.Cushion(Paint.Steel, new Vector3(.34f, .08f, 0), new Vector3(.2f, .18f, .24f));
            bot.Beam(Paint.Ink, new Vector3(-.33f, 0, 0), new Vector3(-.85f, -.11f, .09f), .11f);
            for (int i = 0; i < 4; i++)
                bot.Round(Paint.Gold, new Vector3(-.34f + i * .16f, .24f, 0), .09f, .01f, .23f, 5);
            foreach (int side in Sides)
            {
                bot.Box(Paint.Sky, .4f, .11f, .245f * side, .15f, .09f, .04f);
                foreach (int end in Sides)
                    bot.Beam(Paint.Steel, new Vector3(.2f * end, -.04f, .13f * side),
                        new Vector3(.24f * end, -.23f, .35f * side), .1f);
            }
            robot = bot.Finish(this, "Blocks.ClockworkIguana");
        }

        private void BuildAssembly()
        {
            var part = new Batch();
            part.Box(Paint.Ink, 0, 0, 0, .41f, .41f, .41f, 45);
            foreach (int side in Sides)
            {
                part.Box(Paint.Gold, 0, 0, .216f * side, .34f, .34f, .04f, 45);
                part.Box(Paint.Sky, 0, 0, .243f * side, .21f, .21f, .035f, 45);
                part.Box(Paint.Sky, .237f * side, 0, 0, .054f, .15f, .15f);
            }
            module = part.Finish(this, "component_assembly");
            var helpers = new Batch();
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .39f;
                helpers.Round(Paint.Gold, new Vector3(x, 0, 0), .12f, .064f, .12f, 8);
                helpers.Box(Paint.Pool, x, .08f, 0, .11f, .09f, .11f);
                foreach (var side in Sides)
                    helpers.Box(Paint.Steel, x, -.06f, .08f * side, .26f, .025f, .06f, side * 12);
            }
            bugs = helpers.Finish(this, "Builder Bugs");
        }

        public void Unstick(float fraction)
        {
            // The stage has committed. This short handoff can be skipped, paused
            // or interrupted without repeating a pickup or locking the door again.
            if (robot == null) BuildIguana();
            if (module == null) { BuildAssembly(); bugs.SetActive(false); }
            cubbyDoor.transform.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 105, fraction * 3), 0);
            var path = Mathf.SmoothStep(0, 1, (fraction - .17f) / .83f);
            robot.transform.position = School + new Vector3(2.8f + path * 3.6f, 1.34f + .36f * Mathf.Sin(path * Mathf.PI), 3.45f);
            module.transform.position = robot.transform.position + Vector3.right * .6f;
            module.transform.localScale = Vector3.one * .65f;
        }

        public void ShowMission(FirstContactProgress state, bool visible, bool resume)
        {
            if (visible && state.AtSchool && beacon == null)
            {
                var arrow = new Batch();
                foreach (int sign in Sides)
                    arrow.Box(Paint.Gold, sign * .14f, 0, 0, .44f, .11f, .12f, sign * 40);
                beacon = arrow.Finish(this, "Blocks.Next");
                var beaconLight = beacon.AddComponent<Light>();
                beaconLight.type = LightType.Point;
                beaconLight.color = new Color(.54f, .93f, 1);
                beaconLight.range = 3.7f;
                beaconLight.intensity = 2.4f;
            }
            var step = state.Stage;
            if (visible && state.InClassroom && classroom == null) BuildClassroom();
            if (visible && state.AtSchool && !state.InClassroom && playground == null) BuildPlayground();
            if (visible && step >= BlocksStage.Slip && module == null) BuildAssembly();
            if (visible && step >= BlocksStage.Slip && step <= BlocksStage.Piece && robot == null) BuildIguana();
            if (module != null) module.transform.localScale = Vector3.one;
            actionTime = resume ? 2 : 0;
            classroom?.SetActive(visible && state.InClassroom);
            playground?.SetActive(visible && state.AtSchool && !state.InClassroom);
            goo?.SetActive(visible && step >= BlocksStage.Scan && state.AtSchool);
            puddle?.SetActive(visible && step >= BlocksStage.Catch && state.AtSchool);
            robot?.SetActive(visible && step >= BlocksStage.Slip && step <= BlocksStage.Piece);
            module?.SetActive(visible && step >= BlocksStage.Slip);
            bugs?.SetActive(visible && state.BuilderBugsUnlocked);
            beacon?.SetActive(visible && state.AtSchool);
        }

        public void TickMission(FirstContactProgress state, Transform actor, Vector3 pod, float dt, bool lessMotion)
        {
            actionTime += dt;
            float age = lessMotion ? 2 : actionTime;
            float sway = lessMotion ? 0 : Mathf.Sin(age * 3.2f);
            var step = state.Stage;
            if (state.AtSchool)
            {
                var target = SchoolTarget(step == BlocksStage.Scan ? BlocksStage.Slip : step);
                if (step == BlocksStage.Cubby && !lessMotion)
                    cubbyDoor.transform.localRotation = Quaternion.Euler(0, 3 * Mathf.Abs(Mathf.Sin(age * 13)), 0);
                beacon.transform.position = target + Vector3.up * (1.35f + sway * .09f);
                beacon.transform.rotation = Quaternion.Euler(0, viewer.transform.eulerAngles.y, 0);
            }
            if (step < BlocksStage.Slip) return;
            if (step <= BlocksStage.Piece)
            {
                float t = Mathf.SmoothStep(0, 1, age / .87f);
                var at = step == BlocksStage.Slip ? Vector3.Lerp(new Vector3(-.85f, 1.99f, 1.9f), Slide + Vector3.up * .18f, t)
                    : step == BlocksStage.Catch ? Vector3.Lerp(Slide + Vector3.up * .18f, Sand + Vector3.up * .15f, t)
                    : Sand + Vector3.up * .15f + new Vector3(2.8f, 0, 2) * t;
                robot.transform.position = School + at;
                robot.transform.rotation = Quaternion.Euler(0, step == BlocksStage.Catch ? 360 * t : 0, 0);
                if (step == BlocksStage.Piece && t >= 1 && robot.activeSelf) robot.SetActive(false);
            }
            var center = state.CarryingAssembly ? actor.position + actor.right * .77f + Vector3.up * 1.08f
                : step == BlocksStage.Complete ? pod + Vector3.up * 1.64f
                : step == BlocksStage.Piece ? School + Sand + Vector3.up * .52f
                : robot.transform.position + robot.transform.right * .57f + Vector3.up * .14f;
            module.transform.position = center + Vector3.up * (.056f * sway);
            module.transform.rotation = Quaternion.Euler(0, lessMotion ? 45 : age * 52, 0);
            if (state.BuilderBugsUnlocked)
                bugs.transform.position = pod + new Vector3(.17f * sway, .25f, -1.06f);
        }
    }
}

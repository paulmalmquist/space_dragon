using System.Collections;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryNight
    {
        // Isolated review from the chaise. Keep the head planted, with only the
        // few centimetres of parallax that come from turning at the neck.
        internal IEnumerator SeatedReview()
        {
            // Arrange(1) has already set the room and the undamaged yard.
            Bars(false);
            Banner(null);
            foreach (var person in cast.all) person.root.gameObject.SetActive(false);
            foreach (var block in cubes) block.gameObject.SetActive(false);
            screenPane.enabled = false;
            screenPower = 0;
            voice.Hold("amb_room", .53f, .6f);
            voice.Hold("amb_night", .26f, 1.2f);
            cover = 1;
            Fade(0, .48f);
            var pivot = new Vector3(-4.09f, 1.22f, 2.01f);
            float start = (float)clock;
            Cut(() =>
            {
                float t = (float)clock - start;
                float Sweep(float a, float b)
                {
                    float u = Mathf.InverseLerp(a, b, t);
                    return u * u * u * (10 + u * (6 * u - 15));
                }
                float left = Sweep(1.3f, 4.8f), right = Sweep(5.3f, 11.8f), settle = Sweep(12.3f, 17.4f);
                float yaw = 26 - 28 * left + 60 * right - 28 * settle;
                float pitch = 4 + 2 * left + 5 * right - 8 * settle;
                var facing = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                var forward = Quaternion.AngleAxis(pitch, Vector3.Cross(Vector3.up, facing)) * facing;
                var eye = pivot + facing * .105f + Vector3.up * (.004f * Mathf.Sin(t * 1.64f));
                return new View(eye, eye + forward * 3.8f, 56);
            }, .045f);
            yield return Wait(18.35f);
            voice.Hush(.75f);
            yield return Fading(1, .72f);
        }
    }
}

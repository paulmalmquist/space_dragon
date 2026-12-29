using SpaceDragon.Traversal;
using UnityEngine;

namespace SpaceDragon.Playground
{
    /// <summary>
    /// Reads the proxy's feet and the pose of nearby props. No input,
    /// gameplay, rewards or save access. The scene can pause this behaviour.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PersonFollower : MonoBehaviour
    {
        [SerializeField] private PersonAvatar avatar;
        [SerializeField] private Transform target;
        [Tooltip("Height of the target's origin above its feet.")]
        [SerializeField] private float feetOffset;
        [SerializeField] private Renderer proxy;
        [SerializeField] private Transform screen, pod, lid;
        [SerializeField] private Quaternion closedLid;

        private Vector3 last;
        private bool started, wasOpen, contactMotion;
        private float greeting;

        public void Configure(PersonAvatar person, Transform follow, float originAboveFeet)
        {
            avatar = person; target = follow; feetOffset = originAboveFeet;
        }

        public void ConfigureContact(Renderer fallback, Transform display, Transform arrival, Transform hinge)
        {
            proxy = fallback; screen = display; pod = arrival; lid = hinge;
            closedLid = lid == null ? Quaternion.identity : lid.localRotation;
        }

        private void Awake()
        {
            // Only the generated First Contact follower owns a capsule proxy.
            // The optional follower on an arbitrary selected object stays generic.
            if (proxy != null && avatar != null) avatar.UseLuke();
        }

        private void OnEnable()
        {
            contactMotion = proxy != null && System.Environment.GetEnvironmentVariable("SD_HOUSE_MOTION") == "1";
            // A pause disables the follower. Preserve the planted shoe and
            // blend state on resume, with the normal snap for large restores.
            if (!contactMotion) started = false;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (avatar == null || !avatar.Bound)
            {
                if (proxy != null)
                {
                    proxy.enabled = true;
                    gameObject.SetActive(false);
                }
                return;
            }

            // First Contact caps simulation delta at 50 ms. Use the same
            // interval for strides on slow frames, and snap on a restore.
            float seconds = Mathf.Min(contactMotion ? Time.unscaledDeltaTime : Time.deltaTime, 0.05f);
            Vector3 feet = target.position - Vector3.up * feetOffset;
            bool snap = !started || (feet - last).sqrMagnitude > 1;
            Vector3 velocity = !snap && seconds > 1e-5f ? (feet - last) / seconds : Vector3.zero;
            last = feet;
            var frame = new PersonFrame
            {
                position = feet, yaw = target.eulerAngles.y * Mathf.Deg2Rad, mode = HeroMode.Ground,
                velocity = new Vector3(velocity.x, 0, velocity.z),
                contactMotion = contactMotion,
            };

            // Observe the actual hinge, including the imported open clip.
            // Restoring an already-open lid never replays the greeting.
            bool open = lid != null && Quaternion.Angle(closedLid, lid.localRotation) > 1;
            if (snap) greeting = 0;
            else if (open && !wasOpen)
            {
                greeting = 1;
                avatar.Celebrate();
            }
            wasOpen = open;
            if (pod != null && feet.x > 0 && (feet - pod.position).sqrMagnitude < 18)
            {
                frame.hasFocus = true;
                frame.interaction = Mathf.Sin(greeting * Mathf.PI);
                frame.focus = pod.position + Vector3.up * (open ? Mathf.Lerp(2.85f, 1.35f, Mathf.Clamp01(greeting * 3)) : 1.35f);
            }
            else if (screen != null && feet.x < -1 && (feet - screen.position).sqrMagnitude < 14)
            {
                frame.hasFocus = true;
                frame.focus = screen.position;
            }
            greeting = Mathf.Max(0, greeting - seconds);
            avatar.Present(frame, seconds, snap);
            started = true;
        }
    }
}

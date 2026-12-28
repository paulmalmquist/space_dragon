using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Distant scenery keeps a fixed apparent altitude in this unrestricted combat lab.
    /// Translation follows the camera; rotation never does. This is not a traversable planet.
    /// No gameplay transforms, velocity, collision or save state are changed.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class NearOrbitBackdrop : MonoBehaviour
    {
        // Directly below: yawing through any heading retains the same broad horizon.
        // 800 m above the opaque deck / 592 m above the visual atmosphere shell.
        public Vector3 CameraOffset = new Vector3(0, -26800, 0);
        Transform view;
        Quaternion start;
        bool travels;

        /// <summary>The ground slides by below as the ship flies. Off, it hangs still at any speed.</summary>
        public bool Travels
        {
            get => travels;
            set
            {
                if (value == travels) return;
                if (value) start = transform.rotation; else transform.rotation = start;
                travels = value;
            }
        }

        void LateUpdate()
        {
            if (view == null && Camera.main != null) view = Camera.main.transform;
            if (view == null) return;
            transform.position = view.position + CameraOffset;
            if (travels) transform.rotation = EarthSky.Passing(view.position, transform.lossyScale.x * .5f) * start;
        }
    }
}

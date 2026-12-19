using SpaceDragon.Traversal;
using UnityEngine;

namespace SpaceDragon.Playground
{
    /// <summary>Ambient transit and the rooftop transmitter run on the playable scene's pause-aware clock.</summary>
    public sealed class RelayRunDistrict : MonoBehaviour
    {
        [SerializeField] private Transform[] trains;
        [SerializeField] private GameObject transmission;

        [SerializeField] private Transform dragon;
        [SerializeField] private GameObject[] rings;
        public RelayReturnFlight Flight { get; private set; }
        public int Best { get; private set; } = -1;
        public bool Aboard => Flight != null;

        public void Configure(Transform[] carriages, GameObject beacon, Transform ship, GameObject[] gates)
        {
            trains = carriages;
            transmission = beacon;
            dragon = ship;
            rings = gates;
        }

        public void Restore(int score)
        {
            Best = score;
            Flight = score < 0 ? null : RelayReturnFlight.Completed(score);
            ShowRoute();
        }

        // Frame the hero on the roof and the waiting ship in the same shot before boarding.
        public void ShowRendezvous(float seconds, float clock, Camera camera, SparkSpot receiver)
        {
            var position = new Vector3((float)RelayRunData.LaunchX, (float)RelayRunData.LaunchY + 0.12f * Mathf.Sin(clock * 1.6f), (float)RelayRunData.LaunchZ);
            dragon.gameObject.SetActive(true);
            dragon.SetPositionAndRotation(position, Quaternion.identity);
            Vector3 target = Vector3.Lerp(position, new Vector3((float)receiver.x, (float)receiver.y + 1, (float)receiver.z), 0.68f);
            var vantage = new Vector3((float)receiver.x - 4, (float)receiver.y + 2.9f, (float)receiver.z + 4.5f);
            camera.transform.position = Vector3.Lerp(camera.transform.position, vantage, 1 - Mathf.Exp(-2.5f * seconds));
            camera.transform.rotation = Quaternion.Slerp(camera.transform.rotation, Quaternion.LookRotation(target - camera.transform.position), 1 - Mathf.Exp(-3 * seconds));
        }

        public void Board()
        {
            Flight = new RelayReturnFlight();
            ShowRoute();
        }

        void ShowRoute()
        {
            dragon.gameObject.SetActive(Aboard);
            for (int i = 0; i < rings.Length; i++) rings[i].SetActive(Aboard && !Flight.Finished && i >= Flight.Passed);
        }

        public void Fly(float seconds, Vector2 input, bool boost, Camera camera)
        {
            if (!Aboard) return;
            int passed = Flight.Passed;
            Flight.Advance(seconds, input.x, input.y, boost);
            if (Flight.Passed != passed) ShowRoute();
            if (Flight.Finished) Best = Mathf.Max(Best, Flight.Hits);
            var position = new Vector3((float)Flight.X, (float)Flight.Y, (float)Flight.Z);
            dragon.SetPositionAndRotation(position, Quaternion.Euler((float)Flight.Vy * 2, 0, -(float)Flight.Vx * 2.3f));
            var target = position + new Vector3(0, 0.15f, -3.5f);
            var chase = position + new Vector3(0, 1.5f, 5.6f);
            camera.transform.position = seconds <= 0 ? chase : Vector3.Lerp(camera.transform.position, chase, 1 - Mathf.Exp(-7 * seconds));
            var heading = Quaternion.LookRotation(target - camera.transform.position);
            camera.transform.rotation = seconds <= 0 ? heading : Quaternion.Slerp(camera.transform.rotation, heading, 1 - Mathf.Exp(-9 * seconds));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, 61 + (float)Flight.Speed * 0.48f, 1 - Mathf.Exp(-4 * seconds));
        }

        public void Present(float seconds, bool received)
        {
            for (int i = 0; i < trains.Length; i++)
            {
                Transform train = trains[i];
                var position = train.localPosition;
                float offset = Mathf.Repeat(seconds * 5.3f + 25 + i * 29, 112) - 56;
                position.x = i % 2 == 0 ? offset : -offset;
                train.localPosition = position;
            }
            if (transmission.activeSelf != received) transmission.SetActive(received);
        }
    }
}

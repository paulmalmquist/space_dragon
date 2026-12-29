using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // This is a reading of actual work, not an independent timer. Releasing
    // work freezes the piston and the fill at the same point in the stroke.
    public readonly struct GooPressure
    {
        public readonly float Stroke, Fill, Swell, Grip;
        public readonly int Pumps;

        public GooPressure(float work)
        {
            float p = Mathf.Clamp01(work);
            float a = BoardingState.Ramp(.10f, .23f, p);
            float b = BoardingState.Ramp(.33f, .46f, p);
            float c = BoardingState.Ramp(.56f, .69f, p);
            Stroke = a - BoardingState.Ramp(.23f, .33f, p)
                + b - BoardingState.Ramp(.46f, .56f, p)
                + c - BoardingState.Ramp(.69f, .80f, p);
            Fill = (a + b + c) / 3;
            Pumps = p >= .63f ? 3 : p >= .40f ? 2 : p >= .17f ? 1 : 0;
            Swell = BoardingState.Ramp(.67f, .985f, p);
            Grip = BoardingState.Ramp(.025f, .172f, p) * (1 - BoardingState.Ramp(.89f, 1, p));
        }
    }
}

namespace SpaceDragon.FirstContact
{
    /// <summary>One frame of device input. Check for release before mixing axes or scaling look by time.</summary>
    public struct ContactMotion
    {
        public float Side { get; private set; }
        public float Forward { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool Held { get; private set; }

        private int Axis(bool positive, bool negative)
        {
            Held |= positive || negative;
            return (positive ? 1 : 0) - (negative ? 1 : 0);
        }

        public void AddKeys(bool right, bool left, bool forward, bool back, bool turnRight, bool turnLeft, float seconds)
        {
            Side += Axis(right, left);
            Forward += Axis(forward, back);
            Yaw += Axis(turnRight, turnLeft) * 90 * seconds;
        }

        public void AddSticks(float x, float y, float lookX, float lookY, float seconds)
        {
            // ReadValue already applies the device processors. Keep the existing
            // movement tolerance and apply it to the unscaled look stick as well.
            // A stick that counts as released must not move the player or camera.
            if (x * x + y * y >= .01f)
            {
                Held = true;
                Side += x;
                Forward += y;
            }
            if (lookX * lookX + lookY * lookY >= .01f)
            {
                Held = true;
                Yaw += lookX * (100 * seconds);
                Pitch += lookY * (100 * seconds);
            }
        }
    }
}

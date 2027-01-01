using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// Something that trembles keeps turning back: here, eight times or more within half a second, by a millimetre or more each time for a
    /// grown-up's size. A hand that waves turns back three or four times in half a second, and one that hangs free hardly ever. What flips on every
    /// frame is a mistake in how it's followed, too small for any limit on jumps, and easy to see up close.
    /// </summary>
    internal sealed class Trembles
    {
        public const int Many = 8; private const float Least = .001f; private const double Span = .5;

        private Vector3 far; private readonly int[] going = new int[3]; private bool begun;
        private readonly Queue<double>[] turns = { new Queue<double>(), new Queue<double>(), new Queue<double>() };

        /// <summary>A cut, or somebody who sets off. What came before doesn't count.</summary>
        public void Forget() { begun = false; for (int a = 0; a < 3; a++) { going[a] = 0; turns[a].Clear(); } }

        /// <returns>How often it turned back in the last half second, along the axis where it did so most.</returns>
        public int Watch(Vector3 place, double at, float size)
        {
            if (!begun) { begun = true; far = place; return 0; }
            int most = 0;
            for (int a = 0; a < 3; a++)
            {
                float by = place[a] - far[a];
                if (going[a] == 0) { if (Mathf.Abs(by) >= Least * size) { going[a] = by > 0 ? 1 : -1; far[a] = place[a]; } }
                else if (by * going[a] > 0) far[a] = place[a];
                else if (Mathf.Abs(by) >= Least * size) { turns[a].Enqueue(at); going[a] = -going[a]; far[a] = place[a]; }
                while (turns[a].Count > 0 && turns[a].Peek() <= at - Span) turns[a].Dequeue();
                most = System.Math.Max(most, turns[a].Count);
            }
            return most;
        }
    }
}

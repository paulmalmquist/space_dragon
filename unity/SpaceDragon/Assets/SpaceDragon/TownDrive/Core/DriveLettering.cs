using System;
using System.Collections.Generic;

namespace SpaceDragon.TownDrive
{
    /// <summary>
    /// The store signs' letters are strokes on a small grid, two digits a point: "0060 3038" is a T. Where a real letter
    /// bends, these cut the corner. This bends them, as the metal of a real sign letter is bent.
    /// </summary>
    public static class DriveLettering
    {
        /// <summary>Straight pieces in each quarter turn.</summary>
        public const int Pieces = 6;

        /// <summary>One stroke's points, x and y in turn. A closed stroke ends on the point it starts from.</summary>
        public static double[] Points(string stroke, bool bent)
        {
            if (stroke == null || stroke.Length < 4 || stroke.Length % 2 != 0) throw new ArgumentException("A stroke needs two points or more.", nameof(stroke));
            int count = stroke.Length / 2;
            double X(int i) => stroke[2 * i] - '0';
            double Y(int i) => stroke[2 * i + 1] - '0';
            bool closed = X(0) == X(count - 1) && Y(0) == Y(count - 1);
            var found = new List<double>();
            for (int i = 0; i < count; i++)
            {
                found.Add(X(i)); found.Add(Y(i));
                if (!bent || i == count - 1) continue;
                int before = i > 0 ? i - 1 : closed ? count - 2 : -1, after = i + 2 < count ? i + 2 : closed ? 1 : -1;
                if (before < 0 || after < 0) continue;
                double inX = Math.Sign(X(i) - X(before)), inY = Math.Sign(Y(i) - Y(before));
                double outX = Math.Sign(X(after) - X(i + 1)), outY = Math.Sign(Y(after) - Y(i + 1));
                double cutX = X(i + 1) - X(i), cutY = Y(i + 1) - Y(i);
                // A cut corner comes in along one side of the grid and leaves along the other, without turning back.
                bool corner = inX * inY == 0 && outX * outY == 0 && inX * outX + inY * outY == 0
                    && (inX + outX) * cutX > 0 && (inY + outY) * cutY > 0;
                if (!corner) continue;
                double middleX = X(i) + Math.Abs(outX) * cutX, middleY = Y(i) + Math.Abs(outY) * cutY;
                for (int k = 1; k < Pieces; k++)
                {
                    double turn = Math.PI / 2 * k / Pieces, c = Math.Cos(turn), s = Math.Sin(turn);
                    found.Add(middleX + c * (X(i) - middleX) + s * (X(i + 1) - middleX));
                    found.Add(middleY + c * (Y(i) - middleY) + s * (Y(i + 1) - middleY));
                }
            }
            return found.ToArray();
        }
    }
}

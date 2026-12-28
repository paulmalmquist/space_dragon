using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace SpaceDragon.TownDrive.Tests
{
    /// <summary>The letters on the store signs, read from the sign's own code so the two can't drift apart.</summary>
    public sealed class TownDriveLetteringTests
    {
        private const string Storefront = "unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveStorefront.cs";

        private static Dictionary<char, string[]> Letters()
        {
            var at = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (at != null && !File.Exists(Path.Combine(at.FullName, Storefront))) at = at.Parent;
            Assert.That(at, Is.Not.Null, "the sign's code");
            return Regex.Matches(File.ReadAllText(Path.Combine(at.FullName, Storefront)), "case '([A-Z])': return \"([0-9 ]+)\";").Cast<Match>()
                .ToDictionary(m => m.Groups[1].Value[0], m => m.Groups[2].Value.Split(' '));
        }

        private static double Sharpest(double[] p)
        {
            int n = p.Length / 2; bool closed = p[0] == p[2 * n - 2] && p[1] == p[2 * n - 1]; double most = 0;
            for (int i = closed ? 0 : 1; i < n - 1; i++)
            {
                int a = i > 0 ? i - 1 : n - 2;
                double x1 = p[2 * i] - p[2 * a], y1 = p[2 * i + 1] - p[2 * a + 1], x2 = p[2 * i + 2] - p[2 * i], y2 = p[2 * i + 3] - p[2 * i + 1];
                most = Math.Max(most, Math.Abs(Math.Atan2(x1 * y2 - y1 * x2, x1 * x2 + y1 * y2)) * 180 / Math.PI);
            }
            return most;
        }

        [Test]
        public void EverySignCanBeSpelled()
        {
            var letters = Letters();
            foreach (char c in "HOMEDEPOTGARDENCENTERPICKUP") Assert.That(letters.ContainsKey(c), c.ToString());
        }

        [Test]
        public void TheOldLettersAreExactlyWhatTheyWere()
        {
            foreach (string stroke in Letters().Values.SelectMany(s => s))
                Assert.That(DriveLettering.Points(stroke, false), Is.EqualTo(stroke.Select(c => (double)(c - '0'))), stroke);
        }

        [TestCase('O')] [TestCase('C')] [TestCase('G')] [TestCase('U')] [TestCase('D')] [TestCase('P')]
        public void RoundLettersBendInsteadOfCuttingTheirCorners(char letter)
        {
            string stroke = Letters()[letter][0];
            double[] cut = DriveLettering.Points(stroke, false), bent = DriveLettering.Points(stroke, true);
            Assert.That(Sharpest(cut), Is.GreaterThan(40), "the check must catch the cut corners, or it proves nothing");
            int square = letter == 'D' || letter == 'P' || letter == 'G' ? 90 : 16; // Their straight backs keep a square corner.
            Assert.That(Sharpest(bent), Is.LessThanOrEqualTo(square + 1e-6), "degrees at the sharpest corner");
            Assert.That(bent.Length, Is.GreaterThan(cut.Length));
        }

        [Test]
        public void ABentLetterKeepsItsSizeItsPointsAndItsStraightLines()
        {
            foreach (string stroke in Letters().Values.SelectMany(s => s))
            {
                double[] cut = DriveLettering.Points(stroke, false), bent = DriveLettering.Points(stroke, true);
                var on = Enumerable.Range(0, bent.Length / 2).Select(i => (bent[2 * i], bent[2 * i + 1])).ToList();
                for (int i = 0; i < cut.Length; i += 2) Assert.That(on.Contains((cut[i], cut[i + 1])), stroke);
                for (int axis = 0; axis < 2; axis++)
                {
                    var was = cut.Where((_, i) => i % 2 == axis); var now = bent.Where((_, i) => i % 2 == axis);
                    Assert.That(now.Min(), Is.EqualTo(was.Min()), stroke); Assert.That(now.Max(), Is.EqualTo(was.Max()), stroke);
                }
            }
            foreach (char straight in "HIKMNTE") foreach (string stroke in Letters()[straight])
                Assert.That(DriveLettering.Points(stroke, true), Is.EqualTo(DriveLettering.Points(stroke, false)), "nothing to bend in " + straight);
        }
    }
}

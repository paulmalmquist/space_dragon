using System;
using System.Collections.Generic;

namespace SpaceDragon.TownDrive
{
    /// <summary>SD-169. Which Florida house stands on which mapped lot or footprint. Engine-free and deterministic,
    /// with the same rules as assets/source/houses/v1/placement.py, so the Blender street preview and the game agree.
    /// A house never repeats the plan or the colour of one placed within <see cref="Near"/> metres before it.</summary>
    public static class DriveHouses
    {
        public const double Near = 35;

        public sealed class Kit
        {
            public string[] names, sizes, roofs;     // one per house variant, in houses.json order
            public int[] roofTints;                  // tints available for each variant's roof
            public int palettes;
            public string[] sizeNames;
            public double[] widths, depths;          // nominal footprint per size name
        }

        public struct Lot { public double x, z, yaw; public long seed; public bool compact; }

        public struct Pick
        {
            public int index, variant, palette, roofTint;
            public double x, z, yaw, scaleX, scaleZ;
            public bool mirror;
        }

        /// <summary>TownDriveResidentialArt's ResidentialRandom, in double precision.</summary>
        public static double LotRandom(long seed)
        {
            double v = Math.Sin(seed * 63.17 + 341.8) * 9758.543;
            return v - Math.Floor(v);
        }

        /// <summary>The same width and depth the code-made house had on this lot.</summary>
        public static void LotSize(bool compact, long seed, out double width, out double depth)
        {
            width = (compact ? 14.8 : 17) + LotRandom(seed) * (compact ? 1.7 : 3);
            depth = (compact ? 11.5 : 13) + LotRandom(seed + 4) * (compact ? 1.5 : 2);
        }

        public static uint Mix(long seed, int salt)
        {
            unchecked
            {
                ulong h = ((ulong)seed * 2654435761UL + (ulong)salt * 40503UL) & 0xFFFFFFFFUL;
                h ^= h >> 15;
                h = (h * 2246822519UL) & 0xFFFFFFFFUL;
                h ^= h >> 13;
                return (uint)h;
            }
        }

        static int SizeIndex(Kit kit, string size)
        {
            int i = Array.IndexOf(kit.sizeNames, size);
            if (i < 0) throw new ArgumentException("The house kit has no size " + size);
            return i;
        }

        /// <summary>Choose a variant, colour and roof tint, avoiding what stands within Near metres already.</summary>
        static Pick Choose(Kit kit, long seed, string size, double x, double z, List<Pick> placed)
        {
            var candidates = new List<int>();
            for (int i = 0; i < kit.names.Length; i++) if (kit.sizes[i] == size) candidates.Add(i);
            if (candidates.Count == 0) throw new ArgumentException("The house kit has no " + size + " houses");
            var near = new List<Pick>();
            foreach (var p in placed)
                if (Math.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z)) < Near) near.Add(p);
            int v = (int)(Mix(seed, 1) % (uint)candidates.Count);
            for (int k = 0; k < candidates.Count; k++)
            {
                bool clash = false;
                foreach (var p in near) if (p.variant == candidates[v]) { clash = true; break; }
                if (!clash) break;
                v = (v + 1) % candidates.Count;
            }
            int palette = (int)(Mix(seed, 2) % (uint)kit.palettes);
            for (int k = 0; k < kit.palettes; k++)
            {
                bool clash = false;
                foreach (var p in near) if (p.palette == palette) { clash = true; break; }
                if (!clash) break;
                palette = (palette + 1) % kit.palettes;
            }
            int variant = candidates[v];
            int tint = (int)(Mix(seed, 3) % (uint)Math.Max(1, kit.roofTints[variant]));
            return new Pick { variant = variant, palette = palette, roofTint = tint, x = x, z = z };
        }

        /// <summary>One house per mapped lot, in the export's order.</summary>
        public static Pick[] PickLots(Kit kit, IList<Lot> lots)
        {
            var placed = new List<Pick>();
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                string size = lot.compact ? "compact" : "standard";
                var pick = Choose(kit, lot.seed, size, lot.x, lot.z, placed);
                int s = SizeIndex(kit, size);
                LotSize(lot.compact, lot.seed, out double w, out double d);
                pick.index = i;
                pick.yaw = lot.yaw;
                pick.scaleX = Math.Round(w / kit.widths[s], 4);
                pick.scaleZ = Math.Round(d / kit.depths[s], 4);
                placed.Add(pick);
            }
            return placed.ToArray();
        }

        // ------------------------------------------------------------- mapped footprints (OpenStreetMap buildings)

        [Serializable]
        public sealed class FitRules
        {
            public double minArea = 110, maxArea = 430, minRectangularity = .8, minScale = .8, maxScale = 1.35;
            public double roadReach = 40, lotClearance = 9;
        }

        public struct Footprint { public bool ok; public string reason, size; public double cx, cz, yaw, width, depth, area, roadDistance; }

        /// <summary>Fit a house to a building outline: the smallest rectangle around it, the side that faces the
        /// nearest road as the front, and a size that fits minScale..maxScale on at least one axis arrangement.
        /// Narrow lots may need a smaller house once the front is turned towards the road.
        /// roads are polylines of (x, z) pairs. Returns ok = false with a reason for anything that isn't a house.</summary>
        public static Footprint Fit(IList<double[]> outline, IList<double[][]> roads, Kit kit, FitRules rules)
        {
            var f = new Footprint();
            int n = outline.Count;
            if (n < 4) { f.reason = "fewer than four corners"; return f; }
            double area = 0, cx = 0, cz = 0;
            for (int i = 0; i < n; i++)
            {
                var a = outline[i]; var b = outline[(i + 1) % n];
                double cross = a[0] * b[1] - b[0] * a[1];
                area += cross; cx += (a[0] + b[0]) * cross; cz += (a[1] + b[1]) * cross;
            }
            area *= .5;
            if (Math.Abs(area) < 1e-6) { f.reason = "no area"; return f; }
            cx /= 6 * area; cz /= 6 * area; area = Math.Abs(area);
            f.area = area; f.cx = cx; f.cz = cz;
            if (area < rules.minArea || area > rules.maxArea) { f.reason = "not a house's area"; return f; }
            // Smallest rectangle: try each edge's direction.
            double best = double.PositiveInfinity, bu = 0, bv = 0, ux = 1, uz = 0, mu = 0, mv = 0;
            for (int i = 0; i < n; i++)
            {
                var a = outline[i]; var b = outline[(i + 1) % n];
                double ex = b[0] - a[0], ez = b[1] - a[1], len = Math.Sqrt(ex * ex + ez * ez);
                if (len < 1e-6) continue;
                ex /= len; ez /= len;
                double u0 = double.PositiveInfinity, u1 = double.NegativeInfinity, v0 = u0, v1 = u1;
                foreach (var p in outline)
                {
                    double dx = p[0] - cx, dz = p[1] - cz;
                    double u = dx * ex + dz * ez, v = -dx * ez + dz * ex;
                    u0 = Math.Min(u0, u); u1 = Math.Max(u1, u); v0 = Math.Min(v0, v); v1 = Math.Max(v1, v);
                }
                double box = (u1 - u0) * (v1 - v0);
                if (box < best) { best = box; bu = u1 - u0; bv = v1 - v0; ux = ex; uz = ez; mu = (u0 + u1) / 2; mv = (v0 + v1) / 2; }
            }
            if (area / best < rules.minRectangularity) { f.reason = "not rectangular enough"; return f; }
            // Centre of the rectangle, not of the outline.
            double rx = cx + mu * ux - mv * uz, rz = cz + mu * uz + mv * ux;
            f.cx = rx; f.cz = rz;
            // Nearest road point.
            double nd = double.PositiveInfinity, nx = 0, nz = 0;
            foreach (var road in roads)
                for (int i = 1; i < road.Length; i++)
                {
                    double ax = road[i - 1][0], az = road[i - 1][1], bx = road[i][0], bz = road[i][1];
                    double sx = bx - ax, sz = bz - az, l2 = sx * sx + sz * sz;
                    double t = l2 < 1e-9 ? 0 : Math.Max(0, Math.Min(1, ((rx - ax) * sx + (rz - az) * sz) / l2));
                    double px = ax + sx * t, pz = az + sz * t, d = (px - rx) * (px - rx) + (pz - rz) * (pz - rz);
                    if (d < nd) { nd = d; nx = px; nz = pz; }
                }
            f.roadDistance = Math.Sqrt(nd);
            if (f.roadDistance > rules.roadReach) { f.reason = "no road within reach"; return f; }
            double tx = nx - rx, tz = nz - rz;
            // Try the street-facing arrangement first. The second tests eligibility on a deep lot.
            double alongU = tx * ux + tz * uz, alongV = -tx * uz + tz * ux;
            var fronts = new List<(double fx, double fz, double width, double depth)>();
            double su = alongU >= 0 ? 1 : -1, sv = alongV >= 0 ? 1 : -1;
            var byU = (ux * su, uz * su, bv, bu);
            var byV = (-uz * sv, ux * sv, bu, bv);
            if (Math.Abs(alongU) >= Math.Abs(alongV)) { fronts.Add(byU); fronts.Add(byV); } else { fronts.Add(byV); fronts.Add(byU); }
            double fx = 0, fz = 0, width = 0, depth = 0;
            int s = -1;
            foreach (var front in fronts)
            {
                // The kit size that needs the least stretch.
                int k0 = -1; double worst = double.PositiveInfinity;
                for (int k = 0; k < kit.sizeNames.Length; k++)
                {
                    if (Array.IndexOf(kit.sizes, kit.sizeNames[k]) < 0) continue;
                    double sx = front.width / kit.widths[k], sz = front.depth / kit.depths[k];
                    double w = Math.Max(Math.Abs(Math.Log(sx)), Math.Abs(Math.Log(sz)));
                    if (w < worst) { worst = w; k0 = k; }
                }
                if (k0 < 0) { f.reason = "the kit has no houses"; return f; }
                double scaleX = front.width / kit.widths[k0], scaleZ = front.depth / kit.depths[k0];
                if (scaleX < rules.minScale || scaleX > rules.maxScale || scaleZ < rules.minScale || scaleZ > rules.maxScale) continue;
                (fx, fz, width, depth) = front; s = k0;
                break;
            }
            if (s < 0) { f.reason = "too far from a house's size"; return f; }
            var street = fronts[0];
            if (fx != street.fx || fz != street.fz)
            {
                // The house only fit sideways. Face the street and use the compact plan
                // if the standard frontage would be too wide. Keep the original setback.
                int compact = Array.IndexOf(kit.sizeNames, "compact");
                if (street.width < rules.minScale * kit.widths[s] &&
                    compact >= 0 && Array.IndexOf(kit.sizes, "compact") >= 0) s = compact;
                fx = street.fx; fz = street.fz;
                double sx = Math.Min(rules.maxScale, street.width / kit.widths[s]);
                width = sx * kit.widths[s];
                // Limit extra depth to 15% of the scaled plan. Leave the rest as back yard.
                depth = Math.Min(street.depth, Math.Min(sx * 1.15, rules.maxScale) * kit.depths[s]);
                f.cx += .5 * (street.depth - depth) * fx;
                f.cz += .5 * (street.depth - depth) * fz;
            }
            f.size = kit.sizeNames[s];
            // Unity: a yaw turns local -Z (the street side) to (-sin yaw, -cos yaw).
            f.yaw = Math.Atan2(-fx, -fz);
            f.width = width; f.depth = depth; f.ok = true;
            return f;
        }

        static bool Occupied(Footprint fit, IList<Lot> lots, double clearance)
        {
            if (lots == null) return false;
            foreach (var lot in lots)
                if ((lot.x - fit.cx) * (lot.x - fit.cx) + (lot.z - fit.cz) * (lot.z - fit.cz) < clearance * clearance) return true;
            return false;
        }

        /// <summary>Scenery roads and lot clearance determine which buildings qualify. An optional drive route
        /// can change the frontage of a qualifying building. Each index refers to the original export.</summary>
        public static Pick[] PickFootprints(Kit kit, IList<IList<double[]>> buildings, IList<double[][]> roads, IList<Lot> lots,
            FitRules rules, out Dictionary<string, int> refused, double[][] route = null)
        {
            refused = new Dictionary<string, int>();
            var placed = new List<Pick>();
            var drivenRoad = route != null && route.Length > 1 ? new[] { route } : null;
            for (int i = 0; i < buildings.Count; i++)
            {
                var fit = Fit(buildings[i], roads, kit, rules);
                if (fit.ok && Occupied(fit, lots, rules.lotClearance))
                { fit.ok = false; fit.reason = "a lot house stands there"; }
                if (!fit.ok)
                {
                    refused.TryGetValue(fit.reason, out int c);
                    refused[fit.reason] = c + 1;
                    continue;
                }
                // The export omits the driven lane from scenery.roads. At Le Chalet this
                // used to turn the garage towards a side street and a blank wall towards the van.
                if (drivenRoad != null)
                {
                    var facing = Fit(buildings[i], drivenRoad, kit, rules);
                    if (facing.ok && facing.roadDistance < fit.roadDistance && !Occupied(facing, lots, rules.lotClearance))
                        fit = facing;
                }
                long seed = (long)Math.Round(fit.cx * 10) * 73856093L ^ (long)Math.Round(fit.cz * 10) * 19349663L;
                seed &= 0x7FFFFFFF;
                var pick = Choose(kit, seed, fit.size, fit.cx, fit.cz, placed);
                int s = SizeIndex(kit, fit.size);
                pick.index = i;
                pick.yaw = fit.yaw;
                // Round down so the placed footprint never extends past the fitted edges.
                pick.scaleX = Math.Floor(fit.width / kit.widths[s] * 10000) / 10000;
                pick.scaleZ = Math.Floor(fit.depth / kit.depths[s] * 10000) / 10000;
                pick.mirror = (Mix(seed, 4) & 1) == 1;
                placed.Add(pick);
            }
            return placed.ToArray();
        }
    }
}

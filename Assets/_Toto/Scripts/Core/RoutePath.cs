// Toto 快跑 - 2D math and arc-length route path (engine independent).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    /// <summary>Ground-plane vector. X = east, Z = north (meters).</summary>
    public struct Vec2
    {
        public double X;
        public double Z;

        public Vec2(double x, double z) { X = x; Z = z; }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Z + b.Z); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Z - b.Z); }
        public static Vec2 operator *(Vec2 a, double s) { return new Vec2(a.X * s, a.Z * s); }
        public static Vec2 operator *(double s, Vec2 a) { return new Vec2(a.X * s, a.Z * s); }

        public double Length { get { return Math.Sqrt(X * X + Z * Z); } }
        public double SqrLength { get { return X * X + Z * Z; } }

        public Vec2 Normalized
        {
            get
            {
                double l = Length;
                return l > 1e-12 ? new Vec2(X / l, Z / l) : new Vec2(0, 1);
            }
        }

        /// <summary>Right-hand perpendicular when looking along this vector from above (+Y up).</summary>
        public Vec2 Right { get { return new Vec2(Z, -X); } }

        public static double Dot(Vec2 a, Vec2 b) { return a.X * b.X + a.Z * b.Z; }
        public static double Cross(Vec2 a, Vec2 b) { return a.X * b.Z - a.Z * b.X; }
        public static double Distance(Vec2 a, Vec2 b) { return (a - b).Length; }
        public static Vec2 Lerp(Vec2 a, Vec2 b, double t) { return new Vec2(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t); }

        public override string ToString() { return "(" + X.ToString("0.##") + ", " + Z.ToString("0.##") + ")"; }
    }

    public static class Geometry2D
    {
        /// <summary>Distance from point p to segment ab.</summary>
        public static double PointSegmentDistance(Vec2 p, Vec2 a, Vec2 b)
        {
            Vec2 ab = b - a;
            double len2 = ab.SqrLength;
            double t = len2 < 1e-12 ? 0 : Vec2.Dot(p - a, ab) / len2;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            return Vec2.Distance(p, a + ab * t);
        }

        /// <summary>Even-odd point in polygon test (polygon not closed).</summary>
        public static bool PointInPolygon(Vec2 p, IList<Vec2> poly)
        {
            bool inside = false;
            int n = poly.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vec2 a = poly[i], b = poly[j];
                if (((a.Z > p.Z) != (b.Z > p.Z)) &&
                    (p.X < (b.X - a.X) * (p.Z - a.Z) / (b.Z - a.Z) + a.X))
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Signed distance-ish: distance to polygon boundary, negative when inside.</summary>
        public static double SignedDistanceToPolygon(Vec2 p, IList<Vec2> poly)
        {
            double best = double.MaxValue;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                double d = PointSegmentDistance(p, poly[i], poly[(i + 1) % n]);
                if (d < best) best = d;
            }
            return PointInPolygon(p, poly) ? -best : best;
        }

        /// <summary>Signed area (positive = counter-clockwise when X east, Z north).</summary>
        public static double SignedArea(IList<Vec2> poly)
        {
            double a = 0;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                Vec2 p = poly[i], q = poly[(i + 1) % n];
                a += p.X * q.Z - q.X * p.Z;
            }
            return a * 0.5;
        }

        public static Vec2 Centroid(IList<Vec2> poly)
        {
            double x = 0, z = 0;
            foreach (var p in poly) { x += p.X; z += p.Z; }
            int n = Math.Max(1, poly.Count);
            return new Vec2(x / n, z / n);
        }
    }

    /// <summary>
    /// Arc-length parameterised path built from a polyline whose corners are rounded with
    /// circular fillets (guaranteed minimum turn radius). Closed paths wrap around; open
    /// paths are extended in a straight line past both ends, so lookups never fail.
    /// </summary>
    public sealed class RoutePath
    {
        private readonly double[] _x;
        private readonly double[] _z;
        private readonly double[] _s;
        private readonly double _spacing;

        public bool Closed { get; private set; }
        public double Length { get; private set; }
        public int SampleCount { get { return _x.Length; } }
        /// <summary>Smallest fillet radius actually used (meters). +inf for a straight path.</summary>
        public double MinCornerRadius { get; private set; }

        public RoutePath(IList<Vec2> controlPoints, bool closed, double cornerRadius = 18.0, double spacing = 1.0)
        {
            if (controlPoints == null || controlPoints.Count < 2)
                throw new ArgumentException("A route needs at least two points");
            Closed = closed;
            _spacing = spacing;
            MinCornerRadius = double.PositiveInfinity;

            List<Vec2> pts = RemoveDuplicates(controlPoints, closed);
            List<Vec2> dense = BuildFilleted(pts, closed, cornerRadius);
            // Resample at uniform arc length.
            var cum = new List<double>(dense.Count) { 0 };
            for (int i = 1; i < dense.Count; i++) cum.Add(cum[i - 1] + Vec2.Distance(dense[i - 1], dense[i]));
            double total = cum[cum.Count - 1];
            if (closed) total += Vec2.Distance(dense[dense.Count - 1], dense[0]);
            if (closed) { dense.Add(dense[0]); cum.Add(total); }

            int n = Math.Max(2, (int)Math.Ceiling(total / spacing) + 1);
            _x = new double[n];
            _z = new double[n];
            _s = new double[n];
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                double s = Math.Min(total, i * spacing);
                while (seg < cum.Count - 2 && cum[seg + 1] < s) seg++;
                double segLen = cum[seg + 1] - cum[seg];
                double t = segLen > 1e-9 ? (s - cum[seg]) / segLen : 0;
                Vec2 p = Vec2.Lerp(dense[seg], dense[seg + 1], t);
                _x[i] = p.X; _z[i] = p.Z; _s[i] = s;
            }
            Length = total;
        }

        private static List<Vec2> RemoveDuplicates(IList<Vec2> input, bool closed)
        {
            var list = new List<Vec2>();
            foreach (var p in input)
                if (list.Count == 0 || Vec2.Distance(list[list.Count - 1], p) > 0.05) list.Add(p);
            if (closed && list.Count > 2 && Vec2.Distance(list[0], list[list.Count - 1]) < 0.05) list.RemoveAt(list.Count - 1);
            return list;
        }

        private List<Vec2> BuildFilleted(List<Vec2> pts, bool closed, double radius)
        {
            var output = new List<Vec2>();
            int n = pts.Count;
            if (n < 3 || radius <= 0)
            {
                output.AddRange(pts);
                return output;
            }
            for (int i = 0; i < n; i++)
            {
                bool isEnd = !closed && (i == 0 || i == n - 1);
                if (isEnd) { output.Add(pts[i]); continue; }
                Vec2 prev = pts[(i - 1 + n) % n];
                Vec2 cur = pts[i];
                Vec2 next = pts[(i + 1) % n];
                Vec2 d0 = (cur - prev);
                Vec2 d1 = (next - cur);
                double l0 = d0.Length, l1 = d1.Length;
                d0 = d0.Normalized; d1 = d1.Normalized;
                double cos = Math.Max(-1, Math.Min(1, Vec2.Dot(d0, d1)));
                double theta = Math.Acos(cos); // turning angle
                if (theta < 1e-3) { output.Add(cur); continue; }
                double tanHalf = Math.Tan(theta * 0.5);
                double tLen = radius * tanHalf;
                // Never consume more than 45% of either adjacent segment.
                double maxT = 0.45 * Math.Min(l0, l1);
                double r = radius;
                if (tLen > maxT) { tLen = maxT; r = tLen / tanHalf; }
                if (r < MinCornerRadius) MinCornerRadius = r;
                Vec2 a = cur - d0 * tLen; // fillet start
                double side = Vec2.Cross(d0, d1) > 0 ? 1 : -1; // +1 = left turn (CCW)
                Vec2 normal = side > 0 ? new Vec2(-d0.Z, d0.X) : new Vec2(d0.Z, -d0.X);
                Vec2 center = a + normal * r;
                int steps = Math.Max(2, (int)Math.Ceiling(theta * r / 1.0));
                Vec2 start = a - center;
                for (int k = 0; k <= steps; k++)
                {
                    double ang = side * theta * k / steps;
                    double c = Math.Cos(ang), s = Math.Sin(ang);
                    output.Add(center + new Vec2(start.X * c - start.Z * s, start.X * s + start.Z * c));
                }
            }
            return output;
        }

        /// <summary>Wraps (closed) or leaves (open) a distance value.</summary>
        public double Wrap(double s)
        {
            if (!Closed) return s;
            s %= Length;
            if (s < 0) s += Length;
            return s;
        }

        /// <summary>Position and unit tangent at arc length s.</summary>
        public void Sample(double s, out Vec2 position, out Vec2 tangent)
        {
            int last = _x.Length - 1;
            if (Closed) s = Wrap(s);
            if (!Closed && s < 0)
            {
                tangent = new Vec2(_x[1] - _x[0], _z[1] - _z[0]).Normalized;
                position = new Vec2(_x[0], _z[0]) + tangent * s;
                return;
            }
            if (!Closed && s > Length)
            {
                tangent = new Vec2(_x[last] - _x[last - 1], _z[last] - _z[last - 1]).Normalized;
                position = new Vec2(_x[last], _z[last]) + tangent * (s - Length);
                return;
            }
            int i = (int)(s / _spacing);
            if (i >= last) i = last - 1;
            if (i < 0) i = 0;
            double segLen = _s[i + 1] - _s[i];
            double t = segLen > 1e-9 ? (s - _s[i]) / segLen : 0;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            position = new Vec2(_x[i] + (_x[i + 1] - _x[i]) * t, _z[i] + (_z[i + 1] - _z[i]) * t);
            // Smooth tangent: central difference over +-1.5 m.
            Vec2 pa = RawPoint(s - 1.5), pb = RawPoint(s + 1.5);
            tangent = (pb - pa).Normalized;
        }

        private Vec2 RawPoint(double s)
        {
            int last = _x.Length - 1;
            if (Closed) s = Wrap(s);
            else if (s <= 0)
            {
                Vec2 t0 = new Vec2(_x[1] - _x[0], _z[1] - _z[0]).Normalized;
                return new Vec2(_x[0], _z[0]) + t0 * s;
            }
            else if (s >= Length)
            {
                Vec2 t1 = new Vec2(_x[last] - _x[last - 1], _z[last] - _z[last - 1]).Normalized;
                return new Vec2(_x[last], _z[last]) + t1 * (s - Length);
            }
            int i = (int)(s / _spacing);
            if (i >= last) i = last - 1;
            double segLen = _s[i + 1] - _s[i];
            double t = segLen > 1e-9 ? (s - _s[i]) / segLen : 0;
            if (t > 1) t = 1;
            return new Vec2(_x[i] + (_x[i + 1] - _x[i]) * t, _z[i] + (_z[i + 1] - _z[i]) * t);
        }

        public Vec2 PositionAt(double s)
        {
            Vec2 p, t;
            Sample(s, out p, out t);
            return p;
        }

        /// <summary>World point at arc length s with a lateral offset (positive = right of travel).</summary>
        public Vec2 OffsetPoint(double s, double lateral)
        {
            Vec2 p, t;
            Sample(s, out p, out t);
            return p + t.Right * lateral;
        }

        /// <summary>Approximate signed curvature (1/m, positive = left turn) at s.</summary>
        public double Curvature(double s)
        {
            Vec2 p, t0, t1;
            Sample(s - 2, out p, out t0);
            Sample(s + 2, out p, out t1);
            double ang = Math.Atan2(Vec2.Cross(t0, t1), Vec2.Dot(t0, t1));
            return ang / 4.0;
        }
    }
}

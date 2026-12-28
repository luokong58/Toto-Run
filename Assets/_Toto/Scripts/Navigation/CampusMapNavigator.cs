// Toto 快跑 V2.0 - Live 2D Minimap & Full-Screen Campus Map rasterizer from verified CampusMapData.
using System;
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusMapNavigator
    {
        public Texture2D MapTexture { get; private set; }
        public float MinX { get; private set; }
        public float MaxX { get; private set; }
        public float MinZ { get; private set; }
        public float MaxZ { get; private set; }

        public void BuildTexture(CampusMapData map, int resolution = 512)
        {
            if (MapTexture != null) UnityEngine.Object.Destroy(MapTexture);
            MapTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            // Compute square world bounds centered on campus boundary
            double loX = double.MaxValue, hiX = double.MinValue, loZ = double.MaxValue, hiZ = double.MinValue;
            if (map != null && map.Boundary.Count >= 3)
            {
                for (int i = 0; i < map.Boundary.Count; i++)
                {
                    loX = Math.Min(loX, map.Boundary[i].X);
                    hiX = Math.Max(hiX, map.Boundary[i].X);
                    loZ = Math.Min(loZ, map.Boundary[i].Z);
                    hiZ = Math.Max(hiZ, map.Boundary[i].Z);
                }
            }
            else
            {
                loX = -150; hiX = 150; loZ = -150; hiZ = 150;
            }
            double cx = (loX + hiX) * 0.5;
            double cz = (loZ + hiZ) * 0.5;
            double halfSpan = Math.Max(hiX - loX, hiZ - loZ) * 0.56 + 18.0;
            MinX = (float)(cx - halfSpan);
            MaxX = (float)(cx + halfSpan);
            MinZ = (float)(cz - halfSpan);
            MaxZ = (float)(cz + halfSpan);

            Color32[] pixels = new Color32[resolution * resolution];
            Color32 bg = new Color32(28, 42, 58, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            if (map != null)
            {
                // 1. Off-campus roads & rivers
                for (int i = 0; i < map.OffCampus.Count; i++)
                {
                    var oc = map.OffCampus[i];
                    Color32 col = oc.Type == "river" ? new Color32(42, 128, 178, 255) : new Color32(62, 74, 90, 255);
                    DrawPolyline(pixels, resolution, oc.Points, Mathf.Max(2, WorldToPxDist(oc.Width * 0.7f, resolution)), col);
                }

                // 2. Campus interior ground polygon
                if (map.Boundary.Count >= 3)
                {
                    FillPolygon(pixels, resolution, map.Boundary, new Color32(104, 158, 96, 255));
                }

                // 3. Areas (gardens, plazas, sports tracks, courts, water)
                for (int i = 0; i < map.Areas.Count; i++)
                {
                    var a = map.Areas[i];
                    Color32 col = a.Type == "water" ? new Color32(50, 156, 204, 255)
                        : a.Id.Contains("TRACK") ? new Color32(194, 84, 68, 255)
                        : a.Id.Contains("SOCCER") ? new Color32(68, 176, 86, 255)
                        : a.Id.Contains("COURT") ? new Color32(190, 114, 68, 255)
                        : a.Type == "plaza" ? new Color32(214, 202, 178, 255)
                        : new Color32(84, 146, 82, 255);
                    FillPolygon(pixels, resolution, a.Polygon, col);
                }

                // 4. Campus internal roads + runner loop centerline
                for (int i = 0; i < map.Roads.Count; i++)
                {
                    var r = map.Roads[i];
                    DrawPolyline(pixels, resolution, r.Points, Mathf.Max(2, WorldToPxDist(r.Width * 0.75f, resolution)), new Color32(94, 108, 126, 255));
                }
                if (map.Path != null && map.Path.Length > 10.0)
                {
                    var routePts = new List<Vec2>();
                    for (double s = 0; s < map.Path.Length; s += 4.0) routePts.Add(map.Path.PositionAt(s));
                    if (map.RouteClosed && routePts.Count > 1) routePts.Add(routePts[0]);
                    DrawPolyline(pixels, resolution, routePts, Mathf.Max(2, WorldToPxDist(5.2f, resolution)), new Color32(66, 178, 210, 255));
                }

                // 5. Buildings (bright sky-blue = verified named; muted sand = aerial/plan TBD)
                for (int i = 0; i < map.Buildings.Count; i++)
                {
                    var b = map.Buildings[i];
                    if (b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                    Color32 col = b.Verified ? new Color32(66, 156, 224, 255) : new Color32(204, 174, 124, 255);
                    FillPolygon(pixels, resolution, b.Footprint, col);
                    DrawPolygonOutline(pixels, resolution, b.Footprint, new Color32(26, 38, 52, 255));
                }

                // 6. Campus boundary outline
                if (map.Boundary.Count >= 3)
                    DrawPolygonOutline(pixels, resolution, map.Boundary, new Color32(236, 82, 72, 255));
            }

            MapTexture.SetPixels32(pixels);
            MapTexture.Apply();
        }

        public Vector2 WorldToNormalized(Vector3 worldPos)
        {
            float u = Mathf.InverseLerp(MinX, MaxX, worldPos.x);
            float v = Mathf.InverseLerp(MinZ, MaxZ, worldPos.z);
            return new Vector2(u, v);
        }

        private int WorldToPxDist(float meters, int res)
        {
            return Mathf.Max(1, Mathf.RoundToInt(meters / Mathf.Max(1f, MaxX - MinX) * res));
        }

        private Vector2Int WorldToPx(Vec2 p, int res)
        {
            int x = Mathf.RoundToInt(Mathf.InverseLerp(MinX, MaxX, (float)p.X) * (res - 1));
            int y = Mathf.RoundToInt(Mathf.InverseLerp(MinZ, MaxZ, (float)p.Z) * (res - 1));
            return new Vector2Int(x, y);
        }

        private void FillPolygon(Color32[] pixels, int res, List<Vec2> poly, Color32 col)
        {
            if (poly == null || poly.Count < 3) return;
            int minY = res, maxY = -1, minX = res, maxX = -1;
            var pts = new Vector2Int[poly.Count];
            for (int i = 0; i < poly.Count; i++)
            {
                pts[i] = WorldToPx(poly[i], res);
                if (pts[i].x < minX) minX = pts[i].x;
                if (pts[i].x > maxX) maxX = pts[i].x;
                if (pts[i].y < minY) minY = pts[i].y;
                if (pts[i].y > maxY) maxY = pts[i].y;
            }
            minY = Mathf.Clamp(minY, 0, res - 1); maxY = Mathf.Clamp(maxY, 0, res - 1);
            minX = Mathf.Clamp(minX, 0, res - 1); maxX = Mathf.Clamp(maxX, 0, res - 1);
            var nodes = new List<float>(16);
            for (int y = minY; y <= maxY; y++)
            {
                nodes.Clear();
                int j = pts.Length - 1;
                for (int i = 0; i < pts.Length; i++)
                {
                    if ((pts[i].y < y && pts[j].y >= y) || (pts[j].y < y && pts[i].y >= y))
                        nodes.Add(pts[i].x + (float)(y - pts[i].y) / (pts[j].y - pts[i].y) * (pts[j].x - pts[i].x));
                    j = i;
                }
                nodes.Sort();
                for (int i = 0; i + 1 < nodes.Count; i += 2)
                {
                    int x0 = Mathf.Clamp(Mathf.RoundToInt(nodes[i]), minX, maxX);
                    int x1 = Mathf.Clamp(Mathf.RoundToInt(nodes[i + 1]), minX, maxX);
                    int row = y * res;
                    for (int x = x0; x <= x1; x++) pixels[row + x] = col;
                }
            }
        }

        private void DrawPolygonOutline(Color32[] pixels, int res, List<Vec2> poly, Color32 col)
        {
            for (int i = 0; i < poly.Count; i++)
            {
                var a = WorldToPx(poly[i], res);
                var b = WorldToPx(poly[(i + 1) % poly.Count], res);
                DrawLine(pixels, res, a.x, a.y, b.x, b.y, 1, col);
            }
        }

        private void DrawPolyline(Color32[] pixels, int res, List<Vec2> pts, int thickness, Color32 col)
        {
            if (pts == null || pts.Count < 2) return;
            int rad = Mathf.Max(0, thickness / 2);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var a = WorldToPx(pts[i], res);
                var b = WorldToPx(pts[i + 1], res);
                DrawLine(pixels, res, a.x, a.y, b.x, b.y, rad, col);
            }
        }

        private static void DrawLine(Color32[] pixels, int res, int x0, int y0, int x1, int y1, int rad, Color32 col)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int s = 0; s <= steps; s++)
            {
                int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, (float)s / steps));
                int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, (float)s / steps));
                for (int dy = -rad; dy <= rad; dy++)
                {
                    int py = cy + dy;
                    if (py < 0 || py >= res) continue;
                    int row = py * res;
                    for (int dx = -rad; dx <= rad; dx++)
                    {
                        int px = cx + dx;
                        if (px >= 0 && px < res) pixels[row + px] = col;
                    }
                }
            }
        }
    }
}

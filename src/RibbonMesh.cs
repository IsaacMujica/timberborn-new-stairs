using System.Collections.Generic;
using Timberborn.BuildingsNavigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewStairs
{
    /// <summary>Bends the game's straight road mark along lines, so our part of the road looks like the rest of it.</summary>
    public sealed class RibbonMesh
    {
        private const int Slices = 8;             // of one mark, which is one tile long
        private const float OverFloor = 0.035f;   // the game's marks lie 0.03 over the ground
        private const float OverSteps = 0.12f;    // a tread reaches this far over the line beavers walk
        private const float Reach = 0.2f;         // the line leaves the floor this far before the first step

        private readonly int _layer = LayerMask.NameToLayer("UI");
        private readonly List<Corner>[] _slices = new List<Corner>[Slices];
        private readonly DistanceToColorConverter _colors;
        private readonly Mesh _mesh = new Mesh { name = "NewStairs-RoadLine", indexFormat = IndexFormat.UInt32 };
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<Color32> _tints = new List<Color32>();
        private readonly List<int> _triangles = new List<int>();

        public RibbonMesh(Mesh mark, DistanceToColorConverter colors)
        {
            _colors = colors;
            _mesh.MarkDynamic();
            Slice(mark);
        }

        public void Draw(Material material) => Graphics.DrawMesh(_mesh, Vector3.zero, Quaternion.identity, material, _layer, null, 0, null, false, false, false);

        public void Build(List<List<Vector4>> lines)
        {
            _vertices.Clear();
            _uv.Clear();
            _tints.Clear();
            _triangles.Clear();
            foreach (var line in lines)
            {
                AddLine(Smooth(Smooth(line)));
            }
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_tints);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        private void AddLine(List<Vector4> line)
        {
            var length = 0f;
            for (var i = 1; i < line.Count; i++)
            {
                length += Flat(line[i] - line[i - 1]).magnitude;
            }
            if (length < 0.02f)
            {
                return;
            }
            var count = Mathf.Max(1, Mathf.RoundToInt(length * Slices));
            var stations = new Vector4[count + 1];
            for (var i = 0; i <= count; i++)
            {
                stations[i] = Along(line, length * i / count);
            }
            var step = length / count;
            var frames = new Frame[count + 1];
            for (var i = 0; i <= count; i++)
            {
                var way = Flat(stations[Mathf.Min(i + 1, count)] - stations[Mathf.Max(i - 1, 0)]).normalized;
                var steepest = 0f;
                for (var k = 1; k <= count; k++)
                {
                    if (Mathf.Min(Mathf.Abs(k - i), Mathf.Abs(k - 1 - i)) * step <= Reach)
                    {
                        steepest = Mathf.Max(steepest, Mathf.Abs(stations[k].y - stations[k - 1].y) / step);
                    }
                }
                Vector3 middle = stations[i];
                middle.y += Mathf.Lerp(OverFloor, OverSteps, steepest * 3f);
                frames[i] = new Frame(middle, new Vector3(-way.y, 0f, way.x), _colors.DistanceToColor(stations[i].w));
            }
            for (var i = 0; i < count; i++)
            {
                foreach (var corner in _slices[i % Slices])
                {
                    _triangles.Add(_vertices.Count);
                    _vertices.Add(Vector3.Lerp(frames[i].Middle, frames[i + 1].Middle, corner.Along)
                                  + Vector3.Lerp(frames[i].Aside, frames[i + 1].Aside, corner.Along) * corner.Aside + Vector3.up * corner.Up);
                    _uv.Add(corner.UV);
                    _tints.Add(Color.Lerp(frames[i].Tint, frames[i + 1].Tint, corner.Along));
                }
            }
        }

        /// <summary>Cuts every corner of a line at a quarter, and keeps its ends.</summary>
        private static List<Vector4> Smooth(List<Vector4> line)
        {
            if (line.Count < 3)
            {
                return line;
            }
            var smooth = new List<Vector4> { line[0] };
            for (var i = 1; i < line.Count - 1; i++)
            {
                smooth.Add(Vector4.Lerp(line[i], line[i - 1], 0.25f));
                smooth.Add(Vector4.Lerp(line[i], line[i + 1], 0.25f));
            }
            smooth.Add(line[line.Count - 1]);
            return smooth;
        }

        private static Vector4 Along(List<Vector4> line, float distance)
        {
            for (var i = 1; i < line.Count; i++)
            {
                var part = Flat(line[i] - line[i - 1]).magnitude;
                if (distance <= part && part > 0f)
                {
                    return Vector4.Lerp(line[i - 1], line[i], distance / part);
                }
                distance -= part;
            }
            return line[line.Count - 1];
        }

        private static Vector2 Flat(Vector4 way) => new Vector2(way.x, way.z);

        private void Slice(Mesh mark)
        {
            var vertices = mark.vertices;
            var uv = mark.uv;
            var triangles = mark.triangles;
            var middle = mark.bounds.center;
            var left = mark.bounds.min.x;
            var width = mark.bounds.size.x / Slices;
            for (var i = 0; i < Slices; i++)
            {
                _slices[i] = new List<Corner>();
                for (var t = 0; t < triangles.Length; t += 3)
                {
                    var face = new List<Corner>();
                    for (var k = 0; k < 3; k++)
                    {
                        var at = vertices[triangles[t + k]];
                        face.Add(new Corner((at.x - left) / width - i, at.z - middle.z, at.y, uv.Length > 0 ? uv[triangles[t + k]] : Vector2.zero));
                    }
                    face = Cut(Cut(face, corner => corner.Along), corner => 1f - corner.Along);
                    for (var k = 1; k < face.Count - 1; k++)
                    {
                        _slices[i].Add(face[0]);
                        _slices[i].Add(face[k]);
                        _slices[i].Add(face[k + 1]);
                    }
                }
            }
        }

        private static List<Corner> Cut(List<Corner> face, System.Func<Corner, float> inside)
        {
            var kept = new List<Corner>();
            for (var i = 0; i < face.Count; i++)
            {
                var a = face[(i + face.Count - 1) % face.Count];
                var b = face[i];
                var (da, db) = (inside(a), inside(b));
                if (da * db < 0f)
                {
                    kept.Add(Corner.Between(a, b, da / (da - db)));
                }
                if (db >= 0f)
                {
                    kept.Add(b);
                }
            }
            return kept;
        }

        private readonly struct Frame
        {
            public Frame(Vector3 middle, Vector3 aside, Color tint)
            {
                Middle = middle;
                Aside = aside;
                Tint = tint;
            }

            public Vector3 Middle { get; }
            public Vector3 Aside { get; }
            public Color Tint { get; }
        }

        /// <summary>A corner of the mark: along its slice from 0 to 1, aside from its middle, over the ground.</summary>
        private readonly struct Corner
        {
            public Corner(float along, float aside, float up, Vector2 uv)
            {
                Along = along;
                Aside = aside;
                Up = up;
                UV = uv;
            }

            public float Along { get; }
            public float Aside { get; }
            public float Up { get; }
            public Vector2 UV { get; }

            public static Corner Between(Corner a, Corner b, float t) =>
                new Corner(Mathf.Lerp(a.Along, b.Along, t), Mathf.Lerp(a.Aside, b.Aside, t), Mathf.Lerp(a.Up, b.Up, t), Vector2.Lerp(a.UV, b.UV, t));
        }
    }
}

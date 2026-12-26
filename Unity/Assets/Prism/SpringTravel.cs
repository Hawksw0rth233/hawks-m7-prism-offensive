using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hawks.Prism.Client
{
    // Station along the original winding, plus the axial offset within its wire.
    internal sealed class SpringTravel
    {
        private static readonly Dictionary<int, (float Height, Vector2[] Wire)> Maps = Load();
        private readonly Mesh mesh;
        private readonly float height;
        private readonly Vector2[] wire;
        private readonly Vector3[] points;

        private static Dictionary<int, (float, Vector2[])> Load()
        {
            var data = new Dictionary<int, (float, Vector2[])>();
            using var stream = typeof(SpringTravel).Assembly.GetManifestResourceStream(
                "Prism.spring-travel"
            );
            using var reader = new BinaryReader(stream);
            while (stream.Position < stream.Length)
            {
                int count = reader.ReadInt32();
                float span = reader.ReadSingle();
                var map = new Vector2[count];
                for (int i = 0; i < count; i++)
                    map[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                data.Add(count, (span, map));
            }
            return data;
        }

        internal SpringTravel(Transform spring)
        {
            var filter = spring.GetComponent<MeshFilter>();
            if (
                !filter
                || !filter.sharedMesh
                || !filter.sharedMesh.isReadable
                || !Maps.TryGetValue(filter.sharedMesh.vertexCount, out var profile)
            )
                return;
            height = profile.Height;
            wire = profile.Wire;
            string name = filter.sharedMesh.name;
            mesh = filter.mesh;
            mesh.name = name;
            mesh.MarkDynamic();
            points = mesh.vertices;
            spring.localScale = Vector3.one;
        }

        internal void Apply(float scale)
        {
            if (!mesh)
                return;
            float span = height * scale;
            float radius = Mathf.Min(
                .00036f,
                span
                    / (
                        wire.Length == 2426 ? 72f
                        : wire.Length == 2679 ? 82f
                        : 54f
                    )
            );
            for (int i = 0; i < points.Length; i++)
            {
                var v = wire[i];
                points[i].z = radius + v.x * (span - 2 * radius) + v.y * (radius / .00036f);
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
        }

        internal void Release()
        {
            if (mesh)
                Object.Destroy(mesh);
        }
    }
}

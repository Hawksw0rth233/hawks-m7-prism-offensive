using System.IO;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal static class InspectExtras
    {
        private static AssetBundle bundle;
        private static readonly Material[] labels = new Material[2];
        private static readonly Mesh[] meshes = new Mesh[2];
        private static AssetBundle Assets =>
            bundle
                ? bundle
                : bundle = AssetBundle.LoadFromFile(
                    Path.Combine(
                        Path.GetDirectoryName(typeof(InspectExtras).Assembly.Location),
                        "prism-inspect.bundle"
                    )
                );

        internal static void SetRing(MeshRenderer renderer, bool unit01)
        {
            int index = unit01 ? 1 : 0;
            var label = labels[index];
            var labelMesh = meshes[index];
            if (!label)
            {
                string word = unit01 ? "Max_Jason" : "HawksWorks";
                var tex = Assets
                    .LoadAsset(
                        "Assets/Prism/InspectExtras/" + word + ".png",
                        Il2CppInterop.Runtime.Il2CppType.Of<Texture2D>()
                    )
                    ?.TryCast<Texture2D>();
                label = new Material(
                    Assets
                        .LoadAsset(
                            "Assets/Prism/InspectExtras/Ring.shader",
                            Il2CppInterop.Runtime.Il2CppType.Of<Shader>()
                        )
                        ?.TryCast<Shader>()
                );
                label.mainTexture = tex;
                label.SetColor("_Color", renderer.sharedMaterial.GetColor("_Color"));
                // Original digit strip centre and cap height, in the guard UI mesh frame.
                var c = new Vector3(-.03859674f, -.043926f, .02155305f);
                var y = Vector3.forward * .00179059f;
                var x = Vector3.right * (y.magnitude * tex.width / tex.height);
                labelMesh = new Mesh
                {
                    name = word + " guard label",
                    vertices = new[] { c - x - y, c + x - y, c + x + y, c - x + y },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 },
                };
                labelMesh.RecalculateBounds();
                labels[index] = label;
                meshes[index] = labelMesh;
            }
            renderer.GetComponent<MeshFilter>().sharedMesh = labelMesh;
            renderer.sharedMaterial = label;
        }
    }
}

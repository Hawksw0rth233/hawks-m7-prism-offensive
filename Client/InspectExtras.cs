using System.IO;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal static class InspectExtras
    {
        private static AssetBundle bundle;
        private static Material label;
        private static Mesh labelMesh;
        private static AssetBundle Assets => bundle ? bundle : bundle = AssetBundle.LoadFromFile(
            Path.Combine(Path.GetDirectoryName(typeof(InspectExtras).Assembly.Location), "prism-inspect.bundle"));
        internal static void SetRing(MeshRenderer renderer)
        {
            if (!label)
            {
                var tex = Assets.LoadAsset<Texture2D>("Assets/Prism/InspectExtras/HawksWorks.png");
                label = new Material(Assets.LoadAsset<Shader>("Assets/Prism/InspectExtras/Ring.shader"));
                label.mainTexture = tex;
                label.SetColor("_Color", renderer.sharedMaterial.GetColor("_Color"));
                // Original digit strip centre and cap height, in the guard UI mesh frame.
                var c = new Vector3(-.03859674f, -.043926f, .02155305f);
                var y = Vector3.forward * .00179059f;
                var x = Vector3.right * (y.magnitude * tex.width / tex.height);
                labelMesh = new Mesh
                {
                    name = "HawksWorks guard label",
                    vertices = new[] { c - x - y, c + x - y, c + x + y, c - x + y },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                labelMesh.RecalculateBounds();
            }
            renderer.GetComponent<MeshFilter>().sharedMesh = labelMesh;
            renderer.sharedMaterial = label;
        }
    }
}

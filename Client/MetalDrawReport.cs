using System.Collections.Generic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class MetalDrawReport : MonoBehaviour
    {
        static readonly HashSet<string> Seen = new HashSet<string>();
        internal string Part;
        internal int Template;

        void OnWillRenderObject()
        {
            Camera camera = Camera.current;
            if (!camera || Part == null)
                return;
            var renderer = GetComponent<MeshRenderer>();
            var key = camera.name + "/" + Part + "/" + Template;
            if (Seen.Add(key))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i)
                {
                    var m = slots[i];
                    if (!m || !m.shader || !m.shader.name.Contains("Prism"))
                        continue;
                    Debug.Log(
                        $"[Prism draw] camera={camera.name} path={camera.actualRenderingPath} part={Part} template={Template} mesh={name} slot={i} material={m.name} shader={m.shader.name} queue={m.renderQueue} deferred={m.FindPass("DEFERRED")}"
                    );
                }
            }
            enabled = false;
        }
    }
}

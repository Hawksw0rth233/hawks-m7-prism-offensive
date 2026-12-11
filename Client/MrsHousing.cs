using System.Collections.Generic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class MrsHousing : MonoBehaviour
    {
        readonly Dictionary<MeshRenderer, Material[]> originals =
            new Dictionary<MeshRenderer, Material[]>();
        readonly Dictionary<Material, Material> finishes = new Dictionary<Material, Material>();

        internal bool Sync(bool mounted)
        {
            if (!mounted)
            {
                Restore();
                return false;
            }
            if (originals.Count > 0)
                return true;
            var finishSource = Effects
                .Art()
                ?.LoadAsset<Material>("Assets/Generated/Mou_hydra_029.mat");
            if (!finishSource)
                return false;
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                // The game's prefab gives the body and switches slot zero at both LODs.
                // The near mesh carries the glass in slot one.
                var name = renderer.gameObject.name;
                if (!(name.StartsWith("scope_all_walther_mrs_LOD") || name.StartsWith("switch_")))
                    continue;
                var original = renderer.sharedMaterials;
                var replacement = (Material[])original.Clone();
                bool changed = false;
                for (int i = 0; i < original.Length; i++)
                {
                    var mat = original[i];
                    if (i != 0 || !mat)
                        continue;
                    if (!finishes.TryGetValue(mat, out var finish))
                    {
                        finish = new Material(finishSource.shader);
                        finish.mainTexture = mat.mainTexture;
                        finish.SetTexture(
                            "_LocalReflection",
                            finishSource.GetTexture("_LocalReflection")
                        );
                        finishes.Add(mat, finish);
                    }
                    replacement[i] = finish;
                    changed = true;
                }
                if (changed)
                {
                    originals.Add(renderer, original);
                    renderer.sharedMaterials = replacement;
                }
            }
            return originals.Count > 0;
        }

        void Restore()
        {
            foreach (var entry in originals)
                if (entry.Key)
                    entry.Key.sharedMaterials = entry.Value;
            originals.Clear();
            foreach (var mat in finishes.Values)
                Destroy(mat);
            finishes.Clear();
        }

        void OnDisable()
        {
            Restore();
        }
    }
}

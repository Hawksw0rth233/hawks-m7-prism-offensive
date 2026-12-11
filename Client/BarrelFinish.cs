using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class BarrelFinish : MonoBehaviour
    {
        private Material[] originals, owned;
        private Renderer target;
        internal Material[] GetMaterials(Renderer renderer)
        {
            if (owned != null) return owned;
            target = renderer;
            originals = renderer.sharedMaterials;
            owned = (Material[])originals.Clone();
            for (int i = 0; i < owned.Length; i++)
                if (owned[i] && owned[i].HasProperty("_Seed")) owned[i] = new Material(originals[i]);
            renderer.sharedMaterials = owned;
            return owned;
        }
        private void OnDestroy()
        {
            if (owned == null) return;
            if (target) target.sharedMaterials = originals;
            for (int i = 0; i < owned.Length; i++) if (owned[i] != originals[i]) Destroy(owned[i]);
        }
    }
}

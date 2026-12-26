using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed partial class MrsHousing
    {
        static AssetBundle coatBundle;
        static Shader coatShader;
        readonly List<(Renderer Renderer, int Slot, Material Original, Material Painted)> coats =
            new();

        static bool LoadCoat()
        {
            if (coatShader)
                return true;
            if (!coatBundle)
                coatBundle = AssetBundle.LoadFromFile(
                    Path.Combine(
                        Path.GetDirectoryName(typeof(MrsHousing).Assembly.Location),
                        "prism-coat.bundle"
                    )
                );
            if (!coatBundle)
                return false;
            var shader = coatBundle
                .LoadAsset(
                    "assets/prism/coat.shader",
                    Il2CppInterop.Runtime.Il2CppType.Of<Shader>()
                )
                ?.TryCast<Shader>();
            if (!shader || !shader.isSupported)
                return false;
            coatShader = shader;
            return true;
        }

        internal void Paint(string template, TemplateCatalog row, bool studio, bool thirdPerson)
        {
            ReleaseCoats();
            if (!LoadCoat())
                return;
            int index = Finish.Accent(row);
            var color = Finish.Tint(index);
            var surface = Effects
                .Art()
                ?.LoadAsset(
                    "Assets/Generated/Mou_hydra_029.mat",
                    Il2CppInterop.Runtime.Il2CppType.Of<Material>()
                )
                ?.TryCast<Material>();
            var reflection = surface ? surface.GetTexture("_LocalReflection") : null;
            var tint = new Vector4(color.r, color.g, color.b, index == 13 ? 1 : 0);
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var owner = renderer.GetComponentInParent<TemplateBinding>(true);
                if (!owner || owner.gameObject != gameObject)
                    continue;
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; ++i)
                {
                    var mat = materials[i];
                    if (
                        !mat
                        || !mat.HasProperty("_MainTex")
                        || mat.renderQueue >= 3000
                        || OpticalSurface(renderer.gameObject.name)
                        || OpticalSurface(mat.name)
                        || mat.HasProperty("_Reticle")
                    )
                        continue;
                    string name = mat.name.Replace(" (Instance)", "").Replace(" (Clone)", "");
                    if (
                        !CoatCatalog.Bands.TryGetValue(
                            $"{template}|{renderer.gameObject.name}|{i}|{name}",
                            out var band
                        )
                    )
                        continue;
                    var source = mat.GetTexture("_MainTex");
                    if (!source)
                        continue;
                    LensMasks.TryGetValue(name, out var mask);
                    if (renderer.gameObject.name.StartsWith("scope_30mm") && mask == null)
                        continue;
                    var protection =
                        mask == null
                            ? Texture2D.blackTexture
                            : coatBundle
                                .LoadAsset(mask, Il2CppInterop.Runtime.Il2CppType.Of<Texture2D>())
                                ?.TryCast<Texture2D>();
                    if (!protection)
                        continue;
                    var painted = new Material(coatShader)
                    {
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    painted.SetTexture("_MainTex", source);
                    painted.SetTextureScale("_MainTex", mat.GetTextureScale("_MainTex"));
                    painted.SetTextureOffset("_MainTex", mat.GetTextureOffset("_MainTex"));
                    if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap"))
                        painted.SetTexture("_OriginalNormal", mat.GetTexture("_BumpMap"));
                    if (mat.HasProperty("_SpecMap") && mat.GetTexture("_SpecMap"))
                        painted.SetTexture("_OriginalSpec", mat.GetTexture("_SpecMap"));
                    painted.SetTexture("_Protect", protection);
                    band.w = row.Color1 == 16 && row.Color2 == 17 ? 1f : 0f;
                    painted.SetVector("_Band", band);
                    if (reflection)
                        painted.SetTexture("_LocalReflection", reflection);
                    painted.SetFloat("_SpecialFinish", row.SpecialFinish);
                    painted.SetFloat("_ThirdPerson", thirdPerson ? (studio ? 2f : 1f) : 0f);
                    painted.SetVector("_Paint", tint);
                    painted.SetFloat("_PreviewStudio", studio && !thirdPerson ? 1f : 0f);
                    coats.Add((renderer, i, mat, painted));
                    materials[i] = painted;
                    changed = true;
                }
                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }

        void ReleaseCoats()
        {
            foreach (var entry in coats)
            {
                if (entry.Renderer)
                {
                    var current = entry.Renderer.sharedMaterials;
                    var active = entry.Slot < current.Length ? current[entry.Slot] : null;
                    if (
                        active
                        && (
                            active == entry.Painted
                            || (
                                active.shader == coatShader
                                && entry.Painted
                                && active.mainTexture == entry.Painted.mainTexture
                            )
                        )
                    )
                    {
                        current[entry.Slot] = entry.Original;
                        entry.Renderer.sharedMaterials = current;
                    }
                }
                if (entry.Painted)
                    Destroy(entry.Painted);
            }
            coats.Clear();
        }
    }
}

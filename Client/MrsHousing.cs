using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed partial class MrsHousing : MonoBehaviour
    {
        public MrsHousing(System.IntPtr pointer)
            : base(pointer) { }

        readonly Dictionary<Renderer, MaterialPropertyBlock[]> savedBlocks =
            new Dictionary<Renderer, MaterialPropertyBlock[]>();
        readonly Dictionary<Renderer, Material[]> originals =
            new Dictionary<Renderer, Material[]>();
        readonly Dictionary<Material, Material> finishes = new Dictionary<Material, Material>();

        static AssetBundle tubeBundle;
        static Shader tubeShader;
        static bool attempted;

        static Shader TubeShader()
        {
            if (tubeShader || attempted)
                return tubeShader;
            attempted = true;
            var path = Path.Combine(
                Path.GetDirectoryName(typeof(MrsHousing).Assembly.Location),
                "prism-tube.bundle"
            );
            if (File.Exists(path))
                tubeBundle = AssetBundle.LoadFromFile(path);
            if (tubeBundle)
                tubeShader = tubeBundle
                    .LoadAsset(
                        "assets/prism/tube.shader",
                        Il2CppInterop.Runtime.Il2CppType.Of<Shader>()
                    )
                    ?.TryCast<Shader>();
            if (!tubeShader || !tubeShader.isSupported)
            {
                Debug.LogWarning(
                    "[Prism] Tube shader unavailable. Keeping original scope materials."
                );
                tubeShader = null;
            }
            return tubeShader;
        }

        private static BepInEx.Configuration.ConfigEntry<bool> autoSkin;
        internal static bool AutoSkin => autoSkin?.Value ?? true;

        internal static void Configure(Plugin plugin)
        {
            autoSkin = plugin.Config.Bind(
                "Effects",
                "Prism calibrated fittings",
                true,
                "Apply the Prism finish to the Walther MRS, XM157 and calibrated 30 mm scopes, mounts and caps. Disable to restore their original materials."
            );
        }

        internal static bool IsTubePart(string kind) =>
            kind == "coat" || kind == "xm157" || kind == "ring30" || kind == "cap30";

        internal static bool Handles(string kind) => kind == "mrs" || IsTubePart(kind);

        // Native renderer names disambiguate shared atlases (Burris) and switches.
        // The first slot is the housing. JP also has a second metal mount slot.
        private static readonly Dictionary<string, HashSet<string>> Bodies = new Dictionary<
            string,
            HashSet<string>
        >
        {
            ["xm157"] = new HashSet<string>
            {
                "hawks_xm157_LOD0",
                "hawks_xm157_LOD1",
                "switch_000_LOD0",
            },
            ["ring30"] = new HashSet<string>
            {
                "mount_all_burris_ar_p_e_p_r_30mm_LOD0",
                "mount_all_burris_ar_p_e_p_r_30mm_LOD1",
                "mount_all_geissele_super_precision_30mm_LOD0",
                "mount_all_geissele_super_precision_30mm_LOD1",
                "mount_all_jp_enterprises_ftsm_30mm_LOD0",
                "mount_all_jp_enterprises_ftsm_30mm_LOD1",
                "mount_all_lobaev_dvl_std_LOD0",
                "mount_all_lobaev_dvl_std_LOD1",
                "mount_all_nightforce_x_treme_duty_ultralite_30mm_LOD0",
                "mount_all_nightforce_x_treme_duty_ultralite_30mm_LOD1",
                "mount_all_recknagel_era_tac_one_piece_mount_30mm_LOD0",
                "mount_all_recknagel_era_tac_one_piece_mount_30mm_LOD1",
                "mount_all_sig_alpha4_ultralight_30mm_LOD0",
                "mount_all_sig_alpha4_ultralight_30mm_LOD1",
            },
            ["cap30"] = new HashSet<string>
            {
                "mount_geissele_geissele_super_precision_top_ring_cap_30mm_LOD0",
                "mount_geissele_geissele_super_precision_top_ring_cap_30mm_LOD1",
                "mount_geissele_reptilia_rof_90_trijicon_30mm_LOD0",
                "mount_geissele_reptilia_rof_90_trijicon_30mm_LOD1",
            },
            ["mrs"] = new HashSet<string>
            {
                "scope_all_walther_mrs_LOD0",
                "scope_all_walther_mrs_LOD1",
                "switch_000_LOD0",
                "switch_001_LOD0",
                "switch_002_LOD0",
                "switch_003_LOD0",
            },
        };

        internal static bool Body(string kind, string name) =>
            Bodies.TryGetValue(kind, out var names) && names.Contains(name);

        private static Shader xmShader;
        private static Texture2D xmMask;

        private static Shader XmShader()
        {
            if (!TubeShader())
                return null;
            if (!xmShader)
                xmShader = tubeBundle
                    .LoadAsset(
                        "assets/prism/xm157.shader",
                        Il2CppInterop.Runtime.Il2CppType.Of<Shader>()
                    )
                    ?.TryCast<Shader>();
            if (!xmMask)
                xmMask = tubeBundle
                    .LoadAsset(
                        "assets/prism/xm157mask.png",
                        Il2CppInterop.Runtime.Il2CppType.Of<Texture2D>()
                    )
                    ?.TryCast<Texture2D>();
            return xmShader && xmShader.isSupported && xmMask ? xmShader : null;
        }

        // Coarse binding refresh only. A pooled renderer can lose its material independently of the item.
        internal bool Intact(string kind)
        {
            if (kind == "coat")
            {
                if (coats.Count == 0)
                    return false;
                foreach (var coat in coats)
                {
                    if (!coat.Renderer || !coat.Painted)
                        return false;
                    var current = coat.Renderer.sharedMaterials;
                    if (coat.Slot >= current.Length || current[coat.Slot] != coat.Painted)
                        return false;
                }
                return true;
            }
            if (originals.Count == 0)
                return false;
            foreach (var pair in originals)
            {
                if (!pair.Key)
                    return false;
                var current = pair.Key.sharedMaterials;
                for (int i = 0; i < pair.Value.Length; ++i)
                    if (
                        pair.Value[i]
                        && finishes.TryGetValue(pair.Value[i], out var expected)
                        && (!expected || i >= current.Length || current[i] != expected)
                    )
                        return false;
            }
            return true;
        }

        internal static bool OpticalSurface(string name)
        {
            var n = name.ToLowerInvariant();
            return n.Contains("glass")
                || n.Contains("lens")
                || n.Contains("linza")
                || n.Contains("reticle")
                || n.Contains("collimator")
                || n.Contains("_back_")
                || (n.StartsWith("scope_all_") && n.Contains("_lod1"));
        }

        internal bool Sync(string kind, bool mounted)
        {
            if (!mounted)
            {
                Restore();
                return false;
            }
            if (originals.Count > 0)
            {
                if (Intact(kind))
                    return true;
                Restore();
            }
            var finishSource = Effects
                .Art()
                ?.LoadAsset(
                    "Assets/Generated/Mou_hydra_029.mat",
                    Il2CppInterop.Runtime.Il2CppType.Of<Material>()
                )
                ?.TryCast<Material>();
            if (!finishSource)
                return false;
            bool muzzle = kind == Plugin.MuzzlePart;
            var shader =
                kind == "xm157" ? XmShader()
                : muzzle ? TubeShader() ?? finishSource.shader
                : finishSource.shader;
            if (!shader)
                return false;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                // The game's prefab gives the body and switches slot zero at both LODs.
                // The near mesh carries the glass in slot one.
                var name = renderer.gameObject.name;
                if (OpticalSurface(name))
                    continue;
                // Keep nested optics and muzzle devices under their own binding.
                if (renderer.GetComponentInParent<TemplateBinding>(true)?.gameObject != gameObject)
                    continue;
                bool mesh = renderer.TryCast<MeshRenderer>() != null;
                if (
                    muzzle
                        ? !mesh && !renderer.TryCast<SkinnedMeshRenderer>()
                        : !mesh || !Body(kind, name)
                )
                    continue;
                var original = renderer.sharedMaterials;
                Material[] replacement = original;
                replacement = (Material[])replacement.Clone();
                bool changed = false;
                for (int i = 0; i < original.Length; i++)
                {
                    var mat = original[i];
                    if (
                        !mat
                        || OpticalSurface(mat.name)
                        || mat.HasProperty("_Reticle")
                        || (
                            muzzle
                                ? mat.renderQueue >= 3000
                                : i != 0
                                    && !(
                                        i == 1 && name == "mount_all_jp_enterprises_ftsm_30mm_LOD0"
                                    )
                        )
                    )
                        continue;
                    if (kind == "xm157" && !mat.name.StartsWith("hawks_xm157_LOD"))
                        continue;
                    if (!finishes.TryGetValue(mat, out var finish))
                    {
                        finish = new Material(shader);
                        if (
                            (muzzle || kind == "xm157")
                            && mat.HasProperty("_BumpMap")
                            && finish.HasProperty("_OriginalNormal")
                        )
                            finish.SetTexture("_OriginalNormal", mat.GetTexture("_BumpMap"));
                        if (!muzzle || mat.HasProperty("_MainTex"))
                            finish.mainTexture = mat.mainTexture;
                        finish.SetTexture(
                            "_LocalReflection",
                            finishSource.GetTexture("_LocalReflection")
                        );
                        if (muzzle || IsTubePart(kind))
                        {
                            finish.SetTexture(
                                "_DiamondNCE",
                                finishSource.GetTexture("_DiamondNCE")
                            );
                            // The shader reads the red mask for primary hardware.
                            finish.SetTexture(
                                "_Packed",
                                kind == "xm157" ? xmMask : Texture2D.whiteTexture
                            );
                        }
                        finishes.Add(mat, finish);
                    }
                    replacement[i] = finish;
                    changed = true;
                }
                if (changed)
                {
                    var blocks = new MaterialPropertyBlock[original.Length];
                    for (int slot = 0; slot < original.Length; slot++)
                    {
                        if (original[slot] == replacement[slot])
                            continue;
                        var saved = new MaterialPropertyBlock();
                        renderer.GetPropertyBlock(saved, slot);
                        blocks[slot] = saved.isEmpty ? null : saved;
                    }
                    savedBlocks[renderer] = blocks;
                    originals.Add(renderer, original);
                    if (renderer.TryGetComponent<RendererFinish>(out var native))
                        native.enabled = false;
                    renderer.sharedMaterials = replacement;
                }
            }
            return originals.Count > 0;
        }

        // Preview rendering can clear per-renderer property blocks. Only write to the
        // privately owned replacement materials, never to an EFT material or shared asset.
        internal void SetMuzzleDefaults(TemplateCatalog row, bool preview, bool third)
        {
            int accent = Finish.Accent(row);
            foreach (var mat in finishes.Values)
            {
                if (!mat || !mat.HasProperty("_Seed"))
                    continue;
                mat.SetFloat("_Seed", .5f);
                mat.SetVector(
                    "_Pattern",
                    new Vector4(row.Material1, row.Material2, accent, accent)
                );
                mat.SetColor("_ChannelA", Finish.Tint(accent));
                mat.SetColor("_ChannelB", Finish.Tint(accent));
                mat.SetFloat("_SpecialFinish", row.SpecialFinish);
                mat.SetFloat("_UsePattern", row.Id == 15921 || row.SpecialFinish != 0 ? 0f : 1f);
                mat.SetFloat(
                    "_AttachmentTint",
                    Finish.AttachmentChannel(Plugin.MuzzlePart, row.Material1)
                );
                mat.SetFloat("_ThirdPerson", third ? (preview ? 2f : 1f) : 0f);
                mat.SetFloat("_PreviewStudio", preview && !third ? 1f : 0f);
            }
        }

        internal void Restore()
        {
            ReleaseCoats();
            if (originals.Count == 0)
                return;
            foreach (var entry in originals)
                if (entry.Key)
                {
                    var materials = entry.Key.sharedMaterials;
                    var blocks = savedBlocks[entry.Key];
                    for (int slot = 0; slot < materials.Length && slot < blocks.Length; slot++)
                    {
                        if (!materials[slot] || !finishes.ContainsValue(materials[slot]))
                            continue;
                        materials[slot] = entry.Value[slot];
                        entry.Key.SetPropertyBlock(blocks[slot], slot);
                    }
                    entry.Key.sharedMaterials = materials;
                    if (entry.Key.TryGetComponent<RendererFinish>(out var native))
                        native.enabled = false;
                }
            savedBlocks.Clear();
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

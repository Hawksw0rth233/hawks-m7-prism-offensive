using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal static class Finish
    {
        internal const string Weapon = "86518a7cd34b4af42aac79c6";
        static bool reportedMetalRevision;
        static readonly int Seed = Shader.PropertyToID("_Seed");
        static readonly Color[] Colors =
        {
            Color.white,
            new Color(.035f, .035f, .04f),
            Color.white,
            Color.gray,
            new Color(.86f, .08f, .07f),
            new Color(1, .37f, .06f),
            new Color(1, .83f, .09f),
            new Color(.12f, .74f, .25f),
            Color.cyan,
            new Color(.12f, .31f, .95f),
            new Color(.58f, .16f, .94f),
            new Color(.99f, .32f, .64f),
            Color.white,
            Color.white,
            new Color32(118, 74, 165, 255),
            new Color32(146, 224, 55, 255),
            new Color32(115, 54, 183, 255),
            new Color32(177, 124, 222, 255),
        };

        static bool matsForMrs(string name) =>
            name.StartsWith("scope_all_walther_mrs_LOD") || name.StartsWith("switch_");

        static Color Tint(int index) =>
            index >= 0 && index < Colors.Length ? Colors[index].linear : Color.white;

        internal static void Bind(
            GameObject go,
            string kind,
            int seed,
            bool preview,
            bool thirdPerson
        )
        {
            var row = TemplateCatalog.ById[seed];
            var block = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Nested attachments receive their own factory callback and seed.
                var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                if (
                    !mesh
                    || !(
                        (
                            kind == "longMag"
                            && (mesh.name == "longFollower" || mesh.name == "longSpring")
                        )
                        || mesh.name == kind
                        || (
                            (kind == "frontSight" || kind == "rearSight")
                            && (mesh.name == kind + "Up" || mesh.name == kind + "Down")
                        )
                        || (kind == "mrs" && matsForMrs(r.gameObject.name))
                        || ((kind == "mag" || kind == "longMag") && mesh.name == "prismCartridge")
                        || (kind == "lower" && (mesh.name == "selector" || mesh.name == "trigger"))
                        || (kind == "upper" && (mesh.name == "carrier" || mesh.name == "bolt"))
                        || (
                            kind == "mag"
                            && (
                                mesh.name == "spring"
                                || mesh.name == "follower"
                                || mesh.name == "guide"
                            )
                        )
                    )
                )
                    continue;
                var report = r.GetComponent<MetalDrawReport>();
                if (!report || report.Template != seed)
                {
                    if (!report)
                        report = r.gameObject.AddComponent<MetalDrawReport>();
                    report.Part = kind;
                    report.Template = seed;
                    report.enabled = true;
                }
                var mats = r.sharedMaterials;
                if (!reportedMetalRevision && kind == "guard")
                {
                    foreach (var material in mats)
                    {
                        if (!material || material.shader.name != "Hawks/Prism15921/Metal_Icon")
                            continue;
                        reportedMetalRevision = true;
                        int revision = material.HasProperty("_PrismRainCurveRevision") ? 1 : 0;
                        Debug.Log("[Prism] Loaded handguard metal rain curve revision " + revision);
                        break;
                    }
                }
                var pattern = new Vector4(row.Material1, row.Material2, row.Color1, row.Color2);
                float usePattern = row.Id == 15921 || row.SpecialFinish != 0 ? 0f : 1f;
                if (kind == "barrel" || kind == "guard" || kind == "muzzle")
                {
                    var finish = r.GetComponent<RendererFinish>()
                        ?? r.gameObject.AddComponent<RendererFinish>();
                    finish.Bind(
                        r,
                        mats,
                        pattern,
                        Tint(row.Color1),
                        Tint(row.Color2),
                        row.SpecialFinish,
                        usePattern,
                        thirdPerson ? (preview ? 2f : 1f) : 0f,
                        preview && !thirdPerson ? 1f : 0f
                    );
                    continue;
                }
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty(Seed))
                        continue;
                    r.GetPropertyBlock(block, i);
                    if (
                        block.GetFloat(Seed) == .5f
                        && block.GetVector("_Pattern") == pattern
                        && block.GetFloat("_SpecialFinish") == row.SpecialFinish
                        && block.GetFloat("_UsePattern") == usePattern
                        && block.GetFloat("_ThirdPerson")
                            == (thirdPerson ? (preview ? 2f : 1f) : 0f)
                        && block.GetFloat("_PreviewStudio") == (preview && !thirdPerson ? 1f : 0f)
                        && block.GetFloat("_AttachmentTint")
                            == (
                                kind == "mrs" ? 2
                                : kind == "hydra" ? 1
                                : 0
                            )
                        && block.GetColor("_ChannelA") == Tint(row.Color1)
                        && block.GetColor("_ChannelB") == Tint(row.Color2)
                        && (mesh.name != "prismCartridge" || block.GetFloat("_RoundRegion") == i)
                    )
                        continue;
                    block.SetFloat(Seed, .5f);
                    block.SetFloat(
                        "_AttachmentTint",
                        kind == "mrs" ? 2
                            : kind == "hydra" ? 1
                            : 0
                    );
                    block.SetFloat("_ThirdPerson", thirdPerson ? (preview ? 2f : 1f) : 0f);
                    block.SetFloat("_PreviewStudio", preview && !thirdPerson ? 1f : 0f);
                    block.SetColor("_ChannelA", Tint(row.Color1));
                    block.SetColor("_ChannelB", Tint(row.Color2));
                    block.SetVector("_Pattern", pattern);
                    block.SetFloat("_SpecialFinish", row.SpecialFinish);
                    block.SetFloat("_UsePattern", usePattern);
                    if (mesh.name == "prismCartridge")
                        block.SetFloat("_RoundRegion", i);
                    r.SetPropertyBlock(block, i);
                    block.Clear();
                }
            }
        }
    }
}

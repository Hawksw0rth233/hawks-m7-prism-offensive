using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal static class Finish
    {
        internal const string Weapon = "86518a7cd34b4af42aac79c6";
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

        internal static Color Tint(int index) =>
            index >= 0 && index < Colors.Length ? Colors[index].linear : Color.white;

        // Shader channel 1 selects A and channel 2 selects B. A finish includes
        // its color, film and facet response, so route the entire channel together.
        internal static int Accent(TemplateCatalog row) =>
            row.Color1 <= 3 && row.Color2 > 3 ? row.Color2
            : row.Color1 == 0 ? row.Color2
            : row.Color1;

        internal static float AttachmentChannel(string kind, int materialA)
        {
            switch (kind)
            {
                case "ring30":
                case "cap30":
                    return materialA == 1 ? 1f : 2f;
                case "muzzle":
                case Plugin.MuzzlePart:
                    return materialA == 1 ? 2f : 1f;
                case "xm157":
                case "hydra":
                    return 1f;
                case "mrs":
                    return 2f;
                default:
                    return 0f;
            }
        }

        internal static void Bind(
            GameObject go,
            string kind,
            int seed,
            bool preview,
            bool thirdPerson
        )
        {
            var row = TemplateCatalog.ById[seed];
            float attachment = AttachmentChannel(kind, row.Material1);
            var block = new MaterialPropertyBlock();
            bool muzzle = kind == Plugin.MuzzlePart;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                // Nested attachments receive their own factory callback and seed.
                var skin = r.TryCast<SkinnedMeshRenderer>();
                if (!r.TryCast<MeshRenderer>() && !(muzzle && skin))
                    continue;
                if (muzzle && r.GetComponentInParent<TemplateBinding>(true)?.gameObject != go)
                    continue;
                var mesh = skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (
                    !mesh
                    || !(
                        (
                            kind == "longMag"
                            && (mesh.name == "longFollower" || mesh.name == "longSpring")
                        )
                        || muzzle
                        || mesh.name == kind
                        || (
                            (kind == "frontSight" || kind == "rearSight")
                            && (mesh.name == kind + "Up" || mesh.name == kind + "Down")
                        )
                        || (
                            MrsHousing.Body(kind, r.gameObject.name)
                            && r.GetComponentInParent<TemplateBinding>(true)?.gameObject == go
                        )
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
                var mats = r.sharedMaterials;
                var pattern = new Vector4(row.Material1, row.Material2, row.Color1, row.Color2);
                float usePattern = row.Id == 15921 || row.SpecialFinish != 0 ? 0f : 1f;
                bool device = muzzle || kind == "muzzle";
                if (device || kind == "barrel" || kind == "guard" || MrsHousing.Handles(kind))
                {
                    if (
                        (device || MrsHousing.Handles(kind))
                        && MrsHousing.OpticalSurface(r.gameObject.name)
                    )
                        continue;
                    if (device)
                    {
                        int accent = Accent(row);
                        pattern.z = pattern.w = accent;
                    }
                    var finish = r.GetComponent<RendererFinish>()
                        ?? r.gameObject.AddComponent<RendererFinish>();
                    finish.enabled = true;
                    finish.Bind(
                        r,
                        mats,
                        pattern,
                        Tint((int)pattern.z),
                        Tint((int)pattern.w),
                        row.SpecialFinish,
                        usePattern,
                        attachment,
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
                        && block.GetFloat("_AttachmentTint") == attachment
                        && block.GetColor("_ChannelA") == Tint(row.Color1)
                        && block.GetColor("_ChannelB") == Tint(row.Color2)
                        && (mesh.name != "prismCartridge" || block.GetFloat("_RoundRegion") == i)
                    )
                        continue;
                    block.SetFloat(Seed, .5f);
                    block.SetFloat("_AttachmentTint", attachment);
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

using EFT.InventoryLogic;
using UnityEngine;
namespace Hawks.Prism.Client
{
    internal static class Finish
    {
        internal const string Weapon = "86518a7cd34b4af42aac79c6";
        static readonly int Seed = Shader.PropertyToID("_Seed");
        static readonly Color[] Colors = {
            Color.white, new Color(.035f,.035f,.04f), Color.white, Color.gray,
            new Color(.86f,.08f,.07f), new Color(1,.37f,.06f), new Color(1,.83f,.09f),
            new Color(.12f,.74f,.25f), Color.cyan, new Color(.12f,.31f,.95f),
            new Color(.58f,.16f,.94f), new Color(.99f,.32f,.64f)
        };
        static bool matsForMrs(string name) => name.StartsWith("scope_all_walther_mrs_LOD") || name.StartsWith("switch_");
        static Color Tint(int index) => index >= 0 && index < Colors.Length ? Colors[index].linear : Color.white;
        internal static void Bind(GameObject go, string kind, int seed, bool preview, bool thirdPerson)
        {
            var row = TemplateCatalog.ById[seed];
            var block = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Nested attachments receive their own factory callback and seed.
                var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh || !((kind == "longMag" && (mesh.name == "longFollower" || mesh.name == "longSpring")) || mesh.name == kind || ((kind == "frontSight" || kind == "rearSight") && (mesh.name == kind + "Up" || mesh.name == kind + "Down")) || (kind == "mrs" && matsForMrs(r.gameObject.name)) || ((kind == "mag" || kind == "longMag") && mesh.name == "prismCartridge") || (kind == "lower" && (mesh.name == "selector" || mesh.name == "trigger")) || (kind == "upper" && (mesh.name == "carrier" || mesh.name == "bolt")) || (kind == "mag" && (mesh.name == "spring" || mesh.name == "follower" || mesh.name == "guide")))) continue;
                // HotObject replaces the entire per-slot block on temperature updates.
                // Put the barrel finish on owned materials beneath that block.
                var barrel = kind == "barrel" ? (r.GetComponent<BarrelFinish>() ?? r.gameObject.AddComponent<BarrelFinish>()) : null;
                var mats = barrel ? barrel.GetMaterials(r) : r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty(Seed)) continue;
                    var pattern = new Vector4(row.Material1, row.Material2, row.Color1, row.Color2);
                    float usePattern = row.Id == 15921 || row.SpecialFinish != 0 ? 0f : 1f;
                    if (barrel)
                    {
                        var mat = mats[i];
                        mat.SetFloat(Seed, .5f);
                        mat.SetFloat("_ThirdPerson", thirdPerson ? (preview ? 2f : 1f) : 0f);
                        mat.SetFloat("_PreviewStudio", preview && !thirdPerson ? 1f : 0f);
                        mat.SetColor("_ChannelA", Tint(row.Color1));
                        mat.SetColor("_ChannelB", Tint(row.Color2));
                        mat.SetVector("_Pattern", pattern);
                        mat.SetFloat("_SpecialFinish", row.SpecialFinish);
                        mat.SetFloat("_UsePattern", usePattern);
                        continue;
                    }
                    r.GetPropertyBlock(block, i);
                    if (block.GetFloat(Seed) == .5f && block.GetVector("_Pattern") == pattern
                        && block.GetFloat("_SpecialFinish") == row.SpecialFinish
                        && block.GetFloat("_UsePattern") == usePattern
                        && block.GetFloat("_ThirdPerson") == (thirdPerson ? (preview ? 2f : 1f) : 0f)
                        && block.GetFloat("_PreviewStudio") == (preview && !thirdPerson ? 1f : 0f)
                        && block.GetFloat("_AttachmentTint") == (kind == "mrs" ? 2 : kind == "hydra" ? 1 : 0)
                        && block.GetColor("_ChannelA") == Tint(row.Color1) && block.GetColor("_ChannelB") == Tint(row.Color2)
                        && (mesh.name != "prismCartridge" || block.GetFloat("_RoundRegion") == i)) continue;
                    block.SetFloat(Seed, .5f);
                    block.SetFloat("_AttachmentTint", kind == "mrs" ? 2 : kind == "hydra" ? 1 : 0);
                    block.SetFloat("_ThirdPerson", thirdPerson ? (preview ? 2f : 1f) : 0f);
                    block.SetFloat("_PreviewStudio", preview && !thirdPerson ? 1f : 0f);
                    block.SetColor("_ChannelA", Tint(row.Color1));
                    block.SetColor("_ChannelB", Tint(row.Color2));
                    block.SetVector("_Pattern", pattern);
                    block.SetFloat("_SpecialFinish", row.SpecialFinish);
                    block.SetFloat("_UsePattern", usePattern);
                    if (mesh.name == "prismCartridge") block.SetFloat("_RoundRegion", i);
                    r.SetPropertyBlock(block, i); block.Clear();
                }
            }
        }
    }
}

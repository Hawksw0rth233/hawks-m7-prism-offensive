using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class RendererFinish : MonoBehaviour
    {
        public RendererFinish(System.IntPtr pointer)
            : base(pointer) { }

        static readonly int Seed = Shader.PropertyToID("_Seed"),
            Pattern = Shader.PropertyToID("_Pattern"),
            A = Shader.PropertyToID("_ChannelA"),
            B = Shader.PropertyToID("_ChannelB"),
            Special = Shader.PropertyToID("_SpecialFinish"),
            Use = Shader.PropertyToID("_UsePattern"),
            Attachment = Shader.PropertyToID("_AttachmentTint"),
            Third = Shader.PropertyToID("_ThirdPerson"),
            Preview = Shader.PropertyToID("_PreviewStudio");
        Renderer target;
        Material[] slots;
        MaterialPropertyBlock block;
        Vector4 pattern;
        Color a,
            b;
        float attachment,
            special,
            use,
            third,
            preview;

        internal void Bind(
            Renderer renderer,
            Material[] materials,
            Vector4 finish,
            Color primary,
            Color secondary,
            float specialFinish,
            float usePattern,
            float attachmentTint,
            float thirdPerson,
            float studio
        )
        {
            target = renderer;
            slots = materials;
            pattern = finish;
            a = primary;
            b = secondary;
            special = specialFinish;
            use = usePattern;
            attachment = attachmentTint;
            third = thirdPerson;
            preview = studio;
            if (block == null)
                block = new MaterialPropertyBlock();
            Apply();
        }

        // The game can replace a barrel, handguard or muzzle material slot property block.
        // Restore the template before drawing while preserving other properties.
        void OnWillRenderObject() => Apply();

        internal void Apply()
        {
            if (!target)
                return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i] || !slots[i].HasProperty(Seed))
                    continue;
                target.GetPropertyBlock(block, i);
                if (
                    block.GetFloat(Seed) == .5f
                    && block.GetVector(Pattern) == pattern
                    && block.GetColor(A) == a
                    && block.GetColor(B) == b
                    && block.GetFloat(Special) == special
                    && block.GetFloat(Use) == use
                    && block.GetFloat(Attachment) == attachment
                    && block.GetFloat(Third) == third
                    && block.GetFloat(Preview) == preview
                )
                    continue;
                block.SetFloat(Seed, .5f);
                block.SetVector(Pattern, pattern);
                block.SetColor(A, a);
                block.SetColor(B, b);
                block.SetFloat(Special, special);
                block.SetFloat(Use, use);
                block.SetFloat(Attachment, attachment);
                block.SetFloat(Third, third);
                block.SetFloat(Preview, preview);
                target.SetPropertyBlock(block, i);
            }
        }
    }
}

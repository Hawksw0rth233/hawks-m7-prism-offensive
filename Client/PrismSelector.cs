using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class PrismSelector : MonoBehaviour
    {
        public PrismSelector(System.IntPtr pointer)
            : base(pointer) { }

        // Source Bone012 pivot and mark directions measured in the receiver mesh frame.
        static readonly Vector3 Pivot = new Vector3(-.0000065f, .0057045f, -.0042926f);
        const float Auto = -180f,
            Single = Auto - 90f,
            BakedMeshRotation = -44.25f;
        Transform[] levers;
        Weapon weapon;
        float angle,
            from,
            target,
            start;
        bool moving;

        internal void Bind(Weapon item)
        {
            if (levers == null || levers.Length == 0)
                levers = System.Array.FindAll<Transform>(
                    GetComponentsInChildren<Transform>(true),
                    t =>
                        t.name.StartsWith("spear_selector_LOD", System.StringComparison.Ordinal)
                        && t.parent
                        && t.parent.name == "mod_selector"
                );
            weapon = item;
            angle = target = ModeAngle();
            moving = false;
            Draw();
        }

        float ModeAngle() => weapon.SelectedFireMode == Weapon.EFireMode.fullauto ? Auto : Single;

        void LateUpdate()
        {
            if (weapon == null)
                return;
            float desired = ModeAngle();
            if (desired != target)
            {
                from = angle;
                target = desired;
                start = Time.time;
                moving = true;
            }
            if (moving)
            {
                // Both native switch clips turn at frames 8..11 (30 fps).
                float frame = Mathf.Clamp((Time.time - start) * 30f - 8f, 0f, 3f);
                float t =
                    frame < 1f ? frame * .2592f
                    : frame < 2f ? Mathf.Lerp(.2592f, .7407f, frame - 1f)
                    : Mathf.Lerp(.7407f, 1f, frame - 2f);
                angle = Mathf.Lerp(from, target, t);
                moving = frame < 3f;
            }
            Draw();
        }

        void Draw()
        {
            Quaternion sourceTurn = Quaternion.AngleAxis(angle, Vector3.right);
            Quaternion meshTurn = Quaternion.AngleAxis(angle - BakedMeshRotation, Vector3.right);
            Vector3 offset = Pivot - sourceTurn * Pivot;
            foreach (var lever in levers)
            {
                if (!lever)
                    continue;
                // The driver remains animated by SPEAR. Express the corrected visual
                // in its parent frame so its rotation is not applied a second time.
                Quaternion inverse = Quaternion.Inverse(lever.parent.localRotation);
                lever.localRotation = inverse * meshTurn;
                lever.localPosition = inverse * offset;
            }
        }
    }
}

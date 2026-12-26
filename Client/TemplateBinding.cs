using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class TemplateBinding : MonoBehaviour
    {
        public TemplateBinding(System.IntPtr pointer)
            : base(pointer) { }

        private Item item;
        private string kind;
        private Dictionary<string, int> snapshot;
        private Item lastReceiver;
        private int applied;
        private bool wasPreview;
        private bool wasThirdPerson;
        private TemplateBinding previewOwner;

        private List<Transform> previewSlots;
        private Transform inferredSlot;

        // Inspection clones can be assembled after CreateItemAsync, with no usable item address.
        // Only adopt a model below this rifle's actual muzzle socket. A later factory binding wins.
        private void BindPreviewChild()
        {
            if (previewSlots == null)
            {
                previewSlots = new List<Transform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    var slot = transform.GetChild(i);
                    if (
                        slot.name == "mod_muzzle"
                        || slot.name.StartsWith(
                            "mod_muzzle_",
                            System.StringComparison.OrdinalIgnoreCase
                        )
                    )
                        previewSlots.Add(slot);
                }
            }
            foreach (var socket in previewSlots)
                BindSocket(socket);
        }

        private void BindSocket(Transform previewSlot)
        {
            if (!previewSlot || previewSlot.childCount != 1)
                return;
            var child = previewSlot.GetChild(0);
            var binding = child.GetComponent<TemplateBinding>();
            if (binding && binding.item != null)
                return;

            var attachment = Plugin.PreviewMuzzle(item, previewSlot.name);
            if (attachment == null || attachment.Pointer == item.Pointer)
                return;
            if (!binding)
                binding = child.gameObject.AddComponent<TemplateBinding>();
            binding.Bind(
                attachment.StringTemplateId == Plugin.Brake ? "muzzle" : Plugin.MuzzlePart,
                attachment,
                snapshot
            );
            binding.inferredSlot = previewSlot;
        }

        internal void Bind(string part, Item instance, Dictionary<string, int> templates)
        {
            ReleaseMuzzle();
            inferredSlot = null;
            previewSlots = null;
            kind = part;
            item = instance;
            snapshot = templates;
            BeginAssembly();
            if (kind == "lower" && instance?.TryCast<Weapon>() is Weapon selectorWeapon)
                (GetComponent<PrismSelector>() ?? gameObject.AddComponent<PrismSelector>()).Bind(
                    selectorWeapon
                );
            if (kind == "upper" && !GetComponent<UpperAction>())
                gameObject.AddComponent<UpperAction>();
            Refresh();
        }

        internal void ReleaseMuzzle()
        {
            if (kind != Plugin.MuzzlePart && !inferredSlot)
                return;
            GetComponent<MrsHousing>()?.Restore();
            inferredSlot = null;
            item = null;
            kind = null;
            previewOwner = null;
            lastReceiver = null;
            applied = 0;
        }

        private void OnEnable()
        {
            BeginAssembly();
            if (item != null)
                Refresh();
        }

        private void OnTransformParentChanged()
        {
            if (inferredSlot && transform.parent != inferredSlot)
                ReleaseMuzzle();
            previewOwner = null;
            BeginAssembly();
        }

        private float nextRefresh;
        private float settleUntil;

        private void BeginAssembly()
        {
            applied = 0;
            nextRefresh = 0;
            settleUntil = Time.unscaledTime + 2f;
        }

        private void LateUpdate()
        {
            bool preview = gameObject.layer == LayersMaskController.WeaponPreview;
            if (
                (kind == Plugin.MuzzlePart || kind == "muzzle")
                && previewOwner
                && previewOwner.gameObject.layer == LayersMaskController.WeaponPreview
            )
                preview = true;
            if (preview == wasPreview && Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + .20f;
            Refresh();
        }

        private void Refresh()
        {
            if (item == null)
                return;
            bool preview = gameObject.layer == LayersMaskController.WeaponPreview;
            if (MrsHousing.Handles(kind) && !MrsHousing.AutoSkin)
            {
                if (TryGetComponent<MrsHousing>(out var housing))
                    housing.Restore();
                applied = 0;
                wasPreview = preview;
                return;
            }
            bool prismMagazine = kind == "mag" || kind == "longMag";
            bool muzzle = kind == Plugin.MuzzlePart;
            var receiver = muzzle ? Plugin.MuzzleReceiver(item) : Plugin.Receiver(item, live: true);
            if (
                (
                    preview
                    || prismMagazine
                    || kind == "barrel"
                    || muzzle
                    || kind == "muzzle"
                    || MrsHousing.Handles(kind)
                )
                && kind != "lower"
            )
            {
                if (!previewOwner || !transform.IsChildOf(previewOwner.transform))
                {
                    previewOwner = null;
                    for (var p = transform.parent; p; p = p.parent)
                    {
                        var binding = p.GetComponent<TemplateBinding>();
                        if (binding && binding.kind == "lower")
                        {
                            previewOwner = binding;
                            break;
                        }
                    }
                }
                if (previewOwner && previewOwner.item?.TryCast<Weapon>() is Weapon owner)
                    receiver = owner;
            }
            // The preview can assign the weapon layer before copying it to accessories.
            if (
                (muzzle || kind == "muzzle")
                && previewOwner
                && previewOwner.gameObject.layer == LayersMaskController.WeaponPreview
            )
                preview = true;
            if (
                inferredSlot
                && (
                    !previewOwner
                    || transform.parent != inferredSlot
                    || previewOwner.gameObject.layer != LayersMaskController.WeaponPreview
                )
            )
            {
                ReleaseMuzzle();
                return;
            }
            if ((muzzle || MrsHousing.Handles(kind)) && receiver == null)
            {
                GetComponent<MrsHousing>()?.Restore();
                applied = 0;
                return;
            }
            snapshot = Plugin.RefreshMissing(
                previewOwner && previewOwner.item != null ? previewOwner.item : item,
                snapshot
            );
            int ownerSeed =
                (preview || muzzle || kind == "muzzle" || MrsHousing.Handles(kind))
                && previewOwner
                && previewOwner.item != null
                    ? Plugin.Seed(previewOwner.item, snapshot)
                    : 0;
            if (preview && Plugin.TryBuildTemplateSource(transform, out var buildSource))
                ownerSeed =
                    buildSource == null
                        ? TemplateCatalog.Loose
                        : Plugin.Seed(buildSource, snapshot);
            var wearer = preview ? null : GetComponentInParent<EFT.Player>();
            bool characterPreview = GetComponentInParent<EFT.UI.PlayerModelView>(true) != null;
            bool thirdPerson =
                characterPreview
                || (
                    wearer
                    && (!wearer.IsYourPlayer || wearer.PointOfView == EFT.EPointOfView.ThirdPerson)
                );
            preview |= characterPreview;
            if (
                previewOwner
                && previewOwner.gameObject.layer == LayersMaskController.WeaponPreview
                && (kind == "barrel" || kind == "muzzle" || muzzle)
            )
                BindPreviewChild();
            int resolved = ownerSeed != 0 ? ownerSeed : Plugin.Seed(item, snapshot);
            if ((kind == "coat" || prismMagazine) && previewOwner)
            {
                // Never choose a temporary skin from an accessory clone during equip.
                if (previewOwner.applied == 0)
                    return;
                resolved = previewOwner.applied;
            }
            if (
                applied == resolved
                && wasThirdPerson == thirdPerson
                && wasPreview == preview
                && lastReceiver?.Pointer == receiver?.Pointer
                && (
                    !(muzzle || MrsHousing.Handles(kind))
                    || (TryGetComponent<MrsHousing>(out var existing) && existing.Intact(kind))
                )
            )
            {
                if (
                    kind != "coat"
                    && (!preview || muzzle || kind == "muzzle")
                    && Time.unscaledTime <= settleUntil
                )
                    Finish.Bind(gameObject, kind, resolved, preview, thirdPerson);
                return;
            }
            settleUntil = Time.unscaledTime + 2f;
            wasPreview = preview;
            wasThirdPerson = thirdPerson;
            lastReceiver = receiver;
            applied = resolved;
            if ((kind == "mag" || kind == "longMag") && item?.TryCast<Magazine>() is Magazine mag)
                (
                    GetComponent<PrismCartridges>() ?? gameObject.AddComponent<PrismCartridges>()
                ).Bind(mag);
            if (kind == "coat")
            {
                var paint = GetComponent<MrsHousing>() ?? gameObject.AddComponent<MrsHousing>();
                paint.Paint(
                    item.StringTemplateId,
                    TemplateCatalog.ById[applied],
                    preview,
                    thirdPerson
                );
                return;
            }
            if (muzzle || MrsHousing.Handles(kind))
            {
                var housing = GetComponent<MrsHousing>() ?? gameObject.AddComponent<MrsHousing>();
                if (!housing.Sync(kind, receiver != null || previewOwner))
                {
                    if (receiver != null || previewOwner)
                        applied = 0;
                    return;
                }
            }
            if (muzzle)
                GetComponent<MrsHousing>()
                    .SetMuzzleDefaults(TemplateCatalog.ById[applied], preview, thirdPerson);
            Finish.Bind(gameObject, kind, applied, preview, thirdPerson);
            if (kind == "lower" || kind == "upper" || kind == "guard" || kind == "longMag")
                (GetComponent<SourceHologram>() ?? gameObject.AddComponent<SourceHologram>()).Bind(
                    kind,
                    receiver?.TryCast<Weapon>(),
                    TemplateCatalog.ById[applied],
                    item?.StringTemplateId == "3ca52286cfec79306b530e30"
                );
        }
    }
}

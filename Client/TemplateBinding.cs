using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class TemplateBinding : MonoBehaviour
    {
        private Item item;
        private string kind;
        private Dictionary<string, int> snapshot;
        private Item lastReceiver;
        private int applied;
        private bool wasPreview;
        private bool wasThirdPerson;
        private TemplateBinding previewOwner;

        internal void Bind(string part, Item instance, Dictionary<string, int> templates)
        {
            kind = part;
            item = instance;
            snapshot = templates;
            BeginAssembly();
            if (kind == "lower" && instance is Weapon selectorWeapon)
                (GetComponent<PrismSelector>() ?? gameObject.AddComponent<PrismSelector>()).Bind(
                    selectorWeapon
                );
            if (kind == "upper" && !GetComponent<UpperAction>())
                gameObject.AddComponent<UpperAction>();
            Refresh();
        }

        private void OnEnable()
        {
            BeginAssembly();
            if (item != null)
                Refresh();
        }

        private void OnTransformParentChanged()
        {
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
            if (preview == wasPreview && Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + .20f;
            Refresh();
        }

        private void Refresh()
        {
            if (item == null)
                return;
            var receiver = Plugin.Receiver(item, live: true);
            bool preview = gameObject.layer == LayersMaskController.WeaponPreview;
            if ((preview || kind == "mrs") && kind != "lower")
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
                if (previewOwner && previewOwner.item is Weapon owner)
                    receiver = owner;
            }
            snapshot = Plugin.RefreshMissing(
                previewOwner && previewOwner.item != null ? previewOwner.item : item,
                snapshot
            );
            int ownerSeed =
                (preview || kind == "mrs") && previewOwner && previewOwner.item != null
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
            int resolved = ownerSeed != 0 ? ownerSeed : Plugin.Seed(item, snapshot);
            if (
                applied == resolved
                && wasThirdPerson == thirdPerson
                && wasPreview == preview
                && ReferenceEquals(lastReceiver, receiver)
            )
            {
                if (!preview && Time.unscaledTime <= settleUntil)
                    Finish.Bind(gameObject, kind, resolved, preview, thirdPerson);
                return;
            }
            settleUntil = Time.unscaledTime + 2f;
            wasPreview = preview;
            wasThirdPerson = thirdPerson;
            lastReceiver = receiver;
            applied = resolved;
            if ((kind == "mag" || kind == "longMag") && item is Magazine mag)
                (
                    GetComponent<PrismCartridges>() ?? gameObject.AddComponent<PrismCartridges>()
                ).Bind(mag);
            if (kind == "mrs")
            {
                var housing = GetComponent<MrsHousing>() ?? gameObject.AddComponent<MrsHousing>();
                if (!housing.Sync(receiver != null || previewOwner))
                {
                    if (receiver != null || previewOwner)
                        applied = 0;
                    return;
                }
            }
            Finish.Bind(gameObject, kind, applied, preview, thirdPerson);
            if (kind == "lower" || kind == "upper" || kind == "guard" || kind == "longMag")
                (GetComponent<SourceHologram>() ?? gameObject.AddComponent<SourceHologram>()).Bind(
                    kind,
                    receiver as Weapon,
                    TemplateCatalog.ById[applied],
                    item?.StringTemplateId == "3ca52286cfec79306b530e30"
                );
        }
    }
}

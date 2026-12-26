using System;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class PrismCartridges : MonoBehaviour
    {
        public PrismCartridges(System.IntPtr pointer)
            : base(pointer) { }

        private static BepInEx.Configuration.ConfigEntry<bool> replace;
        internal static bool Replace => replace?.Value ?? true;
        private Transform[] anchors;
        private bool? lastMode;
        private Transform[] rounds;

        internal static void Configure(Plugin plugin)
        {
            replace = plugin.Config.Bind(
                "Effects",
                "Replace cartridge models",
                true,
                "Show Prism cartridges in Prism magazines. Turn off to display the loaded ammunition's own models."
            );
        }

        private Magazine magazine;
        internal bool IsSpear => magazine?.StringTemplateId == LongMagazineFeed.SpearId;
        private int shown = -1;

        internal static Weapon HeldWeapon(Transform model)
        {
            var hands =
                Singleton<GameWorld>.Instance?.MainPlayer?.HandsController?.TryCast<Player.FirearmController>();
            var root = hands?._weaponPrefab;
            if (!root || !model.IsChildOf(root.transform))
                return null;
            return hands.Item?.TryCast<Weapon>();
        }

        internal void Bind(Magazine item)
        {
            magazine = item;
            if (rounds == null)
                rounds = GetComponentsInChildren<Transform>(true)
                    .Where(node =>
                        node.name.StartsWith("PrismCartridge_", StringComparison.Ordinal)
                    )
                    .OrderBy(node => node.name, StringComparer.Ordinal)
                    .ToArray();
            if (anchors == null)
                anchors = GetComponentsInChildren<Transform>(true)
                    .Where(t =>
                        t.name.StartsWith("patron_", StringComparison.Ordinal)
                        && int.TryParse(t.name.Substring(7), out _)
                    )
                    .ToArray();
            lastMode = null;
            shown = -1;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (magazine == null || rounds == null)
                return;
            if (!ApplyMode(Replace))
                return;
            DisplayRounds(RoundCount(transform, magazine));
        }

        internal static int RoundCount(Transform model, Magazine item)
        {
            var live = HeldWeapon(model)?.GetCurrentMagazine();
            if (live != null && (live.Pointer == item.Pointer || live.Id.Equals(item.Id)))
                return live.Count;
            if (item.StringTemplateId == LongMagazineFeed.SpearId)
                return Plugin.PreviewSource(item)?.TryCast<Magazine>()?.Count ?? item.Count;
            return item.Count;
        }

        private bool ApplyMode(bool usePrism)
        {
            if (lastMode != usePrism)
            {
                lastMode = usePrism;
                // EFT still populates these sockets. The original bundles hide them at zero scale.
                foreach (var anchor in anchors)
                    if (anchor)
                        anchor.localScale = usePrism ? Vector3.zero : Vector3.one;
                foreach (var round in rounds)
                    if (round)
                        round.gameObject.SetActive(false);
                shown = -1;
            }
            return usePrism;
        }

        private void DisplayRounds(int count)
        {
            if (shown == count)
                return;
            shown = count;
            for (int i = 0; i < rounds.Length; i++)
                rounds[i].gameObject.SetActive(i < count);
        }
    }
}

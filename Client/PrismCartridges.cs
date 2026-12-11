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
        private Transform[] rounds;
        private Magazine magazine;
        private int shown = -1;

        internal static Weapon HeldWeapon(Transform model)
        {
            var hands =
                Singleton<GameWorld>.Instance?.MainPlayer?.HandsController
                as Player.FirearmController;
            var root = hands?._weaponPrefab;
            if (!root || !model.IsChildOf(root.transform))
                return null;
            return hands.Item as Weapon;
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
            shown = -1;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (magazine == null || rounds == null)
                return;
            var current = HeldWeapon(transform)?.GetCurrentMagazine();
            int count =
                current?.StringTemplateId == magazine.StringTemplateId
                    ? current.Count
                    : magazine.Count;
            if (shown == count)
                return;
            shown = count;
            for (int i = 0; i < rounds.Length; i++)
                rounds[i].gameObject.SetActive(i < count);
        }
    }
}

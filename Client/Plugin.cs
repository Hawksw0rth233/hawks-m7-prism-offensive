using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BepInEx;
using Diz.Jobs;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using Newtonsoft.Json;
using SPT.Common.Http;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hawks.Prism.Client
{
    [BepInPlugin("team.aminus.m7-prism.client", "Hawks's M7 Prism Offensive", "0.1.5")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static readonly Dictionary<string, string> Kinds = new Dictionary<string, string>
        {
            { "570fd721d2720bc5458b4596", "mrs" },
            { "b5a291ca29a2d6f20034673f", "hydra" },
            { "fec860c0205011f805b305e5", "foregrip" },
            { "63bb1a4a6002268a78f400ae", "frontSight" },
            { "7520013810cde69a42c6736c", "rearSight" },
            { "3ca52286cfec79306b530e30", "longMag" },
            { "c8978522fde5d8b407b42d1e", "longMag" },
            { "32c4f65394531f64892c5a35", "charge" },
            { "86518a7cd34b4af42aac79c6", "lower" },
            { "2035d3e105eb81718550f58c", "upper" },
            { "cb32b2d3f08d747a32729eb0", "mag" },
            { "8d404b7df93c884efc533c55", "stock" },
            { "4cee41f4bd9fed9b0ad24c36", "grip" },
            { "b4de0ea23239aac632fa3a97", "guard" },
            { "5c66889aa3872881a7265245", "barrel" },
            { "f6dd5bb04b79e881485067e6", "muzzle" },
        };

        sealed class PreviewOrigin
        {
            public Item Item;
        }

        static readonly ConditionalWeakTable<Item, PreviewOrigin> PreviewOrigins =
            new ConditionalWeakTable<Item, PreviewOrigin>();

        sealed class ModelUse
        {
            public int Revision;
        }

        static readonly ConditionalWeakTable<GameObject, ModelUse> ModelUses =
            new ConditionalWeakTable<GameObject, ModelUse>();

        static void RememberVisibleParts(Item originalItem, Item __result)
        {
            if (originalItem == null || __result == null || ReferenceEquals(originalItem, __result))
                return;
            if (Kinds.ContainsKey(originalItem.StringTemplateId))
                PreviewOrigins.GetValue(__result, _ => new PreviewOrigin()).Item = PreviewSource(
                    originalItem
                );
            if (
                !(originalItem is ContainerCollection source)
                || !(__result is ContainerCollection copy)
            )
                return;
            foreach (var container in source.Containers)
            {
                if (!(container is Slot sourceSlot) || sourceSlot.ContainedItem == null)
                    continue;
                if (
                    copy.GetContainer(container.ID) is Slot copySlot
                    && copySlot.ContainedItem != null
                )
                    RememberVisibleParts(sourceSlot.ContainedItem, copySlot.ContainedItem);
            }
        }

        static DateTime retryAfter;
        static readonly Dictionary<string, DateTime> missingUntil =
            new Dictionary<string, DateTime>();
        static readonly HashSet<string> requestedIds = new HashSet<string>();
        static Dictionary<string, int> lastGoodSnapshot = new Dictionary<string, int>();
        static readonly object SnapshotLock = new object();
        static Task<Dictionary<string, int>> seedSnapshot;
        internal static Plugin Instance;

        internal void LoggerForPrism(string message) => Logger.LogWarning(message);

        void Awake()
        {
            Instance = this;
            PrismCartridges.Configure(this);
            var h = new Harmony(Info.Metadata.GUID);
            h.Patch(
                AccessTools.Method(typeof(ObjectsFactory), "CreateItemAsync"),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(Model))
            );
            h.Patch(
                AccessTools
                    .Method(typeof(EFT.InventoryLogic.ItemExtensions), "CloneVisibleItem")
                    .MakeGenericMethod(typeof(Item)),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(RememberVisibleParts))
            );
            h.Patch(
                AccessTools.Method(typeof(IconsHash), nameof(IconsHash.HashForItem)),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(Icon))
            );
            Effects.Install(h);
        }

        static readonly Dictionary<string, int> EmptySeeds = new Dictionary<string, int>();

        static Task<Dictionary<string, int>> Snapshot(Item item)
        {
            var receiver = Receiver(item);
            if (receiver == null)
                return Task.FromResult(EmptySeeds);
            var id = receiver.Id.ToString();
            lock (SnapshotLock)
            {
                if (seedSnapshot != null && !seedSnapshot.IsCompleted)
                {
                    requestedIds.Add(id);
                    return seedSnapshot;
                }
                var now = DateTime.UtcNow;
                if (
                    lastGoodSnapshot.ContainsKey(id)
                    || now < retryAfter
                    || (missingUntil.TryGetValue(id, out var until) && now < until)
                )
                    return seedSnapshot ?? Task.FromResult(lastGoodSnapshot);

                requestedIds.Add(id);
                retryAfter = now.AddSeconds(2);
                seedSnapshot = LoadSnapshot();
                return seedSnapshot;
            }
        }

        internal static Dictionary<string, int> RefreshMissing(
            Item item,
            Dictionary<string, int> seeds
        )
        {
            var receiver = Receiver(item);
            if (receiver == null || seeds.ContainsKey(receiver.Id.ToString()))
                return seeds;
            var pending = Snapshot(receiver);
            return pending.IsCompleted ? pending.Result : seeds;
        }

        static async Task<Dictionary<string, int>> LoadSnapshot()
        {
            try
            {
                var json = await Task.Run(() =>
                    RequestHandler.PostJson("/hawks/m7-prism/template-snapshot", "{}")
                );
                var loaded = JsonConvert.DeserializeObject<Dictionary<string, int>>(json)
                    ?? throw new InvalidDataException("Missing pattern snapshot");
                lock (SnapshotLock)
                {
                    var now = DateTime.UtcNow;
                    var expired = new List<string>();
                    foreach (var pair in missingUntil)
                        if (pair.Value <= now || loaded.ContainsKey(pair.Key))
                            expired.Add(pair.Key);
                    foreach (var key in expired)
                        missingUntil.Remove(key);
                    foreach (var key in requestedIds)
                        if (!loaded.ContainsKey(key))
                            missingUntil[key] = now.AddMinutes(10);
                    requestedIds.Clear();
                    lastGoodSnapshot = loaded;
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                Instance.Logger.LogWarning("Pattern service: " + ex.GetBaseException().Message);
                lock (SnapshotLock)
                {
                    requestedIds.Clear();
                    retryAfter = DateTime.UtcNow.AddMinutes(1);
                    return lastGoodSnapshot;
                }
            }
        }

        internal static int Seed(Item item, Dictionary<string, int> exceptions)
        {
            var receiver = Receiver(item);
            if (receiver == null)
                return TemplateCatalog.Loose;
            string id = receiver.Id.ToString();
            return
                exceptions.TryGetValue(id, out var saved) && TemplateCatalog.ById.ContainsKey(saved)
                ? saved
                : TemplateCatalog.FromInstance(id);
        }

        static readonly System.Reflection.FieldInfo BuildBody = AccessTools.Field(
            typeof(EFT.UI.EditBuildScreen),
            "_itemBody"
        );
        static readonly System.Reflection.FieldInfo SelectedBuild = AccessTools.Field(
            typeof(EFT.UI.EditBuildScreen),
            "_selectedBuild"
        );

        internal static bool TryBuildTemplateSource(Transform model, out Item source)
        {
            source = null;
            var ui = EFT.UI.CommonUI.Instance;
            var buildScreen = ui ? ui.EditBuildScreen : null;
            if (!buildScreen || !buildScreen.isActiveAndEnabled)
                return false;
            var rotator = buildScreen._weaponPreview?.Rotator;
            if (!rotator || !model.IsChildOf(rotator.transform))
                return false;
            source = BuildBody.GetValue(buildScreen) as Item;
            if (
                source == null
                && SelectedBuild.GetValue(buildScreen) is EFT.UI.Builds.WeaponBuild build
            )
                source = build.Item;
            return true;
        }

        internal static Item Receiver(Item item, bool live = false)
        {
            for (int depth = 0; item != null && depth < 32; depth++)
            {
                if (item.StringTemplateId == Hawks.Prism.Client.Finish.Weapon)
                    return live ? item : OriginalRangeReceiver(PreviewSource(item));
                if (
                    item.CurrentAddress?.Container is Slot slot
                    && !ReferenceEquals(slot.ParentItem, item)
                )
                {
                    item = slot.ParentItem;
                    continue;
                }
                var original = PreviewSource(item);
                if (ReferenceEquals(original, item))
                    return null;
                item = original;
            }
            return null;
        }

        static Item PreviewSource(Item item)
        {
            for (
                int i = 0;
                i < 32
                    && PreviewOrigins.TryGetValue(item, out var source)
                    && source.Item != null
                    && !ReferenceEquals(source.Item, item);
                i++
            )
                item = source.Item;
            return item;
        }

        static Item OriginalRangeReceiver(Item item)
        {
            var world = Comfort.Common.Singleton<GameWorld>.Instance;
            if (
                !world
                || !(world.MainPlayer is HideoutPlayer player)
                || !(item.CurrentAddress?.Container is Slot slot)
            )
                return item;
            var range = player.ShootingRangeInventory?.Inventory?.Equipment;
            var original = player.OriginalInventory?.Inventory?.Equipment;
            if (range == null || original == null || !ReferenceEquals(slot.ParentItem, range))
                return item;
            var source = (original.GetContainer(slot.ID) as Slot)?.ContainedItem;
            return source?.StringTemplateId == item.StringTemplateId ? source : item;
        }

        static void Icon(Item item, ref int __result)
        {
            if (item == null || !Kinds.TryGetValue(item.StringTemplateId, out var kind))
                return;
            if (kind == "mrs" && Receiver(item) == null)
                return;
            if (
                kind == "lower"
                || kind == "barrel"
                || kind == "guard"
                || kind == "mag"
                || kind == "grip"
            )
                __result ^= unchecked((int)0xb661a930);
            __result ^= 0x790c3155; // Inventory lighting and template binding revision.
            if (kind == "muzzle" || kind == "lower")
                __result ^= 0x3cb475d3;
            if (kind == "mag" || kind == "lower")
                __result ^= 0x326ae171;
            if (!PrismCartridges.Replace && (kind == "mag" || kind == "longMag" || kind == "lower"))
                __result ^= 0x37564a17;
            var snapshot = Snapshot(item);
            // Pending snapshots get a separate per-instance provisional icon key.
            // The corresponding renderer waits asynchronously for the authoritative seed.
            if (
                !snapshot.IsCompleted
                || (
                    Receiver(item) is Item known
                    && !snapshot.Result.ContainsKey(known.Id.ToString())
                )
            )
            {
                var origin = item;
                for (
                    int depth = 0;
                    depth < 32
                        && PreviewOrigins.TryGetValue(origin, out var source)
                        && !ReferenceEquals(origin, source.Item);
                    depth++
                )
                    origin = source.Item;
                __result ^= unchecked(
                    (int)0x4a3136e7
                    ^ (Receiver(origin)?.Id.ToString().GetHashCode() ?? TemplateCatalog.Loose)
                );
                return;
            }
            __result ^= unchecked((int)0x65cfa239 * (Seed(item, snapshot.Result) + 1));
        }

        static void Model(Item item, YieldDelegate yield, ref Task<GameObject> __result)
        {
            if (item == null || !Kinds.TryGetValue(item.StringTemplateId, out var kind))
                return;

            if (yield == JobYieldPriority.Immediate)
            {
                // CreateItem reads the result immediately and returns null for a pending task.
                if (__result.Status == TaskStatus.RanToCompletion)
                    _ = ApplyFinish(__result.Result, kind, item);
                else
                    __result = Finish(__result, kind, item);
                return;
            }

            __result = Finish(__result, kind, item);
        }

        static async Task<GameObject> Finish(Task<GameObject> task, string kind, Item item)
        {
            var go = await task;
            await ApplyFinish(go, kind, item);
            return go;
        }

        static async Task ApplyFinish(GameObject go, string kind, Item item)
        {
            if (!go)
                return;

            try
            {
                // A pooled model may be rented to another item before the snapshot arrives.
                if (kind == "mag" && item is Magazine magazine)
                    MagazineFeed.Bind(go, magazine);
                if (kind == "longMag" && item is Magazine longMagazine)
                    LongMagazineFeed.Bind(go, longMagazine);
                if ((kind == "mag" || kind == "longMag") && item is Magazine rounds)
                    (go.GetComponent<PrismCartridges>() ?? go.AddComponent<PrismCartridges>()).Bind(rounds);
                Effects.ObserveWorld();
                var use = ModelUses.GetValue(go, _ => new ModelUse());
                int revision = ++use.Revision;
                var pending = Snapshot(item);
                var seeds = await pending;
                if (go && use.Revision == revision)
                    (go.GetComponent<TemplateBinding>() ?? go.AddComponent<TemplateBinding>()).Bind(
                        kind,
                        item,
                        seeds
                    );
            }
            catch (Exception ex)
            {
                Instance.Logger.LogError(ex);
            }
        }
    }
}

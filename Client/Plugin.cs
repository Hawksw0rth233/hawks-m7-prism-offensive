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
using SPTushonka.Common.Http;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hawks.Prism.Client
{
    [BepInPlugin("team.aminus.m7-prism", "Hawks's M7 Prism Offensive", "0.2.0")]
    public sealed class Bootstrap : BepInEx.Unity.IL2CPP.BasePlugin
    {
        internal static Bootstrap Instance;

        public override void Load()
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<LongMagazineFeed>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<MagazineFeed>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<MrsHousing>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<PrismCartridges>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<PrismSelector>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<RendererFinish>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<SourceHologram>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<TemplateBinding>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<UpperAction>();
            Instance = this;
            AddComponent<Plugin>();
        }
    }

    public sealed class Plugin : UnityEngine.MonoBehaviour
    {
        private sealed class ModelPatch : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() =>
                AccessTools.Method(typeof(ObjectsFactory), "CreateItemAsync");

            [PatchPostfix]
            static void InvokePatch(
                Item item,
                YieldDelegate yield,
                ref Il2CppSystem.Threading.Tasks.Task<GameObject> __result
            ) => Model(item, yield, ref __result);
        }

        private sealed class RememberVisiblePartsPatch : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() =>
                AccessTools
                    .Method(typeof(EFT.InventoryLogic.ItemExtensions), "CloneItemInternal")
                    .MakeGenericMethod(typeof(Item));

            [PatchPostfix]
            static void InvokePatch(Item originalItem, bool skipInvisibleContent, Item __result)
            {
                if (skipInvisibleContent && originalItem != null && TryPart(originalItem, out _))
                    RememberVisibleParts(originalItem, __result);
            }
        }

        private sealed class IconPatch : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() =>
                AccessTools.Method(typeof(IconsHash), nameof(IconsHash.GetItemHash));

            [PatchPostfix]
            static void InvokePatch(Item item, ref int __result) => Icon(item, ref __result);
        }

        public Plugin(System.IntPtr pointer)
            : base(pointer) { }

        internal BepInEx.Configuration.ConfigFile Config => Bootstrap.Instance.Config;
        private BepInEx.Logging.ManualLogSource Logger => Bootstrap.Instance.Log;
        internal static readonly Dictionary<string, string> Kinds = new Dictionary<string, string>
        {
            { "57c5ac0824597754771e88a9", "coat" }, // scope_30mm_march_tactical_3-24x42
            { "5a37cb10c4a282329a73b4e7", "coat" }, // scope_30mm_leupold_mark4_lr_6,5_20x50_switch
            { "5aa66a9be5b5b0214e506e89", "coat" }, // mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_34mm
            { "5aa66c72e5b5b00016327c93", "coat" }, // mount_all_nightforce_x_treme_duty_ultralite_one_piece_magmount_multimount_34mm
            { "5b2388675acfc4771e1be0be", "coat" }, // scope_30mm_burris_fullfield_tac30_1_4x24_switch
            { "5b3b99475acfc432ff4dcbee", "coat" }, // scope_30mm_eotech_vudu_1_6x24
            { "5bfebc5e0db834001a6694e5", "coat" }, // mount_m700_remington_integral_scope_mount
            { "5c86592b2e2216000e69e77c", "coat" }, // mount_all_iea_kh_f_34mm
            { "5dff77c759400025ea5150cf", "coat" }, // mount_all_utg_rings_25_4mm
            { "61713cc4d8e3106d9806c109", "coat" }, // mount_all_recknagel_era_tac_one_piece_mount_34mm
            { "617151c1d92c473c770214ab", "coat" }, // scope_30mm_s&b_pm_ii_1_8x24
            { "618ba27d9008e4636a67f61d", "coat" }, // scope_30mm_razor_hd_gen_2_1_6x24
            { "62811f461d5df4475f46a332", "coat" }, // mount_all_accuracy_international_ax50_scope_mount_34mm
            { "6567e7681265c8a131069b0f", "coat" }, // scope_30mm_sig_tango6t_1_6x24_switch
            { "6761759e7ee06333f108bf86", "coat" }, // mount_all_leupold_ims_top_ring_cap_35mm
            { "686a04000000000000000401", "coat" }, // scope_30mm_burris_fullfield_tac30_1_4x24_switch
            { "686a04000000000000000600", "coat" }, // scope_30mm_sig_tango6t_1_6x24_switch
            { "686a04000000000000000706", "coat" }, // mount_all_sig_alpha4_ultralight_30mm
            { "68caacc7933990601c07f479", "coat" }, // mount_all_arms_22_scope_rings_high
            { "68caace5f42a4476cf0be2b4", "coat" }, // mount_base_arms_22_ring_cap
            { "68caacf7c8ac87b10507c5a9", "coat" }, // mount_base_arms_22_trr
            { "68caad7f933990601c07f47c", "coat" }, // scope_30mm_leupold_mark_4_mr_t_ts_30a2_25_8x36
            { "6a3ceaf01ac10a22850e295a", "coat" }, // mount_all_howa_30mm_scope_mount_ring
            { "6a3ceaff7047a606b90f5321", "coat" }, // scope_30mm_march_f_shorty_1_8x24_switch
            { "57c69dd424597774c03b7bbc", "ring30" }, // Lobaev Arms 30mm scope mount
            { "5a37ca54c4a282000d72296a", "ring30" }, // JP Enterprises Flat-Top 30mm ring scope mount
            { "5b2389515acfc4771e1be0c0", "ring30" }, // Burris AR-P.E.P.R. 30mm ring scope mount
            { "5b3b99265acfc4704b4a1afb", "ring30" }, // Nightforce Magmount 30mm ring scope mount
            { "6171407e50224f204c1da3c5", "ring30" }, // Recknagel Era-Tac 30mm ring scope mount
            { "618b9643526131765025ab35", "ring30" }, // Geissele Super Precision 30mm ring scope mount
            { "618b9671d14d6d5ab879c5ea", "cap30" }, // Geissele Super Precision top ring cap
            { "618b9682a3884f56c957ca78", "cap30" }, // Reptilia ROF-90 RMR mount for Geissele scope mounts
            { "618ba91477b82356f91ae0e8", "cap30" }, // Geissele Super Precision top ring cap (DDC)
            { "618ba92152ecee1505530bd3", "cap30" }, // Reptilia ROF-90 RMR mount for Geissele scope mounts (DDC)
            { "618bab21526131765025ab3f", "ring30" }, // Geissele Super Precision 30mm ring scope mount (DDC)
            { "6567e751a715f85433025998", "ring30" }, // SIG Sauer ALPHA4 30mm ring scope mount
            // Optional Nourishment optics. No assembly or server dependency.
            { "03675443c83c47f9d8d7e157", "xm157" },
            { "203452627974cf39fe0ea8c7", "xm157" },
            { "c858ded3054340cf689610eb", "xm157" },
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
            { Brake, "muzzle" },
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

        // Distinct managed wrappers may represent the same native item.
        static bool SameItem(Item a, Item b) => a?.Pointer == b?.Pointer;

        static void RememberVisibleParts(Item originalItem, Item __result)
        {
            if (originalItem == null || __result == null || SameItem(originalItem, __result))
                return;
            if (TryPart(originalItem, out _))
                PreviewOrigins.GetValue(__result, _ => new PreviewOrigin()).Item = PreviewSource(
                    originalItem
                );
            if (
                !(originalItem.TryCast<ContainerCollection>() is ContainerCollection source)
                || !(__result.TryCast<ContainerCollection>() is ContainerCollection copy)
            )
                return;
            foreach (var container in source.Containers)
            {
                if (
                    !(container?.TryCast<Slot>() is Slot sourceSlot)
                    || sourceSlot.ContainedItem == null
                )
                    continue;
                if (
                    copy.GetContainer(container.ID)?.TryCast<Slot>() is Slot copySlot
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
            MrsHousing.Configure(this);

            new ModelPatch().Enable();
            new RememberVisiblePartsPatch().Enable();
            new IconPatch().Enable();
            Effects.Install();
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
                var loaded = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, int>>(
                    json
                ) ?? throw new InvalidDataException("Missing pattern snapshot");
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
            source = buildScreen._itemBody;
            if (source == null && buildScreen._selectedBuild is EFT.UI.Builds.WeaponBuild build)
                source = build.Item;
            return true;
        }

        internal static Item Receiver(Item item, bool live = false) =>
            FindReceiver(item, live, out _);

        // Slot chains are normally short. Only allocate cycle protection for unusually
        // deep modded assemblies, without imposing a maximum attachment depth.
        static Item FindReceiver(Item item, bool live, out bool muzzle)
        {
            muzzle = false;
            HashSet<IntPtr> visited = null;
            for (int depth = 0; item != null; depth++)
            {
                if (depth == 32)
                    visited = new HashSet<IntPtr>();
                if (visited != null && !visited.Add(item.Pointer))
                    return null;
                if (item.StringTemplateId == Hawks.Prism.Client.Finish.Weapon)
                    return live ? item : OriginalRangeReceiver(PreviewSource(item));
                if (
                    item.CurrentAddress?.Container?.TryCast<Slot>() is Slot slot
                    && !SameItem(slot.ParentItem, item)
                )
                {
                    muzzle |=
                        slot.ID == "mod_muzzle"
                        || slot.ID.StartsWith("mod_muzzle_", StringComparison.OrdinalIgnoreCase);
                    item = slot.ParentItem;
                    continue;
                }
                var original = PreviewSource(item);
                if (SameItem(original, item))
                    return null;
                item = original;
            }
            return null;
        }

        internal static Item PreviewMuzzle(Item parent, string slotName)
        {
            Item Child(Item source) =>
                source
                    ?.TryCast<ContainerCollection>()
                    ?.GetContainer(slotName)
                    ?.TryCast<Slot>()
                    ?.ContainedItem;
            return Child(parent) ?? Child(PreviewSource(parent));
        }

        internal static Item PreviewSource(Item item)
        {
            for (
                int i = 0;
                i < 32
                    && PreviewOrigins.TryGetValue(item, out var source)
                    && source.Item != null
                    && !SameItem(source.Item, item);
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
                || !(world.MainPlayer?.TryCast<HideoutPlayer>() is HideoutPlayer player)
                || !(item.CurrentAddress?.Container?.TryCast<Slot>() is Slot slot)
            )
                return item;
            var range = player.ShootingRangeInventory?.Inventory?.Equipment;
            var original = player.OriginalInventory?.Inventory?.Equipment;
            if (range == null || original == null || !SameItem(slot.ParentItem, range))
                return item;
            var source = (original.GetContainer(slot.ID)?.TryCast<Slot>())?.ContainedItem;
            return source?.StringTemplateId == item.StringTemplateId ? source : item;
        }

        internal const string Brake = "f6dd5bb04b79e881485067e6";
        internal const string MuzzlePart = "mountedMuzzle";

        // A suppressor or cover can be several slots beyond the barrel adapter.
        // Only the path to the owning rifle matters, not the accessory template.
        internal static Item MuzzleReceiver(Item item)
        {
            var receiver = FindReceiver(item, true, out var muzzle);
            return muzzle ? receiver : null;
        }

        static readonly HashSet<string> MuzzleModels = new HashSet<string>();

        static bool TryPart(Item item, out string kind)
        {
            // Prism's own brake already has a UV-matched finish on both LODs.
            if (Kinds.TryGetValue(item.StringTemplateId, out kind) && kind == "muzzle")
                return true;
            if (MuzzleReceiver(item) != null)
            {
                kind = MuzzlePart;
                return true;
            }
            return kind != null;
        }

        static void Icon(Item item, ref int __result)
        {
            if (item == null || !TryPart(item, out var kind))
                return;
            if (MrsHousing.Handles(kind) && (!MrsHousing.AutoSkin || Receiver(item) == null))
                return;
            if (!MrsHousing.AutoSkin && (kind == "lower" || kind == "upper" || kind == "hydra"))
                __result ^= 0x24be78f1;
            if (
                kind == "lower"
                || kind == "barrel"
                || kind == "guard"
                || kind == "mag"
                || kind == "grip"
            )
                __result ^= unchecked((int)0xb661a930);
            if (kind == "lower" || MrsHousing.IsTubePart(kind))
                __result ^= 0x301fea25;
            if (kind == "coat" || kind == "lower")
                __result ^= 0x136921b0;
            if (kind == "longMag" || kind == "lower")
            {
                var original = PreviewSource(item);
                var mag = original.TryCast<Magazine>()
                    ?? original.TryCast<Weapon>()?.GetCurrentMagazine();
                if (mag?.StringTemplateId == LongMagazineFeed.SpearId)
                    __result = unchecked((__result * 397) ^ 0x58c21afa ^ mag.Count);
            }
            __result ^= 0x790c3157; // Inventory lighting and template binding revision.
            if (kind == MuzzlePart || kind == "barrel" || kind == "upper" || kind == "lower")
                __result ^= 0x56d64a93;
            if (kind == "muzzle" || kind == "lower")
                __result ^= 0x3cb475d3;
            if (kind == "mag" || kind == "lower")
                __result ^= 0x326ae172;
            if (kind == "mag" || kind == "longMag" || kind == "lower")
                __result ^= 0x528f6194;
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
                        && !SameItem(origin, source.Item);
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

        static void Model(
            Item item,
            YieldDelegate yield,
            ref Il2CppSystem.Threading.Tasks.Task<GameObject> __result
        )
        {
            if (item == null)
                return;
            if (!TryPart(item, out var kind))
            {
                if (!MuzzleModels.Contains(item.StringTemplateId))
                    return;
                // Reused muzzle models must not carry an old rifle's finish.
                if (__result.Status == Il2CppSystem.Threading.Tasks.TaskStatus.RanToCompletion)
                    ResetMuzzle(__result.Result);
                else
                    __result = Bridge(ResetAfterLoad(__result));
                return;
            }

            if (kind == MuzzlePart)
                MuzzleModels.Add(item.StringTemplateId);

            if (yield == JobYieldPriority.Immediate)
            {
                // CreateItem reads the result immediately and returns null for a pending task.
                if (__result.Status == Il2CppSystem.Threading.Tasks.TaskStatus.RanToCompletion)
                    _ = ApplyFinish(__result.Result, kind, item);
                else
                    __result = Bridge(Finish(__result, kind, item));
                return;
            }

            __result = Bridge(Finish(__result, kind, item));
        }

        static void ResetMuzzle(GameObject model)
        {
            if (!model || !ModelUses.TryGetValue(model, out var use))
                return;
            ++use.Revision;
            if (model.TryGetComponent<TemplateBinding>(out var binding))
                binding.ReleaseMuzzle();
        }

        static Il2CppSystem.Threading.Tasks.Task<T> Bridge<T>(
            System.Threading.Tasks.Task<T> pending
        )
        {
            var result = new Il2CppSystem.Threading.Tasks.TaskCompletionSource<T>();
            _ = FinishTask();
            return result.Task;
            async System.Threading.Tasks.Task FinishTask()
            {
                try
                {
                    result.TrySetResult(await pending);
                }
                catch (System.OperationCanceledException)
                {
                    result.TrySetCanceled();
                }
                catch (System.Exception e)
                {
                    result.TrySetException(new Il2CppSystem.Exception(e.ToString()));
                }
            }
        }

        static async Task<GameObject> ResetAfterLoad(
            Il2CppSystem.Threading.Tasks.Task<GameObject> task
        )
        {
            var model = await task;
            ResetMuzzle(model);
            return model;
        }

        static async Task<GameObject> Finish(
            Il2CppSystem.Threading.Tasks.Task<GameObject> task,
            string kind,
            Item item
        )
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
                if (kind == "mag" && item?.TryCast<Magazine>() is Magazine magazine)
                    MagazineFeed.Bind(go, magazine);
                if (kind == "longMag" && item?.TryCast<Magazine>() is Magazine longMagazine)
                    LongMagazineFeed.Bind(go, longMagazine);
                if (
                    (kind == "mag" || kind == "longMag")
                    && item?.TryCast<Magazine>() is Magazine rounds
                )
                    (go.GetComponent<PrismCartridges>() ?? go.AddComponent<PrismCartridges>()).Bind(
                        rounds
                    );
                if (
                    kind == "lower"
                    && PreviewSource(item)?.TryCast<Weapon>()?.GetCurrentMagazine()
                        is Magazine installed
                    && installed.StringTemplateId == LongMagazineFeed.SpearId
                )
                {
                    // The assembled rifle icon may use a stripped magazine clone.
                    foreach (var feed in go.GetComponentsInChildren<PrismCartridges>(true))
                    {
                        if (!feed.IsSpear)
                            continue;
                        feed.Bind(installed);
                        LongMagazineFeed.Bind(feed.gameObject, installed);
                    }
                }
                Effects.ObserveWorld();
                var use = ModelUses.GetValue(go, _ => new ModelUse());
                int revision = ++use.Revision;
                if (kind == MuzzlePart && !go.GetComponent<TemplateBinding>())
                    go.AddComponent<TemplateBinding>();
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

using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Ragfair;
using SPTarkov.Server.Core.Utils;
using Path = System.IO.Path;

namespace Hawks.Prism;

public record Lookup : SPTarkov.Server.Core.Models.Utils.IRequestData
{
    public string Id { get; set; } = "";
    public string Template { get; set; } = "";
}

[Injectable]
public sealed class PatternRouter(JsonUtil json, Patterns patterns)
    : StaticRouter(
        json,
        [
            new RouteAction<Lookup>(
                "/hawks/m7-prism/template-snapshot",
                (url, req, session, output, token) =>
                    new ValueTask<string>(JsonSerializer.Serialize(patterns.Resolve(session)))
            ),
        ]
    ) { }

[Injectable(InjectionType.Singleton)]
public sealed class Patterns(
    SaveServer saves,
    RagfairOfferService market,
    SPTarkov.Server.Core.Models.Spt.Tables.TradersTable traders
)
{
    const string Field = "HawksM7PrismTemplate";
    static readonly string Receiver = Catalog.Id("lower");
    static readonly HashSet<string> Supported = Catalog.Variants.Values.ToHashSet();
    readonly object gate = new();

    internal static int Normalize(Item item)
    {
        var fields = item.Upd?.ExtensionData;
        fields?.Remove("HawksM7PrismSeed");
        if (item.Template.ToString() != Receiver)
        {
            fields?.Remove(Field);
            return TemplateCatalog.Loose;
        }
        if (
            fields != null
            && fields.TryGetValue(Field, out var raw)
            && int.TryParse(raw?.ToString(), out int saved)
            && TemplateCatalog.ById.ContainsKey(saved)
        )
            return saved;
        int template = TemplateCatalog.FromInstance(item.Id.ToString());
        ((item.Upd ??= new()).ExtensionData ??= new())[Field] = template;
        return template;
    }

    // Migrate only a documented loss: an unchanged receiver ID first loses its
    // field, then gets the deterministic fallback. Never replace an intentional
    // stored non-default value or an item with no matching history.
    static void Recover(
        string folder,
        MongoId session,
        Dictionary<string, int> saved,
        List<Item> receivers
    )
    {
        var pending = receivers
            .Where(i => Normalize(i) == TemplateCatalog.FromInstance(i.Id.ToString()))
            .Select(i => i.Id.ToString())
            .ToHashSet();
        var gaps = new HashSet<string>();
        if (!Directory.Exists(folder))
            return;
        foreach (var dir in Directory.GetDirectories(folder).OrderDescending())
        {
            if (pending.Count == 0)
                break;
            var file = Path.Combine(dir, session + ".json");
            if (!File.Exists(file))
                continue;
            using var stream = File.OpenRead(file);
            using var doc = JsonDocument.Parse(stream);
            var node = doc.RootElement;
            foreach (var key in new[] { "characters", "pmc", "Inventory", "items" })
                if (!node.TryGetProperty(key, out node))
                    break;
            if (node.ValueKind != JsonValueKind.Array)
                continue;
            foreach (var row in node.EnumerateArray())
            {
                if (!row.TryGetProperty("_id", out var idNode))
                    continue;
                string id = idNode.GetString()!;
                if (!pending.Contains(id) || row.GetProperty("_tpl").GetString() != Receiver)
                    continue;
                if (
                    !row.TryGetProperty("upd", out var upd)
                    || !upd.TryGetProperty(Field, out var raw)
                )
                {
                    gaps.Add(id);
                    continue;
                }
                if (
                    !int.TryParse(raw.ToString(), out var value)
                    || !TemplateCatalog.ById.ContainsKey(value)
                )
                    continue;
                if (gaps.Contains(id))
                {
                    saved[id] = value;
                    pending.Remove(id);
                }
            }
        }
    }

    internal static void Remember(Dictionary<string, int> known, string id, int value)
    {
        if (!TemplateCatalog.ById.ContainsKey(value))
            return;
        if (!known.TryGetValue(id, out var current) || current == TemplateCatalog.FromInstance(id))
            known[id] = value;
    }

    public Dictionary<string, int> Resolve(MongoId session)
    {
        var snapshot = new Dictionary<string, int>();
        void Visit(Item item)
        {
            if (!Supported.Contains(item.Template.ToString()))
                return;
            int template = Normalize(item);
            if (item.Template.ToString() == Receiver)
                snapshot[item.Id.ToString()] = template;
        }
        lock (gate)
        {
            if (!saves.ProfileExists(session))
                return snapshot;
            const string registry = "HawksM7ReceiverTemplates";
            var profiles = saves.GetProfiles().ToArray();
            var known = new Dictionary<string, int>();
            // Fika preserves the receiver instance ID when another player takes it.
            // Read historical ownership first, including receivers already dropped.
            foreach (var (_, profile) in profiles)
            {
                if (profile.ExtensionData?.TryGetValue(registry, out var raw) != true)
                    continue;
                var history = JsonSerializer.Deserialize<Dictionary<string, int>>(
                    JsonSerializer.Serialize(raw)
                );
                if (history == null)
                    continue;
                foreach (var (id, value) in history)
                    Remember(known, id, value);
            }
            var current = saves.GetProfile(session);
            var ext = current.ExtensionData ??= new();
            var mine = current.CharacterData?.PmcData?.Inventory?.Items ?? [];
            var saved = ext.TryGetValue(registry, out var previous)
                ? JsonSerializer.Deserialize<Dictionary<string, int>>(
                    JsonSerializer.Serialize(previous)
                ) ?? new()
                : new Dictionary<string, int>();
            if (!ext.ContainsKey(registry))
            {
                Recover(
                    Path.Combine(AppContext.BaseDirectory, "user", "profiles", "backups"),
                    session,
                    saved,
                    mine.Where(i => i.Template.ToString() == Receiver).ToList()
                );
                foreach (var (id, value) in saved)
                    Remember(known, id, value);
            }
            // Inspect peers read-only. Never normalize a missing field on someone else's item.
            foreach (var (_, profile) in profiles)
            {
                foreach (
                    var inventory in new[]
                    {
                        profile.CharacterData?.PmcData?.Inventory,
                        profile.CharacterData?.ScavData?.Inventory,
                    }
                )
                foreach (var item in inventory?.Items ?? [])
                    if (
                        item.Template.ToString() == Receiver
                        && item.Upd?.ExtensionData?.TryGetValue(Field, out var value) == true
                        && int.TryParse(value?.ToString(), out var template)
                    )
                        Remember(known, item.Id.ToString(), template);
            }
            foreach (var (id, value) in known)
                snapshot[id] = value;
            foreach (
                var inventory in new[]
                {
                    current.CharacterData?.PmcData?.Inventory,
                    current.CharacterData?.ScavData?.Inventory,
                }
            )
            foreach (var item in inventory?.Items ?? [])
            {
                if (
                    item.Template.ToString() == Receiver
                    && known.TryGetValue(item.Id.ToString(), out var value)
                )
                    ((item.Upd ??= new()).ExtensionData ??= new())[Field] = value;
                Visit(item);
                if (item.Template.ToString() == Receiver)
                    saved[item.Id.ToString()] = snapshot[item.Id.ToString()];
            }
            if (
                current.DialogueRecords?.TryGetValue("579dc571d53a0658a154fbec", out var fence)
                == true
            )
                foreach (var message in fence.Messages ?? [])
                foreach (var item in message.Items?.Data ?? [])
                    if (
                        item.Template.ToString() == Receiver
                        && item.Upd?.ExtensionData?.TryGetValue(Field, out var raw) == true
                        && int.TryParse(raw?.ToString(), out var value)
                        && TemplateCatalog.ById.ContainsKey(value)
                    )
                        snapshot[item.Id.ToString()] = saved[item.Id.ToString()] = value;
            var stock = traders.GetTrader(PeacekeeperRestock.TraderId)?.Assort.Items;
            var rifle = stock?.FirstOrDefault(item =>
                item.SlotId == "hideout" && item.Template.ToString() == Receiver
            );
            if (rifle != null)
                Visit(rifle);
            ext[registry] = saved;
            foreach (var offer in market.GetOffers())
                if (offer.Items != null)
                    foreach (var item in offer.Items)
                        Visit(item);
        }
        return snapshot;
    }
}

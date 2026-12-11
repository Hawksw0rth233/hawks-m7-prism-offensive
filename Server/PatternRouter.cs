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
            new RouteAction<Lookup>("/hawks/m7-prism/template-snapshot",
                (url, req, session, output, token) =>
                    new ValueTask<string>(JsonSerializer.Serialize(patterns.Resolve(session)))),
        ]
    )
{ }

[Injectable(InjectionType.Singleton)]
public sealed class Patterns(SaveServer saves, RagfairOfferService market)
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
        if (fields != null && fields.TryGetValue(Field, out var raw)
            && int.TryParse(raw?.ToString(), out int saved) && TemplateCatalog.ById.ContainsKey(saved))
            return saved;
        int template = TemplateCatalog.FromInstance(item.Id.ToString());
        ((item.Upd ??= new()).ExtensionData ??= new())[Field] = template;
        return template;
    }

    // Migrate only a documented loss: an unchanged receiver ID first loses its
    // field, then gets the deterministic fallback. Never replace an intentional
    // stored non-default value or an item with no matching history.
    static void Recover(string folder, MongoId session, Dictionary<string, int> saved, List<Item> receivers)
    {
        var pending = receivers.Where(i => Normalize(i) == TemplateCatalog.FromInstance(i.Id.ToString()))
            .Select(i => i.Id.ToString()).ToHashSet();
        var gaps = new HashSet<string>();
        if (!Directory.Exists(folder)) return;
        foreach (var dir in Directory.GetDirectories(folder).OrderDescending())
        {
            if (pending.Count == 0) break;
            var file = Path.Combine(dir, session + ".json");
            if (!File.Exists(file)) continue;
            using var stream = File.OpenRead(file);
            using var doc = JsonDocument.Parse(stream);
            var node = doc.RootElement;
            foreach (var key in new[] { "characters", "pmc", "Inventory", "items" })
                if (!node.TryGetProperty(key, out node)) break;
            if (node.ValueKind != JsonValueKind.Array) continue;
            foreach (var row in node.EnumerateArray())
            {
                if (!row.TryGetProperty("_id", out var idNode)) continue;
                string id = idNode.GetString()!;
                if (!pending.Contains(id) || row.GetProperty("_tpl").GetString() != Receiver) continue;
                if (!row.TryGetProperty("upd", out var upd) || !upd.TryGetProperty(Field, out var raw))
                { gaps.Add(id); continue; }
                if (!int.TryParse(raw.ToString(), out var value) || !TemplateCatalog.ById.ContainsKey(value)) continue;
                if (gaps.Contains(id)) { saved[id] = value; pending.Remove(id); }
            }
        }
    }

    public Dictionary<string, int> Resolve(MongoId session)
    {
        var snapshot = new Dictionary<string, int>();
        void Visit(Item item)
        {
            if (!Supported.Contains(item.Template.ToString())) return;
            int template = Normalize(item);
            if (item.Template.ToString() == Receiver)
                snapshot[item.Id.ToString()] = template;
        }
        lock (gate)
        {
            if (saves.ProfileExists(session))
            {
                var profile = saves.GetProfile(session);
                var items = profile.CharacterData?.PmcData?.Inventory?.Items ?? [];
                var ext = profile.ExtensionData ??= new();
                const string registry = "HawksM7ReceiverTemplates";
                var saved = new Dictionary<string, int>();
                if (ext.TryGetValue(registry, out var raw))
                    saved = JsonSerializer.Deserialize<Dictionary<string, int>>(JsonSerializer.Serialize(raw)) ?? saved;
                else
                    Recover(Path.Combine(AppContext.BaseDirectory, "user", "profiles", "backups"), session, saved, items.Where(i => i.Template.ToString() == Receiver).ToList());
                foreach (var item in items)
                {
                    if (item.Template.ToString() == Receiver && saved.TryGetValue(item.Id.ToString(), out int template)
                        && TemplateCatalog.ById.ContainsKey(template))
                        ((item.Upd ??= new()).ExtensionData ??= new())[Field] = template;
                    Visit(item);
                    if (item.Template.ToString() == Receiver) saved[item.Id.ToString()] = snapshot[item.Id.ToString()];
                }
                ext[registry] = saved;
            }
            foreach (var offer in market.GetOffers())
                if (offer.Items != null)
                    foreach (var item in offer.Items) Visit(item);
        }
        return snapshot;
    }
}

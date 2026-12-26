using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Routers.Static;
using SPTarkov.Server.Core.Servers;

namespace Hawks.Prism;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public sealed class InsuranceFinishes(MatchStaticRouter matches, SaveServer saves) : IOnLoad
{
    private static readonly string Receiver = Catalog.Id("lower");
    private const string Field = "HawksM7PrismTemplate";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        // Resolving all StaticRouters here can run unrelated mods' route registrations.
        matches.OnBeforeAction -= BeforeRaidEnd;
        matches.OnBeforeAction += BeforeRaidEnd;

        // Pending returns still have the original instance IDs until mail delivery.
        foreach (var (_, profile) in saves.GetProfiles())
        foreach (var entry in profile.InsuranceList ?? [])
            Restore(profile, entry.Items);

        return Task.CompletedTask;
    }

    private void BeforeRaidEnd(object? sender, IOnBeforeEventRequestData args)
    {
        if (
            args
                is StaticDynamicOnBeforeEventRequestData
                {
                    Url: "/client/match/local/end",
                    RequestData: EndLocalRaidRequestData { LostInsuredItems: { } items }
                } request
            && saves.ProfileExists(request.SessionId)
        )
            Restore(saves.GetProfile(request.SessionId), items);
    }

    internal static bool Read(Item item, out int finish)
    {
        finish = 0;
        return item.Template.ToString() == Receiver
            && item.Upd?.ExtensionData?.TryGetValue(Field, out var raw) == true
            && int.TryParse(raw?.ToString(), out finish)
            && TemplateCatalog.ById.ContainsKey(finish);
    }

    internal static void Restore(SptProfile profile, IEnumerable<Item>? items)
    {
        if (items == null)
            return;
        JsonElement history = default;
        bool loaded = false;
        foreach (var item in items)
        {
            if (item.Template.ToString() != Receiver)
                continue;
            if (!loaded)
            {
                loaded = true;
                if (
                    profile.ExtensionData?.TryGetValue("HawksM7ReceiverTemplates", out var raw)
                    == true
                )
                    history = JsonSerializer.SerializeToElement(raw);
            }
            string id = item.Id.ToString();
            int finish;
            if (
                history.ValueKind != JsonValueKind.Object
                || !history.TryGetProperty(id, out var saved)
                || !int.TryParse(saved.ToString(), out finish)
                || !TemplateCatalog.ById.ContainsKey(finish)
            )
            {
                var original = profile.CharacterData?.PmcData?.Inventory?.Items?.FirstOrDefault(i =>
                    i.Id == item.Id
                );
                if (original == null || !Read(original, out finish))
                {
                    if (Read(item, out _))
                        continue;
                    finish = TemplateCatalog.FromInstance(id);
                }
            }
            ((item.Upd ??= new()).ExtensionData ??= new())[Field] = finish;
        }
    }

    internal static void IndexMail(
        SptProfile profile,
        Dictionary<string, int> snapshot,
        Dictionary<string, int> saved
    )
    {
        if (profile.DialogueRecords == null)
            return;
        foreach (var (sender, chat) in profile.DialogueRecords)
        foreach (var message in chat.Messages ?? [])
        {
            if (
                message.MessageType != MessageType.InsuranceReturn
                && sender.ToString() != "579dc571d53a0658a154fbec"
            )
                continue;
            foreach (var item in message.Items?.Data ?? [])
                if (Read(item, out var value))
                    snapshot[item.Id.ToString()] = saved[item.Id.ToString()] = value;
        }
    }
}

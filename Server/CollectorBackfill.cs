using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace Hawks.Prism;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public sealed class CollectorBackfill(SaveServer saves, MailSendService mail) : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        foreach (var (session, profile) in saves.GetProfiles())
        {
            var pmc = profile.CharacterData?.PmcData;
            if (pmc?.Id == null || pmc.Info?.RegistrationDate is not > 0)
                continue;
            string character = $"{pmc.Id}/{pmc.Info.RegistrationDate}";
            const string key = "HawksM7CollectorGiftHandled";
            var flags = profile.ExtensionData ??= new();
            if (flags.TryGetValue(key, out var previous) && previous?.ToString() == character)
                continue;

            bool complete =
                pmc.Quests?.Any(q =>
                    q.QId.ToString() == Catalog.Collector && q.Status == QuestStatusEnum.Success
                ) == true;
            var dialogue = profile.DialogueRecords?.GetValueOrDefault(Catalog.Fence);
            bool delivered =
                dialogue?.Messages?.Any(m =>
                    m.TemplateId == Catalog.GiftMessage || m.Text == Catalog.GiftLine
                ) == true;
            if (complete && !delivered)
            {
                var root = new MongoId();
                var items = Catalog.CandyGift("collector/backfill/" + root, root);
                foreach (var item in items)
                    (item.Upd ??= new()).SpawnedInSession = true;
                mail.SendDirectNpcMessageToPlayer(
                    session,
                    Catalog.Fence,
                    MessageType.NpcTraderMessage,
                    Catalog.GiftLine,
                    items
                );
            }
            // An unfinished character will receive the ordinary Collector success reward.
            // Store this decision with the mailbox so claiming or deleting mail cannot repeat it.
            flags[key] = character;
            await saves.SaveProfileAsync(session, cancellationToken);
        }
    }
}

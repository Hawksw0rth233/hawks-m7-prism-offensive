using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace Hawks.Prism;

public record CounterRequest : IRequestData
{
    public string Id { get; set; } = "";
    public string Event { get; set; } = "";
}

[Injectable]
public class CounterRouter(JsonUtil json, SaveServer saves)
    : StaticRouter(
        json,
        [
            new RouteAction<CounterRequest>(
                "/hawks/m7-prism/counter",
                (url, req, session, output, token) =>
                    new ValueTask<string>(Lookup(saves, session, req))
            ),
        ]
    )
{
    static readonly object Gate = new();

    static string Lookup(SaveServer saves, MongoId session, CounterRequest request)
    {
        lock (Gate)
        {
            if (!saves.ProfileExists(session))
                return "0";
            var weapon = saves
                .GetProfile(session)
                .CharacterData?.PmcData?.Inventory?.Items?.FirstOrDefault(i =>
                    i.Id.ToString() == request.Id && i.Template.ToString() == Catalog.Id("lower")
                );
            if (weapon is null)
                return "0";
            var data = (weapon.Upd ??= new Upd()).ExtensionData ??= new();
            _ = int.TryParse(data.GetValueOrDefault("HawksPrismKills")?.ToString(), out var count);
            if (
                Guid.TryParseExact(request.Event, "N", out _)
                && data.GetValueOrDefault("HawksPrismLastKill")?.ToString() != request.Event
            )
            {
                data["HawksPrismLastKill"] = request.Event;
                data["HawksPrismKills"] = ++count;
            }
            return count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}

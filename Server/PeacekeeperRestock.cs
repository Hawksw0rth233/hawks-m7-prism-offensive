using System.Security.Cryptography;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.Prism;

[Injectable(InjectionType.Singleton)]
public sealed class PeacekeeperRestock(TradersTable traders, TemplateTable templates) : IOnUpdate
{
    internal const string TraderId = "5935c25fb3acc3127c3d8cd9";
    private const string FinishField = "HawksM7PrismTemplate";
    private static readonly MongoId Receiver = Catalog.Id("lower");
    private List<Item>? lastStock;
    private long? deadline;

    public Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        var trader = traders.GetTrader(TraderId);
        if (trader == null || Catalog.InitialStock == null)
            return Task.FromResult(false);
        var stock = trader.Assort;
        var next = trader.Base.NextResupply;
        if (!ReferenceEquals(stock.Items, lastStock ?? Catalog.InitialStock) && next != deadline)
        {
            var rifle = stock.Items.FirstOrDefault(i =>
                i.Template == Receiver && i.SlotId == "hideout"
            );
            if (
                rifle?.Upd?.ExtensionData?.TryGetValue(FinishField, out var raw) == true
                && int.TryParse(raw?.ToString(), out int old)
                && TemplateCatalog.ById.ContainsKey(old)
                && rifle.Id.ToString() == Catalog.StockId(old)
                && stock.BarterScheme.TryGetValue(rifle.Id, out var barter)
                && barter is [[var usd]]
                && stock.LoyalLevelItems.TryGetValue(rifle.Id, out int level)
            )
            {
                var choices = Catalog.Finishes.Where(id => id != old).ToArray();
                int finish = choices[RandomNumberGenerator.GetInt32(choices.Length)];
                MongoId id = Catalog.StockId(finish);
                var upd = rifle.Upd with
                {
                    ExtensionData = new(rifle.Upd.ExtensionData),
                    BuyRestrictionCurrent = 0,
                };
                upd.ExtensionData[FinishField] = finish;
                var updated = rifle with { Id = id, Upd = upd };
                var items = stock
                    .Items.Select(i =>
                        ReferenceEquals(i, rifle) ? updated
                        : i.ParentId == rifle.Id.ToString() ? i with { ParentId = id }
                        : i
                    )
                    .ToList();
                double Market(MongoId tpl) =>
                    templates.Prices.TryGetValue(tpl, out var value) && value > 0
                        ? value
                        : Convert.ToDouble(templates.Handbook.Items.Single(x => x.Id == tpl).Price);
                var build = new List<Item> { rifle };
                for (int i = 0; i < build.Count; i++)
                    build.AddRange(stock.Items.Where(x => x.ParentId == build[i].Id.ToString()));
                double unit = Convert.ToDouble(
                    templates.Handbook.Items.Single(x => x.Id == usd.Template).Price
                );
                var offers = new Dictionary<MongoId, List<List<BarterScheme>>>(stock.BarterScheme);
                offers.Remove(rifle.Id);
                offers[id] =
                [
                    [
                        usd with
                        {
                            Count = Math.Ceiling(
                                build.Sum(i => Market(i.Template))
                                    * TemplateCatalog.ById[finish].Premium
                                    * .90
                                    / unit
                            ),
                        },
                    ],
                ];
                var levels = new Dictionary<MongoId, int>(stock.LoyalLevelItems);
                levels.Remove(rifle.Id);
                levels[id] = level;
                trader.Assort = stock with
                {
                    Items = items,
                    BarterScheme = offers,
                    LoyalLevelItems = levels,
                };
                trader.Base.RefreshTraderRagfairOffers = true;
            }
        }
        lastStock = trader.Assort.Items;
        deadline = next;
        return Task.FromResult(true);
    }
}

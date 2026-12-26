using System.Security.Cryptography;
using System.Text;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Hawks.Prism;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration - 1)]
public sealed class Catalog(
    CustomItemService custom,
    TemplateTable templates,
    GlobalTable globals,
    TradersTable traders,
    BotTable bots,
    LocaleTable locales,
    SPTarkov.Server.Core.Models.Spt.Config.TraderConfig traderConfig
) : IOnLoad
{
    internal static string Id(string key) =>
        Convert
            .ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("team.aminus.m7-prism/" + key)))[
                ..24
            ]
            .ToLowerInvariant();

    internal static readonly int[] Finishes = TemplateCatalog.ById.Keys.ToArray();
    internal static readonly int PeacekeeperFinish = Finishes[
        RandomNumberGenerator.GetInt32(Finishes.Length)
    ];

    internal static string StockId(int finish) => Id("offer/lower/" + finish);

    internal static readonly string PeacekeeperOffer = StockId(PeacekeeperFinish);
    internal static List<Item>? InitialStock;

    record Part(string Key, string Donor, string En, string Zh, string Ja, string Short);

    static readonly Part[] Parts =
    [
        new(
            "lower",
            "65290f395ae2ae97b80fdf2d",
            "SIG MCX-SPEAR 6.8x51 assault rifle (Prism Offensive)",
            "SIG MCX SPEAR 6.8x51突击步枪（棱镜攻势）",
            "SIG MCX-SPEAR 6.8x51 アサルトライフル（プリズムオフェンシブ）",
            "M7 Prism"
        ),
        new(
            "upper",
            "6529119424cbe3c74a05e5bb",
            "HAAVK Industries M7 6.8x51 upper receiver (Prism Offensive)",
            "HAAVK Industries M7 6.8x51上机匣（棱镜攻势）",
            "HAAVK Industries M7 6.8x51 アッパーレシーバー（プリズムオフェンシブ）",
            "Prism 6.8"
        ),
        new(
            "mag",
            "65293c38fc460e50a509cb25",
            "HAAVK Industries M7 6.8x51 20-round magazine (Prism Offensive)",
            "HAAVK Industries M7 6.8x51 20发弹匣（棱镜攻势）",
            "HAAVK Industries M7 6.8x51 20連マガジン（プリズムオフェンシブ）",
            "Prism 20"
        ),
        new(
            "longMag",
            "65293c7a17e14363030ad308",
            "HAAVK Industries M7 6.8x51 30-round magazine (Prism Offensive)",
            "HAAVK Industries M7 6.8x51 30发弹匣（棱镜攻势）",
            "HAAVK Industries M7 6.8x51 30連マガジン（プリズムオフェンシブ）",
            "Prism 30"
        ),
        new(
            "extendedMag",
            "65293c7a17e14363030ad308",
            "HAAVK Industries M7 6.8x51 45-round magazine (Prism Offensive)",
            "HAAVK Industries M7 6.8x51 45发弹匣（棱镜攻势）",
            "HAAVK Industries M7 6.8x51 45連マガジン（プリズムオフェンシブ）",
            "Prism 45"
        ),
        new(
            "charge",
            "6529109524cbe3c74a05e5b7",
            "HAAVK Industries M7 charging handle (Prism Offensive)",
            "HAAVK Industries M7拉机柄（棱镜攻势）",
            "HAAVK Industries M7 チャージングハンドル（プリズムオフェンシブ）",
            "Prism CH"
        ),
        new(
            "stock",
            "6529348224cbe3c74a05e5c4",
            "HAAVK Industries M7 Strike stock (Prism Offensive)",
            "HAAVK Industries M7 Strike枪托（棱镜攻势）",
            "HAAVK Industries M7 Strike ストック（プリズムオフェンシブ）",
            "Strike"
        ),
        new(
            "grip",
            "652911675ae2ae97b80fdf3c",
            "HAAVK Industries M7 pistol grip (Prism Offensive)",
            "HAAVK Industries M7手枪式握把（棱镜攻势）",
            "HAAVK Industries M7 ピストルグリップ（プリズムオフェンシブ）",
            "Prism PG"
        ),
        new(
            "guard",
            "652910ef50dc782999054b97",
            "HAAVK Industries M7 long handguard (Prism Offensive)",
            "HAAVK Industries M7长护木（棱镜攻势）",
            "HAAVK Industries M7 ロングハンドガード（プリズムオフェンシブ）",
            "Prism HG"
        ),
        new(
            "barrel",
            "652910565ae2ae97b80fdf35",
            "HAAVK Industries M7 6.8x51 13 inch barrel (Prism Offensive)",
            "HAAVK Industries M7 6.8x51 13英寸枪管（棱镜攻势）",
            "HAAVK Industries M7 6.8x51 13インチバレル（プリズムオフェンシブ）",
            "Prism 13\""
        ),
        new(
            "muzzle",
            "6529113b5ae2ae97b80fdf39",
            "HAAVK Industries M7 6.8x51 muzzle brake (Prism Offensive)",
            "HAAVK Industries M7 6.8x51制退器（棱镜攻势）",
            "HAAVK Industries M7 6.8x51 マズルブレーキ（プリズムオフェンシブ）",
            "Prism MB"
        ),
        new(
            "hydra",
            "65392f611406374f82152ba5",
            "HAAVK Industries Multi-Purpose Tactical Riser (Prism Offensive)",
            "HAAVK Industries 多用途战术增高架（棱镜攻势）",
            "HAAVK Industries 多目的タクティカルライザー（プリズムオフェンシブ）",
            "MPT Riser"
        ),
        new(
            "foregrip",
            "5a7dbfc1159bd40016548fde",
            "HAAVK Industries CQR tactical foregrip (Prism Offensive)",
            "HAAVK Industries CQR 战术前握把（棱镜攻势）",
            "HAAVK Industries CQR タクティカルグリップ（プリズムオフェンシブ）",
            "CQR Prism"
        ),
        new(
            "frontSight",
            "5bc09a30d4351e00367fb7c8",
            "MCX-SPEAR flip-up front sight (Prism Offensive)",
            "MCX SPEAR翻转式准星（棱镜攻势）",
            "MCX-SPEAR 折り畳み式フロントサイト（プリズムオフェンシブ）",
            "Prism FS"
        ),
        new(
            "rearSight",
            "5bc09a18d4351e003562b68e",
            "MCX-SPEAR flip-up rear sight (Prism Offensive)",
            "MCX SPEAR翻转式照门（棱镜攻势）",
            "MCX-SPEAR 折り畳み式リアサイト（プリズムオフェンシブ）",
            "Prism RS"
        ),
    ];

    record Balance(
        int Width,
        int Height,
        double Weight,
        double Ergo,
        double Recoil,
        string En,
        string Zh,
        string Ja
    );

    static readonly Dictionary<string, Balance> Specs = new()
    {
        ["lower"] = new(
            1,
            1,
            0.4,
            46,
            0,
            "A 6.8x51 SPEAR from the Prism Offensive collection. The lower receiver carries the finish pattern shared by its fitted Prism parts.",
            "棱镜攻势系列的 6.8×51 SPEAR。涂装模板保存在下机匣上，安装的棱镜配件随之配色。",
            "プリズムオフェンシブの6.8×51 SPEAR。装着した専用パーツの配色はロアレシーバーのパターンで決まる。"
        ),
        ["upper"] = new(
            2,
            1,
            0.29,
            8,
            -5,
            "The Prism upper receiver houses the bolt assembly and carries the top rail and rear display.",
            "棱镜上机匣容纳枪机组件，顶部设有导轨，后方配有显示屏。",
            "ボルト機構を収める専用アッパー。上面にレール、後部にディスプレイを備える。"
        ),
        ["charge"] = new(
            1,
            1,
            0.04,
            3.5,
            0,
            "A removable charging handle for the Prism upper receiver. Its finish matches the fitted receiver.",
            "棱镜上机匣专用的可拆卸拉机柄，表面随整枪模板变色。",
            "プリズムアッパー専用の着脱式チャージングハンドル。装着すると本体と同じ配色になる。"
        ),
        ["mag"] = new(
            1,
            2,
            0.25,
            0,
            0,
            "A 20-round magazine with a transparent body that reveals the cartridges and follower.",
            "20 发透明弹匣，透过匣体可见弹列和托弹板。",
            "弾列とフォロワーが見える透明ボディの20連マガジン。"
        ),
        ["extendedMag"] = new(
            1,
            2,
            0.46,
            -5,
            0,
            "The SpearXL magazine carries 45 rounds of 6.8x51 mm in a wide, transparent body. Four columns converge into two below the feed lips, keeping the magazine shorter than the 30-round Prism.",
            "SpearXL 45 发透明弹匣。加宽的匣体下部容纳四排弹药，向上收束为双排。比 30 发棱镜弹匣更短，却能多携带 15 发。",
            "M7用のSpearXL 45連マガジン。幅広の透明な本体に4列で収めた弾薬が上部で2列にまとまる。30連型よりも短く、装弾数は15発多い。"
        ),
        ["longMag"] = new(
            1,
            2,
            0.34,
            -2,
            0,
            "An extended 30-round Prism magazine. The transparent housing exposes the spring and the full cartridge stack.",
            "加长型 30 发棱镜弹匣，透明匣体内可见弹簧和整列弹药。",
            "スプリングと弾列が見える、延長型のプリズム30連マガジン。"
        ),
        ["stock"] = new(
            2,
            1,
            0.46,
            2,
            -25,
            "The Strike stock favors recoil control over handling. Its open frame takes the receiver pattern.",
            "Strike 枪托侧重后坐控制，人机加成较低。镂空框架随机匣模板配色。",
            "反動の制御を重視したStrikeストック。肉抜きされたフレームにレシーバーの配色が入る。"
        ),
        ["grip"] = new(
            1,
            1,
            0.11,
            15,
            0,
            "A contoured Prism pistol grip with a pronounced palm shelf.",
            "棱镜后握把采用贴合掌形的轮廓，下端带有掌托。",
            "手のひらに沿う形状とパームレストを備えたプリズム用ピストルグリップ。"
        ),
        ["guard"] = new(
            3,
            1,
            0.37,
            12,
            -3,
            "A long Prism handguard with mounting points for a foregrip and a folding front sight.",
            "棱镜长护木提供前握把和折叠准星的安装位。",
            "フォアグリップと折り畳み式フロントサイトを装着できるロングハンドガード。"
        ),
        ["barrel"] = new(
            3,
            1,
            0.52,
            -5,
            -5,
            "A 330 mm barrel chambered in 6.8x51 for the Prism upper receiver.",
            "棱镜上机匣专用的 330 毫米枪管，口径为 6.8×51。",
            "プリズムアッパー用の330 mmバレル。口径は6.8×51。"
        ),
        ["muzzle"] = new(
            1,
            1,
            0.115,
            -2,
            -12,
            "A stand-alone Prism muzzle brake. Its ports help control recoil. It has no suppressor mount.",
            "独立式棱镜制退器，通过排气口减轻后坐，不带消音器接口。",
            "反動を抑える単体式のプリズムマズルブレーキ。サプレッサー用マウントは備えていない。"
        ),
        ["hydra"] = new(
            2,
            1,
            0.15,
            1,
            0,
            "A raised platform for a compact optic with a separate mounting position for a tactical device.",
            "为紧凑型瞄具提供抬高的安装平台，并另设战术设备安装位。",
            "小型照準器の取り付け位置を高くするライザー。タクティカルデバイス用の取り付け部を別に備える。"
        ),
        ["foregrip"] = new(
            1,
            2,
            0.17,
            4,
            -4,
            "A rail-mounted CQR foregrip with an angled, open frame and a broad supporting surface.",
            "导轨安装式 CQR 前握把，倾斜的开放式框架提供宽大的支撑面。",
            "傾斜したオープンフレームと広い支持面を持つレール装着式CQRフォアグリップ。"
        ),
        ["frontSight"] = new(
            1,
            1,
            0.034,
            2,
            0,
            "A folding rail-mounted front post for the Prism handguard.",
            "安装在棱镜护木导轨上的折叠式准星。",
            "プリズムハンドガードのレールに装着する折り畳み式フロントポスト。"
        ),
        ["rearSight"] = new(
            1,
            1,
            0.036,
            2,
            0,
            "A folding rear aperture for the receiver rail, paired with the Prism front post.",
            "安装于机匣导轨的折叠式觇孔照门，与棱镜准星配套。",
            "プリズムフロントサイトと組み合わせて使う、レシーバーレール用の折り畳み式リアサイト。"
        ),
    };
    internal static readonly HashSet<string> SupportedTemplates = Parts
        .Select(p => Id(p.Key))
        .ToHashSet();
    static readonly (string Parent, string Slot, string Child)[] Fit =
    [
        ("lower", "mod_reciever", "upper"),
        ("lower", "mod_magazine", "mag"),
        ("lower", "mod_stock_000", "stock"),
        ("lower", "mod_pistol_grip", "grip"),
        ("upper", "mod_charge", "charge"),
        ("upper", "mod_handguard", "guard"),
        ("upper", "mod_barrel", "barrel"),
        ("barrel", "mod_muzzle", "muzzle"),
    ];

    static string Template(string key) => key.Length == 24 ? key : Id(key);

    internal const string Collector = "5c51aac186f77432ea65c552";
    internal const string Fence = "579dc571d53a0658a154fbec";
    internal const string GiftLine = "Good work. You earned this. Consider it a present.";
    internal static string GiftMessage => Id("collector/message") + " successMessageText";

    static List<Item> Assembly(string ns, MongoId root)
    {
        var nodes = new Dictionary<string, MongoId> { ["lower"] = root };
        var parts = new List<Item>();
        foreach (var (parent, slot, child) in Fit)
        {
            var id = Id(ns + "/" + child);
            nodes[child] = id;
            parts.Add(
                new Item
                {
                    Id = id,
                    Template = Template(child),
                    ParentId = nodes[parent],
                    SlotId = slot,
                }
            );
        }
        return parts;
    }

    internal static List<Item> CandyGift(string ns, MongoId root) =>
        [
            new Item
            {
                Id = root,
                Template = Id("lower"),
                Upd = new()
                {
                    StackObjectsCount = 1,
                    SpawnedInSession = true,
                    ExtensionData = new() { ["HawksM7PrismTemplate"] = 90001 },
                },
            },
            .. Assembly(ns, root),
        ];

    internal static void ConfigureGuard(TemplateTable database)
    {
        var guard = database.Items[Id("guard")].Properties!;
        guard.Slots = [.. guard.Slots!.Where(s => s.Name is "mod_foregrip" or "mod_sight_front")];
        // Copy both CAA rail slots without sharing mutable filters with the donor.
        var donor = database.Items["5e5699df2161e06ac158df6f"].Properties!.Slots!;
        var cloner = new SPTarkov.Server.Core.Utils.Cloners.FastCloner();
        foreach (var name in new[] { "mod_tactical_000", "mod_tactical_001" })
        {
            var socket = cloner.Clone(donor.Single(s => s.Name == name))!;
            socket.Id = Id("guard/" + name);
            socket.Parent = Id("guard");
            socket.Required = false;
            guard.Slots = [.. guard.Slots, socket];
        }
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        foreach (var p in Parts)
        {
            var spec = Specs[p.Key];
            var donor = templates.Items[p.Donor];
            var book = templates.Handbook.Items.Single(b => b.Id == donor.Id);
            var result = custom.CreateItemFromClone(
                new NewItemFromCloneDetails
                {
                    ItemTplToClone = donor.Id,
                    NewId = Id(p.Key),
                    NewItemName = "m7_prism_" + p.Key,
                    ParentId = donor.Parent,
                    HandbookParentId = book.ParentId,
                    HandbookPriceRoubles = book.Price * (p.Key == "extendedMag" ? 3 : 2),
                    FleaPriceRoubles =
                        (p.Key == "extendedMag" ? 3 : 2)
                        * templates.Prices.GetValueOrDefault(
                            donor.Id,
                            Convert.ToDouble(book.Price)
                        ),
                    AddToHandbook = true,
                    AddToFleaPriceDb = true,
                    Locales = new()
                    {
                        ["en"] = new()
                        {
                            Name = p.En,
                            ShortName = p.Short,
                            Description = spec.En,
                        },
                        ["ch"] = new()
                        {
                            Name = p.Zh,
                            ShortName = p.Short,
                            Description = spec.Zh,
                        },
                        ["jp"] = new()
                        {
                            Name = p.Ja,
                            ShortName = p.Short,
                            Description = spec.Ja,
                        },
                    },
                }
            );
            if (!result.Success)
                throw new InvalidDataException(string.Join(", ", result.Errors));
            var prop = templates.Items[Id(p.Key)].Properties!;
            prop.Prefab = prop.Prefab! with
            {
                Path = "hawks_prism_" + p.Key.ToLowerInvariant() + ".bundle",
            };
            prop.Width = spec.Width;
            prop.Height = spec.Height;
            prop.Weight = spec.Weight;
            prop.Ergonomics = spec.Ergo;
            if (p.Key != "lower")
                prop.Recoil = spec.Recoil;
            if (p.Key == "stock")
            {
                prop.ExtraSizeRight = 1;
                prop.ExtraSizeForceAdd = true;
                prop.HasShoulderContact = true;
            }
            if (p.Key is "mag" or "longMag" or "extendedMag")
            {
                prop.CheckTimeModifier = -15;
                prop.LoadUnloadModifier = -10;
            }
            foreach (var s in prop.Slots ?? [])
            {
                s.Id = Id(p.Key + "/" + s.Name);
                s.Parent = Id(p.Key);
            }
            if (p.Key == "barrel")
            {
                // Mounted muzzle socket sits 246 mm farther forward than on the SPEAR donor.
                prop.ExtraSizeLeft = 4;
                prop.Slots = [.. prop.Slots!.Where(s => s.Name != "mod_gas_block")];
            }
            foreach (var s in prop.Cartridges ?? [])
            {
                s.Id = Id(p.Key + "/" + s.Name);
                s.Parent = Id(p.Key);
            }
            foreach (var s in prop.Chambers ?? [])
            {
                s.Id = Id(p.Key + "/" + s.Name);
                s.Parent = Id(p.Key);
            }
            if (p.Key == "extendedMag")
            {
                prop.Cartridges!.Single().MaxCount = 45;
                prop.ExtraSizeDown = 0;
            }
            if (p.Key == "longMag")
                prop.Cartridges!.Single().MaxCount = 30;
            if (p.Key is "stock" or "muzzle")
                prop.Slots = [];
        }
        var guard = templates.Items[Id("guard")].Properties!;
        ConfigureGuard(templates);
        var rail = templates
            .Items["5b7be4895acfc400170e2dd5"]
            .Properties!.Slots!.Single(s => s.Name == "mod_foregrip");
        var nativeRailFilter = rail.Properties!.Filters!.Single().Filter!;
        foreach (
            var filter in guard.Slots!.Single(s => s.Name == "mod_foregrip").Properties!.Filters!
        )
            filter.Filter = [.. nativeRailFilter];
        foreach (var item in templates.Items.Values)
        foreach (var slot in item.Properties?.Slots ?? [])
            if (slot.Name == "mod_foregrip")
                foreach (var filter in slot.Properties!.Filters!)
                    if (filter.Filter!.Contains("5a7dbfc1159bd40016548fde"))
                        filter.Filter.Add(Id("foregrip"));
        var lower = templates.Items[Id("lower")].Properties!;
        var upper = templates.Items[Id("upper")].Properties!;
        var handle = lower.Slots!.Single(s => s.Name == "mod_charge");
        lower.Slots = [.. lower.Slots!.Where(s => s != handle)];
        handle.Parent = Id("upper");
        handle.Id = Id("upper/mod_charge");
        foreach (var filter in handle.Properties!.Filters!)
            filter.Filter = [Id("charge")];
        upper.Slots = [.. upper.Slots!, handle];
        foreach (var (parent, slot, child) in Fit)
        {
            var filters = templates
                .Items[Id(parent)]
                .Properties!.Slots!.Single(s => s.Name == slot)
                .Properties!.Filters!;
            foreach (var f in filters)
            {
                if (slot == "mod_magazine")
                    f.Filter!.UnionWith([Id("longMag"), Id("extendedMag")]);
                if (slot is "mod_muzzle" or "mod_magazine")
                    f.Filter!.Add(Template(child));
                else
                    f.Filter = [Template(child)];
            }
        }
        foreach (
            var (parent, slot, child) in new[]
            {
                ("guard", "mod_foregrip", "foregrip"),
                ("guard", "mod_sight_front", "frontSight"),
                ("upper", "mod_sight_rear", "rearSight"),
                ("upper", "mod_scope", "hydra"),
            }
        )
        {
            foreach (
                var filter in templates
                    .Items[Id(parent)]
                    .Properties!.Slots!.Single(s => s.Name == slot)
                    .Properties!.Filters!
            )
                filter.Filter!.Add(Id(child));
        }
        var railScopes = templates
            .Items["5c064c400db834001d23f468"]
            .Properties!.Slots!.Single(s => s.Name == "mod_scope")
            .Properties!.Filters!;
        foreach (
            var filter in templates
                .Items[Id("hydra")]
                .Properties!.Slots!.Single(s => s.Name == "mod_scope")
                .Properties!.Filters!
        )
            filter.Filter!.UnionWith(railScopes.SelectMany(f => f.Filter!));
        var mastery = globals.Configuration.Mastering.FirstOrDefault(s =>
            s.Templates.Contains(Parts[0].Donor)
        );
        if (mastery != null && !mastery.Templates.Contains(Id("lower")))
            mastery.Templates = [.. mastery.Templates, Id("lower")];
        var preset = Id("preset");
        var root = Id("preset/root");
        globals.ItemPresets[preset] = new Preset
        {
            Id = preset,
            Type = "Preset",
            Name = Parts[0].En,
            Encyclopedia = Id("lower"),
            Parent = root,
            ChangeWeaponName = false,
            Items = [new() { Id = root, Template = Id("lower") }, .. Assembly("preset", root)],
        };
        var shop = traders.GetTrader("5935c25fb3acc3127c3d8cd9")!.Assort;
        const string usd = "5696686a4bdc2da3298b456a";
        foreach (var p in Parts)
        {
            var offer = p.Key == "lower" ? PeacekeeperOffer : Id("offer/" + p.Key);
            List<Item> parts = p.Key == "lower" ? Assembly("shop", offer) : [];
            var listing = new Item
            {
                Id = offer,
                Template = Id(p.Key),
                ParentId = "hideout",
                SlotId = "hideout",
                Upd = new() { UnlimitedCount = true, StackObjectsCount = 999999 },
            };
            if (p.Key == "lower")
            {
                var mount = Id("shop/hydra");
                parts.Add(
                    new Item
                    {
                        Id = mount,
                        Template = Id("hydra"),
                        ParentId = Id("shop/upper"),
                        SlotId = "mod_scope",
                    }
                );
                parts.Add(
                    new Item
                    {
                        Id = Id("shop/mrs"),
                        Template = "570fd721d2720bc5458b4596",
                        ParentId = mount,
                        SlotId = "mod_scope",
                    }
                );
                listing.Upd.ExtensionData = new() { ["HawksM7PrismTemplate"] = PeacekeeperFinish };
                listing.Upd.BuyRestrictionCurrent = 0;
                listing.Upd.BuyRestrictionMax = 1;
            }
            shop.Items.Add(listing);
            shop.Items.AddRange(parts);
            double Price(MongoId id) =>
                Convert.ToDouble(templates.Handbook.Items.Single(b => b.Id == id).Price);
            shop.BarterScheme[offer] =
            [
                [
                    new()
                    {
                        Template = usd,
                        Count = Math.Ceiling(
                            (Price(Id(p.Key)) + parts.Sum(i => Price(i.Template))) / Price(usd)
                        ),
                    },
                ],
            ];
            if (p.Key == "lower")
            {
                double Flea(MongoId tpl) =>
                    templates.Prices.TryGetValue(tpl, out var price) && price > 0
                        ? price
                        : Price(tpl);
                double market =
                    (Flea(listing.Template) + parts.Sum(i => Flea(i.Template)))
                    * TemplateCatalog.ById[PeacekeeperFinish].Premium;
                shop.BarterScheme[offer] =
                [
                    [new() { Template = usd, Count = Math.Ceiling(market * .90 / Price(usd)) }],
                ];
            }
            shop.LoyalLevelItems[offer] = 4;
        }
        InitialStock = shop.Items;
        traderConfig.Fence.Blacklist.Add(Id("lower"));
        var collector = templates.Quests[Collector];
        var gift = Id("collector/gift");
        collector
            .Rewards!["Success"]
            .Add(
                new Reward
                {
                    Id = Id("collector/reward"),
                    Type = RewardType.Item,
                    Value = 1,
                    Target = gift,
                    Items = CandyGift("collector", gift),
                }
            );
        var originalMessage = collector.SuccessMessageText!;
        var giftMessage = GiftMessage;
        collector.SuccessMessageText = giftMessage;
        foreach (var language in locales.Global.Values)
            language.AddTransformer(data =>
            {
                if (data != null)
                    data[giftMessage] =
                        data.TryGetValue(originalMessage, out var original)
                        && !string.IsNullOrWhiteSpace(original)
                            ? original + "\n\n" + GiftLine
                            : GiftLine;
                return data;
            });
        foreach (var bot in bots.Types.Values)
        {
            var inv = bot?.BotInventory;
            if (inv?.Equipment == null || inv.Mods == null)
                continue;
            var eligible = inv
                .Equipment.Values.Where(p =>
                    p.TryGetValue(Parts[0].Donor, out var weight) && weight > 0
                )
                .ToArray();
            if (eligible.Length == 0)
                continue;
            foreach (var pool in eligible)
                pool[Id("lower")] = Math.Max(1, pool[Parts[0].Donor] / 5);
            foreach (var (par, slot, child) in Fit)
            {
                var id = Id(par);
                if (!inv.Mods.TryGetValue(id, out var slots))
                    inv.Mods[id] = slots = new();
                slots[slot] = [Template(child)];
            }
        }
        OfferInstances.Install();
        return Task.CompletedTask;
    }
}

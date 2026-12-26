using System;
using System.Collections;
using System.Reflection;
using BepInEx.Bootstrap;

namespace Hawks.Prism.Client
{
    internal static class PrismDisplay
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        static readonly Type Api =
            BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.TryGetValue(
                "com.acidphantasm.stattrack",
                out var plugin
            )
                ? plugin.Instance.GetType().Assembly.GetType("StattrackClient.Utils.JsonFileUtils")
                : null;
        static readonly FieldInfo Loaded = Api?.GetField("_hasLoadedFromServer", Static);
        static readonly PropertyInfo Saved = Api?.GetProperty("WeaponInfoOutOfRaid", Static);
        static readonly PropertyInfo Raid = Api?.GetProperty("WeaponInfoForRaid", Static);
        static readonly FieldInfo Kills = Saved
            ?.PropertyType.GetGenericArguments()[1]
            .GetField("Kills");

        internal static int? Count(string instance, bool inRaid)
        {
            if (Loaded?.GetValue(null) as bool? != true || Kills == null || Raid == null)
                return null;
            int Read(PropertyInfo table)
            {
                var entry = (table.GetValue(null) as IDictionary)?[instance];
                return entry == null ? 0 : (int)Kills.GetValue(entry);
            }
            return Read(Saved) + (inRaid ? Read(Raid) : 0);
        }
    }
}

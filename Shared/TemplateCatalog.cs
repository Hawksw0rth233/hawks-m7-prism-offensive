using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Hawks.Prism
{
    internal sealed class TemplateCatalog
    {
        internal readonly int Id,
            Group,
            Material1,
            Material2,
            Color1,
            Color2;
        internal readonly bool HasKillCounter;

        TemplateCatalog(int[] v)
        {
            Id = v[0];
            Group = v[1];
            Material1 = v[2];
            Material2 = v[3];
            Color1 = v[4];
            Color2 = v[5];
            HasKillCounter = v[6] != 0;
        }

        static readonly TemplateCatalog[] Rows = Load();
        internal static readonly Dictionary<int, TemplateCatalog> ById = Rows.ToDictionary(row =>
            row.Id
        );
        static readonly Dictionary<int, TemplateCatalog[]> Groups = Rows.GroupBy(row => row.Group)
            .ToDictionary(group => group.Key, group => group.ToArray());
        internal double Premium =>
            Group == 11491 ? 3
            : Group == 11482 ? 2
            : Group == 11481 ? 1.5
            : 1;
        internal int SpecialFinish =>
            Id == 90001 ? 1
            : Id == 90002 ? 2
            : 0;
        internal const int Unit01 = 90003;
        internal const int Loose = 15704;

        static TemplateCatalog[] Load()
        {
            using (
                var reader = new StreamReader(
                    typeof(TemplateCatalog).Assembly.GetManifestResourceStream("Prism.templates")
                        ?? throw new InvalidDataException("Missing Prism template catalog")
                )
            )
            {
                return reader
                    .ReadToEnd()
                    .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => new TemplateCatalog(
                        line.Split('\t').Select(int.Parse).ToArray()
                    ))
                    .ToArray();
            }
        }

        internal static int FromInstance(string id, bool newOffer = false)
        {
            uint h = 2166136261;
            foreach (char c in id)
                h = unchecked((h ^ c) * 16777619);
            h = Mix(h);
            uint roll = h % 100;
            int group =
                roll < 65 ? 11358
                : roll < 89 ? 11481
                : roll < 98 ? 11482
                : 11491;
            var choices = Groups[group];
            // Keep the historical fallback stable for receivers without a saved finish.
            int count = choices.Length;
            if (group == 11491)
            {
                if (newOffer && Mix(h ^ 0xd6379f5bu) % (uint)count == 0)
                    return 90004;
                count--;
                if (newOffer && Mix(h ^ 0xa6de3287u) % (uint)count == 0)
                    return Unit01;
                count--;
            }
            return choices[Mix(h ^ 0x9e3779b9u) % (uint)count].Id;
        }

        static uint Mix(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x85ebca6bu;
                h ^= h >> 13;
                h *= 0xc2b2ae35u;
                return h ^ (h >> 16);
            }
        }
    }
}

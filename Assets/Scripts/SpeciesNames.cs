using System.Collections.Generic;
using UnityEngine;

// Names a 随机角色 can get, by species (中文, English). To add names, add lines to a species' list;
// a species with no names keeps the default 玩家N.
public static class SpeciesNames
{
    static readonly Dictionary<Species, string[][]> names = new Dictionary<Species, string[][]>
    {
        { Species.Fox, new[]
            {
                // Male
                new[] { "墨白", "Mobai" },
                new[] { "南风", "Nanfeng" },
                new[] { "长明", "Changming" },
                new[] { "洛川", "Luochuan" },
                new[] { "凌云", "Lingyun" },
                new[] { "白羽", "Baiyu" },
                new[] { "无尘", "Wuchen" },
                new[] { "明渊", "Mingyuan" },
                new[] { "苍羽", "Cangyu" },
                new[] { "云墨", "Yunmo" },
                new[] { "归山", "Guishan" },
                new[] { "怀玉", "Huaiyu" },
                // Female
                new[] { "青黛", "Qingdai" },
                new[] { "绯月", "Feiyue" },
                new[] { "兰音", "Lanyin" },
                new[] { "洛衣", "Luoyi" },
                new[] { "云姬", "Yunji" },
                new[] { "明珠", "Mingzhu" },
                new[] { "琉璃", "Liuli" },
                new[] { "苏月", "Suyue" },
                new[] { "瑶华", "Yaohua" },
            }
        },
    };

    // A random name of this species in the current language that isn't in `taken`; null if there is none.
    public static string Pick(Species species, ICollection<string> taken)
    {
        if (!names.TryGetValue(species, out var list) || list.Length == 0) return null;
        int lang = L.Current == Language.English ? 1 : 0;
        var free = new List<string>();
        foreach (var pair in list)
            if (!taken.Contains(pair[0]) && !taken.Contains(pair[1])) free.Add(pair[lang]);
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
    }
}

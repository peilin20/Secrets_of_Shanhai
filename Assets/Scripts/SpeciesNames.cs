using System.Collections.Generic;
using UnityEngine;

// Names a 随机角色 can get, by species and body type (中文, English). To add names, add lines to a list;
// a species / body type with no names keeps the default 玩家N. 体型1 = the male names, 体型2 = the female names.
public static class SpeciesNames
{
    static readonly Dictionary<Species, string[][][]> names = new Dictionary<Species, string[][][]>
    {
        { Species.Fox, new[]
            {
                new[]   // 体型1 (male)
                {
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
                },
                new[]   // 体型2 (female)
                {
                    new[] { "青黛", "Qingdai" },
                    new[] { "绯月", "Feiyue" },
                    new[] { "兰音", "Lanyin" },
                    new[] { "洛衣", "Luoyi" },
                    new[] { "云姬", "Yunji" },
                    new[] { "明珠", "Mingzhu" },
                    new[] { "琉璃", "Liuli" },
                    new[] { "苏月", "Suyue" },
                    new[] { "瑶华", "Yaohua" },
                },
            }
        },
        { Species.Baize, new[]
            {
                new[]   // 体型1 (male)
                {
                    new[] { "明德", "Mingde" },
                    new[] { "文渊", "Wenyuan" },
                    new[] { "天衡", "Tianheng" },
                    new[] { "伯言", "Boyan" },
                    new[] { "元白", "Yuanbai" },
                    new[] { "观海", "Guanhai" },
                    new[] { "墨言", "Moyan" },
                    new[] { "怀真", "Huaizhen" },
                    new[] { "文山", "Wenshan" },
                    new[] { "景明", "Jingming" },
                    new[] { "守一", "Shouyi" },
                    new[] { "太初", "Taichu" },
                    new[] { "道远", "Daoyuan" },
                    new[] { "闻道", "Wendao" },
                    new[] { "云台", "Yuntai" },
                    new[] { "明玄", "Mingxuan" },
                },
                new[]   // 体型2 (female)
                {
                    new[] { "文兰", "Wenlan" },
                    new[] { "明心", "Mingxin" },
                    new[] { "素问", "Suwen" },
                    new[] { "玉衡", "Yuheng" },
                    new[] { "知微", "Zhiwei" },
                    new[] { "兰台", "Lantai" },
                    new[] { "清和", "Qinghe" },
                    new[] { "月白", "Yuebai" },
                    new[] { "天音", "Tianyin" },
                    new[] { "若水", "Ruoshui" },
                    new[] { "明玉", "Mingyu" },
                    new[] { "文瑶", "Wenyao" },
                    new[] { "宁安", "Ning'an" },
                    new[] { "素言", "Suyan" },
                    new[] { "星河", "Xinghe" },
                    new[] { "观月", "Guanyue" },
                },
            }
        },
        { Species.Taoyi, new[]
            {
                new[]   // 体型1 (male)
                {
                    new[] { "墨岩", "Moyan" },
                    new[] { "铁山", "Tieshan" },
                    new[] { "恒山", "Hengshan" },
                    new[] { "守心", "Shouxin" },
                    new[] { "石磊", "Shilei" },
                    new[] { "岳明", "Yueming" },
                    new[] { "古岩", "Guyan" },
                    new[] { "苍山", "Cangshan" },
                    new[] { "定元", "Dingyuan" },
                    new[] { "赤岩", "Chiyan" },
                    new[] { "坚石", "Jianshi" },
                    new[] { "石虎", "Shihu" },
                    new[] { "昆山", "Kunshan" },
                    new[] { "戒生", "Jiesheng" },
                    new[] { "厚土", "Houtu" },
                    new[] { "山岳", "Shanyue" },
                },
                new[]   // 体型2 (female)
                {
                    new[] { "石兰", "Shilan" },
                    new[] { "丹宁", "Danning" },
                    new[] { "素禾", "Suhe" },
                    new[] { "山岚", "Shanlan" },
                    new[] { "玉岩", "Yuyan" },
                    new[] { "安禾", "Anhe" },
                    new[] { "南石", "Nanshi" },
                    new[] { "静山", "Jingshan" },
                    new[] { "素心", "Suxin" },
                    new[] { "岩玉", "Yanyu" },
                    new[] { "木兰", "Mulan" },
                    new[] { "苦莲", "Kulian" },
                    new[] { "青禾", "Qinghe" },
                    new[] { "宁玉", "Ningyu" },
                    new[] { "丹岩", "Danyan" },
                    new[] { "沉香", "Chenxiang" },
                },
            }
        },
        { Species.Human, new[]
            {
                new[]   // 体型1 (male)
                {
                    new[] { "元朗", "Yuanlang" },
                    new[] { "道安", "Dao'an" },
                    new[] { "伯仁", "Boren" },
                    new[] { "仲文", "Zhongwen" },
                    new[] { "安国", "Anguo" },
                    new[] { "德元", "Deyuan" },
                    new[] { "弘毅", "Hongyi" },
                    new[] { "子良", "Ziliang" },
                    new[] { "延年", "Yannian" },
                    new[] { "怀仁", "Huairen" },
                    new[] { "季安", "Ji'an" },
                    new[] { "元武", "Yuanwu" },
                    new[] { "文远", "Wenyuan" },
                    new[] { "宗明", "Zongming" },
                    new[] { "敬之", "Jingzhi" },
                    new[] { "道生", "Daosheng" },
                    new[] { "长寿", "Changshou" },
                    new[] { "伯安", "Bo'an" },
                    new[] { "法明", "Faming" },
                    new[] { "永宁", "Yongning" },
                },
                new[]   // 体型2 (female)
                {
                    new[] { "令仪", "Lingyi" },
                    new[] { "惠兰", "Huilan" },
                    new[] { "玉容", "Yurong" },
                    new[] { "妙音", "Miaoyin" },
                    new[] { "灵华", "Linghua" },
                    new[] { "德音", "Deyin" },
                    new[] { "阿鸾", "Aluan" },
                    new[] { "元姬", "Yuanji" },
                    new[] { "素娥", "Su'e" },
                    new[] { "婉仪", "Wanyi" },
                    new[] { "静容", "Jingrong" },
                    new[] { "芳仪", "Fangyi" },
                    new[] { "宝月", "Baoyue" },
                    new[] { "兰英", "Lanying" },
                    new[] { "安娘", "Anniang" },
                    new[] { "明惠", "Minghui" },
                    new[] { "玉真", "Yuzhen" },
                    new[] { "令容", "Lingrong" },
                    new[] { "文君", "Wenjun" },
                    new[] { "阿蛮", "Aman" },
                },
            }
        },
    };

    // A random name of this species and body type in the current language that isn't in `taken`; null if there is none.
    public static string Pick(Species species, BodyType body, ICollection<string> taken)
    {
        if (!names.TryGetValue(species, out var lists) || (int)body >= lists.Length) return null;
        var list = lists[(int)body];
        int lang = L.Current == Language.English ? 1 : 0;
        var free = new List<string>();
        foreach (var pair in list)
            if (!taken.Contains(pair[0]) && !taken.Contains(pair[1])) free.Add(pair[lang]);
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
    }
}

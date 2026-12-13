using System;
using System.Linq;
using System.Runtime.CompilerServices;
using ChezhouLib.CustomMission.Levels;
using ChezhouLib.CustomMission.MapTemplates;
using ChezhouLib.CustomMission.MapTemplates.Variants;
using Verse;

namespace NingshaRaceLib.Rogue;

//把战斗节点指向可由 CL 地图编辑器修改、发布的变体工程。
public sealed class RoadLevelExtension : DefModExtension
{
    public ClMapTemplateDef template;
    public bool useMapDescription = true;
    public RoadVariantIds variants;
}

//策划可在节点 XML 内为四档骰面直接填写 CL 变体 ID。
public sealed class RoadVariantIds
{
    public string greatFailure, failure, success = "base", greatSuccess;

    //未填写的档位按成功、失败、大成功、大失败选择首个映射。
    internal string Select(int tier, string nodeName)
    {
        string chosen = tier switch { 0 => greatFailure, 1 => failure, 2 => success, 3 => greatSuccess,
            _ => throw new ArgumentOutOfRangeException(nameof(tier)) };
        if (!string.IsNullOrWhiteSpace(chosen)) return chosen.Trim();
        return new[] { success, failure, greatSuccess, greatFailure }.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim()
            ?? throw new InvalidOperationException(string.Format(RoadText.Get("Ningsha_Road_LevelData_01"), nodeName));
    }
}

//读取基准地图的关卡说明和骰面映射，地图重新发布后跟随 CL 缓存一起更新。
public static class RoadLevelData
{
    public const string MetadataType = "NingshaRoad_Metadata";
    private static readonly ConditionalWeakTable<ClCompiledMapTemplate, ClLevelNode> descriptions = new();

    //在基准模板中定位唯一的说明控件，把错误定位到策划使用的模板。
    private static ClLevelNode ReadMetadata(ClCompiledMapTemplate template)
    {
        var matches = ClLevelMounts.ReadNodes(template).Where(node => node.Type == MetadataType).ToList();
        if (matches.Count != 1) throw new InvalidOperationException(string.Format(RoadText.Get("Ningsha_Road_LevelData_02"), template.Name, matches.Count));
        return matches[0];
    }

    //同一份已编译模板只解码一次，节点图预览不会反复读取地图标记。
    private static ClLevelNode CachedMetadata(RoadNodeDef node)
    {
        var template = node.GetModExtension<RoadLevelExtension>()?.template;
        return template == null || template.variantProjectPath.NullOrEmpty() ? null :
            descriptions.GetValue(ClMapVariants.Select(template, "base").Template, ReadMetadata);
    }

    //返回可供外部读取的副本，保留已发布的原始配置。
    public static ClLevelNode Metadata(RoadNodeDef node) => CachedMetadata(node)?.Clone();

    //取地图说明，非战斗节点与留空的文案沿用节点定义。
    public static string Describe(RoadNodeDef node, string key, string fallback)
    {
        if (node.GetModExtension<RoadLevelExtension>()?.useMapDescription != true) return fallback;
        string value = CachedMetadata(node)?.Get(key);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    //按已判定的骰面档读取变体，缺项优先采用普通成功，其次失败、大成功、大失败。
    internal static string Variant(RoadNodeDef node, int tier)
    {
        var ext = node.GetModExtension<RoadLevelExtension>();
        if (ext.template.variantProjectPath.NullOrEmpty()) return null;
        var variants = ext.variants;
        if (variants == null)
        {
            var marker = CachedMetadata(node);
            variants = new RoadVariantIds
            {
                greatFailure = marker.Get("road.greatFailure"),
                failure = marker.Get("road.failure"),
                success = marker.Get("road.success", "base"),
                greatSuccess = marker.Get("road.greatSuccess")
            };
        }
        return variants.Select(tier, node.label);
    }
}

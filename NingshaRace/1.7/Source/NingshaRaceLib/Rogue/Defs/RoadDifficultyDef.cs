using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//历史区引用的难度档按颤音下限递增，入场时锁定当前档位。
public sealed class RoadDifficultyDef : Def
{
    public List<RoadDifficultyBand> tiers = new();
    private string thresholds;
    public string Thresholds => thresholds ??= string.Join("，", tiers.Select(t => string.Format(RoadText.Get("Ningsha_Road_Threshold"), t.minEcho, t.label)));

    //从最高档向下查找，阈值本身归入较高档。
    public int Index(int echo) => tiers.FindLastIndex(t => echo >= t.minEcho);

    //保证基准档和每档增援抽取都有定义。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (tiers.Count == 0 || tiers[0].minEcho != 0) yield return "首档必须从颤音 0 开始";
        for (int i = 0; i < tiers.Count; i++)
        {
            var band = tiers[i];
            if (band.label.NullOrEmpty() || (i > 0 && band.minEcho <= tiers[i - 1].minEcho)) yield return $"第 {i + 1} 档名称或颤音下限无效";
            if (band.extraEnemies.min < 0 || band.extraEnemies.max < band.extraEnemies.min || band.entryDistance < 0 ||
                !float.IsFinite(band.priceFactor) || band.priceFactor <= 0 || band.qualityBonus < 0 || band.qualityBonus > 6 ||
                !RoadRoll.Probability(band.stormChance) || !float.IsFinite(band.amountFactor) || band.amountFactor <= 0 ||
                !RoadRoll.Probability(band.hiddenChanceBonus)) yield return $"第 {i + 1} 档数值无效";
            if (band.extraEnemies.max > 0 && !RoadRoll.ValidPool(band.enemies, e => e.pawnKind != null && e.dropPool != null, e => e.weight))
                yield return $"第 {i + 1} 档缺少可用的增援兵种或掉落池";
        }
    }
}

//同档的敌方状态、增援数量、品质和价格共用一行配置。
public sealed class RoadDifficultyBand
{
    public string label;
    public int minEcho, entryDistance = 15, qualityBonus;
    public float priceFactor = 1f, hiddenChanceBonus, amountFactor = 1f;
    public bool hostileField;
    public float stormChance = .5f;
    public HediffDef enemyEffect;
    public IntRange extraEnemies = IntRange.Zero;
    public List<RoadEnemyWeight> enemies = new();
}

//一个可被选作关卡增援的兵种及其专属掉落池。
public sealed class RoadEnemyWeight
{
    public PawnKindDef pawnKind;
    public RoadDropPoolDef dropPool;
    public float weight = 1f;
}

using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//路线、场景与奖励共用种子随机数；固定值不会额外推进随机数序列。
internal static class RoadRoll
{
    //检查 XML 使用的闭区间概率。
    internal static bool Probability(float value) => value >= 0f && value <= 1f;

    //必出和停用项不占用这次抽选的随机数。
    internal static bool Pass(Random random, float chance) => chance >= 1f || (chance > 0f && random.NextDouble() < chance);

    //从包含两个端点的整数范围中抽取次数或数量。
    internal static int Count(Random random, IntRange range) => range.min == range.max ? range.min :
        (int)random.NextInt64(range.min, (long)range.max + 1);

    //零权重条目可保留在表中，但至少有一个候选能被抽到。
    internal static bool ValidPool<T>(List<T> items, Func<T, bool> valid, Func<T, float> weight) =>
        items.All(x => x != null && valid(x) && float.IsFinite(weight(x)) && weight(x) >= 0) && items.Any(x => weight(x) > 0);

    //按相对权重抽取，末尾的零权重条目永远不会被返回。
    internal static T Pick<T>(Random random, IReadOnlyList<T> items, Func<T, float> weight)
    {
        double total = 0;
        for (int i = 0; i < items.Count; i++) total += weight(items[i]);
        double ticket = random.NextDouble() * total;
        for (int i = 0; i < items.Count; i++)
            if ((ticket -= weight(items[i])) < 0) return items[i];
        throw new InvalidOperationException("随机池缺少可抽取的正权重条目。");
    }
}

//四档共用百分骰，配置中的整数直接对应一百个骰面。
public sealed class RoadDiceRules
{
    public int greatFailure = 15, failure = 25, success = 40, greatSuccess = 20;
    public bool Valid => greatFailure >= 0 && failure >= 0 && success >= 0 && greatSuccess >= 0 &&
        (long)greatFailure + failure + success + greatSuccess == 100;
    //返回该档占用的骰面数，供面板按真实比例绘制。
    public int Chance(int tier) => tier switch { 0 => greatFailure, 1 => failure, 2 => success, 3 => greatSuccess, _ => 0 };
    //返回该档首个骰点，第五个边界用于标记整条标尺的终点。
    public int Start(int tier) => tier switch { 0 => 0, 1 => greatFailure, 2 => greatFailure + failure, 3 => 100 - greatSuccess, _ => 100 };
    //将实际掷出的 00～99 映射到四种结果。
    public int Tier(int roll) => roll < Start(1) ? 0 : roll < Start(2) ? 1 : roll < Start(3) ? 2 : 3;
}

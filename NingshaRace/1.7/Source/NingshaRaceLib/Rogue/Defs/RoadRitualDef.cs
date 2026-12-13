using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//祭礼的支付选项由节点提供，祭礼定义控制可选择的遗物数。
public sealed class RoadRitualDef : Def
{
    public int choices = 3;

    //无候选的仪式不能收费。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var message in base.ConfigErrors()) yield return message;
        if (choices < 1 || choices > 3) yield return defName + " 的候选数量须在 1～3 之间";
    }
}

using System;
using System.Linq;
using ChezhouLib.CustomMission.Levels;
using Verse;

namespace NingshaRaceLib.Rogue;

//注册策划说明与生成器掉落配置，复用 CL 的属性草稿、撤销和发布流程。
[StaticConstructorOnStartup]
internal static class RoadLevelRegistration
{
    //在 Def 装载后建立选池菜单，包含当前模组和第三方添加的所有掉落池。
    static RoadLevelRegistration()
    {
        ClLevelTypes.Register(new ClLevelObjectType
        {
            Id = RoadLevelData.MetadataType,
            Label = RoadText.Get("Ningsha_Editor_Metadata"),
            Category = ClLevelObjectCategory.Marker,
            Spatial = false,
            ObservesPresence = false,
            WorkerType = typeof(RoadMetadataWorker),
            CustomInspector = RoadEditorPresentation.DrawMetadata,
            CustomInspectorHeight = RoadEditorPresentation.Height
        });
        ClLevelTypes.Get(RoadLevelData.MetadataType).Properties.Add(new ClLevelProperty("cl.requireGates", RoadText.Get("Ningsha_Editor_Gates"), ClLevelPropertyKind.Boolean, "True"));
        string[] pools = DefDatabase<RoadDropPoolDef>.AllDefsListForReading.Select(pool => pool.defName).OrderBy(id => id).Prepend("None").ToArray();
        foreach (string type in new[] { "Once", "Repeat", "Npc" })
            ClLevelTypes.Get(type).Properties.Add(new ClLevelProperty(RoadDrops.PoolKey, RoadText.Get("Ningsha_Editor_Drops"), ClLevelPropertyKind.Choice, "None") { Choices = pools });
        foreach (string type in new[] { "Once", "Npc" })
            ClLevelTypes.Get(type).Properties.Add(new ClLevelProperty("road.boss", RoadText.Get("Ningsha_Editor_Boss"), ClLevelPropertyKind.Boolean, "False"));
        foreach (string type in new[] { "Once", "Repeat" })
            ClLevelTypes.Get(type).Properties.Add(new ClLevelProperty("road.enemyPool", RoadText.Get("Ningsha_Editor_EnemyPool"), ClLevelPropertyKind.Boolean, "False"));
        ClLevelPawnProviders.Incapacitating += RoadDrops.RemoveGear;
        ClLevelPawnProviders.Killed += RoadDrops.Killed;
        ClLevelPawnProviders.Spawned += RoadDifficulty.ApplyToEnemy;
    }
}

//校验策划输入的变体身份，具体条目在选择发布工程时由 CL 校验。
public sealed class RoadMetadataWorker : ClLevelObjectWorker
{
    //变体 ID 与 CL 工程使用同一字符范围；留空的类别按结算规则回退。
    public override void Validate(ClLevelNode node, bool starting)
    {
        foreach (string key in new[] { "road.success", "road.failure", "road.greatSuccess", "road.greatFailure" })
        {
            string id = node.Get(key).Trim();
            if (id.Any(c => !(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '-')))
                throw new InvalidOperationException($"变体「{id}」只能使用英文字母、数字、下划线或连字符。");
        }
    }
}

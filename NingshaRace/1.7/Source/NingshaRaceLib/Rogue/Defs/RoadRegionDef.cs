using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using UnityEngine;

namespace NingshaRaceLib.Rogue;

//历史区决定玩家可选的开局，以及按什么次序探索各层。
public sealed class RoadRegionDef : Def
{
    public bool tutorial, locked;
    public string era, recommendedDifficulty = "黄昏";
    public SongDef music;
    public Color palette = Color.clear;
    public int order, teamLimit = 4, exportPointsPerLayer = 10, ripplesPerLayer = 3, overflowAshPerSoul = 10;
    public string iconPath = "UI/Rogue/Route";
    public RoadRulesDef rules;
    public RoadDifficultyDef difficulty;
    public RoadDiceRules dice = new();
    public RoadEndingDef ending;
    public List<PawnKindDef> enemyPool = new();
    public List<RoadStrategyDef> strategies = new();
    public List<RoadRecruitDef> recruits = new();
    public int recruitCandidates = 3;
    public int maxLooseness = int.MaxValue;
    public List<RoadShopStep> shopSteps = new();
    public List<RoadLayer> layers = new();

    //在祭坛使用区域之前报告会导致死路或无法结算的配置。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        var shared = rules ?? RoadActorDefs.NingshaRoad_DefaultRules;
        if (shared == null) yield return "缺少往昔之路规则";
        else foreach (var error in shared.ConfigErrors()) yield return shared.defName + " " + error;
        if (teamLimit < 1 || exportPointsPerLayer < 0 || ripplesPerLayer < 0 || overflowAshPerSoul < 0 || recruitCandidates < 1)
            yield return "编队上限、招募人数、带出点、涟漪或满魂折灰数值无效";
        if (difficulty == null || ending == null) yield return "缺少难度表或最终结局";
        if (dice == null || !dice.Valid) yield return "四档骰面概率必须非负且总和为 100";
        if (strategies.Contains(null) || strategies.Distinct().Count() != strategies.Count) yield return "策略清单有重复或无效引用";
        if (recruits.Contains(null) || recruits.Distinct().Count() != recruits.Count) yield return "招募清单有重复或无效引用";
        if (layers.Count == 0) yield return "至少需要一层";
        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i] == null) { yield return $"第 {i + 1} 层为空"; continue; }
            foreach (string error in layers[i].Errors(i == 0)) yield return $"第 {i + 1} 层：{error}";
            var exits = layers[i].exits;
            if (exits.Count > 0 && (!RoadRoll.ValidPool(exits, e => e.layer > i + 1 && e.layer <= layers.Count, e => e.weight) ||
                exits.Select(e => e.layer).Distinct().Count() != exits.Count)) yield return $"第 {i + 1} 层的分支必须指向不同的后续层并有正权重";
        }
    }
}

//每层可以使用固定连线，也可以按行抽取可重复出现的节点模板。
public sealed class RoadLayer
{
    public string label, style;
    public HediffDef enemyEffect;
    public List<PawnKindDef> enemyPool = new();
    public RoadNodeDef entry;
    public List<RoadNodeDef> nodes = new();
    public List<RoadRow> rows = new();
    public List<RoadLayerLink> exits = new();
    public float extraLinkChance, entryChance = 1f;
    public int minEcho, enterEcho;
    public bool requiresPass;
    public RoadEndingDef ending;

    //第一层总可进入；固定图和随机行各自检查入口与可达性。
    public IEnumerable<string> Errors(bool first)
    {
        if (label.NullOrEmpty()) yield return "缺少层名";
        if (!RoadRoll.Probability(extraLinkChance) || !RoadRoll.Probability(entryChance) || minEcho < 0 || enterEcho < 0)
            yield return "层的出现条件、额外连线概率或颤音无效";
        if (first && (entryChance != 1f || requiresPass || minEcho != 0)) yield return "第一层不能设置进入门槛";
        if (rows.Count > 0)
        {
            if (entry != null || nodes.Count != 0) yield return "随机层不能同时声明固定节点";
            for (int i = 0; i < rows.Count; i++)
            {
                RoadRow row = rows[i];
                if (row == null) { yield return $"第 {i + 1} 行为空"; continue; }
                if (row.repeat.min < 1 || row.repeat.max < row.repeat.min || row.count.min < 1 || row.count.max < row.count.min ||
                    !RoadRoll.Probability(row.chance)) yield return $"第 {i + 1} 行的重复次数、宽度或概率无效";
                if (!RoadRoll.ValidPool(row.pool, n => n.node != null, n => n.weight)) yield return $"第 {i + 1} 行需要有效的节点和正的总权重";
            }
            if (rows[0] == null || rows[^1] == null || rows[0].count != IntRange.One || rows[0].repeat != IntRange.One || rows[0].chance != 1f || rows[^1].chance != 1f)
                yield return "起始行须固定为一行一个节点，起始行与关底行均须必现";
            yield break;
        }
        if (entry == null || !nodes.Contains(entry) || nodes.Contains(null)) { yield return "固定层需包含有效的节点和起点"; yield break; }
        if (nodes.Select(n => (n.row, n.lane)).Distinct().Count() != nodes.Count) yield return "固定节点行列重叠，请为每个节点指定独立位置";
        HashSet<RoadNodeDef> seen = new();
        Queue<RoadNodeDef> pending = new();
        pending.Enqueue(entry);
        while (pending.Count > 0)
        {
            var node = pending.Dequeue();
            if (!seen.Add(node)) continue;
            foreach (string id in node.next)
            {
                var target = nodes.Find(n => n.defName == id);
                if (target == null || target.row <= node.row) yield return node.defName + " 有无效出边：" + id;
                else pending.Enqueue(target);
            }
        }
        if (seen.Count != nodes.Count) yield return "存在从起点不可达或重复的节点";
    }
}

//一行可以重复多次，每次单独判定是否出现并抽取宽度和各列的节点。
public sealed class RoadRow
{
    public IntRange count = IntRange.One, repeat = IntRange.One;
    public float chance = 1f;
    public List<RoadNodeWeight> pool = new();
}

//同一节点可在不同的行和历史区具有不同的权重。
public sealed class RoadNodeWeight
{
    public RoadNodeDef node;
    public float weight = 1f;
}

//可选的跨层分支，以一开始的层序号和相对权重选择目标。
public sealed class RoadLayerLink
{
    public int layer;
    public float weight = 1f;
}

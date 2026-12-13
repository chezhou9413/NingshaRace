using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//同一张地图在本局出现多次时，每个位置拥有独立身份与出边。
public sealed class RoadStop : IExposable
{
    public string id;
    public bool hidden;
    public RoadNodeDef node;
    public int row, lane;
    public List<string> next = new();

    //已抽出的路线随局面保存，读档不会重抽。
    public void ExposeData()
    {
        Scribe_Values.Look(ref hidden, "hidden");
        Scribe_Values.Look(ref id, "id");
        Scribe_Defs.Look(ref node, "node");
        Scribe_Values.Look(ref row, "row");
        Scribe_Values.Look(ref lane, "lane");
        Scribe_Collections.Look(ref next, "next", LookMode.Value);
    }
}

//固定路线和随机路线最终生成同一种可序列化节点图，列表首项为本层入口。
internal static class RoadLayout
{
    internal static List<RoadStop> Build(RoadLayer layer, int depth, Random random)
    {
        var result = new List<RoadStop>();
        if (layer.rows.Count == 0)
        {
            foreach (var node in layer.nodes.OrderBy(n => n == layer.entry ? 0 : 1))
                result.Add(new RoadStop { id = depth + "/" + node.defName, node = node, row = node.row, lane = node.lane,
                    next = node.next.Select(id => depth + "/" + id).ToList() });
            return result;
        }
        var previous = new List<RoadStop>();
        int rowIndex = 0;
        foreach (var rule in layer.rows)
        {
            int repeats = RoadRoll.Count(random, rule.repeat);
            for (int r = 0; r < repeats; r++)
            {
                if (!RoadRoll.Pass(random, rule.chance)) continue;
                int width = RoadRoll.Count(random, rule.count);
                var row = new List<RoadStop>(width);
                for (int lane = 0; lane < width; lane++)
                {
                    var stop = new RoadStop { id = $"{depth}/{rowIndex}/{lane}", row = rowIndex, lane = lane,
                        node = RoadRoll.Pick(random, rule.pool, choice => choice.weight).node };
                    row.Add(stop);
                }
                if (previous.Count != 0) Connect(previous, row, random, layer.extraLinkChance);
                result.AddRange(row);
                previous = row;
                rowIndex++;
            }
        }
        return result;
    }

    //按有向边检查入口可达性、前进方向及非终点的出边。
    internal static bool Connected(List<RoadStop> graph)
    {
        if (graph.Count == 0) return false;
        var byId = graph.ToDictionary(s => s.id);
        var seen = new HashSet<string> { graph[0].id };
        int last = graph.Max(x => x.row);
        foreach (var stop in graph.OrderBy(s => s.row))
        {
            if (!seen.Contains(stop.id) || stop.row < last && stop.next.Count == 0) return false;
            foreach (var id in stop.next)
            {
                if (!byId.TryGetValue(id, out var target) || target.row <= stop.row) return false;
                seen.Add(id);
            }
        }
        return true;
    }

    //连接相邻两行并保证每个位置可达。
    private static void Connect(List<RoadStop> left, List<RoadStop> right, Random random, float chance)
    {
        for (int i = 0; i < right.Count; i++)
            left[Nearest(i, right.Count, left.Count)].next.Add(right[i].id);
        for (int i = 0; i < left.Count; i++)
        {
            var edges = left[i].next;
            int center = Nearest(i, left.Count, right.Count);
            if (!edges.Contains(right[center].id)) edges.Add(right[center].id);
            for (int j = Math.Max(0, center - 1); j <= Math.Min(right.Count - 1, center + 1); j++)
                if (!edges.Contains(right[j].id) && RoadRoll.Pass(random, chance)) edges.Add(right[j].id);
        }
    }

    //按列中心的相对位置映射到相邻行。
    private static int Nearest(int lane, int from, int to) => (int)(((long)lane * 2 + 1) * to / (2L * from));
}

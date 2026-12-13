using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//从当前商人节点导出独立补丁，保留其他商品条件和掉落池。
internal sealed class Dialog_RoadShopEditor : Window
{
    private RoadNodeDef node;
    private string[] prices, counts;
    private bool[] guaranteed, fixedPrice;
    private bool occupies;
    private Vector2 scroll;
    public override Vector2 InitialSize => new(640, 584);

    //默认读取镜中行商。
    internal Dialog_RoadShopEditor()
    {
        forcePause = true;
        doCloseX = true;
        Select(DefDatabase<RoadNodeDef>.GetNamed("NingshaRoad_MirrorTrader"));
    }

    //编辑原价，避免把当前局难度写进配置。
    private void Select(RoadNodeDef def)
    {
        node = def;
        prices = node.options.Select(o => o.costs.Find(c => c.thingDef == RoadItems.Ash)?.count.ToString() ?? "").ToArray();
        counts = node.options.Select(o => o.stock.ToString()).ToArray();
        guaranteed = node.options.Select(o => o.guaranteed).ToArray();
        fixedPrice = node.options.Select(o => o.fixedPrice).ToArray();
        occupies = node.guaranteedCountsTowardStock;
        scroll = Vector2.zero;
    }

    //不同历史区的商人按节点分别维护。
    public override void DoWindowContents(Rect rect)
    {
        if (Widgets.ButtonText(new Rect(0, 0, 210, 30), node.label))
            Find.WindowStack.Add(new FloatMenu(DefDatabase<RoadNodeDef>.AllDefsListForReading.Where(d => d.kind == "shop")
                .Select(d => new FloatMenuOption(d.label, () => Select(d))).ToList()));
        Widgets.CheckboxLabeled(new Rect(224, 2, rect.width - 267, 28), RoadText.Get("Ningsha_Editor_StockRule"), ref occupies);
        Widgets.Label(new Rect(218, 44, 72, 28), RoadText.Get("Ningsha_Editor_Price"));
        Widgets.Label(new Rect(314, 44, 72, 28), RoadText.Get("Ningsha_Editor_Stock"));
        Widgets.Label(new Rect(408, 44, 72, 28), RoadText.Get("Ningsha_Editor_Guarantee"));
        Widgets.Label(new Rect(500, 44, 80, 28), RoadText.Get("Ningsha_Editor_Fixed"));
        var view = new Rect(0, 0, rect.width - 20, node.options.Count * 36);
        Widgets.BeginScrollView(new Rect(0, 76, rect.width, rect.height - 124), ref scroll, view);
        for (int i = 0; i < prices.Length; i++)
        {
            float y = i * 36;
            Widgets.Label(new Rect(0, y + 4, 200, 30), node.options[i].label);
            prices[i] = Widgets.TextField(new Rect(218, y, 82, 30), prices[i]);
            counts[i] = Widgets.TextField(new Rect(314, y, 82, 30), counts[i]);
            Widgets.CheckboxLabeled(new Rect(408, y + 2, 30, 26), "", ref guaranteed[i]);
            Widgets.CheckboxLabeled(new Rect(500, y + 2, 30, 26), "", ref fixedPrice[i]);
        }
        Widgets.EndScrollView();
        if (Widgets.ButtonText(new Rect(rect.width - 185, rect.height - 36, 185, 34), RoadText.Get("Ningsha_Editor_SaveShop"))) SavePatch();
    }

    //仅覆盖被编辑的字段，目标字段不存在时补入当前节点。
    private static XElement Set(string parent, string key, object value)
    {
        string path = parent + "/" + key;
        var content = new XElement("value", new XElement(key, value));
        return new XElement("Operation", new XAttribute("Class", "PatchOperationConditional"), new XElement("xpath", path),
            new XElement("match", new XAttribute("Class", "PatchOperationReplace"), new XElement("xpath", path), content),
            new XElement("nomatch", new XAttribute("Class", "PatchOperationAdd"), new XElement("xpath", parent), content));
    }

    //校验全部行后写入玩家目录，每次导出均保留之前的方案。
    private void SavePatch()
    {
        var patch = new XElement("Patch");
        string root = "Defs/" + typeof(RoadNodeDef).FullName + "[defName='" + node.defName + "']";
        patch.Add(Set(root, "guaranteedCountsTowardStock", occupies));
        for (int i = 0; i < prices.Length; i++)
        {
            var option = node.options[i];
            if (!int.TryParse(prices[i], out int price) || price < 1 || !int.TryParse(counts[i], out int stock) || stock < 1)
            {
                Messages.Message(option.label + " " + RoadText.Get("Ningsha_Editor_InvalidPrice"), MessageTypeDefOf.RejectInput, false);
                return;
            }
            string row = root + "/options/li[" + (i + 1) + "]";
            if (option.costs.Count == 0) patch.Add(Set(row, "costs", new XElement(RoadItems.Ash.defName, price)));
            else if (price != option.costs.Find(c => c.thingDef == RoadItems.Ash)?.count) patch.Add(Set(row + "/costs", RoadItems.Ash.defName, price));
            if (stock != option.stock) patch.Add(Set(row, "stock", stock));
            if (guaranteed[i] != option.guaranteed) patch.Add(Set(row, "guaranteed", guaranteed[i]));
            if (fixedPrice[i] != option.fixedPrice) patch.Add(Set(row, "fixedPrice", fixedPrice[i]));
        }
        try
        {
            string folder = Path.Combine(GenFilePaths.SaveDataFolderPath, "NingshaRace", "Shops");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, node.defName + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".xml");
            using (var stream = new FileStream(path, FileMode.CreateNew)) patch.Save(stream);
            Find.WindowStack.Add(new Dialog_MessageBox(string.Format(RoadText.Get("Ningsha_Editor_ExportShop"), path)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { Messages.Message(e.Message, MessageTypeDefOf.RejectInput, false); }
    }
}

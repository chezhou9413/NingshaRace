using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//从当前残影配装生成独立的 Def 文件，不在游戏运行时替换已有角色。
internal sealed class Dialog_RoadRecruitEditor : Window
{
    private readonly Dictionary<string, string> values = new();
    private Vector2 scroll;
    private bool revive;
    public override Vector2 InitialSize => new(680f, 730f);

    //初始内容取已加载的候选模板。
    internal Dialog_RoadRecruitEditor()
    {
        forcePause = true;
        doCloseX = true;
        Load(DefDatabase<RoadRecruitDef>.AllDefsListForReading.First());
    }

    //列表按定义名保存，避免标签翻译造成重名。
    private void Load(RoadRecruitDef def)
    {
        var kit = def.pawnKind.GetModExtension<RoadEchoLoadout>();
        values["id"] = def.defName + "_Copy";
        values["label"] = def.label;
        values["description"] = def.description ?? "";
        values["cost"] = def.cost.ToString();
        values["tier"] = def.tier;
        values["aiWeight"] = def.aiWeight.ToString(CultureInfo.InvariantCulture);
        values["portraitPath"] = def.portraitPath ?? "";
        values["melee"] = kit.melee.ToString();
        values["body"] = kit.body?.defName ?? "";
        values["hair"] = kit.hair?.defName ?? "";
        values["weapon"] = kit.weapon.defName;
        values["combatState"] = kit.combatState?.defName ?? "";
        values["apparel"] = Join(kit.apparel);
        values["inventory"] = Join(kit.inventory);
        values["traits"] = Join(kit.traits);
        values["initialHealth"] = Join(kit.initialHealth);
        values["skills"] = Join(kit.skills);
        revive = def.reviveOnClear;
    }

    //多项引用以逗号分隔。
    private static string Join(IEnumerable<Def> defs) => string.Join(",", defs.Select(d => d.defName));

    //编辑区滚动，模板选择和导出保持可见。
    public override void DoWindowContents(Rect rect)
    {
        if (Widgets.ButtonText(new Rect(0, 0, 152, 30), RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_01")))
            Find.WindowStack.Add(new FloatMenu(DefDatabase<RoadRecruitDef>.AllDefsListForReading.Select(d =>
                new FloatMenuOption(d.label, () => Load(d))).ToList()));
        Widgets.Label(new Rect(162, 3, rect.width - 196, 30), RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_02"));
        var view = new Rect(0, 0, rect.width - 20, 18 * 36);
        Widgets.BeginScrollView(new Rect(0, 42, rect.width, rect.height - 88), ref scroll, view);
        float y = 0;
        void Field(string key, string label)
        {
            Widgets.Label(new Rect(0, y + 4, 170, 30), label);
            values[key] = Widgets.TextField(new Rect(172, y, view.width - 176, 30), values[key]);
            y += 36;
        }
        Field("id", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_03")); Field("label", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_04")); Field("description", RoadText.Get("Ningsha_Editor_EditorPresentation_02"));
        Field("cost", RoadText.Get("Ningsha_HUD_BattleHudCommand_24")); Field("tier", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_05")); Field("aiWeight", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_06"));
        Field("portraitPath", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_07")); Field("body", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_08")); Field("hair", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_09"));
        Field("melee", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_10")); Field("weapon", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_11")); Field("apparel", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_12"));
        Field("inventory", RoadText.Get("Ningsha_HUD_BattleHudControls_09")); Field("traits", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_13")); Field("initialHealth", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_14"));
        Field("combatState", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_15")); Field("skills", RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_16"));
        Widgets.CheckboxLabeled(new Rect(0, y, view.width - 4, 28), RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_17"), ref revive);
        Widgets.EndScrollView();
        if (Widgets.ButtonText(new Rect(rect.width - 180, rect.height - 36, 180, 34), RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_18"))) Export();
    }

    //导出前逐项检查引用，防止写出缺失武器或无效列表。
    private XElement Link<T>(string key, bool multiple = false) where T : Def
    {
        string value = values[key].Trim();
        if (value.Length == 0 && key != "weapon") return null;
        var result = new XElement(key);
        foreach (var id in multiple ? value.Split(',', '，') : new[] { value })
        {
            var def = DefDatabase<T>.GetNamedSilentFail(id.Trim());
            if (def == null || key == "weapon" && def is not ThingDef { IsWeapon: true } ||
                key == "apparel" && def is not ThingDef { IsApparel: true })
                throw new InvalidDataException(key + " 无效 " + id);
            if (multiple) result.Add(new XElement("li", def.defName));
            else result.Value = def.defName;
        }
        return result;
    }

    //只向用户数据目录写新文件，已有模板必须另存为新名称。
    private void Export()
    {
        try
        {
            string id = values["id"];
            if (!Regex.IsMatch(id, "^[A-Za-z_][A-Za-z_0-9]{0,100}$") || values["label"].NullOrEmpty() ||
                DefDatabase<RoadRecruitDef>.GetNamedSilentFail(id) != null || DefDatabase<PawnKindDef>.GetNamedSilentFail(id + "_Pawn") != null ||
                !int.TryParse(values["cost"], out int cost) || cost < 0 ||
                !int.TryParse(values["melee"], out int melee) || melee is < -1 or > 20 ||
                !float.TryParse(values["aiWeight"], NumberStyles.Float, CultureInfo.InvariantCulture, out float weight) || !float.IsFinite(weight) || weight < 0)
                throw new InvalidDataException("请核对新定义名、姓名、费用、等级和权重。");
            var loadout = new XElement("li", new XAttribute("Class", typeof(RoadEchoLoadout).FullName),
                Link<ThingDef>("weapon"), Link<ThingDef>("apparel", true), Link<ThingDef>("inventory", true),
                Link<BodyTypeDef>("body"), Link<HairDef>("hair"), Link<TraitDef>("traits", true),
                Link<HediffDef>("initialHealth", true), Link<HediffDef>("combatState"), Link<AbilityDef>("skills", true),
                new XElement("melee", melee));
            var kind = new XElement("PawnKindDef", new XAttribute("ParentName", "NingshaRoad_EchoBase"),
                new XElement("defName", id + "_Pawn"), new XElement("label", values["label"]), new XElement("modExtensions", loadout));
            var recruit = new XElement(typeof(RoadRecruitDef).FullName, new XElement("defName", id),
                new XElement("pawnKind", id + "_Pawn"), new XElement("cost", cost), new XElement("aiWeight", weight),
                new XElement("reviveOnClear", revive), new[] { "label", "description", "tier", "portraitPath" }
                    .Where(k => values[k].Length != 0).Select(k => new XElement(k, values[k])));
            string folder = Path.Combine(GenFilePaths.SaveDataFolderPath, "NingshaRace", "Recruits");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, id + ".xml");
            using (var stream = new FileStream(path, FileMode.CreateNew)) new XElement("Defs", kind, recruit).Save(stream);
            Find.WindowStack.Add(new Dialog_MessageBox((RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_19") + " ") + path + RoadText.Get("Ningsha_Recruit_DialogRoadRecruitEditor_20")));
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
        { Messages.Message(error.Message, MessageTypeDefOf.RejectInput, false); }
    }
}

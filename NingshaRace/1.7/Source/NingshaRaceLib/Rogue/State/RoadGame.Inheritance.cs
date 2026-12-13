using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//每个殖民地单独写出一份已结算的进度，不复制地图、人物或局内物品。
public sealed partial class RoadGame
{
    private string profileId;
    private HashSet<string> unlockedRegions = new();
    private static string ProfileFolder => Path.Combine(GenFilePaths.SaveDataFolderPath, "NingshaRace", "RoadProgress");

    //历史区由前置结局开启。
    private bool RegionAvailable(RoadRegionDef def) => !def.locked || unlockedRegions.Contains(def.defName);

    //新游戏才提供选择，关闭窗口或按回车保留独立进度。
    public override void StartedNewGame()
    {
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            if (!Directory.Exists(ProfileFolder)) return;
            try
            {
                var options = new List<FloatMenuOption> { new(RoadText.Get("Ningsha_Run_Inheritance_01"), () => { }) };
                foreach (var file in new DirectoryInfo(ProfileFolder).EnumerateFiles("*.xml").OrderByDescending(f => f.LastWriteTimeUtc))
                {
                    try
                    {
                        var data = XElement.Load(file.FullName);
                        if (data.Name != "RoadProgress") continue;
                        string title = (string)data.Attribute("name") + " · " + file.LastWriteTime.ToString("g") +
                            (" " + RoadText.Get("Ningsha_Run_Inheritance_02") + " ") + ReadCount(data, "clears") + (" " + RoadText.Get("Ningsha_Run_Inheritance_03"));
                        options.Add(new FloatMenuOption(title, () => ImportProgress(data)));
                    }
                    catch (XmlException e) { Log.Warning("[往昔之路] 无法读取进度 " + file.Name + " " + e.Message); }
                }
                if (options.Count > 1)
                    Find.WindowStack.Add(new Dialog_MessageBox(RoadText.Get("Ningsha_Run_Inheritance_04"),
                        RoadText.Get("Ningsha_Run_Inheritance_01"), null, RoadText.Get("Ningsha_Run_Inheritance_05"), () => Find.WindowStack.Add(new FloatMenu(options))));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { Log.Warning("[往昔之路] 无法列出继承记录：" + e.Message); }
        });
    }

    //写入成功后再替换此殖民地的旧记录。
    private void WriteProgress()
    {
        if (!Guid.TryParseExact(profileId, "N", out _)) profileId = Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(ProfileFolder);
            string path = Path.Combine(ProfileFolder, profileId + ".xml");
            var data = new XElement("RoadProgress", new XAttribute("name", Faction.OfPlayer.Name ?? profileId),
                new XElement("openings", openings), new XElement("clears", clears), new XElement("lessons", lessons),
                new XElement("trueEndings", trueEndings), new XElement("falseEndings", falseEndings),
                new XElement("ripples", ripples), new XElement("looseness", looseness), new XElement("lastDeathLayer", lastDeathLayer),
                new XElement("discovered", Current.Game.GetComponent<RoadHistoryDiscovery>().Unlocked),
                unlockedRegions.Select(id => new XElement("region", id)), permanent.Select(id => new XElement("upgrade", id)));
            data.Save(path + ".tmp");
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { Log.Warning("[往昔之路] 写入继承记录失败，本局进度仍保存在游戏存档中：" + e.Message); }
    }

    //新字段未提供时采用初始值。
    private static int ReadCount(XElement data, string key) =>
        int.TryParse((string)data.Element(key), out int value) ? Math.Max(0, value) : 0;

    //仅从已安装的定义恢复永久提升，避免导入其他存档中的实体引用。
    private void ImportProgress(XElement data)
    {
        if (phase != RoadPhase.Idle || openings != 0) return;
        openings = ReadCount(data, "openings");
        clears = ReadCount(data, "clears");
        lessons = ReadCount(data, "lessons");
        trueEndings = ReadCount(data, "trueEndings");
        falseEndings = ReadCount(data, "falseEndings");
        ripples = ReadCount(data, "ripples");
        looseness = ReadCount(data, "looseness");
        lastDeathLayer = ReadCount(data, "lastDeathLayer");
        unlockedRegions.UnionWith(data.Elements("region").Select(e => e.Value));
        permanent.UnionWith(data.Elements("upgrade").Select(e => e.Value)
            .Where(id => DefDatabase<RoadPermanentDef>.GetNamedSilentFail(id) != null));
        if (bool.TryParse((string)data.Element("discovered"), out bool known) && known)
            Current.Game.GetComponent<RoadHistoryDiscovery>().Discover(null);
        Messages.Message(RoadText.Get("Ningsha_Run_Inheritance_06"), MessageTypeDefOf.PositiveEvent, false);
    }

    //开发者重置只清空往昔记录，不逆转已完成的原版研究。
    private void ResetProgress()
    {
        if (phase != RoadPhase.Idle) return;
        openings = clears = lessons = trueEndings = falseEndings = ripples = looseness = lastDeathLayer = 0;
        unlockedRegions.Clear();
        permanent.Clear();
        WriteProgress();
    }
}

using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//界面显示的阶段只由本局管理器推进。
public enum RoadPhase { Idle, Depth, Strategy, Route, Dice, Battle, Spring, Reward, Recruit, Extraction, Summary, Location, Passage }

//列表中的身份与可操作条件由逻辑层生成。
public sealed record RoadCard(string Id, string Title, string Description, string Icon, int Count = 1,
    int Cost = 0, bool Enabled = true, string Reason = "");

//路线连线与当前位置共用已存档的节点身份。
public sealed record RoadNodeView(string Id, string Title, string Description, string Kind, string Difficulty,
    string Reward, string Icon, int Row, int Lane, IReadOnlyList<string> Next, bool Reachable, bool Visited, bool Current);

//面板从同一局读取状态，并将玩家操作提交给局面管理器。
public interface IRoadSession
{
    RoadPhase Phase { get; }
    Pawn Diver { get; }
    IReadOnlyList<Pawn> Team { get; }
    IReadOnlyList<RoadNodeView> Nodes { get; }
    IReadOnlyList<RoadCard> Choices { get; }
    IReadOnlyList<RoadCard> Inventory { get; }
    RoadInventorySummary InventorySummary { get; }
    int RelicCount { get; }
    IReadOnlyList<RoadCard> Relics { get; }
    IReadOnlyList<RoadCard> Skills { get; }
    IReadOnlyDictionary<string, int> ExtractionSelection { get; }
    int Soul { get; }
    int MaxSoul { get; }
    int Ash { get; }
    int Reason { get; }
    int Echo { get; }
    int Layer { get; }
    int TeamLimit { get; }
    int Budget { get; }
    int Dice { get; }
    string LayerName { get; }
    string BattleNodeTitle { get; }
    string Difficulty { get; }
    string Strategy { get; }
    string StrategyDescription { get; }
    string Outcome { get; }
    string LocationTitle { get; }
    string DifficultyHint { get; }
    float SpringHealing { get; }
    RoadDiceRules DiceRules { get; }
    void ChooseDepth(string id);
    void ChooseNodeOption(string id);
    void CancelOpening();
    void ChooseStrategy(string id);
    void EnterNode(string id);
    void ContinueDice();
    void ChooseReward(string id);
    void ChooseRecruit(string id);
    void OpenRecruit();
    void ReorderTeam(int from, int to);
    void VisitSpring(bool leave);
    bool CanUseSoul { get; }
    void UseSoul();
    void RequestExtraction();
    void SetExtractionCount(string id, int count);
    void ClearExtractionSelection();
    void ConfirmExtraction(IReadOnlyDictionary<string, int> selected);
    void CloseSummary();
}

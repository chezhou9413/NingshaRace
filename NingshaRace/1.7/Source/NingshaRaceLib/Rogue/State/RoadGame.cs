using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//持有当前潜入和本存档的历史记录，界面只能调用阶段操作。
public sealed partial class RoadGame : GameComponent, IThingHolder, IRoadSession
{
    private static readonly ConditionalWeakTable<Game, RoadGame> Games = new();
    private RoadPhase phase;
    private RoadRegionDef region;
    private RoadStrategyDef strategy;
    private List<RoadStop> stops = new();
    private Dictionary<string, RoadStop> stopIndex;
    private string currentId, selectedId;
    private RoadNodeDef encounterOverride;
    private RoadEndingDef completedEnding;
    private int pendingLayer, encounterTier;
    private int pendingOption = -1;
    private int recruitDraw;
    private bool hiddenPass;
    private List<RoadOptionStock> optionStock = new();
    private Pawn original;
    private Building_RoadAltar altar;
    private Map homeMap, levelMap;
    private IntVec3 homeCell;
    private string instanceId, outcome;
    private int layer = 1, seed, dice = -1;
    private int openings, clears, lessons, ripples, looseness, lastDeathLayer, trueEndings, falseEndings;
    private bool fullReturn, payoutCommitted;
    private string exitReason;
    private ThingOwner<Pawn> reserve;
    private RoadPayout payout;
    private List<Pawn> roster = new();
    private HashSet<string> visited = new();
    private List<RoadOffer> offers = new();
    private List<RoadRecruitDef> candidates = new();
    private List<ThingDef> obtainedRelics = new();
    private IReadOnlyList<RoadNodeView> nodeCache;

    //节点图阶段的队伍由当前游戏持有。
    public RoadGame(Game game)
    {
        reserve = new ThingOwner<Pawn>(this);
        payout = new RoadPayout(this);
    }

    public RoadPhase Phase => phase;
    public Pawn Diver => roster.Count > 0 ? roster[0] : null;
    public IReadOnlyList<Pawn> Team => roster;
    public List<Pawn> Roster => roster;
    public ThingOwner<Pawn> Reserve => reserve;
    public Map HomeMap => homeMap;
    public Map LevelMap { get => levelMap; set => levelMap = value; }
    public string InstanceId { get => instanceId; set => instanceId = value; }
    private RoadStop SelectedStop => FindStop(selectedId);
    private RoadStop CurrentStop => FindStop(currentId);
    //按当前层位置建索引，战斗 HUD 和地图共用。
    private RoadStop FindStop(string id) => id == null ? null :
        (stopIndex ??= stops.ToDictionary(s => s.id)).GetValueOrDefault(id);
    private RoadNodeDef SelectedNode => SelectedStop.node;
    public RoadNodeDef ActiveNode => encounterOverride ?? SelectedStop?.node ?? CurrentStop?.node;
    public int Seed => seed;
    public int Layer => layer;
    public int Dice => dice;
    public int TeamLimit => region?.teamLimit ?? 0;
    public int Budget => region == null ? 0 : (int)Math.Min(int.MaxValue, (long)layer * region.exportPointsPerLayer);
    public int MaxSoul => strategy?.soulCapacity ?? 3;
    public int Soul => CountResource(RoadItems.Soul);
    public int Ash => CountResource(RoadItems.Ash);
    public int Reason => CountResource(RoadItems.Reason);
    public int Echo => CountResource(RoadItems.Echo);
    internal int Tier => region.difficulty.Index(Echo) + 1;
    //策划档号从一开始，入场与结算共用同一行配置。
    internal RoadDifficultyBand Band(int tier) => region.difficulty.tiers[tier - 1];
    public string Difficulty => region == null ? "" : region.difficulty.tiers[region.difficulty.Index(InventorySummary.Echo)].label;
    public string DifficultyHint => region?.difficulty.Thresholds ?? "历史颤音决定当前难度";
    public RoadDiceRules DiceRules => ActiveNode?.dice ?? region.dice;
    public float SpringHealing => SelectedNode.springHealing;
    public string LocationTitle => phase == RoadPhase.Passage ? "层间抉择" : ActiveNode?.label ?? "";
    public string Strategy => strategy?.LabelCap.ToString() ?? "";
    public string StrategyDescription => strategy?.description ?? "";
    public string Outcome => outcome ?? "";
    public string LayerName => region?.layers.ElementAtOrDefault(layer - 1)?.label ?? "";
    public IThingHolder ParentHolder => null;

    //跨图持有的角色跟随游戏组件深存档。
    public ThingOwner GetDirectlyHeldThings() => reserve;

    //让持有者遍历能找到队员身上的物品和待发还物品。
    public void GetChildHolders(List<IThingHolder> children)
    {
        ThingOwnerUtility.AppendThingHoldersFromThings(children, reserve);
        children.Add(payout);
    }

    //原版界面会频繁查询潜入状态，每个存档只查一次游戏组件。
    internal static RoadGame Active => Current.ProgramState == ProgramState.Playing && Current.Game is { } game &&
        Games.GetValue(game, static owner => owner.GetComponent<RoadGame>()) is { Phase: not (RoadPhase.Idle or RoadPhase.Summary) } run ? run : null;

    //原版完成地图更新后处理队员死亡和复苏。
    public override void GameComponentTick()
    {
        if (phase == RoadPhase.Battle && levelMap != null && RoadEncounter.IsRunning(this)) CheckParty();
    }

    //即使游戏暂停，仍能领取已完成的关卡结果并操作窗口。
    public override void GameComponentUpdate()
    {
        if (Current.ProgramState != ProgramState.Playing) return;
        if (phase == RoadPhase.Battle && levelMap != null) RoadEncounter.Check(this);
        RoadPresentation.Sync(this);
    }

    //战斗覆盖层和独立窗口共用一个局面。
    public override void GameComponentOnGUI()
    {
        if (Current.ProgramState == ProgramState.Playing) RoadPresentation.Draw(this);
    }

    //进入选择界面时立即打开暂停窗口，让同一帧的后续游戏刻也遵守窗口状态。
    private void Go(RoadPhase target)
    {
        bool openMenu = (phase is RoadPhase.Idle or RoadPhase.Battle) && target is not (RoadPhase.Idle or RoadPhase.Battle);
        phase = target;
        nodeCache = null;
        inventorySummary.Invalidate();
        if (openMenu)
        {
            if (Find.MainTabsRoot.OpenTab == MainButtonDefOf.Inspect) Find.MainTabsRoot.EscapeCurrentTab(false);
            RoadPresentation.Sync(this);
        }
    }

    //将可恢复的操作错误展示给玩家，并保留具体原因。
    private static void Reject(string reason) => Messages.Message(reason, MessageTypeDefOf.RejectInput, false);

    //重置局内引用，存档级解锁与统计持续保留。
    private void ClearRun()
    {
        region = null; strategy = null; currentId = null; selectedId = null;
        stops.Clear(); stopIndex = null; optionStock.Clear(); encounterOverride = null; completedEnding = null;
        hiddenPass = false; pendingLayer = 0; encounterTier = 0; pendingOption = -1; recruitDraw = 0;
        recruitPrize = null; recruitReturn = RoadPhase.Idle; choiceEnding = null;
        original = null; altar = null; homeMap = null; levelMap = null; instanceId = null;
        dice = -1; layer = 1; payoutCommitted = false; fullReturn = false;
        outcome = null; exitReason = null;
        roster.Clear(); visited.Clear(); offers.Clear(); candidates.Clear();
        obtainedRelics.Clear();
    }
}

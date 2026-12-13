using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

using NingshaRaceLib.Combat.GroundSpike.Abilities;
using NingshaRaceLib.Combat.GroundSpike.Rendering;
using NingshaRaceLib.Combat.GroundSpike.Utility;
using NingshaRaceLib.Combat.GroundSpike.Verbs;
using NingshaRaceLib.Core.Defs;

namespace NingshaRaceLib.Combat.GroundSpike.Tracking
{
    //类职责：登记地刺召唤物攻击并逐 Tick 推进所有直线地刺横排。
    public class GameComponent_GroundSpikeAttacks : GameComponent
    {
        //字段职责：保存当前仍有横排尚未完成伤害结算的地刺攻击。
        private readonly List<(Map map, IGroundSpikeAttackSequence attack)> attacks = new();

        //构造函数职责：让 RimWorld 为当前游戏创建地刺攻击组件。
        public GameComponent_GroundSpikeAttacks(Game game)
        {
        }

        //属性职责：获取当前游戏的地刺攻击组件。
        public static GameComponent_GroundSpikeAttacks Current
        {
            get
            {
                return Verse.Current.Game.GetComponent<GameComponent_GroundSpikeAttacks>();
            }
        }

        //函数职责：登记从起点逐行推进到目标格的地刺攻击。
        public void Register(Verb_GroundSpikeSummoner verb, IntVec3 origin, IntVec3 targetCell, Vector3 attackDirection)
        {
            attacks.Add((verb.CasterPawn.Map, new GroundSpikeAttackSequence(
                verb,
                origin,
                targetCell,
                attackDirection,
                Find.TickManager.TicksGame)));
        }

        //函数职责：登记以固定圆心逐圈向外推进的砂岩棘环攻击。
        public void RegisterRing(Pawn caster, IntVec3 origin, CompProperties_AbilitySandstoneSpikeRing props)
        {
            attacks.Add((caster.Map, new GroundSpikeRingAttackSequence(
                caster,
                origin,
                props,
                Find.TickManager.TicksGame)));
        }

        //按游戏刻推进全部地刺。
        public override void GameComponentTick()
        {
            int currentTick = Find.TickManager.TicksGame;
            for (int i = attacks.Count - 1; i >= 0; i--)
            {
                var (map, attack) = attacks[i];
                if (map.Disposed || attack.Tick(currentTick))
                {
                    attacks.RemoveAt(i);
                }
            }
        }
    }
}

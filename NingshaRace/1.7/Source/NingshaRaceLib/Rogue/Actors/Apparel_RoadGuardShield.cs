using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//守泉人手中的实体盾牌截住正面袭来的兵刃和弹丸，盾牌以自身耐久承受打击。
public sealed class Apparel_RoadGuardShield : Apparel
{
    //只在持盾者面朝来袭者时格挡，侧后方、爆炸和无视护盾的伤害仍按原版结算。
    public override bool CheckPreAbsorbDamage(DamageInfo damage)
    {
        var wearer = Wearer;
        var attacker = damage.Instigator;
        if (wearer == null || wearer.Downed || attacker == null || !attacker.Spawned || attacker.Map != wearer.Map ||
            damage.Def.ignoreShields || damage.Def.isExplosive || !damage.Def.ExternalViolenceFor(wearer))
            return false;
        var delta = attacker.Position - wearer.Position;
        var facing = wearer.Rotation.FacingCell;
        int forward = delta.x * facing.x + delta.z * facing.z;
        if (forward <= 0 || 2 * forward * forward < delta.x * delta.x + delta.z * delta.z) return false;
        HitPoints -= Mathf.Max(1, Mathf.CeilToInt(damage.Amount));
        if (HitPoints <= 0) Destroy(DestroyMode.Vanish);
        return true;
    }
}

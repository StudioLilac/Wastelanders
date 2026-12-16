using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

#nullable enable
public class Flow : StatusEffect
{
    public const string buffName = "Flow";
    private record ConsumeFlow(StatusEffect Source, int FlowConsumed) : IBuffSideEffect
    {
        public void Commit() => Source.LoseStacks(FlowConsumed);
    }

    public override void ApplySingleUseEffects(RolledStats dup)
    {
        if (dup.CardType == CardType.Defense) return;
        dup.FloorBuffs.Add(new BuffAmount { Amount = buffStacks, Source = this });
        dup.CeilingBuffs.Add(new BuffAmount { Amount = buffStacks, Source = this });
        dup.OneTimeBuffs.Add(new OneTimeBuff { Source = this, SideEffect = new ConsumeFlow(this, buffStacks), FloorBuff = buffStacks, CeilingBuff = buffStacks });
    }

    public override void OnAttackEnd(EntityClass? target, RolledStats dup)
    {
        if (target != null && !target.IsDead)
        {
            dup.OneTimeBuffs
                .Select(b => b.SideEffect)
                .OfType<ConsumeFlow>()
                .ForEach(b => b.Commit());
        }
        dup.OneTimeBuffs.RemoveAll(b => b.Source == this);
    }

    public override Sprite? GetIcon()
    {
        Sprite? buffSprite = new GetStatusIcons().Query()?.flow;
        if (!buffSprite)
        {
            Debug.LogWarning("Buff Sprite is missing");
        }
        return buffSprite;
    }
}

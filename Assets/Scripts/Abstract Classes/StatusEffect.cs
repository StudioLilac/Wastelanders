using UnityEngine;
using UnityEngine.EventSystems;

#nullable enable
public abstract class StatusEffect
{
    protected int buffStacks = 0;
    public int Stacks => buffStacks;
    public delegate void StatusEffectDelegate();
    public delegate void StatusEffectModifyValueDelegate(ref int integer);
    public virtual bool ShouldRenderBuffIcon() => buffStacks > 0 && GetIcon() != null;
    public virtual bool ShouldRenderStackCount() => buffStacks > 0;
    public EntityClass? Host { get; private set; }

    public virtual void OnHostAssigned(EntityClass host)
    {
        Host = host;
    }

    // increments buffStacks by the amount given    
    public virtual void GainStacks(int stacks)
    {
        this.buffStacks += stacks;
    }

    // lowers buffStacks by amount specified clamped at 0 and returns the amount of stacks lost
    public int LoseStacks(int amount)
    {
        int oldStacks = this.buffStacks;
        this.buffStacks = Mathf.Clamp(this.buffStacks - amount, 0, this.buffStacks);
        return oldStacks - this.buffStacks;
    }

    public StatusEffectModifyValueDelegate OnEntityHitHandler { get; set; } = delegate(ref int damage){ };

    //Should swap these out for Handlers
    public virtual void NewRound() { }

    // adds buffStacks to the struct card limits
    public virtual void ApplyStacks(RolledStats dup)
    {

    }

    // adds buffStacks to the struct card limits
    public virtual void ApplySingleUseEffects(RolledStats dup)
    {

    }

    public virtual void OnAttackEnd(EntityClass? target, RolledStats dup) { }

    // clears buffStacks
    public void ClearBuff() { buffStacks = 0; }

    //Whenever a new Buff is created, make sure to add its Icon to Resources folder
    public abstract Sprite? GetIcon();

}
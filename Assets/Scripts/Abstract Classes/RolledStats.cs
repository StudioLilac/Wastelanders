using System;
using System.Collections.Generic;
using System.Linq;
#nullable enable

// class to Apply Buffs to so as to avoid modifying the cards
public class RolledStats
{
    private int baseRollFloor;
    private int baseRollCeiling;
    public CardType CardType { get; private set; }
    public int ActualRoll { get; set; } = 0;
    public List<BuffAmount> FloorBuffs { get; } = new();
    public List<BuffAmount> CeilingBuffs { get; } = new();
    public int RollFloor => Math.Clamp(value: baseRollFloor + FloorBuffs.Sum(b => b.Amount), min: 0, max: RollCeiling);
    public int RollCeiling => Math.Max(baseRollCeiling + CeilingBuffs.Sum(b => b.Amount), baseRollFloor);

    //We want to render these one time buffs so we keep track of its name, lower and upper bound buffs to this card.
    public List<OneTimeBuff> OneTimeBuffs { get; } = new();

    public void ResetState(CardType cardType, int rollFloor, int rollCeiling)
    {
        this.CardType = cardType;
        this.baseRollFloor = rollFloor;
        this.baseRollCeiling = rollCeiling;
        FloorBuffs.Clear();
        CeilingBuffs.Clear();
    }
}

public class BuffAmount
{
    public int Amount;
    public StatusEffect? Source;
}

public class OneTimeBuff
{
    public StatusEffect? Source;
    public IBuffSideEffect? SideEffect;
    public int FloorBuff;
    public int CeilingBuff;
    public static OneTimeBuff Empty => new OneTimeBuff { FloorBuff = 0, CeilingBuff = 0, Source = null, SideEffect = null };
}

public interface IBuffSideEffect
{
    StatusEffect Source { get; }
    void Commit();
}   
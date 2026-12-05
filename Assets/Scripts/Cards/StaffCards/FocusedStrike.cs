using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UtilClass;

public class FocusedStrike : StaffCards
{
    // Start is called before the first frame update
    public override void Initialize()
    {
        CardType = CardType.MeleeAttack;
        myName = "Focused Strike";
        description = "Flow counts as double for this attack.";
        lowerBound = 2;
        upperBound = 2;
        Speed = 3;
        CostToAddToDeck = IsEvolved ? 4 : 2;
        evolutionCriteria = "Strike for a power of 8+ with this card three times.";
        evolutionDescription = "Double your flow then make this attack, this card does not consume flow";
        MaxEvolutionProgress = 3;
       
        base.Initialize();
    }
    
    protected override GlossaryNode[] GetChildrenGlossaryNodes() => new[] { StatusEffects.Flow };

    protected override void ModifyAppliedBuffs()
    {
        rolledCardStats.FloorBuffs.Where(b => b.Source is Flow).ForEach(b => b.Amount *= 2);
        rolledCardStats.CeilingBuffs.Where(b => b.Source is Flow).ForEach(b => b.Amount *= 2);
        rolledCardStats.OneTimeBuffs.Where(b => b.Source is Flow).ForEach(b => { b.FloorBuff *= 2; b.CeilingBuff *= 2; });
    }

    public override void OnHit()
    {
        base.OnHit();

        if (getRolledDamage() >= 8) {
            CurrentEvolutionProgress++;
        }
    }

}

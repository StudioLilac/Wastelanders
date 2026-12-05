using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;
using UtilClass;

public class Trip : StaffCards
{
    // Start is called before the first frame update
    public override void Initialize()
    {
        lowerBound = 2;
        upperBound = 4;

        Speed = 4;
        myName = "Sweep";
        description = "This attack refunds Flow even if it does not kill its target.";
        CardType = CardType.MeleeAttack;
        base.Initialize();
    }
    
    protected override GlossaryNode[] GetChildrenGlossaryNodes() => new[] { StatusEffects.Flow };

    protected override void ModifyAppliedBuffs()
    {
        rolledCardStats.OneTimeBuffs.Where(b => b.Source is Flow).ForEach(b => b.SideEffect = null);
    }
}
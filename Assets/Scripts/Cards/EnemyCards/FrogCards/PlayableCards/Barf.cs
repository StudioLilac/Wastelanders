using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Barf : FrogAttacks, IPlayablePrincessFrogCard
{
    // Start is called before the first frame update
    public override void Initialize()
    {
        base.Initialize();
        lowerBound = 1;
        upperBound = 4;

        Speed = 3;

        CostToAddToDeck = 2;

        myName = "Barf";
        description = "On kill, gain 2 Resonance.";
        frogAttackAnimationName = PRINCESS_FROG_ATTACK_NAME;
    }

    protected override void OnProjectileHit()
    {
        base.OnProjectileHit();
        if (Target.IsDead)
        {
            Origin.AddStacks(Resonate.buffName, 2);
        }
    }
}


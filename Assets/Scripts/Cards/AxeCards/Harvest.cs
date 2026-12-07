using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UtilClass;

public class Harvest : AxeCards
{
    public override void Initialize()
    {
        lowerBound = 2;
        upperBound = 6;
        Speed = 1;

        myName = "Harvest";
        description = "On kill, gain health equal to damage inflicted.";
        evolutionCriteria = "Heal 10.";
        evolutionDescription = "On hit, gain health equal to damage inflicted.";
        MaxEvolutionProgress = 10;

        base.Initialize();
        CardType = CardType.MeleeAttack;
    }

    public override void OnHit()
    {
        int targetHealth = Target.Health;
        base.OnHit();
        if (Target.IsDead)
        {
            Origin.Heal(targetHealth);
            CurrentEvolutionProgress += targetHealth;
        }
    }
}

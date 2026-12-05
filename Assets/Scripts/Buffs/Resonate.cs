using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Resonate : StatusEffect
{
    public const string buffName = "Resonance";

    public override void ApplyStacks(RolledStats dup)
    {
        dup.CeilingBuffs.Add(new BuffAmount { Amount = buffStacks, Source = this });
    }

    public override Sprite GetIcon()
    {
        Sprite buffSprite = new GetStatusIcons().Query()?.resonance;
        if (!buffSprite)
        {
            Debug.LogWarning("Buff Sprite is missing");
        }
        return buffSprite;
    }
}
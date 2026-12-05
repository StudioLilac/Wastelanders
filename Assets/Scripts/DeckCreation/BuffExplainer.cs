
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements.Experimental;
using static CardDatabase;

public class BuffExplainer : MonoBehaviour
{
    [SerializeField] SpriteRenderer buffIcon;
    [SerializeField] TextMeshPro explanationTitleField;
    [SerializeField] TextMeshPro explanationTextField;
    List<WeaponExplanation> explanationText = WeaponExplanation.Values;
#nullable enable
    private StatusEffect? currentEffect;

    public void RenderExplanationForBuff(CardDatabase.WeaponType weaponType)
    {
        explanationTextField.text = explanationText.FirstOrDefault(tuple => tuple.WeaponType == weaponType)?.ExplanationText;
        explanationTitleField.text = explanationText.FirstOrDefault(tuple => tuple.WeaponType == weaponType)?.ExplanationTitle;
        currentEffect = weaponType switch
        {
            CardDatabase.WeaponType.STAFF => new Flow(),
            CardDatabase.WeaponType.PISTOL => new Accuracy(),
            CardDatabase.WeaponType.FIST => null,
            CardDatabase.WeaponType.AXE => new Wound(),
            CardDatabase.WeaponType.ENEMY => new Resonate(),
            _ => null
        };
        
        buffIcon.sprite = currentEffect?.GetIcon();
    }


    public class WeaponExplanation
    {
        [field: SerializeField] public CardDatabase.WeaponType WeaponType { get; private set; }
        [field: SerializeField] public string ExplanationTitle { get; private set; } = "";
        [field: SerializeField] public string ExplanationText { get; private set; } = "";

        public static readonly WeaponExplanation STAFF_EXPLANATION = new(weaponType: WeaponType.STAFF, explanationTitle: Flow.buffName.ToUpper(), explanationText: "The lower and upper bound of an Action's Power increases by 1 per stack. Consume all Flow after an attack, unless the Action kills its target.");
        public static readonly WeaponExplanation PISTOL_EXPLANATION = new(weaponType: WeaponType.PISTOL, explanationTitle: Accuracy.buffName.ToUpper(), explanationText: "The lower bound of an Action's Power increases by 1 per stack. On taking damage, stacks are halved (rounded down).");
        public static readonly WeaponExplanation AXE_EXPLANATION = new(weaponType: WeaponType.AXE, explanationTitle: Wound.buffName.ToUpper(), explanationText: "Damage taken by an Action increases by 1 per stack. Stacks are halved after each round (rounded down).");
        public static readonly WeaponExplanation FIST_EXPLANATION = new(weaponType: WeaponType.FIST, explanationTitle: "FIST", explanationText: "Makes several small but impactful attacks.");
        public static readonly WeaponExplanation RESONANCE_EXPLANATION = new(weaponType: WeaponType.ENEMY, explanationTitle: Resonate.buffName.ToUpper(), explanationText: "The upper bound of an Action's power increases by 1 per stack.");
        public static readonly WeaponExplanation DISSONANCE_EXPLANATION = new(weaponType: WeaponType.CLASSLESS, explanationTitle: Dissonance.buffName.ToUpper(), explanationText: "The upper bound of an Action's power decreases by 1 per stack.\nIf stacks exceeds the host's current HP, kills them immediately.");
        public static readonly WeaponExplanation DECOHERANCE_EXPLANATION = new(weaponType: WeaponType.CLASSLESS, explanationTitle: Decoherance.buffName.ToUpper(), explanationText: "When Ives takes damage, gain 1 stack of Dissonance. When Ives deals damage, lose 1 stack of Dissonance.\nIf Ives dies, the fight is lost.");
        public static readonly List<WeaponExplanation> Values = new() { STAFF_EXPLANATION, PISTOL_EXPLANATION, AXE_EXPLANATION, FIST_EXPLANATION, RESONANCE_EXPLANATION, DISSONANCE_EXPLANATION, DECOHERANCE_EXPLANATION };
        WeaponExplanation(WeaponType weaponType, string explanationTitle, string explanationText)
        {
            WeaponType = weaponType;
            ExplanationTitle = explanationTitle;
            ExplanationText = explanationText;
        }
    }
}

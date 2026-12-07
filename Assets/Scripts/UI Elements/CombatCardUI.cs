using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;
using static ActionClass;

[RequireComponent(typeof(SpriteRenderer))]
public class CombatCardUI : DisplayableClass
{
    [SerializeField] SpriteRenderer mainIcon;
    [SerializeField] SpriteRenderer targetRenderer;
    [SerializeField] TextMeshPro rangeText;

    [SerializeField] SpriteRenderer oneTimeUseBuff;
    [SerializeField] TextMeshPro buffIncreaseText;

    [SerializeField] GameObject oneTimeBuffObj;
    [SerializeField] GameObject buffFlipPreserver;
#nullable enable
    private int FadeSortingOrder => new GetFadeSortingOrder().Query() ?? 0;
    private string FadeSortingLayer => new GetFadeSortingLayer().Query() ?? string.Empty;
    public SpriteRenderer SpriteRenderer => mainIcon;

    protected override void OnDestroy()
    {
        if (ActionClass != null)
        {
            ActionClass.TargetChanged -= SetTargetIcon;
            ActionClass.CardValuesUpdating -= UpdateRangeText;
        }
        
        base.OnDestroy();
    }

    private void OnMouseDown()
    {
        if (ActionClass !=null && new CanHighlight().Query() == true)
        {
            new ActionIconClicked(ActionClass).Invoke();
        }
    }

    private void OnEnable()
    {
        mainIcon.sortingLayerName = FadeSortingLayer;
        targetRenderer.sortingLayerName = FadeSortingLayer;
        unseenEnemyActionIndicator.sortingLayerName = FadeSortingLayer;

        rangeText.GetComponent<MeshRenderer>().sortingLayerName = targetRenderer.sortingLayerName;
        rangeText.GetComponent<MeshRenderer>().sortingOrder = targetRenderer.sortingOrder;

        buffIncreaseText.GetComponent<MeshRenderer>().sortingLayerName = targetRenderer.sortingLayerName;
        buffIncreaseText.GetComponent<MeshRenderer>().sortingOrder = targetRenderer.sortingOrder;
    }

    public void FaceRight()
    {/*
        FlipTransform(oneTimeBuffObj.transform, true);
        FlipTransform(buffFlipPreserver.transform, true);*/
    }

    public void FaceLeft()
    {/*
        FlipTransform(oneTimeBuffObj.transform, false);
        FlipTransform(buffFlipPreserver.transform, false);*/
    }

    public void SetBuffIcon(RolledStats cardDup)
    {
        // Assumes only one one-time buff for now.
        OneTimeBuff? otb = cardDup.OneTimeBuffs.FirstOrDefault();
        if (otb != null && (otb.FloorBuff > 0 || otb.CeilingBuff > 0))
        {
            buffIncreaseText.text = "+" + otb.FloorBuff + "-" + otb.CeilingBuff;
            oneTimeUseBuff.sprite = otb.Source?.GetIcon();
        } else
        {
            buffIncreaseText.text = "";
            oneTimeUseBuff.sprite = null;
        }
    }

    public void SetActionClass(ActionClass actionClass)
    {
        if (ActionClass != null)
        {
            ActionClass.TargetChanged -= SetTargetIcon;
            ActionClass.CardValuesUpdating -= UpdateRangeText;
        }
        ActionClass = actionClass;
        ActionClass.TargetChanged += SetTargetIcon;
        ActionClass.CardValuesUpdating += UpdateRangeText;
        SetTargetIcon(ActionClass);
        UpdateRangeText(ActionClass);
        mainIcon.sprite = actionClass.GetIcon();
        if (!ActionClass.IsPlayedByPlayer()) RenderUnseenIndicator();
    }

    void UpdateRangeText(ActionClass actionClass)
    {
        RolledStats stats = actionClass.GetRolledStats();
        var otb = stats.OneTimeBuffs.FirstOrDefault() ?? OneTimeBuff.Empty;
        rangeText.text = (stats.RollFloor - otb.FloorBuff) + "-" + (stats.RollCeiling - otb.CeilingBuff);
        if (actionClass.Origin is EnemyClass)
        {
            rangeText.color = Color.red;
        }
        else
        {
            rangeText.color = Color.green;
        }

        SetBuffIcon(stats);
    }

    public void Emphasize()
    {
        mainIcon.sortingOrder = FadeSortingOrder + 1;

        rangeText.GetComponent<MeshRenderer>().sortingOrder = FadeSortingOrder + 2;
        targetRenderer.GetComponent<SpriteRenderer>().sortingOrder = FadeSortingOrder + 2;
        unseenEnemyActionIndicator.sortingOrder = FadeSortingOrder + 2;

        oneTimeUseBuff.sortingOrder = FadeSortingOrder + 2;
        buffIncreaseText.GetComponent<MeshRenderer>().sortingOrder = FadeSortingOrder + 2;

    }

    public void DeEmphasize()
    {
        mainIcon.sortingOrder = FadeSortingOrder - 3;

        rangeText.GetComponent<MeshRenderer>().sortingOrder = FadeSortingOrder - 1;
        targetRenderer.GetComponent<SpriteRenderer>().sortingOrder = FadeSortingOrder - 1;
        unseenEnemyActionIndicator.sortingOrder = FadeSortingOrder - 2;

        oneTimeUseBuff.sortingOrder = FadeSortingOrder - 1;
        buffIncreaseText.GetComponent<MeshRenderer>().sortingOrder = FadeSortingOrder - 1;
    }

    private void SetTargetIcon(ActionClass actionClass)
    {
        targetRenderer.sprite = actionClass.Target.icon;
    }

    public void FlipTransform(Transform transform, bool faceRight)
    {
        if (faceRight) //Face Right
        {
            Vector3 flippedTransform = transform.localScale;
            flippedTransform.x = Mathf.Abs(flippedTransform.x);
            transform.localScale = flippedTransform;
        }
        else
        {
            Vector3 flippedTransform = transform.localScale;
            flippedTransform.x = -Mathf.Abs(flippedTransform.x);
            transform.localScale = flippedTransform;
        }
    }
}


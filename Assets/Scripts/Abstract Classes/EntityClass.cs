using System;
using System.Collections;
using System.Collections.Generic;
using UI_Toolkit;
using UnityEngine;
using static StatusEffect;
#if UNITY_EDITOR
using UnityEditor.Animations;
#endif

public record OnEntityClicked(EntityClass Entity) : IEvent;
public record OnEntityDeath(EntityClass Entity) : IEvent;
public record OnEntityTakeDamage(EntityClass DamageDealer, EntityClass DamageTaker, int Damage, int RemainingHealth) : IEvent;
public record EntityFacingChanged(EntityClass Entity) : IEvent;
public record OnBuffsUpdatedEvent(EntityClass WhoAmI) : IEvent;

[RequireComponent(typeof(SpriteRenderer))]
public abstract class EntityClass : SelectClass
{
    public const string STAGGERED_ANIMATION_NAME = "IsStaggered";
    public const string BLOCK_ANIMATION_NAME = "IsBlocking";
    protected int MAX_HEALTH;
    public int MaxHealth
    {
        get => MAX_HEALTH;
        protected set
        {
            MAX_HEALTH = value;
            combatInfo.SetMaxHealth(MAX_HEALTH);
        }
    }

    private int health;
    public int Health
    {
        get => health;
        protected set
        {
            health = value;
            combatInfo.SetHealth(health);
        }
    }

    public EntityTeam Team { get; set; } = EntityTeam.NoTeam;
    public bool IsDead { get; set; }
    protected Vector3 initialPosition;
    private bool crosshairStaysActive = false;

    public delegate IEnumerator DeadEntities();
    public DeadEntities DeathHandler { get; set; }
    protected readonly Dictionary<string, StatusEffect> statusEffects = new();

    // Set in the editor
    public Sprite icon;
    public Animator animator;
    public CombatInfo combatInfo;
    private SpriteRenderer spriteRenderer;
    [SerializeField] 
    protected BoxCollider boxCollider;
    [SerializeField] private Sprite passOutSprite;

#nullable enable
    private Vector3 damageSourceDirection = default;

    #if UNITY_EDITOR
    // Used to support handling arbitrary foreign animations 
    [field: SerializeField]
    public AnimatorController? AnimatorController { get; private set; }
    #endif
    public delegate void DamageDelegate(int damage);
    public event DamageDelegate? EntityTookDamage;

    public delegate void EntityDelegate(EntityClass player);
    public static event EntityDelegate? OnEntitySpawn;
    public static event EntityDelegate? OnEntityDeath;
    public event EntityDelegate? BuffsUpdatedEvent;

    private string FadeSortingLayer => new GetFadeSortingLayer().Query() ?? spriteRenderer.sortingLayerName;
    private int FadeSortingOrder => new GetFadeSortingOrder().Query() ?? spriteRenderer.sortingOrder;

    private EntityMovementHandler entityMovement = null!;

    public virtual void Awake()
    {
        entityMovement = this.gameObject.AddComponent<EntityMovementHandler>();
        initialPosition = myTransform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        DeathHandler = Die;
    }

    public virtual void Start()
    {
        DeEmphasize();
        DisableDice();
        AssignTeam();
        spriteRenderer.sortingLayerName = FadeSortingLayer;

        OnEntitySpawn?.Invoke(this);
    }

    protected virtual void OnEnable()
    {
        CombatManager.OnGameStateChanging += UpdateBuffsNewRound;
    }

    protected virtual void OnDisable()
    {
        CombatManager.OnGameStateChanging -= UpdateBuffsNewRound;
    }

    /*
     Purpose: Deals damage to this entity and staggers it back 
     Requires: This Entity is not dead
     */

    public virtual void TakeDamage(EntityClass source, int damage)
    {
        BuffsOnDamageEvent(ref damage);

        Health = Mathf.Clamp(Health - damage, 0, MaxHealth);
        float percentageDone = 1; //Testing different powered knockbacks
        if (Health != 0)
        {
            percentageDone = Mathf.Clamp(damage / (float)Health, 0f, 1f);
        } 
        else
        {
            SetCombatDeath();
        }

        new OnEntityTakeDamage(source, this, damage, Health).Invoke();
        EntityTookDamage?.Invoke(damage);
        combatInfo.DisplayDamage(damage);
        if (damage > 0)
        {
            StartCoroutine(PlayHitAnimation(source, this, percentageDone));
        }
    }

    public void SetCombatDeath()
    {
        if (!IsDead)
        {
            IsDead = true;
            RemoveEntityFromCombat();
            OnEntityDeath?.Invoke(this);
            new OnEntityDeath(this).Invoke();
        }
    }

    //Plays both first the stagger entities then 
    //Requires: Entities are not dead
    private IEnumerator PlayHitAnimation(EntityClass origin, EntityClass target, float percentageDone)
    {
        new ShakeScreen(Intensity: percentageDone).Invoke();
        yield return StartCoroutine(StaggerEntities(origin, target, percentageDone));
    }

    /* 
    Purpose: Staggers an entity back 
    origin: The origin of the damage/attack is coming from
    target: The target being staggered back
    percentageDone: Percentage health done to the target
    Requires: Entities are not dead
     */
    public IEnumerator StaggerEntities(EntityClass origin, EntityClass target, float percentageDone)
    {
        damageSourceDirection = (target.myTransform.position - origin.myTransform.position).normalized;
        float staggerPower = StaggerPowerCalculation(percentageDone);
        yield return StartCoroutine(target.StaggerBack(target.myTransform.position + damageSourceDirection * staggerPower));
    }

    //Calculates the power of the stagger based on the percentage health done
    protected virtual float StaggerPowerCalculation(float percentageDone)
    {
        float minimumPush = 0.8f;
        float pushSlope = 1.8f;
        float percentageUntilMaxPush = 1f / 3f; //Reaches Max push at 33% hp lost
        return minimumPush + pushSlope * Mathf.Clamp(percentageDone / percentageUntilMaxPush, 0f, 1.5f);
    }

    /*
    float radius: Radius is the radius right before the destination the entity will stop at.
    Requires: Entity is not dead
     */
    public virtual IEnumerator MoveToPosition(Vector3 destination, float radius, float duration, Vector3? lookAtPosition = null)
    {
        yield return StartCoroutine(entityMovement.MoveToPosition(destination, radius, duration, lookAtPosition));
    }

    //Removes entity cards and self from BQ and combat manager. Kills itself
    public virtual IEnumerator Die()
    {

        DestroyDeck();
        OutOfCombat();
        UnTargetable();

        yield return DeathRun();
        this.gameObject.SetActive(false);
    }

    public IEnumerator DieRevivable()
    {
        UnTargetable();
        statusEffects.Clear();
        UpdateBuffs();
        yield return DeathRun();
        this.gameObject.SetActive(false);
    }

    private IEnumerator DeathRun()
    {
        float runDirection = (Team == EntityTeam.PlayerTeam) ? -1f : 1f;

        if (damageSourceDirection != default)
            runDirection = Mathf.Sign(damageSourceDirection.x);

        float runDistance = 10f * runDirection;
        yield return StartCoroutine(MoveToPosition(myTransform.position + new Vector3(runDistance, 0, 0), 0, 0.8f));
    }


    public IEnumerator PassOut()
    {
        UnTargetable();
        statusEffects.Clear();
        UpdateBuffs();
        combatInfo.PassOut();
        float distanceToTravel = Vector3.Distance(myTransform.position, initialPosition);
        float unitsPerSecond = 12f;
        float calculatedDuration = distanceToTravel / unitsPerSecond;
        float minDuration = 0.15f;
        float maxDuration = 1.0f;
        float finalDuration = Mathf.Clamp(calculatedDuration, minDuration, maxDuration);
        yield return StartCoroutine(MoveToPosition(initialPosition, 0f, finalDuration));
        yield return new WaitForSeconds(0.1f);

        if (passOutSprite != null)
        {
            spriteRenderer.sprite = passOutSprite;
        } else if (HasAnimationParameter(STAGGERED_ANIMATION_NAME))
        {
            animator.SetBool(STAGGERED_ANIMATION_NAME, true);
            yield return new WaitForSeconds(0.1f);
        }

        animator.enabled = false;
        float randomZRotation = UnityEngine.Random.Range(-30f, -15f);
        transform.rotation = Quaternion.Euler(0, 0, randomZRotation);
    }

    public void Revive()
    {
        this.gameObject.SetActive(true);
        IsDead = false;

        transform.rotation = Quaternion.identity;
        animator.enabled = true;
        if (HasAnimationParameter(STAGGERED_ANIMATION_NAME))
        {
            animator.SetBool(STAGGERED_ANIMATION_NAME, false);
        }
        
        Targetable();
        AssignTeam();
        OnEntitySpawn?.Invoke(this);
    }

    public void FaceRight()
    {
        FlipTransform(this.transform, true);
        combatInfo.FaceRight();
        new EntityFacingChanged(this).Invoke();
    }

    public void FaceLeft()
    {
        FlipTransform(this.transform, false);
        combatInfo.FaceLeft();
        new EntityFacingChanged(this).Invoke();
    }

    public bool IsFacingRight()
    {
        return transform.localScale.x > 0;
    }
    public void FlipTransform(Transform transform, bool faceRight)
    {
        if (faceRight) //Face Right
        {
            Vector3 flippedTransform = transform.localScale;
            flippedTransform.x = Mathf.Abs(flippedTransform.x);
            transform.localScale = flippedTransform;
            if (boxCollider)
            {
                Vector3 currentScale = boxCollider.size;
                boxCollider.size = new Vector3(Mathf.Abs(currentScale.x), Mathf.Abs(currentScale.y), Mathf.Abs(currentScale.z));
            }
        }
        else
        {
            Vector3 flippedTransform = transform.localScale;
            flippedTransform.x = -Mathf.Abs(flippedTransform.x);
            transform.localScale = flippedTransform;
            if (boxCollider)
            {
                Vector3 currentScale = boxCollider.size;
                boxCollider.size = new Vector3(-Mathf.Abs(currentScale.x), Mathf.Abs(currentScale.y), Mathf.Abs(currentScale.z));
            }
        }
    }

    /*
     * Purpose: Updates the entitiy's direction to face a target only when called. (Target.position - my position)
     * diffInLocation: Will face the entity Right if the Target is to its right (positive diffInLocation)
        Left if other way around  
        Note: If you want to reverse the results, add a negative to diffInLocation before calling.
    lookAtPosition: null if you want to use default movement facing, provide a value if you want the player to face a certain direction when called
     */
    public void UpdateFacing(Vector3 diffInLocation, Vector3? lookAtPosition)
    {
        if (lookAtPosition != null)
        {
            diffInLocation = lookAtPosition.Value - myTransform.position;
        }
        if (diffInLocation.x > 0)
        {
            FaceRight();
        }
        else if (diffInLocation.x < 0)
        {
            FaceLeft();
        }
    }


    /* Requires: "IsStaggered" bool exists on the animator controller attatched to this
     * 
     * Purpose: Plays when the enemy is staggered
     * Pushes the enemy back to staggeredPosition
     * Plays the stagger animation
     * 
     * Params:
     * staggeredPosition is the location we want the enemy to stop at. 
     * 
     * Modifies: this.myTransform.position
     * Requires: Entity is not dead
     */
    public virtual IEnumerator StaggerBack(Vector3 staggeredPosition)
    {
        yield return StartCoroutine(entityMovement.StaggerBack(staggeredPosition));
    }

    public virtual void Heal(int val)
    {
        Health = Mathf.Clamp(Health + val, 0, MaxHealth);
    }

    public void SetStaggered(bool isStaggered)
    {
        if (HasAnimationParameter(STAGGERED_ANIMATION_NAME))
        {
            animator.SetBool(STAGGERED_ANIMATION_NAME, isStaggered);
        }
    }

    protected virtual void OnMouseEnter()
    {
        if (PauseMenuV2.IsPaused) return;
        Highlight();
        new EntityHovered(this).Invoke();
    }

    private void OnMouseExit()
    {
        if (PauseMenuV2.IsPaused) return;
        DeHighlight();
        new EntityUnhovered(this).Invoke();
    }

    public void CrossHair(float speed = 0.55f)
    {
        crosshairStaysActive = true;
        Highlight(speed);
    }

    public void UnCrossHair()
    {
        crosshairStaysActive = false;
        DeHighlight();
    }

    public void Highlight(float speed = 0.55f)
    {
        if (new CanHighlight().Query() ?? false)
        {
            combatInfo.ActivateCrosshair(speed);
        }
    }

    public void DeHighlight()
    {
        if (!crosshairStaysActive)
        {
            combatInfo.DeactivateCrosshair();
        }
    }

    public void OnMouseDown()
    {
        if (PauseMenuV2.IsPaused) return;
        new OnEntityClicked(this).Invoke();
    }

    //Run this to reset the entity position back to its starting position
    public abstract IEnumerator ResetPosition();
    public abstract void DestroyDeck();
    public abstract void PerformSelection();

    private void AssignTeam() => new AddEntityToTeam(this, Team).Invoke();

    public void RemoveEntityFromCombat() => new RemoveEntityFromTeam(this, Team).Invoke();

    protected void FaceOpponent()
    {
        Action faceAction = Team switch
        {
            EntityTeam.PlayerTeam => FaceRight,
            EntityTeam.EnemyTeam => FaceLeft,
            EntityTeam.NeutralTeam => FaceLeft,
            _ => throw new ArgumentOutOfRangeException()
        };

        faceAction();
    }


    private void CheckBuff(string buffType)
    {
        if (!statusEffects.ContainsKey(buffType))
        {
            statusEffects[buffType] = BuffFactory.GetStatusEffect(buffType);
            statusEffects[buffType].OnHostAssigned(this);
        }
    }

    // Adds the Stacks of the Card to the Relevant Buff Stacks of the Player    
    public virtual void AddStacks(string buffType, int stacks)
    {
        CheckBuff(buffType);
        statusEffects[buffType].GainStacks(stacks);
        UpdateBuffs();
    }

    public void ReduceStacks(string buffType, int stacks)
    {
        if (statusEffects.ContainsKey(buffType))
        {
            statusEffects[buffType].LoseStacks(stacks);
            UpdateBuffs();
        }
    }

    // Applies the Stacks of the Specified Buff to the Card Roll Limits
    private void ApplyBuffsToCard(RolledStats dup, string buffType)
    {
        CheckBuff(buffType);
        statusEffects[buffType].ApplyStacks(dup);
    }

    // Applies the Stacks of all Buffs to the Card Roll Limits
    public void ApplyAllBuffsToCard(RolledStats dup)
    {
        foreach (string buff in statusEffects.Keys)
        {
            ApplyBuffsToCard(dup, buff);
        }
    }

    public void ApplySingleUseEffects(RolledStats duplicateCard)
    {
        duplicateCard.OneTimeBuffs.Clear();
        foreach (string buff in statusEffects.Keys)
        {
            statusEffects[buff].ApplySingleUseEffects(duplicateCard);
        }
        //Single application will not be rendered in the hand but at runtime, so do not call the BuffUpdatedEvent 
        combatInfo.UpdateBuffs(statusEffects); 
    }

    public void OnAttackEnd(EntityClass? target, RolledStats dup)
    {
        foreach (string buff in statusEffects.Keys)
        {
            statusEffects[buff].OnAttackEnd(target, dup);
        }
        UpdateBuffs();
    }

    public int GetBuffStacks(string s)
    {
        return statusEffects.TryGetValue(s, out var effect) ? effect.Stacks : 0;
    }

    public bool HasBuff(string buffType)
    {
        return statusEffects.ContainsKey(buffType) && statusEffects[buffType].Stacks > 0;
    }

    // Updates buffs affected by player taking damage
    protected void BuffsOnDamageEvent(ref int damage)
    {
        foreach (string s in statusEffects.Keys)
        {
            statusEffects[s].OnEntityHitHandler(ref damage);
        }
        UpdateBuffs();
    }

    // Updates buffs that change when a new round begins
    private void UpdateBuffsNewRound(GameState newState)
    {
        if (newState == GameState.SELECTION)
        {
            foreach (string s in statusEffects.Keys)
            {
                statusEffects[s].NewRound();
            }
            UpdateBuffs();
        }
    }

    public virtual void AttackAnimation(string animationName)
    {
        if (HasAnimationParameter(animationName))
        {
            animator.SetTrigger(animationName);
        }
    }

    public void SetAnimationBool(string paramName, bool state, Animator? paramAnimator = null)
    {
        if (HasAnimationParameter(paramName, paramAnimator))
        {
            animator.SetBool(paramName, state);
        }
    }
    public bool HasAnimationParameter(string paramName, Animator? paramAnimator = null)
    {
        if (!paramAnimator)
        {
            paramAnimator = animator;
        }
        foreach (AnimatorControllerParameter param in paramAnimator!.parameters)
        {
            if (param.name == paramName) return true;
        }
        return false;
    }

    public void ActivateCombatInfo(ActionClass actionClass)
    {
        combatInfo.ActivateCombatSprite(actionClass);
    }

    public void DeactivateCombatInfo(ActionClass actionClass)
    {
        combatInfo.DeactivateCombatSprite(actionClass);
    }

    //Increases this Entity Class' sorting layer (negative number is higher up)
    public void Emphasize()
    {
        Vector3 largeTransform = transform.position;
        largeTransform.z = FadeSortingOrder - 3 + ZOffset(spriteRenderer.bounds.min.y);
        transform.position = largeTransform;
        spriteRenderer.sortingOrder = FadeSortingOrder + 1;
        combatInfo.Emphasize();
    }

    //Decreases this Entity Class' sorting layer. (Standardizes Sorting Layers for entities)
    public void DeEmphasize()
    {
        Vector3 largeTransform = transform.position;
        largeTransform.z = FadeSortingOrder - 1 + ZOffset(spriteRenderer.bounds.min.y);
        transform.position = largeTransform;
        spriteRenderer.sortingOrder = FadeSortingOrder - 10;
        combatInfo.DeEmphasize();
    }

    public float GetSortingZ()
    {
        return ZOffset(spriteRenderer.bounds.min.y);
    }

    // Workaround to prevent z clipping for entities
    // The furthur 'down' a entity is, the more in the foreground it is. 
    // Thus, apply a small offset that is greater for entites farther down in the scene so they appear in front.
    private float ZOffset(float yPosition)
    {
        // Small delta values may still clip during screen shakes :(
        float delta = 0.1f; 
        return yPosition * delta;
    }

    public void OutOfCombat()
    {
        DisableHealthBar();
        DisableDice();
        statusEffects.Clear();
        combatInfo.DeactivateCardIcon();
        UpdateBuffs();
        combatInfo.DisableBuffList();
        combatInfo.RemoveAllCombatSprites();
    }

    public void InCombat()
    {
        EnableHealthBar();
        combatInfo.ActivateCardIcon();
        combatInfo.EnableBuffList();
    }

    public void UnTargetable()
    {
        boxCollider.enabled = false;
    }

    public void Targetable()
    {
        boxCollider.enabled = true;
    }

    public void SetDice(int value)
    {
        combatInfo.SetDice(value);
    }

    public void UpdateBuffs()
    {
        combatInfo.UpdateBuffs(statusEffects);
        BuffsUpdatedEvent?.Invoke(this);
        new OnBuffsUpdatedEvent(this).Invoke();
    }

    public void EnableDice()
    {
        combatInfo.EnableDice();
    }
    public void DisableDice()
    {
        combatInfo.DisableDice();
    }
    private void EnableHealthBar()
    {
        combatInfo.EnableHealthBar();
    }

    private void DisableHealthBar()
    {
        combatInfo.DisableHealthBar();
    }

    //Sets the location an entity returns to after fighting ends.
    public void SetReturnPosition(Vector3 newReturningPosition)
    {
        initialPosition = newReturningPosition;
    }
}

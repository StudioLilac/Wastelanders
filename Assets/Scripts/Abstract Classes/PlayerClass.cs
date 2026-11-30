using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WeaponDeckSerialization;

public abstract class PlayerClass : EntityClass
{
    protected List<InstantiableActionClassInfo> cardPrefabs; 

#nullable enable
    public delegate void PlayerEventDelegate(PlayerClass player);
    public static event PlayerEventDelegate? playerReshuffleDeck;

    public int handSize = 4;
    private int startingHandSize;
    
    private float MIN_ANIMATION_SPEED = 0.5f;
    private float MAX_ANIMATION_SPEED = 1.5f;
    public int DeckSize => hand.Count + pool.Count + discard.Count;
    public List<GameObject> Hand => new(hand);
    public List<GameObject> Pool => new(pool);

    // Drawn cards move from pool to hand
    protected List<GameObject> hand = new();
    
    // This is the pool, which is initialized to the deck. Then draws will remove cards from the pool.
    protected List<GameObject> pool = new();

    protected List<GameObject> discard = new();

    private bool shuffledThisTurn = false;
    public bool Exhausted => handSize == 0;

    public override void Start()
    {
        if (Team == EntityTeam.NoTeam) Team = EntityTeam.PlayerTeam;
        base.Start();
        GrabDeck();
        InstantiatePool();
        startingHandSize = handSize;
    }

    public void InstantiatePool()
    {
        var availableCards = new List<InstantiableActionClassInfo>(cardPrefabs);

        while (availableCards.Count > 0)
        {
            int idx = UnityEngine.Random.Range(0, availableCards.Count);
            GameObject toAdd = InstantiateCardPrefab(availableCards[idx]);
            pool.Add(toAdd);
            toAdd.transform.position = new Vector3(-100, -100, 1);
            availableCards.RemoveAt(idx);
        }
    }

    private GameObject InstantiateCardPrefab(InstantiableActionClassInfo cardInfo)
    {
        GameObject toAdd = Instantiate(cardInfo.ActionClass.gameObject);
        ActionClass card = toAdd.GetComponent<ActionClass>();
        InitializeCard(card, cardInfo);
        return toAdd;
    }

    private void InitializeCard(ActionClass card, InstantiableActionClassInfo cardInfo)
    {
        card.Origin = this;
        card.IsEvolved = cardInfo.IsEvolved;
    }

    public void InjectDeck(List<GameObject> actions)
    {
        DestroyDeck();

        // Recreate new one
        foreach (GameObject action in actions)
        {
            GameObject toAdd = Instantiate(action);
            toAdd.GetComponent<ActionClass>().Origin = this;
            pool.Add(toAdd);
            toAdd.transform.position = new Vector3(-100, -100, 1);
        }
    }

    // Adds card to player hand
    public void InjectCard(GameObject card)
    {
        GameObject toAdd = Instantiate(card);
        toAdd.GetComponent<ActionClass>().Origin = this;
        hand.Add(toAdd);
        toAdd.transform.position = new Vector3(-100, -100, 1);
    }

    public override void DestroyDeck()
    {
        var toDestroy = Pool;
        toDestroy.AddRange(Hand);
        toDestroy.AddRange(discard);
        foreach (GameObject actionClass in toDestroy)
        {
            Destroy(actionClass);
        }
        hand.Clear();
        discard.Clear();
        pool.Clear();
    }

    protected abstract void GrabDeck();
    /*  Draws a single card from the pool, removing it from the pool and refilling it if necessary.
     *  REQUIRES: Nothing
     *  MODIFIES: pool, hand, maxHandSize
     *  
     */
    protected void DrawCard()
    {
        if (pool.Count == 0)
        {
            Reshuffle();
        }

        if (hand.Count < handSize)
        {
            int idx = 0;
            if (pool.Count > 0)
            {
                hand.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            else
            {
                Debug.LogWarning(myName + "'s Pool has no cards");
                
            }
        }
    }

    protected void Reshuffle()
    {
        playerReshuffleDeck?.Invoke(this);

        if (Exhausted) return; // don't fill the pool anymore if the player is exhausted.
        if (!shuffledThisTurn) handSize--;
        shuffledThisTurn = true;


        while (discard.Count > 0)
        {
            int idx = UnityEngine.Random.Range(0, discard.Count);
            pool.Add(discard[idx]);
            discard.RemoveAt(idx);
        }
    }
    /*    Called by HighlightManager whenever an action is declared i.e.selected.Deletes the used card.

       * REQUIRES: Nothing
       * MODIFIES: hand, discard
    */
    public void HandleUseCard(ActionClass a)
    {
        // remove the used card
        GameObject? used = a.gameObject;
        if (used == null) return;
        hand.Remove(used);
        discard.Add(used);
        used.transform.position = new Vector3(500, 500, 1); // spirit the action away; Note: this works because if the action is readded to the deck, the RenderHand() method effectively spirits it back.
        new UpdateHand().Invoke();
    }


    // for manual removal from the battle queue in case the player changes their mind. 
    public void ReaddCard(ActionClass card)
    {
        hand.Add(card.gameObject);
        discard.Remove(card.gameObject);
        new UpdateHand().Invoke();
    }

    public override void PerformSelection()
    {
        shuffledThisTurn = false;
        DrawToMax();
        StartCoroutine(ResetPosition());
    }

    public override IEnumerator ResetPosition()
    {
        yield return StartCoroutine(MoveToPosition(initialPosition, 0f, 0.8f));
        FaceOpponent();
    }

    public void DrawToMax()
    {
        for (int i = hand.Count; i < handSize; i++)
        {
            DrawCard();
        }
        
        if (Exhausted && hand.Count < 1) {
            AddStruggleToHand();
        }
    }

    public void Replenish()
    {
        Health = MAX_HEALTH;
        handSize = startingHandSize;
    }

    private void AddStruggleToHand() {
        var strugglePrefab = new DefaultCard(this).Query();

        if (!strugglePrefab) {
            Debug.LogWarning(strugglePrefab + " could not be found");
            return;
        }
            
        ActionClass struggleCard = Instantiate(strugglePrefab);
        struggleCard.Origin = this;
        struggleCard.IsEvolved = false;

        hand.Add(struggleCard.gameObject);
        struggleCard.transform.position = new Vector3(-100, -100, 1);
    }

    public override IEnumerator MoveToPosition(Vector3 destination, float radius, float duration, Vector3? lookAtPosition = null)
    {
        float distance = Vector3.Distance(myTransform.position, destination);
        float normalizedDistance = Mathf.Clamp01(distance / 5f);
        float animSpeed = Mathf.Lerp(MIN_ANIMATION_SPEED, MAX_ANIMATION_SPEED, normalizedDistance);

        animator.speed = animSpeed;

        yield return base.MoveToPosition(destination, radius, duration, lookAtPosition);

        animator.speed = 1f;
    }

    protected override void OnMouseEnter() {
        if (new CurrentPlayer().Query() != this) base.OnMouseEnter();
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using DialogueScripts;
using UnityEngine.UI;
using LevelSelectInformation;
using SceneBuilder;
using UI_Elements;
using static BattleIntroEnum;
using System;
using UI_Toolkit;

//@author: Andrew
public class BeetleFight : DialogueClasses
{
    [SerializeField] private bool jumpintoCombat;
    [SerializeField] private Jackie jackie;
    [SerializeField] private Transform jackieDefaultTransform;
    [SerializeField] private Transform jackieChasingTransform;
    [SerializeField] private Transform rightEntrance;
    [SerializeField] private Transform beetleRunsFromJackieTransform;
    [SerializeField] private Transform jackieSecondShot;
    [SerializeField] private Transform jackieReturnsToCampCameraPos;
    [SerializeField] private Transform campLeftEntrance;

    [SerializeField] private Transform beetleNestCameraPos;

    [SerializeField] private Ives ives;
    [SerializeField] private Transform ivesDefaultTransform;
    [SerializeField] private Transform playerWave1CombatPosition;
    [SerializeField] private Transform playerWave2CombatPosition;
    [SerializeField] private Transform playerWave3CombatPosition;

    [SerializeField] private WasteFrog frog;
    [SerializeField] private WasteFrog frogThatRunsAway;

    [SerializeField] private Beetle ambushBeetle;
    [SerializeField] private Transform ambushBeetleTransform;
    [SerializeField] private Beetle wrangledBeetle;
    [SerializeField] private Beetle beetleDraggingCrystal;
    [SerializeField] private Beetle tutorialBeetle;
    [SerializeField] private Crystals draggedCrystal;

    [SerializeField] private List<Transform> combatBeetleTransforms;

    [SerializeField] private ActionClass beetleAction;
    [SerializeField] private ActionClass jackieAction;

    [SerializeField] private GameObject floorBg;
    [SerializeField] private GameObject theCampWithBeetles;
    [SerializeField] private GameObject beetleNest;
    [SerializeField] private GameObject background;
    [SerializeField] private GameObject wave1Fight;
    [SerializeField] private GameObject wave2Fight;
    [SerializeField] private GameObject wave3Fight;
    [SerializeField] private Crystals wave3Crystal;
    [SerializeField] private CinemachineVirtualCamera sceneCamera;
    [SerializeField] private Sprite frogDeathSprite;
    [SerializeField] private Sprite jackieCrystalSprite;
    [SerializeField] private Image dialogueMarshBg;
    [SerializeField] private Sprite ivesPortrait;
    [SerializeField] private Sprite excavatePortrait;

    [SerializeField] private List<DialogueText> openingJackieQuipt;
    [SerializeField] private DialogueWrapper openingDiscussion;
    [SerializeField] private DialogueWrapper jackieSurprised;
    [SerializeField] private DialogueWrapper jackieChase;
    [SerializeField] private List<DialogueText> jackieWonAgainstBeetle;
    [SerializeField] private List<DialogueText> jackieLostAgainstBeetle;
    [SerializeField] private List<DialogueText> p2jackieWonAgainstBeetle;
    [SerializeField] private List<DialogueText> p2jackieLostAgainstBeetle;
    [SerializeField] private List<DialogueText> jackieDeclarationOfResolve;
    [SerializeField] private DialogueWrapper jackieBeetleCamp;
    [SerializeField] private List<DialogueText> jackieConcernedAboutBeetles;

    [SerializeField] private DialogueWrapper narratorCamp;
    [SerializeField] private DialogueWrapper jackieShockAtBeetleEnteringCamp;
    [SerializeField] private DialogueWrapper ivesConversation;
    [SerializeField] private DialogueWrapper twoPlayerCombatTutorial;
    [SerializeField] private DialogueWrapper twoPlayerCombatTutorialPart2;
    [SerializeField] private DialogueWrapper ivesTutorial;
    [SerializeField] private DialogueWrapper wave2Dialogue;
    [SerializeField] private DialogueWrapper wave3Dialogue;
    [SerializeField] private DialogueWrapper postBattleDialogue;
    [SerializeField] private DialogueEntryWrapper postBattleDialogueEntry;
    [SerializeField] private DialogueWrapper gameLoseDialogue;
    [SerializeField] private DialogueWrapper resonateExplanation;
    [SerializeField] private DialogueWrapper crystalExplanation;
    [SerializeField] private CutoutFadeHandler cutOutHandler;
    [SerializeField] private ScreenCutoutScrim screenCutoutScrim;
    [SerializeField] private MaterialTintFadeHandler materialTintFadeHandler;
    [SerializeField] private GameObject cardIconRendering;

    [SerializeField] private List<DialogueText> afterWave3Dialogue;
    [SerializeField] private List<DialogueText> outOfCombatCrystalDialogue;
    [SerializeField] private List<DialogueText> jackieFeelsStronger;
    [SerializeField] private List<DialogueText> ivesFeelsStronger;
    [SerializeField] private List<DialogueText> ivesAnalyzeAfterExam;
    [SerializeField] private WaveIndicator waveIndicator;

    private List<EnemyClass> campBeetlesAndCrystals = new();
    private List<EnemyClass> nitesCampBeetles = new();
    List<EnemyClass> wave1 = new();
    List<EnemyClass> wave2 = new();
    List<EnemyClass> wave3 = new();

    private DefaultSceneBuilder sceneBuilder;

    private const float BRIEF_PAUSE = 0.2f; // For use after an animation to make it visually seem smoother
    private const float MEDIUM_PAUSE = 1f; //For use after a text box comes down and we want to add some weight to the text.

    private bool waveComplete = false;
    private bool finishedRedirectTutorial = false;
    private void OnDestroy()
    { 
        CombatManager.PlayersWinEvent -= AllEntitiesDied;
        CombatManager.EnemiesWinEvent -= EnemiesWin;

        Beetle.OnGainBuffs -= ExplainCrystals;

        jackie.BuffsUpdatedEvent -= ExplainPlayerBuffed;
        ives.BuffsUpdatedEvent -= ExplainPlayerBuffed;

        Beetle.OnGainBuffs -= ExplainResonate;

        CombatManager.ClearEvents();
    }
    protected override void GameStateChange(GameState gameState)
    {
        if (gameState == GameState.GAME_START)
        {
            StartCoroutine(ExecuteGameStart());
        }
    }

    private void SetUpEnemyLists()
    {
        foreach (Transform entity in beetleNest.transform)
        {
            campBeetlesAndCrystals.Add(entity.GetComponent<EnemyClass>());
            entity.GetComponent<EnemyClass>().OutOfCombat();
        }
        foreach (Transform entity in theCampWithBeetles.transform)
        {
            var et = entity.GetComponent<EnemyClass>();
            nitesCampBeetles.Add(et);
            et.OutOfCombat();
            et.GetComponent<SpriteRenderer>().sortingOrder -= 1;
            et.animator.enabled = false;
        }
        foreach (Transform enemy in wave1Fight.transform)
        {
            EnemyClass enemyBeetle = enemy.GetComponent<EnemyClass>();
            wave1.Add(enemyBeetle);
        }
        foreach (Transform enemy in wave2Fight.transform)
        {
            EnemyClass enemyBeetle = enemy.GetComponent<EnemyClass>();
            wave2.Add(enemyBeetle);
        }
        foreach (Transform enemy in wave3Fight.transform)
        {
            EnemyClass enemyBeetle = enemy.GetComponent<EnemyClass>();
            wave3.Add(enemyBeetle);
        }
        CombatManager.Instance.SetEnemiesPassive(wave1);
        CombatManager.Instance.SetEnemiesPassive(wave2);
        CombatManager.Instance.SetEnemiesPassive(wave3);
    }

    private void SetUpCombatStatus()
    {
        sceneBuilder = DefaultSceneBuilder.Construct();
        sceneBuilder.PlayersPosition = playerWave1CombatPosition;
        draggedCrystal.OutOfCombat();
        beetleNest.SetActive(false);
        theCampWithBeetles.SetActive(false);
        ives.OutOfCombat();
        jackie.OutOfCombat(); //Workaround for now, ill have to remove this once i manually start instantiating players
        frog.OutOfCombat();
        frog.FaceLeft();
        frogThatRunsAway.OutOfCombat();
        frogThatRunsAway.FaceLeft();
        ambushBeetle.OutOfCombat();
        wrangledBeetle.OutOfCombat();
    }

    private IEnumerator ExecuteGameStart()
    {
        CombatManager.Instance.GameState = GameState.OUT_OF_COMBAT;
        UIFadeScreenManager.Instance.SetDarkScreen();
        yield return new WaitForEndOfFrame(); // Necessary to load in enemies and managers. 
        SetUpEnemyLists();
        SetUpCombatStatus();
        waveIndicator.Hide();
        if (!GameStateManager.Instance.JumpToCombat && !jumpintoCombat)
        {
            sceneCamera.Priority = 2;
            yield return new WaitForSeconds(1f);
            //Lights Camera Action!!
            {
                Coroutine fade = StartCoroutine(UIFadeScreenManager.Instance.FadeInLightScreen(2f));
                yield return new WaitForSeconds(1f);
                frogThatRunsAway.FaceRight();
                yield return fade;
            }

            //Jackie runs in gun blazing
            {
                Coroutine jackieRunCoroutine = StartCoroutine(jackie.MoveToPosition(jackieDefaultTransform.position, 0, 1f)); //Jackie Runs into the scene
                yield return new WaitForSeconds(0.5f);
                yield return StartCoroutine(MakeFrogJump(frogThatRunsAway, 1f));
                StartCoroutine(KillFrog(frogThatRunsAway)); //Just moves them offscreen and kills them
                frog.FaceRight();
                yield return jackieRunCoroutine;
            }

            //Jackie takes down a wild frog
            {
                jackie.AttackAnimation(PistolCards.PISTOL_ANIMATION_NAME);

                AudioManager.Instance?.PlaySFX(SoundID.CB_gun_hit);
                yield return StartCoroutine(frog.StaggerEntities(jackie, frog, 0.2f));
                new ActivateDynamicCameraEvent().Invoke();
                sceneCamera.Priority = 0;
                Coroutine frogTriesToRun = StartCoroutine(frog.MoveToPosition(frog.transform.position + new Vector3(-2, 0, 0), 0, 1f));
                yield return new WaitForSeconds(BRIEF_PAUSE);
                yield return StartCoroutine(jackie.MoveToPosition(frog.transform.position, 1f, 1f));
                StopCoroutine(frogTriesToRun);
                jackie.AttackAnimation(StaffCards.STAFF_ANIMATION_NAME);
                AudioManager.Instance?.PlaySFX(SoundID.CB_staff_hit);
                yield return StartCoroutine(frog.StaggerEntities(jackie, frog, 0.3f));
                DieInScene(frog);
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(openingJackieQuipt.Into()));
            }

            // BEETLE AMBUSH!!
            {
                void ShowCrystal(CustomEvent evt)
                {
                    jackie.FaceRight();
                    jackie.animator.enabled = false;
                    jackie.GetComponent<SpriteRenderer>().sprite = jackieCrystalSprite;
                    this.UnSubscribe<CustomEvent>(ShowCrystal);
                }
                this.Subscribe<CustomEvent>(ShowCrystal);
                yield return new WaitForSeconds(BRIEF_PAUSE);
                yield return StartCoroutine(jackie.MoveToPosition(frog.transform.position, 1.2f, 1f));
                sceneCamera.transform.position = (new GetDynamicCamera().Query())!.transform.position;
                yield return new WaitForSeconds(BRIEF_PAUSE);
                sceneCamera.Priority = 2;
                yield return new WaitForSeconds(BRIEF_PAUSE);
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(openingDiscussion));

                beetleAction.Target = jackie;
                beetleAction.Origin = ambushBeetle;
                jackieAction.Target = ambushBeetle;
                jackieAction.Origin = jackie;
                jackieAction.Speed = 1;

                yield return StartCoroutine(ambushBeetle.MoveToPosition(ambushBeetleTransform.position, 0, 1f));
                jackie.FaceLeft();
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieSurprised));
                jackie.animator.enabled = true;

                sceneCamera.Priority = 0;
                var clashItem = new BattleQueue.ActionWrapper(jackieAction);
                clashItem.SetClashingAction(beetleAction);
                SoundID.CB_roll_dice.Play();
                yield return StartCoroutine(CardComparator.Instance.ClashCards(clashItem));
            }

            //Jackie Chases the beetle and we fade
            {
                sceneCamera.transform.position = (new GetDynamicCamera().Query())!.transform.position;
                yield return StartCoroutine(ambushBeetle.MoveToPosition(jackieChasingTransform.position, 0, 1f)); // beetle runs away

                jackie.DeEmphasize();
                sceneCamera.Priority = 2;
                new ActivateBaseCameraEvent().Invoke();
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieChase));
                Coroutine fade = StartCoroutine(CombatManager.Instance.FadeInDarkScreen(1f));
                yield return StartCoroutine(jackie.MoveToPosition(jackieChasingTransform.position, 1f, 1.3f)); //Jackie Runs into the scene
                yield return fade;

            }

            //Jackie Vows to hunt down that beetle 
            {
                RemoveEnemyFromScene(frog);
                sceneCamera.m_Lens.OrthographicSize = 5f;
                sceneCamera.transform.position = beetleNestCameraPos.transform.position;

                new ActivateBaseCameraEvent().Invoke();
                yield return new WaitForSeconds(MEDIUM_PAUSE);
                if (jackieAction.getRolledDamage() >= beetleAction.getRolledDamage())
                {
                    yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieWonAgainstBeetle.Into()));

                }
                else
                {
                    yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieLostAgainstBeetle.Into()));
                }
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieDeclarationOfResolve.Into()));
                jackie.transform.position = rightEntrance.position;
                ambushBeetle.transform.position = rightEntrance.position;
            }

            //Jackie chases after beetle who might have stolen her crystal
            {
                beetleNest.SetActive(true);
                yield return StartCoroutine(CombatManager.Instance.FadeInLightScreen(1.2f));
                Coroutine beetleRunsIn = StartCoroutine(ambushBeetle.MoveToPosition(beetleRunsFromJackieTransform.position, 0f, 2.5f));
                yield return new WaitForSeconds(0.7f);
                yield return StartCoroutine(jackie.MoveToPosition(jackieSecondShot.position, 0f, 1f));
                yield return new WaitForSeconds(BRIEF_PAUSE);
                jackie.AttackAnimation(PistolCards.PISTOL_ANIMATION_NAME);
                AudioManager.Instance?.PlaySFX(SoundID.CB_gun_hit);   
                StopCoroutine(beetleRunsIn);
                yield return StartCoroutine(ambushBeetle.StaggerEntities(jackie, ambushBeetle, 0.3f));
                DieInScene(ambushBeetle);
                yield return new WaitForSeconds(BRIEF_PAUSE);
                if (jackieAction.getRolledDamage() >= beetleAction.getRolledDamage())
                {
                    jackieConcernedAboutBeetles.RemoveAt(jackieConcernedAboutBeetles.Count - 1);
                    yield return StartCoroutine(DialogueBoxV2.Instance.Play(p2jackieWonAgainstBeetle.Into()));
                }
                else
                {
                    yield return StartCoroutine(DialogueBoxV2.Instance.Play(p2jackieLostAgainstBeetle.Into()));
                }
                yield return StartCoroutine(jackie.MoveToPosition(ambushBeetle.transform.position, 1.2f, 1f));
                yield return new WaitForSeconds(BRIEF_PAUSE);

                Coroutine dragJob = StartCoroutine(beetleDraggingCrystal.MoveToPosition(beetleDraggingCrystal.transform.position + new Vector3(-8, 0, 0), 0, 10f, rightEntrance.position));
                yield return StartCoroutine(ShiftObjectCoroutine(sceneCamera.gameObject, 8f, 2f));
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieBeetleCamp));
                yield return StartCoroutine(jackie.MoveToPosition(rightEntrance.transform.position, 1.2f, 1f));
                yield return StartCoroutine(CombatManager.Instance.FadeInDarkScreen(0.6f));
                StopCoroutine(dragJob);
                jackie.Heal(5);
            }

            //Jackie sees the nest of beetles
            {
                beetleNest.SetActive(false);
                RemoveEnemyFromScene(ambushBeetle);
                sceneCamera.Priority = 2;
                sceneCamera.transform.position = jackieReturnsToCampCameraPos.position;
                sceneCamera.m_Lens.OrthographicSize = 3.5f;

                ives.transform.position = ivesDefaultTransform.position;
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieConcernedAboutBeetles.Into()));
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(narratorCamp));
            }

            //Jackie comes to camp and sees a bunch of beetles/some dead 
            {
                jackie.transform.position = campLeftEntrance.position;
                theCampWithBeetles.SetActive(true);
                wrangledBeetle.animator.enabled = false;
                yield return StartCoroutine(CombatManager.Instance.FadeInLightScreen(0.6f));
                yield return StartCoroutine(jackie.MoveToPosition(campLeftEntrance.position + new Vector3(2f, 0, 0), 0f, 1f));
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieShockAtBeetleEnteringCamp));
                sceneCamera.Priority = 0;
                new ActivateDynamicCameraEvent().Invoke();
                yield return StartCoroutine(jackie.MoveToPosition(ivesDefaultTransform.position, 1.5f, 3.5f));
                yield return StartCoroutine(DialogueBoxV2.Instance.Play(ivesConversation));
                floorBg.SetActive(false);
                Coroutine ivesReset = StartCoroutine(ives.ResetPosition());
                yield return StartCoroutine(jackie.ResetPosition());
                yield return ivesReset;
                yield return new WaitForSeconds(0.5f);
            }

        }
        else // setup scene
        {
            RemoveEnemyFromScene(frog);
            RemoveEnemyFromScene(frogThatRunsAway);
            RemoveEnemyFromScene(ambushBeetle);
            floorBg.SetActive(false);
            ives.transform.position = playerWave1CombatPosition.position + new Vector3(-4, 0, 0);
            StartCoroutine(UIFadeScreenManager.Instance.FadeInLightScreen(2f));
        }

        //kill off the other entities in the scene
        {
            theCampWithBeetles.SetActive(true);
            beetleNest.SetActive(true);
            foreach (EnemyClass entity in campBeetlesAndCrystals)
            {
                DieInScene(entity);
                Destroy(entity.gameObject);
            }
            foreach (EnemyClass entity in nitesCampBeetles)
            {
                DieInScene(entity);
                Destroy(entity.gameObject);
            }
            DieInScene(draggedCrystal);
            Destroy(draggedCrystal.gameObject);
        }

        //Start wave 1 
        {
            waveComplete = false;
            new BattleIntroEvent(Get<ClashIntro>()).Invoke();
            wave2Fight.SetActive(false);
            wave3Fight.SetActive(false);
            CombatManager.Instance.SetEnemiesHostile(wave1);
            jackie.InCombat();
            ives.InCombat();
            jackie.Targetable();
            ives.Targetable();

            yield return new WaitForSeconds(0.2f);
            CombatManager.Instance.BeginCombat();
            Begin2PCombatTutorial();
            waveIndicator.Show(1, 3);

            // Manually make vro target jackie for tutorial purposes.
            var ui = cardIconRendering.GetComponentInChildren<CombatCardUI>();
            ui.ActionClass.Target = jackie;
            ui.SetActionClass(ui.ActionClass);
            yield return StartCoroutine(DialogueBoxV2.Instance.Play(twoPlayerCombatTutorial));

            IEnumerator IvesTutorial()
            {
                bool ivesClicked = false;
                yield return materialTintFadeHandler.FadeToAlpha(200f / 255f, 1f);
                this.Subscribe<OnEntityClicked>(e => {
                    if (e.Entity == ives) ivesClicked = true;
                });
                screenCutoutScrim.SetTarget(new SpriteTarget(ives.GetComponent<SpriteRenderer>(), Padding: new(1f, 1f)));
                yield return cutOutHandler.FadeInLightScreen(0.5f);
                yield return new WaitUntil(() => ivesClicked);
                yield return materialTintFadeHandler.FadeToAlpha(0f, 0.5f);
                screenCutoutScrim.ClearTarget();

                yield return new WaitUntil(() => (!DialogueBoxV2.Instance.IsActive));
                VerticalLayoutChange.MoveBoxV2ToTop();
                yield return DialogueBoxV2.Instance.Play(ivesTutorial);
                yield return RedirectTutorial();
                VerticalLayoutChange.MoveBoxV2ToBottom();
            }

            var coroutine = StartCoroutine(IvesTutorial());
            this.Subscribe<GameStateChanged>(KillTutorial);
            void KillTutorial(GameStateChanged gs)
            {
                if (gs.NewState == GameState.FIGHTING)
                {
                    this.UnSubscribe<GameStateChanged>(KillTutorial);
                    StopCoroutine(coroutine);
                    StartCoroutine(materialTintFadeHandler.FadeToAlpha(0f, 1f));
                    screenCutoutScrim.ClearTarget();
                    finishedRedirectTutorial = true;
                    VerticalLayoutChange.MoveBoxV2ToBottom();
                }
            }

            yield return new WaitUntil(() => waveComplete);
            this.UnSubscribe<GameStateChanged>(KillTutorial);
        }

        //Start wave 2
        {
            waveComplete = false;
            waveIndicator.Hide();
            wave2Fight.SetActive(true);
            CombatManager.Instance.SetEnemiesHostile(wave2);

            sceneBuilder.PlayersPosition = playerWave2CombatPosition;
            yield return ShiftObjectCoroutine((new GetBaseCamera().Query())!.gameObject, -7.5f, 3f);
            yield return new WaitForSeconds(0.5f);
            if (CombatManager.Instance.GameState != GameState.SELECTION) CombatManager.Instance.GameState = GameState.SELECTION;
            waveIndicator.Show(2, 3);
            yield return StartCoroutine(DialogueBoxV2.Instance.Play(wave2Dialogue));
            BeginWave2();
            yield return new WaitUntil(() => waveComplete);
        }

        //Start wave 3
        {
            waveComplete = false;
            waveIndicator.Hide();
            wave3Fight.SetActive(true);
            CombatManager.Instance.SetEnemiesHostile(wave3);
            sceneBuilder.PlayersPosition = playerWave3CombatPosition;

            yield return ShiftObjectCoroutine((new GetBaseCamera().Query())!.gameObject, -9.5f, 3f);
            yield return new WaitForSeconds(0.5f);
            if (CombatManager.Instance.GameState != GameState.SELECTION) CombatManager.Instance.GameState = GameState.SELECTION;
            yield return StartCoroutine(DialogueBoxV2.Instance.Play(wave3Dialogue));
            BeginWave3();
            waveIndicator.Show(3, 3);
            yield return new WaitUntil(() => waveComplete);
            CombatManager.Instance.GameState = GameState.GAME_WIN;
        }

        //End of Scene
        {
            GameStateManager.Instance.UpdateLevelProgress(StageInformation.Get<StageInformation.QueenBeetle>());
            waveIndicator.Hide();
            new SetGameState(GameState.AFTER_COMBAT).Invoke();
            yield return new WaitForSeconds(2);
            if (ives.IsDead)
            {
                ives.gameObject.SetActive(true);
                ives.OutOfCombat();
                sceneBuilder.PlayersPosition = playerWave3CombatPosition;
                StartCoroutine(ives.ResetPosition());
            }

            if (jackie.IsDead)
            {
                jackie.gameObject.SetActive(true);
                jackie.OutOfCombat();
                sceneBuilder.PlayersPosition = playerWave3CombatPosition;
                StartCoroutine(jackie.ResetPosition());
            }

            yield return StartCoroutine(DialogueBoxV2.Instance.Play(afterWave3Dialogue.Into()));
            yield return new WaitForSeconds(BRIEF_PAUSE);

            if (!wave3Crystal.IsDead)
            {
                yield return new WaitForSeconds(BRIEF_PAUSE);
                yield return StartCoroutine(jackie.MoveToPosition(wave3Crystal.transform.position, 1.2f, 1f));
            }

            yield return StartCoroutine(OutOfCombatCrystalDialogue());
            if (!wave3Crystal.IsDead)
            {
                jackie.AttackAnimation(StaffCards.STAFF_ANIMATION_NAME);
                jackie.combatInfo.EnableBuffList();
                wave3Crystal.TakeDamage(jackie, 5);
                SoundID.CB_staff_hit.Play();
                yield return new WaitForSeconds(MEDIUM_PAUSE);
            }

            yield return StartCoroutine(DialogueBoxV2.Instance.Play(ivesAnalyzeAfterExam.Into()));

            jackie.FaceLeft();
            ives.FaceRight();
            jackie.combatInfo.DisableBuffList();

            AudioManager.Instance.FadeOutCurrentBackgroundTrack(2f);
            yield return StartCoroutine(CombatManager.Instance.FadeInDarkScreen(1.5f));
            yield return StartCoroutine(FadeImage(dialogueMarshBg, 1f, true));
            AudioManager.Instance.StartBackgroundTrack();
            yield return StartCoroutine(DialogueBoxV2.Instance.Play(postBattleDialogueEntry));
            yield return new WaitForSeconds(1f);

            GameStateManager.Instance.LoadScene(SceneData.Get<SceneData.PreQueenFight>().SceneName);
            yield break;
        }
    }

    private void Begin2PCombatTutorial()
    {
        CombatManager.PlayersWinEvent += AllEntitiesDied;
        CombatManager.EnemiesWinEvent += EnemiesWin;
    }
    private void BeginWave2()
    {
        CombatManager.PlayersWinEvent += AllEntitiesDied;
        CombatManager.EnemiesWinEvent += EnemiesWin;
        Beetle.OnGainBuffs += ExplainResonate;
    }

    private void BeginWave3()
    {
        CombatManager.PlayersWinEvent += AllEntitiesDied;
        CombatManager.EnemiesWinEvent += EnemiesWin;
        Beetle.OnGainBuffs += ExplainCrystals;

        jackie.BuffsUpdatedEvent += ExplainPlayerBuffed;
        ives.BuffsUpdatedEvent += ExplainPlayerBuffed;
    } 

    IEnumerator RedirectTutorial()
    {
        Coroutine tutorialCoroutine = null;
        bool showNextCutout = false;
        this.Subscribe<CardClicked>(_ => showNextCutout = true); 
        this.Subscribe<ClashFormed>(_ => finishedRedirectTutorial = true);
        this.Subscribe<CardInserted>(ci =>
        {
            if (!finishedRedirectTutorial && ci.ActionClass.Target == tutorialBeetle)
            {
                if (tutorialCoroutine != null) StopCoroutine(tutorialCoroutine);
                tutorialCoroutine = StartCoroutine(new DialogueAsCode().Line(DialogueCharacter.Tutorial, "You targeted the beetle directly! Try dragging Ives' Action onto the highlighted Excavate's Icon instead!").Play());
            }
        });
        yield return materialTintFadeHandler.FadeToAlpha(200f / 255f, 1f);
        var handElement = new GetHandElement().Query(); if (handElement == null) yield break;
        screenCutoutScrim.SetTarget(new VisualElementTarget(handElement, 0.1f));
        yield return cutOutHandler.FadeInLightScreen(0.5f);
        yield return SelectAction.Play();
        yield return new WaitUntil(() => showNextCutout);
        yield return cutOutHandler.FadeInDarkScreen(0.2f);
        SpriteRenderer s = cardIconRendering.GetComponentInChildren<SpriteRenderer>(); if (s == null) yield break;
        var ui = s.GetComponent<CombatCardUI>(); if (ui == null) yield break;
        ui.ActionClass.Target = jackie;
        ui.SetActionClass(ui.ActionClass);
        screenCutoutScrim.SetTarget(new SpriteTarget(s, Padding: new(1f, 1f)));
        yield return cutOutHandler.FadeInLightScreen(0.2f);
        yield return PlaceAction.Play();
        yield return new WaitUntil(() => finishedRedirectTutorial);
        if (tutorialCoroutine != null) StopCoroutine(tutorialCoroutine);
        yield return materialTintFadeHandler.FadeToAlpha(0f, 1f);
        yield return DialogueBoxV2.Instance.Play(twoPlayerCombatTutorialPart2);
    }

    private void ExplainResonate(string buffType, int stacks, Beetle beetle)
    {
        if (buffType == Resonate.buffName)
        {
            StartCoroutine(ExplainResonateDialogue());
        }
    }
    private IEnumerator ExplainResonateDialogue()
    {
        Beetle.OnGainBuffs -= ExplainResonate;
        yield return new WaitUntil(() => !DialogueBoxV2.Instance.IsActive && CombatManager.Instance.GameState != GameState.FIGHTING);
        yield return StartCoroutine(DialogueBoxV2.Instance.Play(resonateExplanation));
    }
    //If a beetle other than a drone has gained stacks, that means they broke a crystal
    private void ExplainCrystals(string buffType, int stacks, Beetle beetle)
    {
        if (buffType == Resonate.buffName && beetle is not DroneBeetle)
        {
            StartCoroutine(ExplainCrystalsDialogue());
        }
    }

    private IEnumerator ExplainCrystalsDialogue()
    {
        Beetle.OnGainBuffs -= ExplainCrystals;
        yield return new WaitUntil(() => !DialogueBoxV2.Instance.IsActive && CombatManager.Instance.GameState != GameState.FIGHTING);
        yield return StartCoroutine(DialogueBoxV2.Instance.Play(crystalExplanation));
    }

    private IEnumerator OutOfCombatCrystalDialogue()
    {
        Beetle.OnGainBuffs -= ExplainCrystals;
        yield return new WaitUntil(() => !DialogueBoxV2.Instance.IsActive && CombatManager.Instance.GameState != GameState.FIGHTING);
        yield return StartCoroutine(DialogueBoxV2.Instance.Play(outOfCombatCrystalDialogue.Into()));
    }

    private void ExplainPlayerBuffed(EntityClass entity)
    {
        if (entity.GetBuffStacks(Resonate.buffName) > 0)
        {
            StartCoroutine(ExplainPlayerBuffedDialogue(entity));
        }
    }

    private IEnumerator ExplainPlayerBuffedDialogue(EntityClass entity)
    {

        jackie.BuffsUpdatedEvent -= ExplainPlayerBuffed;
        ives.BuffsUpdatedEvent -= ExplainPlayerBuffed;
        yield return new WaitUntil(() => !DialogueBoxV2.Instance.IsActive && CombatManager.Instance.GameState != GameState.FIGHTING);
        if (entity is Jackie)
        {
            yield return StartCoroutine(DialogueBoxV2.Instance.Play(jackieFeelsStronger.Into()));
        } else
        {
            yield return StartCoroutine(DialogueBoxV2.Instance.Play(ivesFeelsStronger.Into()));
        }
    }

    private void AllEntitiesDied()
    {
        waveComplete = true;
        CombatManager.PlayersWinEvent -= AllEntitiesDied;
        CombatManager.EnemiesWinEvent -= EnemiesWin;
    }


    private void EnemiesWin()
    {
        CombatManager.EnemiesWinEvent -= EnemiesWin;
        CombatManager.PlayersWinEvent -= AllEntitiesDied;
        Beetle.OnGainBuffs -= ExplainCrystals;
        Beetle.OnGainBuffs -= ExplainResonate;
        jackie.BuffsUpdatedEvent -= ExplainPlayerBuffed;
        ives.BuffsUpdatedEvent -= ExplainPlayerBuffed;
        GameLose();
        CombatManager.Instance.GameState = GameState.GAME_LOSE;
    }
    private void GameLose()
    {   
        GameOver.Instance.FadeInWithDialogue(gameLoseDialogue);
    }


    // moves the background. positive units shift to the left
    private IEnumerator ShiftObjectCoroutine(GameObject g, float shiftDistance, float shiftDuration)
    {
        float elapsedTime = 0.0f;
        Vector3 initialPosition = g.transform.position;
        while (elapsedTime < shiftDuration)
        {
            elapsedTime += Time.deltaTime;

            // Calculate the new position based on the elapsed time and shift duration
            float t = Mathf.Clamp01(elapsedTime / shiftDuration);
            Vector3 newPosition = initialPosition + shiftDistance * t * Vector3.left;

            // Update the position of the background
            g.transform.position = newPosition;

            yield return null; // Wait for the next frame
        }

    }

    IEnumerator MoveToRight(RectTransform rectTransform, float moveAmount, float duration)
    {
        float counter = 0;
        Vector2 startPos = rectTransform.anchoredPosition;
        Vector2 endPos = new Vector2(startPos.x + moveAmount, startPos.y);

        while (counter < duration)
        {
            counter += Time.deltaTime;
            float t = counter / duration;
            rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            yield return null;
        }
    }

    IEnumerator FadeImage(Image image, float duration, bool fadeIn)
    {
        if (fadeIn)
        {
            // Fade in
            image.color = new Color(image.color.r, image.color.g, image.color.b, 0);
            while (image.color.a < 1.0f)
            {
                image.color = new Color(image.color.r, image.color.g, image.color.b, image.color.a + (Time.deltaTime / duration));
                yield return null;
            }
        }
        else
        {
            // Fade out
            image.color = new Color(image.color.r, image.color.g, image.color.b, 1);
            while (image.color.a > 0.0f)
            {
                image.color = new Color(image.color.r, image.color.g, image.color.b, image.color.a - (Time.deltaTime / duration));
                yield return null;
            }
        }
    }

    // removes the entity from combat
    private void RemoveEnemyFromScene(EnemyClass e)
    {
        BattleQueue.BattleQueueInstance.RemoveAllInstancesOfEntity(e);
        e.RemoveEntityFromCombat();
        DieInScene(e);
        e.gameObject.SetActive(false);
    }
    IEnumerator MakeFrogJump(EntityClass origin, float jumpHeight)
    {
        yield return new WaitForSeconds(0.10f);
        if (origin.HasAnimationParameter("IsStaggered"))
        {
            origin.animator.SetBool("IsStaggered", true);
        }
        yield return new WaitForSeconds(0.16f);
        Vector3 originalPosition = origin.myTransform.position;
        origin.myTransform.position = originalPosition + new Vector3(0, jumpHeight, 0);
        yield return new WaitForSeconds(0.28f);
        origin.myTransform.position = originalPosition;
        yield return new WaitForSeconds(0.20f);
        if (origin.HasAnimationParameter("IsStaggered"))
        {
            origin.animator.SetBool("IsStaggered", false);
        }
    }

    IEnumerator KillFrog(WasteFrog wasteFrog)
    {
        int runDistance = -10;
        wasteFrog.RemoveEntityFromCombat();
        yield return StartCoroutine(wasteFrog.MoveToPosition(wasteFrog.transform.position + new Vector3(runDistance, 0, 0), 0, 1.2f));
        DieInScene(wasteFrog);
        wasteFrog.gameObject.SetActive(false);
    }
    void DieInScene(EnemyClass enemyEntity)
    {
        BattleQueue.BattleQueueInstance.RemoveAllInstancesOfEntity(enemyEntity);
        enemyEntity.RemoveEntityFromCombat();
        enemyEntity.animator.enabled = false;
        if (enemyEntity is WasteFrog)
        {
            enemyEntity.GetComponent<SpriteRenderer>().sprite = frogDeathSprite;
        }
        enemyEntity.GetComponent<SpriteRenderer>().sortingOrder -= 1;
        enemyEntity.OutOfCombat();
        enemyEntity.UnTargetable();
        enemyEntity.combatInfo.gameObject.SetActive(false);
        enemyEntity.transform.rotation = Quaternion.Euler(0, 0, 75);
        enemyEntity.DestroyDeck();
    }

    private DialogueAsCode SelectAction => new DialogueAsCode().Line(DialogueCharacter.Ives, "Pick an Action that has an equal or higher speed than Excavate's speed of 2.", picture: ivesPortrait);
    private DialogueAsCode PlaceAction => new DialogueAsCode().Line(DialogueCharacter.Ives, "[Click] or [Drag] it onto the highlighted Action Icon. That'll form a clash and redirect the beetle's attack away from you, Jackie.", picture: excavatePortrait);

}

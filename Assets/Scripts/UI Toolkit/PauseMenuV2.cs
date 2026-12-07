using System;
using System.Collections.Generic;
using Context;
using Managers;
using Systems.Persistence;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI_Toolkit
{
    public record DoubleSpeedChangedEvent(bool enabled) : IEvent;
    public record PauseStateChangedEvent(bool paused) : IEvent;

    public class PauseMenuV2 : MonoBehaviour
    {
        public UIDocument rootDocument;
        public Canvas inputBlockCanvas;

        private VisualElement rootElem;
        private VisualElement dialogue;
        private VisualElement glossary;
        private VisualElement pauseMenuPanel;
        private Button pauseIconButton;

        private Toggle autoRollToggle;
        private Toggle doubleSpeedToggle;
        private Button dialogueLogButton;
        private Button skipDialogueButton;

        private State state;
        private State previousState;
#nullable enable
        private Action? dismissCombatGuard = null;
        private VisualElement? hoveredElement;

        // Retained legacy cruft for compat.
        public static bool IsPaused;
        public static event Action? DidPause;
        
        // is the cursor over an element that should "block/consume" click events?
        // needed for compatability between PauseMenuV2 and Unity native UI elements.
        public static bool IsOverBlockingElement { get; private set; }
        private static bool fastForwardOn;
        public static bool IsHoldingFastForward => fastForwardOn && Input.GetMouseButton(0);

        public void Awake()
        {
            rootElem = rootDocument.rootVisualElement.Q<VisualElement>("pause-menu-root") ?? throw new Exception($"{nameof(rootDocument)} unset");
            dialogue = rootElem.Q<VisualElement>("dialogue");
            glossary = rootElem.Q<VisualElement>("glossary");
            pauseMenuPanel = rootElem.Q<VisualElement>("pause-menu-panel");
            pauseIconButton = rootDocument.rootVisualElement.Q<Button>("pause-icon-button");
            autoRollToggle = rootDocument.rootVisualElement.Q<Toggle>("auto-roll-toggle");
            doubleSpeedToggle = rootDocument.rootVisualElement.Q<Toggle>("2x-speed-toggle");
            dialogueLogButton = rootDocument.rootVisualElement.Q<Button>("log-button");
            skipDialogueButton = rootDocument.rootVisualElement.Q<Button>("skip-dialogue-button");
            // So a spacebar press doesn't trigger any of these. 
            autoRollToggle.focusable = false;
            doubleSpeedToggle.focusable = false;
            dialogueLogButton.focusable = false;
            skipDialogueButton.focusable = false;
            pauseIconButton.focusable = false;

            rootDocument.panelSettings.sortingOrder = UISortOrder.PauseMenu.GetOrder();

            pauseIconButton.clicked += DoPause;

            RegisterCallbacks();
            LoadInitialValues();
            
            this.Subscribe<UIContextChangedEvent>(HandleUIContextChanged);
            
            RegisterBlockingElement(pauseIconButton);
            RegisterBlockingElement(autoRollToggle);
            RegisterBlockingElement(doubleSpeedToggle);
            RegisterBlockingElement(dialogueLogButton);
            RegisterBlockingElement(skipDialogueButton);

            RegisterIconTooltipMouseEvents();
            HideTooltip();

            SetState(State.Unpaused);
        }

        private void OnDestroy()
        {
            fastForwardOn = false;
            IsOverBlockingElement = false;
        }

        private void Update()
        {
            // On Mouse Leave is not a reliable source of truth across scene changes
            // Handle the source of truth ourselves instead of relying on UI toolkit event system.
            if (hoveredElement != null && !IsCursorOver(hoveredElement))
                ClearHover();

            if (!Input.GetMouseButton(0))
                fastForwardOn = false;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            {
                if (state != State.Unpaused) DoStart();
                else DoPause();
            }
        }

        private void DoPause()
        {
            SetState(State.PauseMenuPanel);
            new PauseStateChangedEvent(true).Invoke();
            DidPause?.Invoke();
        }

        private void DoStart()
        {
            SetState(State.Unpaused);
            HideTooltip();
            dismissCombatGuard?.Invoke();
            new PauseStateChangedEvent(false).Invoke();
            SaveLoadSystem.Instance.SavePreferences();
        }

        private void SetState(State to)
        {
            IsPaused = inputBlockCanvas.enabled = to != State.Unpaused;
            previousState = state;
            state = to;

            rootElem.style.display = to != State.Unpaused ? DisplayStyle.Flex : DisplayStyle.None;
            dialogue.style.display = to == State.Dialogue ? DisplayStyle.Flex : DisplayStyle.None;
            glossary.style.display = to == State.Glossary ? DisplayStyle.Flex : DisplayStyle.None;
            pauseMenuPanel.style.display = to == State.PauseMenuPanel ? DisplayStyle.Flex : DisplayStyle.None;
            pauseIconButton.style.display = to == State.Unpaused ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void HandleUIContextChanged(UIContextChangedEvent e) {
            var flags = e.context switch {
                UIContext.Combat        => UIContextCustomFlags.DialogueLog | UIContextCustomFlags.AutoRoll | UIContextCustomFlags.DoubleSpeed,
                UIContext.Dialogue      => UIContextCustomFlags.DialogueLog | UIContextCustomFlags.SkipDialogue,
                UIContext.Custom data   => data.Flags,
                _                       => UIContextCustomFlags.None,
            };

            SetButtonVisibility(autoRollToggle,      flags.HasFlag(UIContextCustomFlags.AutoRoll));
            SetButtonVisibility(doubleSpeedToggle,   flags.HasFlag(UIContextCustomFlags.DoubleSpeed));
            SetButtonVisibility(dialogueLogButton,   flags.HasFlag(UIContextCustomFlags.DialogueLog));
            SetButtonVisibility(skipDialogueButton,  flags.HasFlag(UIContextCustomFlags.SkipDialogue));
        }

        private void SetButtonVisibility(VisualElement element, bool visible) {
            if (!visible && element.style.display != DisplayStyle.None)
                HideTooltip();
            element.Display(visible);
            if (!visible)
            {
                IsOverBlockingElement = false;
                if (element == skipDialogueButton) fastForwardOn = false;
            }
        }
        
        private void RegisterBlockingElement(VisualElement element)
        {
            element.RegisterCallback<MouseEnterEvent>(_ =>
            {
                if (!IsCursorOver(element)) return;
                hoveredElement = element;
                IsOverBlockingElement = true;
            });
            element.RegisterCallback<MouseLeaveEvent>(_ => ClearHover());
            element.RegisterCallback<MouseDownEvent>(evt => 
            {
                evt.StopPropagation();
                evt.StopImmediatePropagation();
            });
        }

        private void ClearHover()
        {
            hoveredElement = null;
            IsOverBlockingElement = false;
            HideTooltip();
        }

        private record LeaveCombatGuard(Button Button, string DefaultText, string ConfirmText, Action OnConfirm);

        private void RegisterLeaveCombatElement(LeaveCombatGuard leaveCombat)
        {
            const string ArmedClass = "combat-exit--armed";
            void ArmVisual(LeaveCombatGuard e)
            {
                e.Button.text = e.ConfirmText;
                e.Button.AddToClassList(ArmedClass);
            }
            void RestoreVisual(LeaveCombatGuard e)
            {
                e.Button.text = e.DefaultText;
                e.Button.RemoveFromClassList(ArmedClass);
            }

            leaveCombat.Button.clicked += () =>
            {
                var gameState = new GetGameState().Query();
                bool requiresConfirmation = gameState is GameState.FIGHTING or GameState.SELECTION;

                if (requiresConfirmation && !leaveCombat.Button.ClassListContains(ArmedClass))
                {
                    dismissCombatGuard?.Invoke();
                    ArmVisual(leaveCombat);
                    dismissCombatGuard = () => RestoreVisual(leaveCombat);
                }
                else
                {
                    leaveCombat.OnConfirm();
                }
            };
        }

        private void RegisterIconTooltipMouseEvents()
        {
            RegisterTooltip(autoRollToggle,     () => "Toggle Auto Roll");
            RegisterTooltip(doubleSpeedToggle,  () => "Toggle Double Speed");
            RegisterTooltip(dialogueLogButton, () => "View Dialogue Log");
            RegisterTooltip(skipDialogueButton, () => IsCombatScene() ? "Skip Dialogue" : "Fast Forward\n[Right Arrow]");
        }

        private void RegisterTooltip(VisualElement element, Func<string> tooltip)
        {
            element.RegisterCallback<MouseEnterEvent>(_ => ShowTooltip(element, tooltip()));
            element.RegisterCallback<MouseLeaveEvent>(_ => HideTooltip());
        }

        private void ShowTooltip(VisualElement source, string tooltip)
        {
            if (!IsCursorOver(source)) return;
            new TooltipEvent(TextTipDisplayStyle.Display, "", tooltip).Invoke();
        }

        private void HideTooltip()
        {
            new TooltipEvent(TextTipDisplayStyle.None).Invoke();
        }

        private void OnRsmClicked()
        {
            DoStart();
        }

        private void OnRstClicked()
        {
            DoStart();
            GameStateManager.Instance.Restart();
        }

        private void OnGlsClicked()
        {
            SetState(State.Glossary);
        }

        private void OnDckClicked()
        {
            DoStart();
            GameStateManager.Instance.LoadScene(SceneData.Get<SceneData.SelectionScreen>().SceneName);
        }

        private void OnLvlClicked()
        {
            DoStart();
            GameStateManager.Instance.LoadScene(SceneData.Get<SceneData.LevelSelect>().SceneName);
        }

        private void OnMnuClicked()
        {
            DoStart();
            GameStateManager.Instance.LoadScene(SceneData.Get<SceneData.MainMenu>().SceneName);
        }

        private void OnDlgClicked()
        {
            if (state != State.Dialogue) {
                SetState(State.Dialogue);
                var scroll = dialogue.Q<ScrollView>("scroll-dlg");
                scroll.Clear();
                foreach (var it in CreateLabels()) scroll.Add(it);
                ScrollToBottomAfterLayout(scroll);
            } else {
                SetState(previousState);
            }
        }

        private void OnClsClicked()
        {
            SetState(previousState);
        }
        private static bool IsCursorOver(VisualElement element)
        {
            if (element.panel == null) return false;
            Vector2 cursor = UICoordinateHelper.ToPanelPoint(Input.mousePosition, element.panel);
            return element.worldBound.Contains(cursor);
        }

        private static void OnAutoRollChanged(bool value) {
            PreferencesManager.Instance.SetAutoRoll(value);
        }
        
        private static void OnDoubleSpeedChanged(bool value) {
            new DoubleSpeedChangedEvent(value).Invoke();
        }

        private static void OnMusChanged(float value)
        {
            PreferencesManager.Instance.SetMusicVolume(value);
        }

        private static void OnSfxChanged(float value)
        {
            PreferencesManager.Instance.SetSFXVolume(value);
        }

        private static void OnMusChecked(bool state)
        {
            PreferencesManager.Instance.SetMusicMuted(state);
        }

        private static void OnSfxChecked(bool state)
        {
            PreferencesManager.Instance.SetSFXMuted(state);
        }

        private static void OnVfxChecked(bool value)
        {
            PreferencesManager.Instance.SetScreenShakeEnabled(value);
        }
        
        private void RegisterCallbacks()
        {
            pauseMenuPanel.Q<Button>("button-rsm").clicked += OnRsmClicked;
            pauseMenuPanel.Q<Button>("button-rst").clicked += OnRstClicked;
            pauseMenuPanel.Q<Button>("button-gls").clicked += OnGlsClicked;

            var dckButton = pauseMenuPanel.Q<Button>("button-dck");
            var lvlButton = pauseMenuPanel.Q<Button>("button-lvl");
            var mnuButton = pauseMenuPanel.Q<Button>("button-mnu");
            RegisterLeaveCombatElement(new LeaveCombatGuard(dckButton, dckButton.text, "leave combat?", OnDckClicked));
            RegisterLeaveCombatElement(new LeaveCombatGuard(lvlButton, lvlButton.text, "leave combat?", OnLvlClicked));
            RegisterLeaveCombatElement(new LeaveCombatGuard(mnuButton, mnuButton.text, "leave combat?", OnMnuClicked));

            dialogue.Q<Button>("button-cls").clicked += OnClsClicked;
            glossary.Q<Button>("button-cls").clicked += OnClsClicked;

            autoRollToggle.RegisterValueChangedCallback(e => OnAutoRollChanged(e.newValue));
            doubleSpeedToggle.RegisterValueChangedCallback(e => OnDoubleSpeedChanged(e.newValue));
            dialogueLogButton.clicked += OnDlgClicked;
            SetUpSkipDialogue();

            pauseMenuPanel.Q<Slider>("slider-mus").RegisterValueChangedCallback(e => OnMusChanged(e.newValue));
            pauseMenuPanel.Q<Slider>("slider-sfx").RegisterValueChangedCallback(e => OnSfxChanged(e.newValue));
            pauseMenuPanel.Q<Toggle>("toggle-mus").RegisterValueChangedCallback(e => OnMusChecked(e.newValue));
            pauseMenuPanel.Q<Toggle>("toggle-sfx").RegisterValueChangedCallback(e => OnSfxChecked(e.newValue));
            pauseMenuPanel.Q<Toggle>("toggle-vfx").RegisterValueChangedCallback(e => OnVfxChecked(e.newValue));
        }
        private static bool IsCombatScene() => new GetGameState().Query() switch
        {
            GameState.GAME_START => true,
            GameState.OUT_OF_COMBAT => true,
            GameState.GAME_LOSE => true,
            _ => false,
        };

        private void SetUpSkipDialogue()
        {
            void SkipDialogue()
            {
                if (IsCombatScene())
                {
                    DoStart();
                    GameStateManager.Instance.Restart(new CombatPayload(SceneData.CurrentScene(), JumpToCombat: true));
                }
            }

            skipDialogueButton.clicked += SkipDialogue;
            skipDialogueButton.RegisterCallback<PointerDownEvent>(evt => {
                if (!IsCombatScene()) fastForwardOn = true;
            }, TrickleDown.TrickleDown);
            skipDialogueButton.RegisterCallback<PointerUpEvent>(evt => fastForwardOn = false, TrickleDown.TrickleDown);
            skipDialogueButton.RegisterCallback<PointerLeaveEvent>(evt => fastForwardOn = false, TrickleDown.TrickleDown);
            skipDialogueButton.RegisterCallback<PointerCancelEvent>(evt => fastForwardOn = false, TrickleDown.TrickleDown);
        }


        private void LoadInitialValues() {
            UserPreferences preferences = SaveLoadSystem.Instance.GetUserPreferences();
            AudioPreferences a = preferences.audioPreferences;
            pauseMenuPanel.Q<Slider>("slider-mus").value = a.BackgroundMusicVolume;
            pauseMenuPanel.Q<Slider>("slider-sfx").value = a.SFXVolume;
            pauseMenuPanel.Q<Toggle>("toggle-mus").value = a.MusicMuted;
            pauseMenuPanel.Q<Toggle>("toggle-sfx").value = a.SFXMuted;
            pauseMenuPanel.Q<Toggle>("toggle-vfx").value = ScreenShakeHandler.IsScreenShakeEnabled;

            autoRollToggle.value = preferences.AutoRollEnabled;
            doubleSpeedToggle.value = TimeManager.Instance.IsDoubleSpeed;
        }

        private enum State
        {
            Unpaused,
            Dialogue,
            Glossary,
            PauseMenuPanel
        }

        private static void ScrollToBottomAfterLayout(ScrollView scroll)
        {
            scroll.schedule.Execute(() =>
            {
                float maxScrollY = Mathf.Max(0, scroll.contentContainer.layout.height - scroll.contentViewport.layout.height);
                scroll.scrollOffset = new Vector2(0, maxScrollY);
            });
        }

        // Hideous.
        private static IEnumerable<VisualElement> CreateLabels()
        {
            var history = DialogueManager.Instance.GetHistory();
            if (history.Count == 0) yield break;
            for (var i = 0; i < history.Count; i++)
            {
                if (history[i].SpeakerName != "" && (i == 0 || history[i].SpeakerName != history[i - 1].SpeakerName))
                {
                    var label1 = new Label($"<b>{history[i].SpeakerName.Trim()}</b>")
                    { style = { marginTop = i == 0 ? 0 : 32 } };
                    label1.AddToClassList("dynamic-dialogue-name");
                    yield return label1;
                }

                var label2 = new Label(history[i].BodyText.Trim()) { style = { marginTop = i == 0 ? 0 : 16 } };
                label2.AddToClassList("dynamic-dialogue-text");
                yield return label2;
            }
        }
    }
}

public static class VisualElementExtensions {
    public static void Display(this VisualElement el, bool visible) {
        el.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}

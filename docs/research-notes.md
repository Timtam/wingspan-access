# Wingspan accessibility mod: research notes

Findings from the initial investigation (2026-11-08). Everything below was read from the installed
game files (IL2CPP metadata), not from decompiled code, so member names are reliable but signatures
and behaviour still need to be confirmed against the generated interop assemblies.

## Game build

- Steam app 1054490, build id 25936483, installed at
  `C:\Program Files (x86)\Steam\steamapps\common\Wingspan`.
- Unity **6000.3.10f1**, scripting backend **IL2CPP**, **32-bit x86** (`Wingspan.exe`,
  `GameAssembly.dll` and `UnityPlayer.dll` are all PE i386).
- `global-metadata.dat` is **version 39**. The header is a list of (offset, size, count) triples, and
  many indices are compressed to 2 bytes.
- 117 assemblies. The game code is in **`ScriptAssembly.dll`** (8,807 types). `Assembly-CSharp.dll`
  only contains the Rewired integration and demos.
- Third-party components: Rewired (input), uGUI with TextMeshPro, I2 Localization (`I2Loc.dll`),
  Addressables, Nakama (online play), Steamworks.NET, GOG Galaxy, Quantum Console (`QFSW.QC`),
  QAATT (QA automation), Anti-Cheat Toolkit. The ACTk assemblies are present, but no detector usage
  was found in the game code; only the ACTk example strings show up.

## UI and navigation architecture

The console ports left a complete gamepad UI in the PC build. That is the main hook for the mod.

- **`GamepadController`** (MonoBehaviour, singleton property `I`):
  - Keeps a screen stack: `Register`, `Unregister`, `PeekScreenFromStack`, `GetScreensOnStack`,
    and the events `StackTopChanged`, `ScreenRegistered` and `ScreenUnregistered`.
  - Has action handlers: `Accept`, `Back`, `Submit`, `Context`, `HabitatUp`/`HabitatDown`,
    `NextCard`/`PreviousCard`, `ContextNavigationX/Y_Positive/Negative`, `PreviewPlayerLeft`/`PreviewPlayerRight`,
    `ToggleCardPreview`, `ToggleDiscards`, `ToggleHabitatsOverview`, `ShowGoals`, `ShowTooltips`,
    `ToggleRulebook`, `Pause` and `HideInterface`.
  - Tracks the controller type: `LastControllerIsMouseOrKeyboard`, `LastControllerIsKeyboard`, `QaattControllerId`.
- **`GamepadScreen`** (MonoBehaviour) is the base class of every screen and popup (35 direct subclasses):
  - Selection: `_lastSelection`, `TrySelectDefault`, `TryRestoreSelection`,
    `TrySelectSomethingIfNothingSelected`, `SaveSelection`.
  - Also `IsPopup`, `ScreenPriority`, and a virtual handler for every action.
- **`BaseGamepadPopup : GamepadScreen`**: `Show`, `Hide`, `IsVisible`. Subclasses include `YesNoPopup`,
  `ConfirmPopup`, `InfoPopup`, `WaitPopup` and `AwaitablePopup`.
- **`Decision : GamepadScreen`** is the base of 369 `*_Decision` classes (actions and bird powers).
  Relevant members: `CurrentActiveDecision`, `ID`, `OnShow`, `Finish`, `Back`,
  `CheckIfRequirementsAreFulfilled`, `GetRequirementNotFulfilledContext`, `StartChildDecision`
  and `RegisterForQaatt`. There are shared panels as well, for example `ChooseFoodFromSupplyPanel`,
  `ChoosePlayerPanel` and the `View.Decisions.PlayBird.States.*` state controllers for the bird payment flow.
- Selection runs through uGUI `Selectable`s and the `EventSystem`: `GamepadCardSlot.OnSelect`/`OnDeselect`,
  `BirdSlot.OnSelect` and `CardSlotSelectables`.
- Rewired actions (`RewiredConsts.Action`): Submit, Back, Context, Accept, HabitatUp, HabitatDown,
  NavigationX, NavigationY, ToggleCardPreview, ToggleDiscards, NextCard, PreviousCard, Pause,
  ShowGoals, ShowTooltips, PreviewPlayerLeft/Right, HideInterface, ToggleHabitatsOverview,
  ToggleFluffs, ToggleRulebook, ExchangeResources and HoldB.
- The Rewired custom controller **`CustomController_QAATT`** (Submit, Back, Context, Accept,
  HabitatUp/Down, NextCard, PreviousCard, Pause, ToggleGoals and others, plus the axes NavigationX/Y)
  is used by the QA automation to inject input. It is a candidate for injecting keyboard input as
  "gamepad" input.
- The `InputMode` enum has the values Mouse, Touch and Gamepad (see `PlayerHandUI.InputMode`).

## Game model

- **`GameStateDriver`**: `Players`, `CurrentPlayerController`, `Deck`, `BonusDeck`, `BirdFeeder`,
  `GoalBoard`, `ScoreCalculator`, `DuetMap`, `ActiveDLCs`, `Operations`/`CurrentOperation`.
- **`BirdData`**: `BirdName` (enum), `LatinName`, `VictoryPoints`, `EggLimit`, `WingspanCM`,
  `NestType`, the habitats (`HabitatForest`/`HabitatGrass`/`HabitatWetlands`), the food costs
  (`FoodWild`/`FoodInvertebrate`/`FoodSeed`/`FoodFruit`/`FoodFish`/`FoodRodent`/`FoodNectar`),
  `PowerType`, `BirdPowerHeader` and the regions. Related: `BirdDatabase`, `BonusCardData` and `BonusCardDatabase`.
- UI classes:
  - `PlayerHandUI`: `SelectedCard`, `NextCard`/`PreviousCard`, `ValidateBirdToPlay`.
  - `BirdfeederUI`: `Dice`.
  - `BirdSlot`: `Card`, `Habitat`.
  - `CardView`, `BirdCardView`, `BonusCardView` and `TooltipsManager`.

## Localization

- I2 Localization: `I2.Loc.LocalizationManager.CurrentLanguageCode` and `CurrentLanguage`,
  `OnLocalizeEvent`, `GetTranslation(term)` and `GetTermsList`.
- Term names follow patterns such as `BirdCards/Names/...`, `BirdCards/Powers/<id>`,
  `BirdCards/Fluffs/...`, `BonusCards/Description/<id>` and `Decisions/A/...`.
- Language codes found in the code: en, de, fr, es, it, pl, pt-BR, ru, ja, ko, tr and nl. Chinese
  voice-over assets also exist.
- Plan: the mod's own strings live in per-language files selected by `CurrentLanguageCode`, with
  English as the fallback. Game terms such as food, habitats and bird names are reused through
  `GetTranslation`.

## Tooling status (as of 2026-11)

- Cpp2IL `2022.1.0-pre-release.21` (Feb 2026) added metadata v35, v38 and v39. Upstream Il2CppDumper
  fails on v39.
- BepInEx 6 bleeding edge: build #755 added metadata v23–106 ("Unity 6+"), and build #774 made
  `UnityInput`/`KeyboardShortcut` available on IL2CPP. The latest build, #793 (2026-11-05), ships
  `BepInEx-Unity.IL2CPP-win-x86`.
- MelonLoader 0.7.2 (Mar 2026) bundles Cpp2IL pre-release.21. Version 0.7.3 (May 2026) ships
  `MelonLoader.x86.zip`.
- Prism v0.18.3 (2026-09-30), MPL-2.0 (since 2026-12-22 the mod uses v1.0.0-rc1, see "Speech under
  Wine"):
  - Windows backends: NVDA, JAWS, SAPI, OneCore, UIA, ZoomText, SenseReader, PC-Talker, ZDSR and
    BoyPCReader, plus System Access and Window-Eyes as legacy backends.
  - The release only ships `windows-x64` and `windows-arm64`, so the **x86 DLL has to be built from
    source**. Visual Studio 2026, CMake and Ninja are installed on this machine.
  - The .NET binding `prismatoid` 0.4.0 targets net8.0 and net10.0 only. A thin P/Invoke wrapper is
    the safer choice inside the loader's runtime.

## Proof of concept results (2026-11-08)

### Loader

- BepInEx 6.0.0-be.793 (`BepInEx-Unity.IL2CPP-win-x86`) works on Unity 6000.3.10f1 with metadata v39.
- On the first start, Cpp2IL and Il2CppInterop generate `BepInEx/interop` (151 assemblies) in about
  65 seconds. Later starts take a few seconds.
- The only warning is "Class::Init signatures have been exhausted, using a substitute!", which is harmless.
  Class injection (custom MonoBehaviour) works.
- Memory: about 3 GB during the first start (interop generation), then about 1.2 GB in normal use.
  This is still within the 32-bit limit.
- BepInEx config changes made for development:
  - `[Logging.Console] Enabled = false`, because the console window steals focus.
  - `[Logging.Disk] WriteUnityLog = true`, so the game's own messages land in `LogOutput.log`, for
    example `[GamepadController] Register - NewsCenter_Screen - Screen stack top: ...`.
  - The disk log is buffered. Set `InstantFlushing = true` when reading it live.

### Speech

- Prism v0.18.3 builds as an x86 DLL with `tools/build-prism-x86.cmd`. It has no CRT dependencies;
  it only imports system DLLs.
- `prism_registry_create_best` picks NVDA when NVDA is running, and `prism_backend_output` speaks and brailles.

### Screens, focus and language

- Read the top screen with `GamepadController.I.screenStack.Peek()` (`AlmostStack<GamepadScreen>`).
  `GetScreensOnStack()` does not return the stack in top-last order.
- `EventSystem.current.currentSelectedGameObject` is set in the main menu even in mouse/keyboard mode
  (the default is "Spielen"). Popups such as `NewsCenter_Screen` do **not** take the selection in
  this mode, so the selection stays on the screen behind them.
- `I2.Loc.LocalizationManager.CurrentLanguageCode` returns `de` for the German game.

### Keyboard

- The input module is `Rewired.Integration.UnityUI.RewiredStandaloneInputModule`.
- Rewired's keyboard map (player 0) only binds game actions:
  - Tab: ToggleHabitatsOverview
  - Up: ToggleCardPreview
  - Down: ToggleDiscards
  - Right: NextCard
  - Left: PreviousCard
  - Space: Submit
  - Return, Keypad Enter and C: Accept
  - X and Ctrl+Z: Back
  - Esc: Pause
  - I: ShowTooltips
  - BackQuote: ShowGoals
  - O: HideInterface
  - S: HabitatDown
  - D: HabitatUp
- **NavigationX/NavigationY have no keyboard binding**, so menus cannot be navigated by keyboard
  natively.
- Mod-side navigation (`Selectable.FindSelectableOn*` plus `Select()`) works in the main menu and
  is announced. Known gaps:
  - It reaches hidden console-only buttons (`Xbox_SwitchUser`, "Change player").
  - It is not limited to the top screen.
- Unity legacy input (`Input.GetKeyDown`) works in this build. Polling `GetAsyncKeyState` misses
  short taps.

## Phase 1 implementation notes (2026-11-08)

### Input through a virtual gamepad

- `ReInput.controllers.CreateCustomController(CustomController_QAATT.sourceId)` creates the game's QA
  automation controller. After `player.controllers.AddController(controller, true)`, the game already
  has a map with 25 bindings for it, covering every gamepad action plus NavigationX/Y.
- The mod feeds it with `SetButtonValueById` and `SetAxisValueById` (`Input/VirtualGamepad.cs`,
  `Input/KeyboardBridge.cs`). Rewired picks it as the last active controller, so
  `LastControllerIsMouseOrKeyboard()` becomes false and the game runs in gamepad mode.
- The game's keyboard map is disabled (`map.enabled = false`); otherwise every key would switch the
  game back to mouse/keyboard mode.
- Hold each press for at least two frames. Count modifiers that were pressed or released in the same
  frame (`GetKeyDown`/`GetKeyUp`), so fast or synthetic combinations work.
- Carousel popups such as `CustomGameChooseMode_Popup` override `PreviewPlayerLeft/Right` for paging,
  which is Control+Page Up/Down in the mod layout. Their arrow buttons are not part of the navigation graph.

### Screens and focus

- Read the top screen with `GamepadController.I.screenStack.Peek()`.
- `StartMenuGamepadScreen` is the root `StartMenu_Canvas`, which contains every main-menu screen.
  Hidden screens stay *active* and are only hidden through a disabled `Canvas` or a `CanvasGroup` with
  alpha 0. Text collection therefore has to check visibility (`UI/UiText.cs`, `Visibility`).
- After a screen change, the game does not always select an element inside the new top screen. The
  mod waits 15 frames and then restores the last selection it remembered for that screen. Failing
  that, it calls `TryRestoreSelection()` and then `TrySelectDefault()`. This correction is skipped
  for `Decision` screens.
- Labels often sit next to a control rather than inside it: options use `TitleTxt (TMP)` siblings,
  and the resolution uses `ResolutionTxt`. Unlabeled controls use the texts of their siblings. Changes
  to those texts, and to texts inside an open popup, are announced.
- Game tooltips: call `BaseTooltip.GetText().ToString()` on `I2.Loc.LocalizedString` to get localized
  descriptions. The mod reads them with F3.
- Custom game setup: `CustomGamePlayer_Panel` exposes `CustomGamePlayerType`, `ColorName`,
  `PortraitName` and `Username`. The localized type names come from the panel's `ChoosePlayerTypeButton`
  texts. Toggle meanings were verified visually:
  - `GoalMat` on means the podium icon, i.e. the green side with direct competition.
  - `Order` on means the shuffle icon, i.e. random order.

### Il2CppInterop pitfalls

- `Component.GetComponentInChildren<T>(bool)` throws `VerificationException` for abstract `T`, for
  example `TMP_Text`. Use `GetComponentsInChildren<T>()` instead.
- Interface and base-class checks work with `TryCast<T>()`.

## In-game notes (2026-11-09)

### Making decisions usable

- The game only selects defaults in decisions when `GamepadController.HasController()` is true, and
  that is only the case for real joysticks. A Harmony postfix (`Patches/GamepadPatches.cs`) returns
  true while the virtual gamepad is active. After that, decisions focus their first card or slot
  (`Game_Canvas/CardSlotSelectables/GamepadCardSlot`).
- The pattern in decisions: Enter (Submit) marks a card, die or bird, and Space (Accept) confirms.
  Start game = Space in the setup screen.

### Where things are

- `UIGod.I` is the UI singleton:
  - `GetCurrentHabitat()` returns the habitat in view; Page Up/Down move it.
  - `CanPlayInCurrentHabitat(BirdCardView)` tells whether a hand card is playable there.
  - It also has `GoTo(ActionType)` and the `Forest`, `Grassland` and `Wetland` `HabitatUI` objects.
- Every `Decision` holds `gameStateDriver`. Its `GameState` is the rules model `Rules.GameState`:
  - `Players` (`Rules.Player`), `BirdFeederState` (`Rules.Food`), `BirdsDeckState.Visible` (the tray),
    `CurrentPlayerID`, `RoundsCounter`.
  - Per player: `GetAllBirdsInHabitat(ActionType)`, `BirdCards`, `BonusCards`, `_pf` (food supply),
    `TokensLeft`.
  - Per bird (`Rules.Bird`): `Eggs`, `CachedFood`, `TuckedCardsCount`.
- Habitat ↔ `ActionType` mapping: GainFood = forest, LayEggs = grassland, DrawBirds = wetland.
- Bird names: `I2 GetTranslation(TextLocalizationHelper.GetBirdCardNameTerm(id))`.
- Card views:
  - Locations: `MainCamera/CardPreview_preview/StartingBirdCardsChoice/SlotN/...` (starting
    choice), `MainCamera/LocalGameStateView/PlayerHand/...` (hand) and
    `HabitatsObjects/CardTray/TrayCardSlotN/...` (tray).
  - Texts: `Name_TMP`, `Food_TMP`, `Wingspan_TMP`, `VP_TMP`, `BirdPowerHeader_TMP` and
    `Description_TMP`.
  - `BaseBirdCardView.ID` is the bird id for `BirdDatabase.Get`; `BirdData` values are ACTk
    `Obscured*` types (`.GetDecrypted()`).
  - `BaseBirdCardView.GameStateBird` is the bird on a board.
  - The face-down deck is a `DeckSlot` (bird view with id 0).
- Instruction texts:
  - Inside the decision object, e.g. `DrawBirds_Decision/CardsTxt`.
  - Or as 3D texts, e.g. `StartingBirdCardsChoice/DescriptionCardsFoodTxt`.
  - 3D texts (`TextMeshPro`) are "shown" when their `MeshRenderer.isVisible` is true.
- Playing a bird (`PlayBird_Decision`):
  - It runs through states (`CurrentState`); `HasShownUIToPlayer` separates real steps from
    pass-through ones.
  - Cost and payment: `_currentData.BirdPayment` (`Food`, `EggsCost`, `EnoughFood`).
  - The payment buttons are `ChangePanel/Buttons/<Food>/ButtonInPanel_*`. The child names can be
    wrong (`Nectar/ButtonInPanel_Seed`), so the parent name is used.
- Food from the feeder: `ChooseDice/DiceN/ButtonInPanel_<Food>`. Chosen dice appear under
  `DicesChosenButtons`.
- Eggs: `BaseLayEggs_Decision` has `numberOfEggs` and `laidEggs`. The eggs are only written to the
  rules model after confirming.
- The new turn popup is reused every turn. Its own texts are `RoundText`, `TurnText` and `TapText`;
  the goal track is under `Turn/RoundGoalN`.
- Round goals: `Game_Canvas/HabitatsNotchPadding/GoalsMiniBoard_HUD/TokenSlotN`. Their tooltips
  (`GoalDescriptionTooltip`) hold the full description.

### Opponent turns

- The AI acts within a few frames of its turn starting. Snapshots of every non-acting player are
  therefore refreshed continuously.
- A finished turn is compared about 1.5 s later (`Game/OpponentWatcher.cs`), because the board
  updates after the turn passes on.
- The game's own log also shows moves, e.g. `[TurnProcessing] Played bird - 250 in habitat LayEggs`.

### Round 2 to game end (2026-11-09, morning)

- Decisions that drop the selection (e.g. after rolling dice for a power) can stop taking gamepad
  input. The focus guard now also runs when a decision's selection becomes empty and calls
  `SetGamepadInteractive(true)` again. Before that, Space did nothing after the roll.
- `GamepadScreen.GamepadAccept` is patched: decisions that do not declare their own `GamepadAccept`
  press the shared Next button (`GAME/Game_Canvas/NEXT_NotchPadding/NEXT`, `MCButton.InvokeClick*`)
  when it is enabled. `Game.NextButton.IsAvailable()` also tells the payment announcer whether a
  payment can be confirmed.
- Drawing from the deck takes two confirmations: the first moves the shown card into the hand
  (`DrawBirds_Decision._isDrawingCardFromDeck`), the second confirms. `_cardsDrawnFromDeck` holds the
  drawn bird ids; marked tray cards count in `CardsTakenTotalCount`.
- Birdfeeder dice: `DiceUI_Image.FoodType` names double faces ("nectar or fruit");
  `BaseGainFoodFromBirdFeeder_Decision.foodChosen.List[i].Token` is the food actually taken and
  `amountToChoose` the food still allowed (it drops after a reroll of an empty feeder).
- Playing a bird: `Rulebook.CanPlay(data, player, null, new Nullable<ActionType>(), 0)` gives the
  habitats where the bird fits now (`CanPlayIn{Forest,Grass,Wetlands}`: habitat, eggs, space); only
  `Can` also covers the food (checked 2026-11-16: Kakapo with 1 invertebrate had `CanPlayInForest`
  but the game refused it). `Rulebook.CanPayFoodForBird(data, player).Can` is the food alone. The cost panel shows the payment
  in `FoodAboutToPay.FoodButtons` (active buttons) of `ChoosePayment_Panel` (proposal) or
  `ChangePayment_Panel` (manual choice); `BirdPayment.Food` is only filled after confirming. The egg
  cost comes from `EggsPaymentStateController.GetEggsCost(_playerController, _currentData)`.
- The hand: `PlayerHandUI.IsInCardPreview` on `GAME/MainCamera/LocalGameStateView/PlayerHand` says
  whether it is open. The selection stays on a card after closing, so Enter would still play it
  while the hand is open only.
- Round goals: `GameState.GoalBoardState.GetGoalForRound(index)` (0-based) with `GoalName`,
  `GetGoalCount(playerId)` and `Players` (`GoalPlayer.P_Score`, provisional for the running round).
  `GoalTileData.GetLocalizedName()` returns placeholders ("KEY Short/24 ...") for many tiles, so the
  mod has its own short names (`goal.*`); `GetLocalizedDescription()` is the tooltip text.
- Round end: `BaseResolveSpecialPowers_Decision._birdsToResolve` / `_notActivatedBirds`;
  `Player.GetBirdHabitatType(birdId)`.
- Goal board (`GoalAndNectarMat_Screen`): standings per round from the rules model; the points row
  belongs to `_playerController.Player`, which is the opponent during their round end turn. Tabs
  switch with the PreviewPlayerLeft/Right buttons (mapped to Left/Right there).
- Game end (`GameFinished_Screen`): per player `GameFinishedPlayerSliders*` with
  `GameFinishedSliderScore_<Category>/Background` texts; the total counts up during an animation,
  so the mod adds up the categories.
- Saved games (`MatchUILocal`): `GameSave` has round, turns left, mode and portraits; the date text
  is a hidden placeholder, the match id ends in the creation time as a Windows file time.
- Message history: every spoken message except focus announcements and information asked for with
  a key (`ScreenReader.SayTransient`) is kept (200 entries).

### Zones (2026-11-09)

The keyboard layout was consolidated after the example of Accessible Arena (MTG Arena): the number
keys open zones (`UI/Zones`), inside a zone Left/Right/Home/End move, Up/Down read detail lines and
Escape leaves. Enter, Space and Tab stay with the game. The key table is at the top of
`ZoneNavigator`, so zones can move to letter keys later.

- Habitat zones read the rules model (`Player.GetAllBirdsInHabitat`) and move the view with
  `UIGod.GoTo(habitat)`. Birds sync to the game's `GamepadCardSlot` (`_birdSlot.Card.GameStateBird`)
  during tasks other than choosing an action, so Enter acts on the bird under the cursor.
- The tray syncs to `GamepadCardSlot._slot.Card` (bird id) and the deck to the `DeckSlot`; birdfeeder
  dice to `DiceUI_Image.Button` while taking food.
- The hand zone presses ToggleCardPreview to open the hand, steps `PlayerHandUI.NextCard()` /
  `PreviousCard()` to the card under the cursor and presses Back to close it again.
- While a zone is open, `KeyboardBridge` does not translate the arrows and Escape (and Enter in the
  players zone), and `FocusAnnouncer` stays silent about selections.
- Page Up/Down moved from the habitats to the message history.
- The hand zone only opens the hand while choosing an action or in tasks about hand cards (type
  name contains "Hand"); elsewhere it reads the hand without opening it.
- Decisions shown right after loading a saved game ignored the first Enter although something was
  selected. The focus guard now calls `SetGamepadInteractive(true)` for every new decision (except
  waiting for other players), not only when nothing is selected.
- Backspace (`Game.UndoKey`) clicks the last active `FoodAboutToPay.FoodButtons` entry in the manual
  payment panel, or calls `CacheUpToAmountOfFoodFromSupplyOnBird_Decision.RevertLastCachedFood()`.
- `PowerProgressAnnouncer`: food cached so far (`foodToCache` of `amountToCache`) and the bonus card
  drawn (`BaseDrawBonusCardFromDeck_Decision.bonusCardDraw` / `bonusCard`). Not seen in a game yet.

### Tutorial (2026-11-09)

- `Tutorial.TutorialDriver._currentTask` is the running `Tutorial.Task`; `Hints` and `_hintIndex`
  tell whether all its hints were shown. Hint bubbles are `Tutorial.HintAnnouncer` screens (Small,
  SmallLeft, ... chosen by `HintAnnouncerChooser`); `BaseHint.GetText()` has the full text while the
  bubble's `SpeechBubble.HintText` types it letter by letter. A new bubble first plays its show
  animation and only then starts revealing, so `RevealNow()` is called whenever `IsRevealing`.
- `Game.TutorialAnnouncer` reads each hint once (with the bird or bonus card the bubble shows) and,
  after the last hint of a task that waits for the player, the keys for it. Task types handled:
  GoToHabitat, ChooseAction, ChooseFood (and the two-faced die, several dice), ChooseBirdCard(s)
  (tray, hand, board via `ClickableBirds`), ChooseBirdInHabitat, ClickDiscardButton (X),
  RerollBirdfeeder, CacheOrTakeSeed, ClickPlayerPortrait, Confirm, popups, goals, overview, back.
- Tutorial bubbles lie over the decision they explain, so the decision announcers get the decision
  under a bubble (`Screens.Find<Decision>()`), selections under a bubble are read once it closes,
  and zones work while a bubble is shown.
- Clicking a player's portrait: the gamepad's PreviewPlayerRight button shows the next player's board
  (`PlayerPreview_Screen`) and satisfies `ClickPlayerPortraitTask`; zone 9 presses it while the task
  runs. The top-bar portraits are no `PlayerButton`/`PlayerPortraitUI` the mod could click.
- The forest trade (discard a card for a die) is the gamepad's Context button (X key); the birdfeeder
  reroll is `Buttons/ReloadBirdfeederButton`, now an item of zone 4.
- Starting a game or chapter passes through the play menu and player setup; `GameStartPatch`
  (prefix on `GameLoader.InvokeStartGame`) silences them until the board or a bubble shows.
  `GameLoader.IsStartingGame` is not usable for this (true while the tutorial menu loads).
- The virtual controller (startup log "[Gamepad] virtual controller ... bindings") maps
  HideInterface to LeftStickButton and ShowTooltips to RightStickButton; the mod binds them to H
  and I. All trades (forest card for a die, grassland food for an egg, wetland egg for a card) are
  the Context button (X).
- All 14 chapters of the base game were played through with the keyboard (2026-11-09). Handled
  task types now also include ClickHideInterface, DiscardEggToDrawCard, ChooseBonusCard,
  tooltips, overview, goals; the food and card hints depend on the decision under the bubble
  (birdfeeder or supply; tray, hand or board). One step was skipped without being noticed, see "The
  tooltip step of tutorial chapter 10".
- The tray zone shows only cards that still have a view in the tray: cards taken this turn stay in
  `BirdsDeckState.Visible` until the turn ends.
- The payment proposal can be plain pictures in `CostPaymentState/Background/FoodPanel`; the food
  sprite names are `food_seed`, `food_fruit`, ... and `food_inverebrate` (sic). Eggs picked for a
  bird's place are counted in `EggsPaymentStateController.ChooseEggsPanel.payment`.
- Untested: the expansion tutorials (Europe, Oceania, Asia, Duet). For the steps there without a key
  hint, see "All tutorial steps" below.
- With the computer-use test harness the first key of a batch is sometimes lost (the window is
  re-activated); a Shift tap first avoids it. Not seen with a real keyboard so far.

### Start screen and news

- The game is in mouse mode until the first key press, so the focus guard did not move the
  selection into the news window that opens at start; arrows then moved through the main menu
  behind it. Menus and popups now get their selection in either mode (decisions still only in
  gamepad mode).
- `NewsCenter_Screen`: entries are `NewsDataButton` (`_titleText`, `_dateText`,
  `_unreadNewsIndicator`, `_pinnedNewsIndicator`); Enter shows the news in `_newsDisplayPanel`
  (`_headerText`, `_contentText`), which `NewsDescriber` reads when it changes.

### Known gaps

- Most bird powers with their own decisions are still untested; seen so far: copy a white power
  (requirement note), roll dice and cache, discard food to tuck cards, tuck cards from the deck,
  gain food from the supply (yes/no), skip power.
- Untested: Automa games, Duet mode, the colour, portrait and background popups, the online menus,
  bonus card scoring details at game end, tie breaks.
- Sometimes the first Enter in a decision is ignored right after the camera moved (e.g. drawing
  right after Page Down). Pressing again works.

### Design decision

- Input goes through the virtual QAATT gamepad, and the game's keyboard map is disabled; see the
  Phase 1 notes above. The rejected alternative was rebinding Rewired's keyboard map, which would
  leave the game in mouse/keyboard mode.
- The key layout is in `Input/KeyboardBridge.cs` and in the README. Gameplay keys (habitats, cards,
  players) are provisional until Phase 2.

### Bird facts and sounds (2026-11-09)

- `BirdData` has `LatinName` and the continent flags (`NorthAmerica`, `SouthAmerica`, `Europe`,
  `Africa`, `Asia`, `Australia`, encrypted bools). The trivia text is a localization term
  `BirdCards/Fluffs/<id>` next to the name term `BirdCards/Names/<id>`
  (`TextLocalizationHelper.GetBirdCardNameTerm`); `BirdCardView.BirdTrivia` is its `Localize`.
  The game calls the trivia "fluffs" (GamepadController.ToggleFluffs shows them on the cards).
- `BirdAudioManager.I.PlayMain(BirdName)` plays a bird's call and returns a length (2 s in all tests).
  `BirdCardView.PlayVoiceOver()` plays the spoken trivia (it loads the voice-overs on demand);
  `BirdAudioManager.PlayVoiceOver(id, forcePlay, isRetry)` is the fallback without a card view.
  Whether the sounds are audible was not checked by the mod's tests.
- The bird atlas in the main menu (`AtlasGamepadScreen`, `BirdAtlasManager`) has song and
  voice-over buttons (`BirdSongButton`, `BirdVOButton`); it is not made accessible yet.
- With all expansions (521 bird cards) a game against the AI started and played: start selection,
  nectar in the supply and payments, opponent summaries with nectar.

### Hand cards for tasks, habitat rewards (2026-11-09, evening)

- Discarding or tucking a card from the hand (`DiscardBirds_Decision`, a `BaseSelectBird_Decision`):
  the hand is in card preview, but `PlayerHandUI.InputMode` stays `Mouse` and nothing is selected,
  so `PlayerHandUI.NextCard()` does nothing. The decision's own `NextCard()` (what the gamepad's
  NextCard button calls) selects the first card at once; zone 7 steps with it.
- The tutorial's `ChooseBirdCardTask` blocks the confirm button with a warning popup
  (`ChooseBaldEaglePopup`, "Please choose the Bald Eagle") until the right card is chosen.
- What a habitat's action gives: `PlayerMatsDatabase.Instance.GetTrackAbility(gameState, player,
  habitat)` for now, `GetTrackAbility(matType, habitat, level)` for any level (`GetLevel(player,
  habitat)`, mats `Base` and `OE`). `TrackAbilityData` has `AmountToGain`, `CanDiscard{Food,
  Nectar,Egg,Card}ToGainMore`, `MaxExchangesCount` and `CanDiscardFoodToReRoll`.
- The eggs a bird costs in a place: `Rulebook.EggsRequiredToPlayABird(slotIndex, birdData,
  eggsDiscount)`; `Rules.Track` has `GetSlotsCount()`, `HasEmptySlotsLeft()` and
  `MAX_SLOTS_COUNT`.
- The tutorial menu (`TutorialGamepadScreen`) has a tab per course (`TutorialCourse`: BaseGame,
  European, Oceania, Asia, Duet; the tab buttons read "Hauptspiel", "Europa", "Ozeanien", "Asien",
  "Asien: Duell"). Its `PreviewPlayerLeft/Right` (the gamepad's shoulder buttons) switch them, wrap
  around and select the course's first chapter. The chapters (`TutorialMenuButtonDynamic`, objects
  `TutorialMenuSlot(Clone)`) form a grid of 4 columns under `<Course>Course/RectMask/Content`.
  `TabsManager.visibleTabToggles` holds the tab buttons (`TabToggle.ControlledTab`).
- The bird atlas (`AtlasGamepadScreen`, main menu "Vögel") is a wall of 521 cards in rows of 5
  (`BirdAtlasManager`). Its arrow navigation moves `AtlasBirdIndex` (Left/Right bird by bird across
  the rows, Up/Down by 5) and sets `SelectedBirdID` and `_isUnlockedBird`; it has no UI selection, so
  the main menu's selection stays behind it and moves with the arrows. `SelectedBirdID` is 0 at
  first and keeps the old bird after sorting or filtering until the frame moves; the bird at a
  place is `allBirdsSort[index].BirdName`, or `filterdBirds[index]` while filters are on
  (`_activeFilters`, `_unlockedBirdsFilter`). Locked birds have a face-down card in
  `_disabledCardsDict` (by bird id). `CardSelected` is true while a bird is opened (Enter);
  `BirdInfo.PlayBirdSong()`/`PlayBirdVO()` play its sounds (BirdAudioManager.PlayMain has no call
  loaded on the wall). The filters (`AtlasFiltersGamepadScreen`, X) are ordinary toggles under
  `AtlasModule/SortCanvas/FilterToggles/<row>`; the sort toggles named `VP` sort by points
  (`_currentSortType`), the game's initial check mark can sit on another one.

### Food trades and bird questions (2026-11-16)

- `TradeFoodFromSupply_Decision` (the Green Heron's "trade 1 food for any other type") has two
  `FoodTogglePanel`s, `Give` (object `FoodPanelGive`, toggles `Give<Food>Toggle`) and `Receive`
  (`FoodPanelReceive`, `Take<Food>Toggle`). The toggles only show an icon; each panel's header text
  ("Geben", "Erhalten") sits in a child named `...Header...`. `FoodTogglePanel` has one `Toggle` and
  one amount text per food (`Seed`/`SeedText` ..., plus `CachedSeed184/185` for seed cached on those
  birds) and `GetSelectedFoodType()`. Space confirms (`CheckIfRequirementsAreFulfilled`,
  `CommitChanges`), Back shows `ShowSkipWarning`. `CacheFoodOnBirds_Decision._foodTogglesPanel` is
  another `FoodTogglePanel`. Not seen in a live game yet (a player's log, 2026-11-16).
- `BirdData.IsFlightless`: these birds print an asterisk (`FontSpriteAtlasAddOn` sprite `asterisk`)
  as wingspan, which counts as any wingspan ("gilt als Joker", Oceania tutorial chapter 3).
- `Rules.Player.P_BirdCards` is a `List<ObscuredInt>` of the bird ids in the hand.

### Copying a neighbour's power (2026-12-01)

- `CopyBrownPowerFromOtherPlayerHabitat_Decision` (Tui, Graurücken-Leierschwanz; a player's report
  of 2026-11-30, reproduced in the Oceania tutorial, chapter 3) shows the copyable birds of the
  neighbour's habitat as a `CardChoice` (`birdCardChoice`; against the Automa the tray's birds).
  Enter (A) on a card sets `chosenBirdCardView` and lifts the card, nothing else; Space (Y) then
  copies, and without a choice Space opens `SkipPower_Popup`. `otherPlayerBirdsAvailable` lists
  the copyable birds (the tutorial: only `Wedge_tailed_Eagle_350`); `neighborPlayerType` is
  `PreviousPlayer` or `NextPlayer`. The flags `isBirdCopyingInProgress`, `powerCopied` and
  `changesCommited` are set while and after copying.

### Choosing cards from the hand (2026-12-06)

- A player's report: discarding at the end of a turn (`DiscardBirds_Decision`, after a Ruddy
  Duck's "draw 2, discard 1 at the end of your turn") said nothing when Enter chose a card. Enter on
  a hand card moves it out of `PlayerHandUI.cards` into the decision's `CardChoice` above the hand
  (the game's selection moves to its `GamepadCardSlot`); Space confirms. The game shows the cards
  left only as icons (`BirdsLeftToChoose`, the text "Übrige Karten:").
- Where the choice is kept: `BaseSelectBird_Decision` (`DiscardBirds_Decision`, Automarazzi's
  `SelectBirdToGiveToAPlayer_Decision`) `_cardsSelected` of `_amountToChoose`;
  `TuckCardsFromHand_Decision` `cardsDiscarded` (bird card views) or `cardsFromHandToTuck` (ids) of
  `amountToChoose` (`_showCanStillTuckCardsWarning`, "up to", exists only since game 1.8.1184; the
  reference assemblies in `lib/interop` are from 1.8.1180, so the mod does not use it);
  `BaseTuckCardsBehindBirds_Decision`
  (flocks: `TuckCardsBehindBirdsInHabitat_Decision`) in `state` `ChooseCardsToTuck` its
  `ChooseCardsToTuckPanel.discardedBirdCardViews` of `maxNumberOfCards`, then `ChooseBirdsToTuckCardsBehind`
  (`ChooseBirdsToTuckCardsBehind_Panel._selectedBirds` of `_amount`). Pressing Next there with fewer
  cards than possible brings the warning "Du kannst noch immer Karten unter Vögel schieben".

### Drawing after tucking from the hand (2026-12-07)

- A player's report: after the Snow Bunting's `TuckACardFromHandToDrawACard_Decision` (a
  `TuckCardsFromHand_Decision`; choosing the card commits it and calls `DrawCard()`), the
  `DrawBirds_Decision` it opens did not draw on Enter until Space brought the skip question and "do
  not skip" was chosen. Earlier in the same log the arrows in that `DrawBirds_Decision` went through
  the hand's cards: the hand the tuck decision opened stays in card preview over the draw and takes
  the input. The mod now closes it with the card preview button (`HandZone.CloseLeftoverHand`,
  `HandFreeTasks`) and logs the hand's state when a `DrawBirds_Decision` opens
  ("[Zone] hand over DrawBirds_Decision: ..."), not yet seen in a live game.
- The card slots (`CardSlotSelectables`) are shared: the slot left selected by the tuck decision
  shows the deck in the draw decision, so the focus announcer's "new card under the selection"
  read the deck before the draw was ready and cut off its announcement.

### Choosing a habitat for a power (2026-12-10)

- A player's report: the Black Redstart's round-end power ("choose a habitat with no eggs, lay 1
  egg on each bird in that habitat") opens `ChooseHabitatWithNoEggsAndLayEggOnEachBird_Decision`.
  Its habitat toggles (objects `ChooseHabitat/Toggle_Forest` and `Toggle_Wetland` in the log;
  fields `ToggleForest`, `ToggleGrassland`, `ToggleWetland`) have no text, so the focus took the
  decision's instruction above them. Only the habitats without eggs were interactable; Enter on one
  selected it and committed the decision at once.
- `MoveBirdToOtherHabitat_Decision` (the same toggle fields, `_bird`, `_fromHabitat`) and
  `MoveBirdToOtherPlayerHabitatDrawCards_Decision` (`_chooseForestToggle` and so on, `_targetPlayer`,
  `_sendToAutomaToggle` in Automa games) choose a habitat with toggles too. `HabitatToggleDescriber`
  names the toggles of all three by their habitat; the two move decisions are not in any log yet.

### Duet mode (2026-12-13)

- A player's report from a duet game against the Automa. Playing a bird opens
  `PlaceTokenOnDuetMap_Decision` and the goal board over it (stack
  `[PlaceTokenOnDuetMap_Decision, GoalAndNectarMat_Screen]`). The board shows `DuetFlow` instead
  of `StandardFlow`: `DuetFlow/Map/Row1` to `RowN` hold the spaces (`slot17`), and
  `DuetFlow/Goal_Panel/ResetSpaceLargestGroupContainer` holds the reset space
  (`ResetSpace/SpareTokensButton`) and "Markiere deine Gruppe" (`LargestGroupOfTokens`).
- The spaces are `DuetSlot_UI` (`Id`, `_button`) in `DuetMap_Screen._slots`
  (`GoalAndNectarMat_Screen.DuetMapScreen`); the reset space is
  `DuetMap_Screen._spareTokensButton._rerollTokenButton`. The game's own navigation only reaches the
  spaces a token can go on, and PreviewPlayerLeft/Right (Left/Right on the goal board) only switch
  between the map and the goal panel (`DuetGoalsFlowController.SwitchFocus`). So the player could
  only place on the space the game selected. Enter on a space places the token at once.
- The rules model: `GameState.IsDuet`, `GameState.DuetMapState` with `Slots` (`DuetSlot`: `Id`,
  `P_PlayerId`, `Neighbours`, `Data`) and `RerollSlots` (`RerollSlot.P_TokensCounter`, the tokens
  on the reset space; `GetRerollSlotForPlayer`). `DuetSlotData` has `Habitat`, `SlotType`
  (Nest, Food, Wingspan, Beak) with `NestType`, `FoodType`, `WingspanType`, `BeakDirection`, and
  `BonusType` (None, Egg, Food, Card). The decision has `_numberOfTokens`, `PlacedTokensCount`,
  `_availableSlots`, `_chosenSlots` (some birds place 2 tokens, `UI/BirdPower/Duet2Tokens`).
- The map's rows come from the UI (the `RowN` parents ordered by height, spaces by x). The round
  goals `Tokens_in_any_one_horizontal_row_38` and `Horizontal_rows_with_al_least_one_token_39`
  have a `SlotsInRow` property; that the UI rows match the goals' rows is not checked yet.
- The edge goals (`Tokens_on_edge_of_map_41`, `Tokens_not_on_edge_of_map_40`) have a
  `MaxNeighbourCount`; the mod counts a space as on the edge when it has fewer neighbours than the
  spaces with the most. The pairs goal (`Tokens_on_pairs_of_matching_symbols_44`) has
  `CheckIfSlotsMatch(slot1, slot2)`, which the mod uses for the neighbours of a space.
- At a round's end the board opens on its own (stack `[GoalAndNectarMat_Screen]`, after
  `OnRoundFinished`); `GameState.P_RoundsCounter` is then the finished round.
- The game's German term is "Duellmarker" (`UI/Endgame/DuetTokens`); the reset space is the
  „Auffrischen“-Feld (`UI/Duet/TokensOnResetSpace/Header`).
- Placing (seen 2026-12-13 in a duet game against an AI): Enter (A) on a space calls `OnSlotClick`,
  which toggles the space in `_chosenSlots`; `PlacedTokensCount` counts the chosen ones, and the
  model's slot shows the token (`P_PlayerId`) at once and drops it when the choice is taken back.
  The decision ends through the Next button (`SetNextButton`, `OnFinish`), most likely with Space
  (the board's own `GamepadAccept`; the log does not show keys). With fewer tokens than allowed the
  game asks to skip (`ShowSkipWarning`, `SkipPower_Popup`: "Du kannst noch einen Duellmarker
  platzieren ..."); "Nicht überspringen" brought the map back with the choice cleared. With a space
  chosen, the reset space stopped being interactable.
- Tested in that game: moving over the map, the space texts, the edge, the reset space and placing
  a token. Not tested yet: what Enter says after choosing, the round end, two-token birds and the
  opponent's tokens.

### The mouse pointer over the hand (2026-12-22)

- A player's report from tutorial chapter 3 (mod 0.4.0, game 1.8.1187): Enter did nothing on a die in
  the birdfeeder. In the log the selection went back to a hand card (`PlayerHand/Bald_Eagle_145`)
  after every die the zone selected and after every closed hint. Gamepad mode stayed on.
- The cause: `PlayerHandDragSelection.Update` casts a ray through `PointerInput.Position` (on a PC
  `Input.mousePosition`) in every frame, whichever controller is in use. While no hand card is
  selected and no popup is on top, it selects the card under the pointer, and
  `PlayerHandUI.OnBirdSelected` makes that card the EventSystem's selection. A popup, or the pointer
  leaving the hand, calls `Deselect`; after that the next frame selects the card anew.
- Reproduced with the released hand code. It depends on where the pointer rests. On the middle of a
  card, the lifted card stays under the pointer: the selection is taken once, when a decision opens or
  a popup closes, and Enter works again after the next arrow key. At the bottom edge the pointer is
  on the resting card but below the lifted one, so the card rises and falls without end and takes the
  selection after every step. That gave the player's log line by line.
- `Decision.Submit` passes Enter to the hand card only while the hand is open (card preview). So
  choosing an action still worked for the player, but dice and everything else that needs the
  selection got no Enter.
- The game's own "gamepad or mouse" is no use as a condition. Its mouse map knows only the left and
  right button and the wheel, not movement; and after a click or a turn of the wheel it stays in mouse
  mode, because digits and the arrows in a zone are handled by the mod and send nothing to the game.
- `Input/MouseUse.cs` therefore decides itself: the mouse is in use from a click, a turn of the wheel
  or a move of more than 10 pixels within a second until the next key press. It asks for the keys one
  by one, as `Input.anyKeyDown` is true in every frame of this game (Unity 6000.3.10f1) without any
  key down; `GetKeyDown` and `anyKey` are fine.
- `Patches/HandHoverPatch.cs` skips the hand's `Update` while the mouse is not in use. When a key ends
  the use of the mouse, the lifted card is lowered and loses the selection: an open zone selects its
  item again (`ZoneNavigator.SelectAgain`), else the guard selects the screen's default. Without the
  former, the default came silently, and Enter would have taken the first die instead of the one read
  last. An open hand keeps its card. A card the mouse lifts is announced in an open zone as well.
- The mod logs `[Hand] the mouse pointer rests over the hand ...` once per game start.
- Tested in the game with the pointer at the bottom edge: the reported steps in chapter 3; the wheel
  or a move of the mouse at the birdfeeder, followed by zone keys, by arrows without a zone and by
  Enter alone; the open hand in chapter 4; trading a card for food in chapter 5. Not tested: playing
  with the mouse (clicking and dragging cards).
- In mouse mode the game writes "ActionElementMap in glyph is null" with a stack trace each time a
  hand card is selected: the virtual controller has no button pictures. Harmless.
- Reading session logs: the last 18 lines are `NullReferenceException` in sessions without problems,
  too; they come when the game closes.

### Speech under Wine (2026-12-22)

- The same report came from Wine 11.0. The mod had found "NVDA", but Prism 0.18.3 returned "Internal
  backend error (9)" for every message, although the player could follow them.
- `prism_backend_output` of the NVDA backend is `speak` (`cancelSpeech` when interrupting, then
  `speakText`) followed by `braille` (`brailleMessage`); each failure gives the same error 9.
  Messages that do not interrupt failed as well, so it is not `cancelSpeech`. As the speech arrived,
  `brailleMessage` was the likely one. Confirmed by the same player's next log (0.4.1, 2026-12-27):
  one `Prism braille output failed: Internal backend error (9)`, no error for speech.
- `ScreenReader.Say` now calls `prism_backend_speak` and `prism_backend_braille` on its own, and logs
  `Prism speech output failed` or `Prism braille output failed` once until it works again. In 0.18.3
  `output` does the same two calls for NVDA, JAWS, ZDSR, System Access and Window-Eyes, and only
  `speak` for backends without braille (their `braille` returns "not implemented", 3). PC-Talker asks
  for a braille display first; there the error is logged once.
- Prism 0.18.3 and 0.18.4 cannot find NVDA under an unmodified Wine: they need `RpcMgmtInqIfIds`,
  which is a stub there (Wine 11.0 and master). So the player's Wine or `prism.dll` must have been
  changed. An update of the mod replaces a changed `prism.dll`.
- The mod therefore moved to Prism 1.0.0-rc1 (2026-12-19), which falls back to `testIfRunning`. It
  makes the same `brailleMessage` call, so the player's error 9 may stay. With 0.18.3,
  `prism_backend_get_features` could also take the game down (OneCore under Wine, Prism issue 200).
- Other changes since 0.18.3 that matter here: a lost NVDA gives "backend not available" instead of
  error 9; JAWS gets the first 238 characters of a long text in braille (it drops script calls over
  255 characters); SAPI and OneCore play their audio in a new way; Dolphin is new; UIA (Narrator) has
  to be asked for by name, but OneCore came before it in 0.18.3 as well.
- Tested as a 32-bit DLL outside the game (2026-12-22): NVDA takes speech and braille, with and
  without interrupting; OneCore and SAPI speak; without a screen reader (own desktop, so that NVDA is
  out of reach) `create_best` picks OneCore, as 0.18.3 did.
- Tested in the game with NVDA (2026-12-22): about 380 messages without an error for speech or
  braille. Not tested: JAWS and Wine.
- Prism's documentation says that its NVDA connection does not come back after NVDA restarts, and that
  the backend should be created again then. The code for this is the same as in 0.18.3; the mod does
  not do that. Still to be tried: restarting NVDA while the game runs.

### The tooltip step of tutorial chapter 10 (2026-12-27)

- Report (0.4.1): stuck on the goal board at the end of round 1; "Enter closes" did nothing. The step
  is `ClickOnTooltipsOrMouseOverTooltipTask` ("Base_Ch10/End of round Tooltips"). Its last hint asks
  to hover the mouse over a goal tile. All of the following is read from the game's code and data.
- The step is done when `UIGod.I.MouseOverTooltips` is raised, which only
  `ShowTooltipOnPointerOver.HideTooltips` does (a tooltip shown at the visible mouse pointer goes
  away again), or when the tooltips are switched off (`TooltipsButtonClicked` with false, as `_open`
  is false in the data). So I twice also gets past it; the first I does nothing for the step.
- Until then the board cannot be closed: `GoalAndNectarMat_Screen.Hide()` returns without a sound
  while, in a tutorial, `UIGod.I.AcceptButtonMenu` is blocked or `TutorialNeedsOpenedGoalsScreen` is
  set. Enter (`Submit`), Space (`GamepadAccept`), Escape (`GamepadBack`) and G (`ShowGoals`) all end
  there. While the board's round end animation runs (`flowCoroutine`), Enter skips it, and the other
  keys do nothing in a tutorial (except Space in the Oceania one). On the duet map Enter never
  closes; G does.
- The mod now raises `MouseOverTooltips` once F3 has read a description
  (`TutorialAnnouncer.DescriptionRead`). `GoalMatDescriber.IsHeldOpen` checks the two conditions: the
  board's key hint ("Enter closes") is left out then, and a closing key repeats the step's keys.
- The board's lines are the mod's own, so the EventSystem's selection on the board is a control behind
  it. F3 therefore asks `ZoneNavigator.CurrentExplanation` and `GoalMatDescriber.Explanation` first.
- The run of 2026-11-09 went from `WaitForEndRoundGoalsTask` straight to `ConfirmTask`; the mouse
  pointer probably lay on a goal tile. For a test, keep the pointer off the goal tiles.
- Tested in the game on 2026-12-28, three runs to the end of the chapter: while the step waits, Enter,
  Space, Escape and G only repeat the keys; F3 on any line completes it; the board then closes with
  Enter or Space. I twice works too: the first I shows all tooltips (nothing is said), the second
  hides them and completes the step.
- F3 before that read the wrong thing during a game: the EventSystem often still holds a button of
  the closed start menu (`PlayerTypeButton`, inactive in the hierarchy), and its tooltip was read. F3
  now skips a hidden selection, and in an open zone everything but the zone's own item. A bird card
  has no tooltip of its own, so F3 says "No description" there.

### All tutorial steps (2026-12-27)

- The chapters are prefabs (`Base_Ch1` to `Duet_Ch6`) in `shareddependencies_assets_all_*.bundle`, not
  in the `scenes_scenes_tutorial*` bundles, which hold only the interface. The bundle has type trees;
  the class of each step comes from the `*_monoscripts_*` bundle. 781 steps in 37 chapters.
- Only the step above needs the mouse. No chapter uses `ClickTooltipsTask` or `MouseOverTooltipTask`.
- In the base game every step that waits for the player has a key hint in `TaskKeys`.
- Steps of the expansions that wait for the player without a key hint (the hints of the decision or of
  the duet map still apply; none of these was played):
  - Asia: `CasinoRollTask` (chapter 1), `CasinoRollForBonusCardTask` (2), `ChooseHabitatToMoveToTask`
    (4), `ChooseAnyBirdCardButTask` (5), `ChooseContiguousGroupTask` (7)
  - Duet: `ChooseSlotsToPlaceDuetTokenTask` (2 to 6), `ClickChangePaymentButtonTask` (2),
    `UseSpareTokenActionTask` (4)
  - Europe: `YesNoDecisionTask` (3), `ClickChangePaymentButtonTask` and `ChooseAnyBirdCardButTask` (5)
  - Oceania: `RerollBirdfeederAsMatActionTask` (3), `ChooseAnyBirdCardButTask` and
    `ResetTrayAsMatActionTask` (4)

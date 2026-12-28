# Changelog

All notable changes to Wingspan Access are listed here. New entries go under "Unreleased"; the
release workflow turns that section into the next version and uses it as the release notes.

## [Unreleased]

## [0.4.2] - 2026-12-28

### Fixed

- Tutorial chapter 10 no longer gets stuck on the goal board at the end of round 1. The tutorial
  waits there until you have looked up what a goal means, and until then the game ignores every key
  that would close the board. The keys the mod named for this were wrong, and so was its hint that
  Enter closes the board. Now Up and Down choose a goal, F3 reads what it means, and the tutorial
  goes on. Pressing Enter, Space, Escape or G too early repeats this hint.
- F3 on the goal board now reads what the goal of the current line means, and in the round goals (0)
  what the selected goal means. Before, it read a control behind the board, such as the food trade.
- During a game F3 no longer reads the help of a button in the closed menu (about choosing the kind
  of player). In a zone it describes only the item you are on, and right after you open a zone it
  asks you to choose with the arrow keys first.
- Tutorial: when a step wants the goal board closed, the hint says "Press G to close the goal board"
  instead of "Press G for the goal board".

## [0.4.1] - 2026-12-22

### Fixed

- Enter did nothing on a die in the birdfeeder (reported from tutorial chapter 3) while the mouse
  pointer lay over your hand at the bottom of the screen. The game selects the hand card under the
  pointer again and again, even when the mouse does not move, and so took the selection from the die
  you had just moved to. This could also hit other choices, such as face-up birds or birds on your
  board. The hand now ignores the pointer while you use the keyboard; moving the mouse brings the
  game's mouse control back.
- With a zone open, a bump of the mouse could select another hand card without a word, and Enter then
  acted on that card. The card is now read out. In the hand, the arrow keys go on from there; in any
  other zone, your next key press goes back to the item you were on.

### Changed

- Speech and braille now go to the screen reader separately, so an error in one of them no longer
  stops the other. The log names the one that failed, once instead of after every message.
- Prism, the library behind speech and braille, is now version 1.0.0-rc1. It should find NVDA under
  Wine and Proton as well; the old version never did without changes to Wine or `prism.dll`. With
  JAWS, the beginning of a long text should appear on the braille display; before, JAWS dropped
  such texts.

## [0.4.0] - 2026-12-13

### Added

- Duet mode (Asia expansion) is now supported. Together with the duet map from 0.3.3, a duet game
  can be played with the keyboard: explore the map, choose and confirm the spaces for your duet
  tokens, hear where the other player or the Automa put theirs, and read the duet round goals with
  0. See "Duet mode" in the README.

### Fixed

- Duet map: Enter only chooses a space for your duet token (pressing it again takes the choice
  back), and Space confirms. The hint said that Enter placed the token, and "Your duet token: ..."
  was said as soon as a space was chosen, so the token seemed placed while the game still waited.
  After Enter the mod now says "row 2, space 3 chosen. Space confirms." or that the choice was
  taken back, the hint names Space, and "Your duet token" follows once you confirm. Enter on
  another space while all tokens are chosen says how to change the choice.

## [0.3.3] - 2026-12-13

### Added

- Duet mode (Asia expansion): the duet map on the goal board can now be explored. Its spaces were
  read as "slot17, button", and the arrow keys only switched between the map and the goals beside
  it, so a token could only go on the space the game had picked. Now the arrow keys move over the
  whole map: Left and Right along a row, Up and Down to the nearest space in the row above or below,
  Home and End to the ends of a row; the reset space lies above the first row. Each space says its
  habitat, bird trait and bonus ("Grassland, cavity nest, egg bonus"), whose token is on it or
  whether your token can go there, how many of your tokens are next to it and its row and place.
  When a round goal counts the map's edge or pairs of matching spaces, the spaces say that, too.
  Tab jumps to the next space your token can go on, or to your next token when you only look at the
  map. Enter places the token; on a space it cannot go on, the mod says so and keeps Enter from the
  game. When the map opens, it says how many tokens to place, how many spaces are available and
  each player's tokens with their largest group; at the end of a round it adds the finished round's
  goal with everyone's points. The mod also says where your token went and where the other player
  or the Automa put theirs. In German the mod now calls the tokens "Duellmarker", like the game.

### Fixed

- Choosing a habitat for a power read every habitat as the power's instruction: for the Black
  Redstart's round-end power ("choose a habitat with no eggs, lay 1 egg on each bird in that
  habitat") each habitat said "Choose a habitat with no eggs ..., not selected". Each habitat now
  says its name and the eggs it would get, with the birds they go on ("Forest, 2 eggs: Azure Tit,
  Black Redstart"), and the screen explains its keys. Moving a bird to another habitat, on your
  board or a neighbour's, names the habitats as well, with the birds already there.

## [0.3.2] - 2026-12-07

### Fixed

- Choosing cards from your hand for a task (discarding at the end of a turn or for the forest's
  trade, tucking cards under a bird or the birds of a flock) was silent: the chosen card just left
  the hand. The mod now says how many cards to choose, which card was chosen or put back
  ("Brown Shrike chosen. All cards chosen, Space confirms."), and the zone's name in zone 7 lists
  the chosen cards; in the row of chosen cards each one reads "selected". The hints say that Space
  confirms.
- Drawing a card right after tucking one from your hand (the Snow Bunting's draw at the end of a
  turn, "tuck a card, then draw one"): the hand stayed open over the deck and took Enter, so the
  deck could not be drawn until the skip question was answered. The mod now closes the hand there
  at once, and the deck's announcement no longer cuts off "Draw bird cards".

## [0.3.1] - 2026-12-01

### Fixed

- Copying the brown power of a neighbour's bird (Tui, lyrebirds) gave no sign that Enter had
  chosen the bird, so Space seemed to offer only skipping. Enter now says "Common Chaffinch chosen.
  Space copies its power.", the screen explains its keys, and a bird whose power cannot be copied
  says so.

## [0.3.0] - 2026-11-24

### Added

- With your hand open to play a bird, 1, 2 and 3 first only turn the view to that habitat and say
  what the selected bird costs there in eggs and what it unlocks, and whether the bird cannot live
  there. The cursor stays on the card, so "7, choose the bird, 2, Enter" plays it in the grassland.
  Pressing the same key again moves into the habitat as before; after choosing another bird, the
  key first turns the view again for that bird.
- Bird questions: single keys answer one question about the bird under the zone cursor or the
  selected card, also in the bird atlas and while you pay for a bird. L: its habitats, and where it
  lives on a board ("lives in your wetland, place 1") or where you can play it from your hand;
  F: its food cost; E: its eggs (on a board with its limit, cached food and tucked cards); N: its
  nest; P: its power with its colour; W: its wingspan; B: the direction of its beak. F1 lists them.
- Up and Down read a bird on your board line by line where the game offers the birds of one habitat,
  like activating round-end powers; while laying eggs they still move between the habitats.
- Report a problem: F4 twice in the game opens a window beside it, which keeps running (also the
  installer's *Report a problem* button and the Start menu entry *Wingspan Access - Report a
  problem*). Describe what happened, add an e-mail address for questions if you like, and choose
  the logs to attach: BepInEx's log of the current session, the mod's logs of the sessions before,
  Unity's logs, the installer's log and, only when you check them, the game's crash dumps. Your
  Windows user name, computer name and Steam ID are replaced in the logs, and the report goes by
  e-mail to the developer through the form service Static Forms. The mod now keeps its logs of the
  last three game sessions in `BepInEx\plugins\WingspanAccess\logs`, so a crashed session's log
  is still there after the game was started again.

### Fixed

- Trading food with a power such as the Green Heron's ("trade 1 food for any other type") could
  not be done: every food toggle said only "Receive, Give". Each now says its side and its food
  ("Give: rodent, 2 available, not selected"), the screen is called "Trade food", and it says how
  to finish: Enter on one food to give and one to receive, Space trades, Escape skips the power.
  The food toggles of other tasks, like caching food on birds, are named the same way.
- Birds whose food you cannot pay were "playable in" their habitats; they now say "not playable
  now, not enough food", and the first press of 1 to 3 in the hand says they cannot be played there.
- Flightless birds read "wingspan: flightless, counts as any" instead of "[asterisk]".
- While drawing birds with the Oceania player mat, Up and Down read the tray cards line by line
  again: the mat's trade options above the tray took the keys and were read as "frame". They are
  now called "trade options, also with X", and the hint says that X uses your wetland's trade.
- The Automa's hoard tokens are read by name ("I gained 2 hoard tokens") instead of
  "[automa_hoard]".

## [0.2.3] - 2026-11-10

### Added

- Birds say the direction of their beak ("beak pointing left") and the colour of their power
  ("power: brown" for "when activated", white, pink, teal, yellow, or "no power"), which round goals
  and bonus cards count but the card only shows in pictures.
- Round goals about bird traits (beak, power colour, points, nests with eggs, no eggs, tucked
  cards) say in zone 0 which of your birds count ("Counting for you: Atlantic Puffin"), for the
  current round and the ones still to come.
- The starting choice is one row: Left and Right go through the dealt cards, then the food (the
  game puts them in two rows), then the switch to the bonus cards; Home and End jump to the first
  and the last, and Up and Down read the selected card line by line. Every item is read alike, with
  its place in the whole row: a card in short (name, points, habitats and food cost), the food by
  name, both with "selected" when taken ("Seed, selected, 10 of 11"), and Enter says "selected" or
  "not selected". The switches between birds with food and the bonus cards are buttons, and the
  choice tells its keys when it opens.

### Fixed

- Up and Down in zone 0 no longer also read the goal board when it is open.
- Settings with previous and next buttons (language, voice-over) read their current value when
  you move to a button ("Language, English, previous, button"), not only after switching.

## [0.2.2] - 2026-11-10

### Added

- Games against the Automa: the Automa keeps its birds face up and face down instead of in habitats,
  so zone 9 now gives its face-up and face-down birds and its eggs ("Automa: 2 face-up birds,
  3 face-down birds, 4 eggs"); Up and Down name its face-up birds with their points, and Enter on it
  explains that it has no board. After its turn the summary says what it did ("Automa: 1 egg
  laid", "takes Blue Jay face up", "1 more face-down bird"). It is called "Automa" instead of its
  colour, and its turn screen is named and says that Enter continues.

### Fixed

- A habitat's yield in the wetland says that the tray is refilled, not the birdfeeder rerolled.
- Decorative wingspan icons on bonus cards are no longer read as "2 [wingspan_]".

## [0.2.1] - 2026-11-10

### Fixed

- Powers that play another bird ("Play a second bird in your wetland", "Play another bird") no
  longer trap you: zone 7 selects the bird in your hand there, and Enter plays it. Before, Enter
  only said "not selectable here", and Escape took back the bird played before, so the same power
  came up again. The task now says its keys, and that Escape takes back the previous bird.

## [0.2.0] - 2026-11-09

### Added

- Zones 1 to 3 end with the habitat's next free place: what a bird costs there in eggs and what the
  habitat's action gives once it is there ("Next place 3 of 5: costs 1 egg, then 2 food"). Up and
  Down read what the action gives now and after the next bird, and the egg cost of every place.
  While you choose an action, 1 to 3 also say what the action gives now ("Forest: gain food, gives
  1 food, trade 1 card for 1 more food"); while you choose the habitat for a bird, what the bird
  costs there and what it unlocks ("Forest, place 3: costs 1 egg, unlocks: 2 food").
- The tutorial menu reaches the tutorials of the expansions: Left and Right switch between the base
  game and the expansions (the gamepad's shoulder buttons), Up and Down go through the chapters in
  order, and Home and End jump to the first and the last. The selection says which course it is on
  ("Europe, tab 2 of 5"), and the menu tells about the keys when it opens.
- The bird atlas ("Birds" in the main menu) is accessible: Left and Right go through the birds with
  their place ("Blue Jay, 2 of 521"; birds not unlocked yet are "face down"), Up and Down read the
  bird line by line (with Latin name, continents and trivia), Enter opens it, S and V play its call
  and spoken trivia. X opens sorting and filters: the icon buttons have names, the rows say what
  they filter ("Food: fruit, check box, off, 2 of 8"), and each change says how many birds are
  left. Arrow keys and Enter in the atlas no longer reach the main menu behind it.

### Fixed

- Zone 7 selects the card again when a task asks for a card from your hand (discarding a card for
  more food, tucking a card): Left and Right move the game's own selection there, and Enter marks
  the card. Before, the tutorial got stuck at "click the Bald Eagle card", because Enter only said
  "not selectable here".
- Enter on a tutorial bubble no longer says "selected": the repeated state of an option already
  chosen is only read when Enter reaches that option, not when it turns a bubble's page.
- While a tutorial bubble is open, moving the selection under it with the arrow keys (between the
  bonus cards to choose, say) reads the new selection at once instead of only after the bubble.

## [0.1.3] - 2026-11-09

### Added

- The game's notifications about your other online games are read ("It is your turn in an online
  game!", "1 minute left"), with the game's mode and players and where to find it. Opening the
  online menu says in how many games it is your turn.
- The goal board (G) is read line by line: it opens with its first line, Up and Down read one round
  (or one nectar habitat) and finally your points, Home and End jump to the first and last line.
- The final result is read line by line: it opens with the places, then Up and Down read each place
  and each category with everybody's points ("Birds: OvsXMGdgvD 31, you 37"), and the food left
  when it decides a tie. Home and End jump to the first and last line.

### Fixed

- The final result names every player correctly. Online both players can have the same color, and
  the other player was called "you" too; the players now come from the game's scores. The nectar
  standings on the goal board name players by their id the same way.
- Online, the other players' moves are announced: the mod now catches every speech bubble at a
  player's portrait ("I drew birds."), also those the game sets on the bubble directly, and it
  sums up their changes as soon as their moves arrive (before a power of yours that reacts to
  them), or else when your turn begins. It reports everything that changed since the player's
  last report, so a move is no longer lost when a round begins with the other player's turn.
  After loading an online game, the other players' state counts as the start.
- Bird powers that take a card from the tray (one with a certain nest, after refilling or
  resetting the tray) say which card is chosen ("Chosen: ... All cards chosen, Space confirms"),
  and chosen cards read "selected" like when drawing.
- The other players' hand size is read as it is now. Online it lagged a turn behind, so the summary
  of their moves left out cards they drew and said "drew a card" when they played a bird. The
  players zone (9), the status (8, also whose turn it is), the actions left and the tray had the
  same lag.
- A question over a task, like "Skip this power?" while drawing several birds, no longer closes
  the open zone: it pauses, and when the question is answered the zone goes on ("Back in zone 5"),
  so Up and Down read the cards again. The same goes for a choice the task opens, like nectar or
  seed for a die taken in zone 4: it is read right away and the arrows reach it, without leaving
  the zone with Escape first.
- Up and Down read the selected card line by line wherever the game's own selection is on a card in
  a single row (the tray while drawing, the hand), also without opening a zone.
- At the end of a round (and of the game) the birds still to activate are named correctly, also
  after the first one. Before, a bird whose condition was not met (one that counts double for a
  round goal it does not meet) was named as still to activate; such birds are now named as "cannot
  be activated". The task also tells that the game only offers the birds of the habitat on screen,
  and that 1 to 3 switch it.

## [0.1.2] - 2026-11-09

### Added

- Online invitations are announced when they arrive ("New invitation from ..."), also those still
  waiting when you log in.
- While the starting cards are chosen, 7 shows them in place of the empty hand: Left and Right
  choose a card, Up and Down read it line by line, Enter chooses it or puts it back.
- Online games announce what the other players did: the mod reads the speech bubbles the game
  shows at their portraits ("I played a bird: ... in the wetland") right away, and when your turn
  begins it sums up all their changes: birds played, eggs laid, food taken or spent, cards drawn.
- Drawing bird cards points to the tray zone (5), where Up and Down read a card line by line.

### Fixed

- "Your active games" in the online menu tells invitations (with the host), running games (whose
  turn, time left), finished and timed out games apart instead of calling all of them saved games.
- The short wait at the end of a round is called "Please wait" instead of its internal name.
- The hand (7) counts bird cards and bonus cards separately ("Hand: 2 bird cards, 1 bonus card").
- Birds on other players' boards (and other birds without a card on screen) include their power
  ("When activated: ..."), taken from the game's card texts.
- A bird tried in a habitat it does not fit in no longer stays chosen: the hand stayed open after
  the game's message, and every habitat action then tried to play that bird again. The mod now
  closes the hand with the card preview button ("Hand closed, no bird chosen any more"); leaving
  zone 7 closes it the same way.
- A selection left in the closed pause menu no longer takes Enter during the next task; Enter on a
  habitat takes its action again.
- The friend list ("Your friends", inviting friends to a custom game) can be used with the arrow
  keys: the game only lets one of its two parts take input and switches them with the shoulder
  buttons; the mod switches for you, Left and Right move between friends, Up goes to the search.
- In the starting choice, Up from the food row returns to the card you came from.
- Number keys on the open habitat overview say that it is open and O closes it.
- A bird on a board reads "0 of 4 eggs" once instead of a second "up to 4 eggs"; cards without
  a board read the nest and the egg limit in one line.
- If one of the mod's hooks into the game no longer fits after a game update, the others still work.
- The habitat overview (O) names each slot and what is in it ("Grassland 1, Carrion Crow, 2 of 2
  eggs", "the habitat's action", "empty") instead of reading the same bird for every slot. A task
  that starts under the open overview says so, and O closes it.
- Text fields can be left with the keyboard: Enter, Tab or Down Arrow end the input and move to
  the control below (the confirm button of the online name dialog), Up Arrow or Shift+Tab to the
  control above. Before, Enter opened the field again and only Escape, which does not save, worked.
- Buttons named by their icon no longer read all texts around them (the confirm button of the
  online profile read the whole profile).
- Enter in a zone no longer acts on the game's hidden selection when the item under the zone
  cursor cannot be chosen in the current task (a tray card while choosing the starting cards
  toggled a starting bird); the mod says "not selectable here" instead.
- Leaving a zone with Escape during a task also reads the game's selection, so you know where the
  arrow keys continue.
- The starting cards no longer begin with the players' speech bubbles ("Talk talk talk talking
  player").
- The nectar board names each player correctly in online games, where two players can have the
  same color (it said "you" twice).

## [0.1.1] - 2026-11-09

### Added

- Text fields (online name, invite a player) say each typed and deleted character.
- Online games: zone 8 tells the time left for the turn, and the mod warns when it runs low.
- Escape answers No in the game's yes/no questions (for example "join an online game?").

### Fixed

- Yes/no questions read their icon buttons as "Yes" and "No" instead of repeating the question;
  other buttons without text are named after what they do.
- The online menu tells the realtime and asynchronous "Standard game" apart by their headers.
- Tutorial hints and key hints are no longer cut off by the screen that opens after them.
- Icons are no longer read twice next to the same word in brackets (the nest types in chapter 2).
- The German name of the birdfeeder die icon fits the game's sentences ("jedes Futter").
- The pause menu no longer reads the opponents' speech bubbles before "Resume", and its
  positions no longer count the invisible background button.
- Options side by side are counted from left to right, as the arrow keys move: in the yes/no
  questions "No" is 1 of 2 and "Yes" 2 of 2.
- Enter on an option that is already chosen repeats "selected" instead of staying silent.
- German: the plural of seeds is read as "Samen" instead of the English "seeds".
- Food counts use the plural ("2 Wirbellose, 2 Früchte" instead of "2 Wirbelloses, 2 Frucht").
- The chapter summary after a tutorial chapter no longer repeats its title before the buttons.

## [0.1.0] - 2026-11-09

### Added

- Installer for Windows (`WingspanAccessInstaller.exe`): finds Wingspan in your Steam libraries,
  installs BepInEx and the mod, updates and uninstalls them, and adds an entry to "Installed apps".
- Update check: after the game starts, the mod tells you when a new version is available. F5
  checks on demand; pressing F5 twice closes the game, installs the update and starts the game again.
- Spoken menus: screens, popups, buttons, options, sliders and their values, including the custom
  game setup, the game mode and expansions popups and the saved games in the play menu.
- Keyboard control through the game's gamepad interface: Enter selects, Space confirms, Escape goes
  back, arrow keys move.
- Zones on the number keys: 1 to 3 your habitats (also moves the view), 4 birdfeeder, 5 bird tray,
  6 supply, 7 hand, 8 status, 9 players, 0 round goals. Left and Right move between items, Up and
  Down read the details line by line, Escape goes back to the game.
- Message history on Page Up and Page Down, Control for the first and the latest message.
- Turn announcements: each task with the food you may take, cards left to draw, the drawn card, eggs
  to lay, the cost and payment of the bird you play, food cached on a bird, bonus cards drawn.
- Other players' turns are summarized: birds played, food gained and spent, eggs, cards.
- Bird and bonus cards read in full; hand cards say where the rules let you play them now.
- Round end powers, the goal board with everyone's standings and points, and the final ranking.
- Backspace takes the last picked food out of a payment or a cache again.
- Tutorial: every hint is read in full with the card it shows, followed by the keys for the task
  (for example "Press 7 for your hand, choose Blue Jay with Left and Right and press Enter"). All 14
  chapters of the base game can be played with the keyboard; the chapter list says which chapters are
  completed.
- The news window at start is announced with its first entry; Enter reads a news item in full.
- X is the context action (trade a card, egg or food in a habitat, reroll), I shows the game's
  tooltips, H hides the interface, G opens the goal board and O the overview of the habitats.
- Zone 9: Enter on a player makes 1 to 3 read that player's board; Enter on "You" switches back.
- Bird facts: the zones read each bird's Latin name, the continents it lives on and the trivia text
  of the card. S plays the bird's call, V the game's spoken trivia about it.
- Speech and braille through Prism (NVDA, JAWS and other screen readers, SAPI fallback). The mod
  follows the game's language; its own messages are in English and German.
- License: GNU General Public License, version 3 or later.

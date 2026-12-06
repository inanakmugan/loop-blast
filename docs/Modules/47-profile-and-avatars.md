# Module 47 - Profile and avatars

Phase 8 (docs/ROADMAP.md, D81, D82; docs/ART-STYLE.md). Gives the
player a profile: an avatar button at the far left of the map top bar,
a profile page with the avatar, the name and two stats, a name set
through the browser's prompt, and the 12 robot avatars on the
Leaderboard in place of the initial discs.

Read first: docs/ART-STYLE.md; docs/DECISIONS.md D24, D61, D78, D80,
D81, D82; docs/LESSONS.md; the Resolved sections of Modules 43, 45 and
46; the toy import (UiKitRecipe, UiKitImportConfig, UiKitSet,
ImportUiKit); AvatarBadge; the map top bar (TopBarPresenter and its
view, UiLayout); LeaderboardPageView and LeaderboardRowLayout;
DialogKit, DialogLayout and the dialog views; SettingsDialogs; the save
store and the Meta progression and Win Streak state; the Platform
service interfaces; UiConfig; the capture tool; the Play Mode tests.

## Responsibility

- Import the 12 avatar pictures.
- Store the player's name and avatar choice with the save.
- Show the player's avatar at the far left of the map top bar; tapping
  it opens the profile page.
- The profile page: the avatar, the name with an Edit button, the
  avatar picker and two stats.
- Ask for the name through the browser's prompt on WebGL, behind a
  Platform interface.
- Show avatars on the Leaderboard: the player's choice on the player's
  row, a stable pick by name for every other row.

## Out of scope

- The other illustrations and icons keep their look (D82); no
  regeneration.
- No online profile, no real other players, no name filtering beyond
  the character rules in section 4.
- The Super bot effect (Module 48).
- No behaviour, reward or flow changes outside the profile.

## 1. Avatars

- Twelve pictures, avatar_01 to avatar_12, 256 x 256 with a transparent
  background, already cut and cleaned in Pictures/Loop Blast UI Kit
  (avatars_sheet.png beside them is the source sheet and is not
  imported). They are illustrations: imported like the coin packs and
  medals (kit sprites, not toy parts), into the UiKit atlas, with a
  kit config entry each.
- Order and look (for reference in tests and captures): 01 pink with a
  bow, 02 blue with headphones, 03 green with a sprout, 04 yellow with
  a crown, 05 orange with a cap, 06 purple with glasses, 07 red with a
  headband, 08 teal with a star, 09 white with a night cap, 10 magenta
  with a bow tie, 11 turquoise with a propeller, 12 navy with
  sunglasses.
- An avatar is always shown on toy_avatar_disc untinted (white), the
  picture fitted inside the disc face with a small margin. The tinted
  initial disc of Module 46 is no longer used where an avatar exists;
  the avatarColors list and the initial stay only if something else
  still reads them (the plan says which).

## 2. Who gets which avatar

- Other Leaderboard rows: the avatar index is AvatarBadge's FNV-1a hash
  of the name modulo 12 (the Module 46 hash, now picking an avatar
  instead of a colour). The same name always shows the same avatar, on
  every run and device.
- The player: the avatar stored in the save. A new or older save with
  no choice uses the hash of the player's name.
- The player's choice is shown on the top bar button, the profile page
  and the player's Leaderboard row.

## 3. Top bar

- An avatar button at the far left of the map top bar: the white disc
  with the player's avatar, about 128 px across, its face the tap area.
- The hearts pill and the coin pill move right and narrow to make room;
  the settings button stays at the right. Text in the pills keeps its
  size (no squeezed text); the pills keep their minimum widths from
  UiConfig, checked by Validate on the D61 aspects.
- Draft: Claude outputs/mockups/topbar_profile.png (the lower bar).
- Tapping the button opens the profile page. Tapping the player's own
  Leaderboard row opens it too.

## 4. Profile page

A dialog on the D80 recipe (blue toy panel, purple title plate
"Profile", red toy close), content top to bottom:
- The player's avatar large (about 240 px) on the white disc.
- The name in white panel text (headline size), with a blue "Edit" toy
  button beside or under it.
- The avatar picker: a 4 x 3 grid of the 12 avatars on white discs; the
  current one marked (a yellow ring or the yellow card behind it).
  Tapping one selects it at once, saves it and updates the top bar and
  the page.
- Two stats on cream cards in navy text: "Levels completed" with the
  count, "Best win streak" with the count.
- Even gaps by the Module 45 stack gap rule; text minimums as in
  Module 45.

Name:
- Edit asks for the name through the name prompt (section 5), with the
  current name filled in.
- Rules: trimmed; 1 to 12 characters; letters (any script), digits and
  single spaces only; anything else is removed. An empty or cancelled
  result keeps the old name. The rules live in a pure function in an
  engine-free assembly with tests.
- The default name is "Player". The Leaderboard shows the player's
  name on the player's row instead of "You".

Stats:
- Levels completed: from the progression already in the save.
- Best win streak: the highest streak reached. If the save does not
  track it yet, add it to the Win Streak state, update it whenever the
  streak rises, and start an older save at its current streak.

## 5. Name prompt

- An engine-free interface in LoopBlast.Platform (for example
  INamePrompt) that asks for a name with a title and a current value
  and returns the answer or nothing.
- WebGL: an implementation over the browser's window.prompt through a
  .jslib plugin. window.prompt blocks only until the player answers; it
  makes no network call, so it fits the WebGL rules.
- Editor and other platforms: an implementation that returns nothing
  (the name stays) unless a Dev setting supplies a test name, so the
  flow can be tested in the Editor and in tests.
- Wired at the app root like the other Platform services; no static
  access.

## Configuration

Avatar sizes (top bar, profile, picker, Leaderboard), the disc margin,
the picker columns and gaps, the selection mark, the pill minimum
widths, the name length limit and the default name in UiConfig or Meta
config as fits; all with defaults and Apply Defaults. No magic numbers.

## Tests

- Edit Mode: the kit import with the 12 avatars; the avatar pick by
  name (stable, in range, spread over the 12); the player avatar
  default for a save without a choice; the name rules (trim, length,
  allowed characters, empty and cancelled keep the old name, other
  scripts allowed); save round trip and migration of the name, avatar
  and best streak; best streak updates; the top bar layout with the
  avatar button on the D61 aspects (nothing overlaps, pills at least
  their minimum); the profile page layout and text minimums; the
  Leaderboard rows show avatars; UiConfig defaults and Validate.
- Play Mode: the map smoke test opens the profile from the top bar,
  picks another avatar and sees it on the top bar; the Leaderboard
  shows avatars.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and the scene setup commands
   run clean; a second run changes nothing.
3. Capture All Dialogs: the map top bar with the avatar button, the
   profile page, and the Leaderboard with avatars.
4. A WebGL development build: Edit opens the browser's prompt and the
   new name shows on the profile and the Leaderboard after a reload.

## Report format

Plain text, also written to Claude outputs/report.md: files created and
modified, the import, the save changes and migration, the top bar
layout, the profile page, the name prompt and its WebGL plugin, the
Leaderboard change, config fields with defaults, test counts, owner
steps in order with exact menu paths, deviations with reasons.

## Resolved during implementation

- Avatars: 12 pictures cut from one generated sheet, imported as kit
  sprites into the UiKit atlas, shown on toy_avatar_disc untinted. The
  tinted initial disc and avatarColors were removed.
- Pick: other Leaderboard names get AvatarBadge's FNV-1a hash modulo 12.
  The player's choice is kept in the save; a save without one uses the
  hash of the player's name.
- Top bar: the avatar button at the far left (topBarMargin 0.5,
  topBarGap 0.6); the pills keep their text size with a minimum width of
  4.9 units; a coin count of up to six digits fits at full size.
- Profile page: the avatar, the name with Edit, a 4 x 3 picker with the
  current avatar on toy_card_yellow, and cream cards for levels
  completed and best win streak. Tapping the player's Leaderboard row
  opens it too.
- Name: asked through an in-game "Your name" dialog over the profile
  (the profile hidden under it), not the browser's prompt: a cream field
  with a blinking caret, a red Cancel (UiButtonKind.Cancel) and a yellow
  Save. Desktop typing comes from the Input System text event (Enter
  saves, Backspace deletes a text element, Escape cancels); phones use
  TouchScreenKeyboard, which shows Unity's own text strip on the Web.
  iOS Safari may not raise the keyboard; accepted for now. The typing
  rules (PlayerName.TryAppend and RemoveLast) share PlayerName with the
  save. The browser prompt plugin, INamePrompt and the Dev test name
  were removed.
- Save: format 2 kept; the name, the avatar and the best win streak are
  new keys with absent-key defaults. The best streak is the highest
  streak the Win Streak showed. The Leaderboard JSON's playerName and
  LeaderboardSettings.PlayerName were removed.
- Fonts: Lilita One and Fredoka lacked I-dot, S-cedilla and G-breve. A
  LiberationSans fallback was tried and rejected for its look. Instead
  Tools/Fonts/patch_turkish.py adds the five letters to both fonts as
  composites of their own glyphs; the Lilita One copy is renamed Loop
  Blast Display under the OFL Reserved Font Name rule. Both builds
  require printable ASCII, the Latin-1 letters, the ten Extended-A
  letters and the Turkish letters; the Latin-1 symbols were dropped so
  the display atlas fits at 1024 (about 72 percent). CREDITS names the
  modified font.
- Fix: Pause > Levels from the Dev level list left the Pause panel
  frozen over the list, because dialog motions did not run without a
  level. They now do.
- Tests: asset tests use a fresh temporary folder per case
  (TempAssetFolder), ending a flaky Windows meta file lock.
- Edit Mode 4507 and Play Mode 19 tests green; a WebGL development
  build was checked by the owner.

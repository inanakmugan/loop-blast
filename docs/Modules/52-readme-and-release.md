# Module 52 - README, itch.io page and public repository

Phase 9 (docs/ROADMAP.md, D85). The last module: the repository and
the itch.io page are made ready for reviewers, then made public.

Read first: docs/ROADMAP.md (Phase 9); docs/DECISIONS.md D85, D86;
docs/Modules/50-release-check.md and 51-portfolio-media.md; the current
README.md, CREDITS.md and .gitignore; the CI workflow; media/.

## Decisions taken with the owner

- The code is released under the MIT licence. Third-party assets keep
  their own licences, listed in CREDITS.md.
- The README is in English.
- What to do if the history scan finds something is decided after the
  scan, not in advance.

## Responsibility

1. Scan, report only: every file in the repository is read for stale
   or wrong statements and for things that must not be public. The
   owner reviews the list; nothing is changed in this step.
2. Fixes from the scan that the owner approves, outside docs/ (docs/ is
   the planning chat's).
3. LICENSE (MIT, the owner's name, 2026), referenced from the README.
4. ImportUiKitTests made robust against the Windows file lock on a
   .meta in its temporary folder.
5. README.md rewritten for reviewers.
6. The itch.io page text, ready to paste.
7. Making the itch.io page and the repository public, by the owner.

## 1. Scan

The report lists, with file and line, grouped:
- statements that no longer match the project: status lines, module or
  phase counts, test counts, file or menu names that changed, features
  described as planned that are done, or done that were dropped (such
  as the gameplay video);
- comments in code that describe old behaviour;
- personal or private data: local paths with the owner's user name,
  e-mail addresses, tokens, keys, machine names;
- files that should not be public or not tracked: build output, logs,
  scratch files, editor caches, large files that are not needed;
- TODO, FIXME and HACK notes;
- spelling of the project name and of feature names (Super bot, Super
  Shooter, Finale, Level Select) where it is inconsistent.

## 2. README

For a reviewer from a game studio, who reads it in two minutes:
- The title, the Finale GIF, one sentence on what the game is, and the
  play link on itch.io.
- Screenshots: a row of the portfolio shots.
- Features, short: the loop and the shooters, the elements, the
  boosters and the Super bot, the 50 levels, the meta screens.
- Technical highlights: the deterministic simulation and its event
  list; engine-free assemblies; the solver, its policies and the
  difficulty measures; the Level Editor with the validator and the live
  panel (the editor shot); Image to Level; the test counts and CI;
  WebGL release settings and the download size; the capture and
  release tooling.
- Project structure: the assemblies and folders, in a short list.
- How to open and run: the Unity version, the scenes, the main menu
  commands.
- Credits and licence: CREDITS.md and LICENSE.
- The AI generation of the avatars and the cover is stated in
  CREDITS.md.

## 3. itch.io page

A text file the owner pastes: a short description (the same opening as
the README), how to play in three lines, the feature list, controls,
a note that the game is a portfolio project with a link to the source,
and the credits line. Tags and genre stay as set.

## Done when

- The scan report is reviewed and the approved fixes are in.
- LICENSE, the README and the itch.io text are in the repository.
- ImportUiKitTests passes three runs in a row.
- The owner has made the itch.io page and the repository public.

## Resolved during implementation

- The scan covered every tracked file and found no e-mail address,
  token or key. Its approved fixes: comments that called parts
  placeholders or pointed at finished modules now describe them as they
  are; names are consistent (Super bot, Finale, Level Select); CLAUDE.md,
  ARCHITECTURE and the CI project list every assembly; tools and docs
  use no local paths; STRINGS.md is dropped, the game ships its own
  wording.
- Files under Claude outputs/ that were added before its ignore rule
  are no longer tracked; they stay on disk.
- Removed as unused: Unity's 2D scene template, the sample scene, and the
  EmojiOne sprite sheet (Loop Blast > Config > Turn Off TMP Emoji clears
  it from TMP Settings; nothing in the game uses TMP sprites or emoji).
  The original gameplay source images that code now draws stay in
  Assets/Art/Source as the record of the art.
- icon_close and icon_pause have no reader in the game; they stay in the
  kit for now.
- ImportUiKitTests runs an import again, up to three times, when the
  only errors it logs are a Windows lock on a fresh .meta in the case's
  own folder; any other error still fails the case. The same lock can
  hit Import UI Kit itself, rarely; it is left as it is.
- LICENSE: MIT. CREDITS.md has an Art section (which art is
  AI-generated, which is drawn by code), Liberation Sans and the Unity
  packages; the in-game credits were regenerated.
- README rewritten for reviewers; media/itch-page.md holds the page text.
- The itch.io page is public with the cover (media/cover@2x.png), five
  screenshots and the page text. The uploaded build is the release build
  made after D87; its in-game credits predate the Art section.
- The repository is public, with its description, website link and
  topics set.
- Edit Mode 4787 and Play Mode 27 tests green.

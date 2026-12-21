# Credits

Third-party assets used in Loop Blast. Everything listed here is either public domain (CC0) or used under its own free licence. The project's own code is under the MIT licence (LICENSE).

## Art

AI-generated (images made with ChatGPT by the owner, then cut, cleaned and processed in the project):

- The gameplay source images in Assets/Art/Source (Bots, elements, conveyor, trays, booster pictures).
- The UI icons, the coin pack and medal illustrations.
- The 12 robot avatars, cut from one generated sheet.
- The cover illustration (media/cover_source.png); its title is set in the game's display font by Tools/Media/make_cover.py.

Drawn by code:

- The UI parts (panels, buttons, plates, nodes, bars, tab bar): Tools/ToyKit/toy_kit.py.
- The Cube, Hard Pixel and Pipe sprites: LitShapes, in the Loop Blast > Art > Build Gameplay Sprites command.
- The sprite recipes (GameplaySpriteRecipe, UiIconRecipe, UiKitRecipe) crop and clean the images above and prepare them for tinting and packing; effects, outlines and marks are drawn at runtime.

The level pictures were first drafted as text grids in AI coding sessions, then played and tuned by hand.

## Music

- "Midnight Drive" by congus-bongus, CC0. https://opengameart.org/content/midnight-drive
  File: Assets/Audio/Music/music_midnight_drive.wav (bars 65-112 of the song, 1:35.8-2:47.6, as a 48-bar loop; loop seam crossfaded over one row, 94 ms; loudness matched to -18 LUFS).

## Sound effects

Kenney (www.kenney.nl), CC0. Trimmed, levelled and padded with leading silence for WebGL.

- Interface Sounds: shot, ui_tap (click_002), cube_pop (select_002), park (drop_001), key_fly (maximize_006), tube_advance (maximize_008), surprise_flip (switch_005), slots_full (error_006), booster (confirmation_003)
- Impact Sounds: element_hit (impactTin_medium_000), ice_break (impactGlass_light_003)
- RPG Audio: unlock (metalClick)
- Sci-Fi Sounds: super_shooter (thrusterFire_000, a crossfaded loop for the Super bot's jet)
- Digital Audio: tray_added (powerUp2)
- Music Jingles: win (jingles_STEEL00), loss (jingles_STEEL04)

Made for this project (procedurally generated): launch, vanish, refill.

## Fonts

- Loop Blast Display, a modified version of Lilita One by Juan Montoreano with the Turkish letters added, SIL Open Font License 1.1. https://fonts.google.com/specimen/Lilita+One
- Fredoka by The Fredoka Project Authors, with the Turkish letters added, SIL Open Font License 1.1. https://github.com/hafontia/Fredoka-One
- Liberation Sans, TextMesh Pro's default font, SIL Open Font License 1.1. Ships through TextMesh Pro's Resources folder.

## Code

- DOTween (free version) by Demigiant, used under its own licence. http://dotween.demigiant.com
- Unity packages (TextMesh Pro, Universal Render Pipeline, Input System and the WebGL template parts) are used under their own licences.

# Loop Blast

[![Tests](https://github.com/inanakmugan/loop-blast/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/inanakmugan/loop-blast/actions/workflows/tests.yml)

A conveyor-and-shooter pixel-clearing puzzle game for mobile, built in Unity
as a portfolio project.

Tap a shooter to send it around the conveyor loop. As it travels it fires at
the pixel-art board, but only at cubes of its own color, and only at the
first cube it can see. Shooters that come back with ammo left park in one
of five slots; fill the slots and the run is over. Manage trays, slots and
the order of your taps to peel the picture away layer by layer.

Play link: coming soon (WebGL on itch.io).

## Status

Planning complete; implementation starting. See `docs/ROADMAP.md`.

## Highlights

- Deterministic, engine-free simulation (`LoopBlast.Simulation`) shared by
  the game, the level tools and the tests.
- Level editor with pixel painting, image import against a fixed palette,
  queue generation and a live validator / playability / pressure panel.
- Pure C# core with assembly definitions that make engine references a
  compile error.

## Documentation

- `docs/MECHANICS.md` - the rules, with what is verified and what is open.
- `docs/ARCHITECTURE.md` - layers, simulation, solver, editor.
- `docs/DECISIONS.md` - numbered design decisions.
- `docs/CONVENTIONS.md` - code style and commit format.
- `docs/ROADMAP.md` - phases and exit checks.

## Running the tests without Unity

The Edit Mode tests that need no engine run on plain .NET 8 (this is what
CI runs on every push and pull request):

```bash
dotnet test ci/LoopBlast.Ci.Tests
```

## Tech

Unity 6000.3.25f1 LTS, Universal Render Pipeline (2D Renderer), C#.
Targets WebGL and Android.

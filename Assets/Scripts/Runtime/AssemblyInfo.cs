using System.Runtime.CompilerServices;

// Test hooks (Module 30): the Play Mode smoke test reaches GameBootstrap's driver and SimDriver.SetScript, which stay
// internal so no game code can use them.
[assembly: InternalsVisibleTo("LoopBlast.PlayModeTests")]

// Module 41 review tooling: Loop Blast > Dev > Capture All Dialogs drives the same internal hooks from the Editor
// assembly, which never reaches a player build.
[assembly: InternalsVisibleTo("LoopBlast.Editor")]

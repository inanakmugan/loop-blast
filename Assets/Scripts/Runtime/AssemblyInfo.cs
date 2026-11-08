using System.Runtime.CompilerServices;

// Test hooks (Module 30): the Play Mode smoke test reaches GameBootstrap's driver and SimDriver.SetScript, which stay
// internal so no game code can use them.
[assembly: InternalsVisibleTo("LoopBlast.PlayModeTests")]

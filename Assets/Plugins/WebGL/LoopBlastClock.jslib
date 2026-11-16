// Module 36: the browser's local time offset for SystemClock (WebGL players only).
// getTimezoneOffset() is minutes west of UTC (Istanbul gives -180); the game wants minutes east (+180).
mergeInto(LibraryManager.library, {
  LoopBlast_LocalUtcOffsetMinutes: function () {
    return -new Date().getTimezoneOffset();
  }
});

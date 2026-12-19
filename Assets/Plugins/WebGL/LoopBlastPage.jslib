// Module 50 device fixes: the page's visibility, for WebGL players only (WebPage.cs).
// Run In Background is on, so a blur (the itch.io fullscreen button, a click outside the game) no longer pauses the
// player and the canvas keeps drawing. A hidden page (another tab, a minimised window, a locked phone) still has to be
// silent: one visibilitychange listener suspends Unity's AudioContext while the page is hidden and resumes it when the
// page shows again, but only when it was this listener that suspended it. Unity's own onstatechange handler in Audio.js
// pauses and resumes every channel on those state changes, and its gesture handler resumes the context on the next tap
// when a browser refuses the resume. It also counts how often the page was hidden; C# polls the count once per frame,
// so the hide is seen on the first frame after the page shows again (no frames run while it is hidden), with no call
// into C# from here.
mergeInto(LibraryManager.library, {
  LoopBlast_WatchPage__deps: ['$WEBAudio'],
  LoopBlast_WatchPage: function () {
    if (Module.loopBlastPage) {
      return;
    }

    var page = { hideCount: 0, isAudioSuspendedByPage: false };
    Module.loopBlastPage = page;
    document.addEventListener("visibilitychange", function () {
      var context = WEBAudio.audioContext;
      if (document.hidden) {
        page.hideCount++;
        if (context && context.state === "running") {
          page.isAudioSuspendedByPage = true;
          context.suspend().catch(function () {});
        }

        return;
      }

      if (page.isAudioSuspendedByPage) {
        page.isAudioSuspendedByPage = false;
        if (context && context.state === "suspended") {
          context.resume().catch(function () {});
        }
      }
    });
  },

  LoopBlast_PageHideCount: function () {
    return Module.loopBlastPage ? Module.loopBlastPage.hideCount : 0;
  }
});

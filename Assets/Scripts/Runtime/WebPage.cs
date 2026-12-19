#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The browser page around a WebGL player (Module 50 device fixes, LoopBlastPage.jslib). <see cref="Watch"/> installs
    /// the page's one visibility listener: it keeps a hidden page silent (Run In Background is on, so nothing else does)
    /// and counts the hides. <see cref="HideCount"/> is polled once per frame; no frame runs while the page is hidden, so
    /// a changed count is seen on the first frame after it shows again. Outside a WebGL player (the Editor, tests) there
    /// is no page: Watch does nothing and the count stays 0. Stateless; the count lives in the page.
    /// </summary>
    public static class WebPage
    {
        /// <summary>Installs the listener once per page; later calls do nothing.</summary>
        public static void Watch()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            LoopBlast_WatchPage();
#endif
        }

        /// <summary>How many times the page has been hidden since <see cref="Watch"/>; 0 outside a WebGL player.</summary>
        public static int HideCount
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return LoopBlast_PageHideCount();
#else
                return 0;
#endif
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void LoopBlast_WatchPage();

        [DllImport("__Internal")]
        private static extern int LoopBlast_PageHideCount();
#endif
    }
}

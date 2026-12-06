using UnityEngine;

namespace PulseDuel
{
    public static class ApplicationDisplay
    {
        public static bool IsFullscreen { get; private set; } = true;
        public static void Initialize() => Set(PlayerPrefs.GetInt("PulseDuel.Fullscreen",1)!=0);
        public static void Toggle() => Set(!IsFullscreen);
        public static void Set(bool fullscreen)
        {
            IsFullscreen=fullscreen;
            if(Application.isEditor || Application.isBatchMode)return;
            PlayerPrefs.SetInt("PulseDuel.Fullscreen",fullscreen?1:0);PlayerPrefs.Save();
            int w=Display.main.systemWidth,h=Display.main.systemHeight;
            Screen.SetResolution(fullscreen?w:Mathf.Min(1280,w),fullscreen?h:Mathf.Min(800,h),fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
    }
}

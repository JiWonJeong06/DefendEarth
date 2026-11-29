using UnityEngine;

namespace BouncyUFO
{
    /// <summary>앱 끝내기(저장 후). 에디터에서는 Play를 멈춘다.</summary>
    public static class AppQuit
    {
        public static void Now()
        {
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

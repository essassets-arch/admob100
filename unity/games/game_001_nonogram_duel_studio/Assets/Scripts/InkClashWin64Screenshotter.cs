#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Windows-only Visual QA & Play Store Phone Screenshot capturer for InkClash (#001).
    /// Compiled strictly out of Android/iOS builds via #if UNITY_STANDALONE_WIN.
    /// </summary>
    public class InkClashWin64Screenshotter : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapIfRequested()
        {
            string outDir = ParseArg("-qaCaptureDir=");
            if (string.IsNullOrEmpty(outDir)) return;

            var go = new GameObject("InkClashWin64Screenshotter");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<InkClashWin64Screenshotter>();
            runner.StartCoroutine(runner.CaptureRoutine(outDir));
        }

        private IEnumerator CaptureRoutine(string outDir)
        {
            Directory.CreateDirectory(outDir);
            yield return new WaitForSecondsRealtime(1.2f);

            var app = FindFirstObjectByType<NonogramStudioApp>();
            if (app == null)
            {
                Debug.LogError("[InkClashQA] NonogramStudioApp not found!");
                Application.Quit(1);
                yield break;
            }

            // 1. Kyoto Lobby Home
            app.ShowLobby();
            yield return WaitAndCapture(Path.Combine(outDir, "01_lobby.png"), 0.8f);

            // 2. Active Puzzle Gameplay (Saga Node Level 1)
            app.StartSagaNodeLevel(1);
            yield return WaitAndCapture(Path.Combine(outDir, "02_gameplay_puzzle.png"), 0.9f);
            app.UseSmartHintCrystal();
            yield return WaitAndCapture(Path.Combine(outDir, "03_gameplay_hint_progress.png"), 0.7f);

            // 3. Handcrafted Kyoto Saga Map
            app.ShowSagaMapScreen();
            yield return WaitAndCapture(Path.Combine(outDir, "04_saga_world.png"), 0.8f);

            // 4. 3D Character Roster & Skins
            app.ShowRosterScreen();
            yield return WaitAndCapture(Path.Combine(outDir, "05_heroes_roster.png"), 0.8f);

            // 5. Daily Studio Rewards
            app.ShowLobby();
            yield return new WaitForSecondsRealtime(0.4f);
            app.ShowDailyRewardsModal();
            yield return WaitAndCapture(Path.Combine(outDir, "06_daily_rewards.png"), 0.7f);

            // 6. Victory Podium with Pixar Figurine Dance
            app.ShowVictoryPreviewForQa();
            yield return WaitAndCapture(Path.Combine(outDir, "07_victory_podium.png"), 0.7f);

            Application.Quit(0);
        }

        private static IEnumerator WaitAndCapture(string fullPath, float waitSec)
        {
            yield return new WaitForSecondsRealtime(waitSec);
            yield return new WaitForEndOfFrame();
            int w = Screen.width;
            int h = Screen.height;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Destroy(tex);
        }

        private static string ParseArg(string prefix)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return args[i].Substring(prefix.Length).Trim('"');
            }
            return null;
        }
    }
}
#endif

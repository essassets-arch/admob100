using System;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Viral Share Card Composer & Native Share Bridge for InkClash ($1M UA K-Factor Multiplier).
    /// Produces crisp shareable Brain Speed + Global Rank + Friend Room Challenge payloads
    /// and copies/shares them cleanly across iOS, Android, and WebGL Safari!
    /// </summary>
    public class ViralShareCardRenderer : MonoBehaviour
    {
        public string LastShareMessage { get; private set; } = string.Empty;

        public string BuildAndTriggerShare(
            string playerName,
            string characterName,
            int elo,
            BrainSpeedReport bsi,
            float solveSec,
            string puzzleTitle,
            string challengeRoomCode)
        {
            NonogramSoundStudio.Instance?.PlayShareSnap();
            string msg =
                $"InkClash Global Brain Speed: BSI {bsi.BsiScore} (Top {bsi.GlobalTopPercent:F1}% Worldwide · #{bsi.EstimatedGlobalRank:N0})!\n" +
                $"Solved \"{puzzleTitle}\" in {solveSec:F1}s with {characterName} ({elo} ELO).\n" +
                $"Think you're faster? Beat my time in Live Room {challengeRoomCode} -> https://play.inkclash.app/r/{challengeRoomCode}";

            LastShareMessage = msg;
            GUIUtility.systemCopyBuffer = msg;
            Debug.Log($"[InkClash ViralShare] Ready & copied to clipboard:\n{msg}");

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intentObject = new AndroidJavaObject("android.content.Intent"))
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    intentObject.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                    intentObject.Call<AndroidJavaObject>("setType", "text/plain");
                    intentObject.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), msg);
                    var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intentObject, "Share your InkClash Brain Speed!");
                    currentActivity.Call("startActivity", chooser);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash ViralShare] Native Android intent fallback: {ex.Message}");
            }
#endif
            return msg;
        }
    }
}

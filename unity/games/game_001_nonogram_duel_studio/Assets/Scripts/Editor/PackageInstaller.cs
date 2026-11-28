using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Headless UPM Package Installer following Unity 6.3 LTS best practices
    /// (invoked in -batchmode WITHOUT -quit so Client.AddAndRemove completes cleanly on EditorApplication.update).
    /// </summary>
    public static class PackageInstaller
    {
        private static readonly string[] PackagesToAdd =
        {
            "com.unity.cloud.gltfast"
        };

        private static AddAndRemoveRequest _req;

        public static void InstallGltfast()
        {
            Debug.Log("[InkClash UPM] Requesting com.unity.cloud.gltfast installation via PackageManager.Client...");
            _req = Client.AddAndRemove(PackagesToAdd, Array.Empty<string>());
            EditorApplication.update += PollRequest;
        }

        private static void PollRequest()
        {
            if (_req == null || !_req.IsCompleted) return;
            EditorApplication.update -= PollRequest;

            if (_req.Status == StatusCode.Success)
            {
                Debug.Log("[InkClash UPM] Installed com.unity.cloud.gltfast cleanly!");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[InkClash UPM] Package installation failed: {_req.Error?.message}");
                EditorApplication.Exit(1);
            }
        }
    }
}

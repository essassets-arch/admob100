using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Android Gradle Post-Build Processor for InkClash (#001).
    /// Injects App Links (`https://play.inkclash.app/r/...`, `/room/...`) and custom URL scheme (`inkclash://room/...`)
    /// `<intent-filter>` entries into the launcher `<activity>` inside the exported Gradle `AndroidManifest.xml`
    /// so Android 10-16 routes 1-tap `INK-XXXX` room invite links straight to `InkClashPushAndDeepLink`.
    /// </summary>
    public sealed class InkClashAndroidPostProcess : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";
        private const string DeepLinkHost = "nonogram.emperorsmartsolutions.com";

        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[InkClash Android] Manifest not found at {manifestPath}; deep-link intent-filters skipped.");
                return;
            }

            string xml = File.ReadAllText(manifestPath);
            string updated = InjectDeepLinkIntentFilters(xml);
            // Unity 6 forces android:hardwareAccelerated="false" on UnityPlayerGameActivity inside unityLibrary/src/main/AndroidManifest.xml,
            // overriding <application android:hardwareAccelerated="true"> and breaking GPU WebView rendering for AdMob/Unity Ads banners.
            if (updated.Contains("android:hardwareAccelerated=\"false\"", StringComparison.Ordinal))
            {
                updated = updated.Replace("android:hardwareAccelerated=\"false\"", "android:hardwareAccelerated=\"true\"", StringComparison.Ordinal);
                Debug.Log("[InkClash Android] Restored android:hardwareAccelerated=\"true\" on UnityPlayerGameActivity in unityLibrary manifest.");
            }
            if (!string.Equals(xml, updated, StringComparison.Ordinal))
            {
                File.WriteAllText(manifestPath, updated, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                Debug.Log($"[InkClash Android] Updated unityLibrary manifest ({manifestPath}) with App Links, inkclash://, and hardwareAccelerated=true");
            }
        }

        public static string InjectDeepLinkIntentFilters(string manifestXml)
        {
            if (string.IsNullOrWhiteSpace(manifestXml)) return manifestXml;

            var doc = new XmlDocument();
            doc.PreserveWhitespace = true;
            doc.LoadXml(manifestXml);

            var nsMgr = new XmlNamespaceManager(doc.NameTable);
            nsMgr.AddNamespace("android", AndroidNs);

            // Locate the main launcher activity (UnityPlayerGameActivity or UnityPlayerActivity)
            XmlNode activityNode = doc.SelectSingleNode(
                "//application/activity[.//intent-filter/action[@android:name='android.intent.action.MAIN']] ", nsMgr)
                ?? doc.SelectSingleNode("//application/activity", nsMgr);
            if (activityNode == null) return manifestXml;

            bool hasAppLinks = activityNode.SelectSingleNode(
                "intent-filter/data[@android:host='" + DeepLinkHost + "']", nsMgr) != null;
            if (!hasAppLinks)
            {
                var filter = doc.CreateElement("intent-filter");
                SetAndroidAttr(doc, filter, "autoVerify", "true");
                AppendNamedChild(doc, filter, "action", "android.intent.action.VIEW");
                AppendNamedChild(doc, filter, "category", "android.intent.category.DEFAULT");
                AppendNamedChild(doc, filter, "category", "android.intent.category.BROWSABLE");

                var dataR = doc.CreateElement("data");
                SetAndroidAttr(doc, dataR, "scheme", "https");
                SetAndroidAttr(doc, dataR, "host", DeepLinkHost);
                SetAndroidAttr(doc, dataR, "pathPrefix", "/r");
                filter.AppendChild(dataR);

                var dataRoom = doc.CreateElement("data");
                SetAndroidAttr(doc, dataRoom, "scheme", "https");
                SetAndroidAttr(doc, dataRoom, "host", DeepLinkHost);
                SetAndroidAttr(doc, dataRoom, "pathPrefix", "/room");
                filter.AppendChild(dataRoom);

                activityNode.AppendChild(filter);
            }

            bool hasCustomScheme = activityNode.SelectSingleNode(
                "intent-filter/data[@android:scheme='inkclash']", nsMgr) != null;
            if (!hasCustomScheme)
            {
                var filter = doc.CreateElement("intent-filter");
                AppendNamedChild(doc, filter, "action", "android.intent.action.VIEW");
                AppendNamedChild(doc, filter, "category", "android.intent.category.DEFAULT");
                AppendNamedChild(doc, filter, "category", "android.intent.category.BROWSABLE");

                var dataCustom = doc.CreateElement("data");
                SetAndroidAttr(doc, dataCustom, "scheme", "inkclash");
                filter.AppendChild(dataCustom);

                activityNode.AppendChild(filter);
            }

            return doc.OuterXml;
        }

        private static void AppendNamedChild(XmlDocument doc, XmlElement parent, string tag, string androidName)
        {
            var el = doc.CreateElement(tag);
            SetAndroidAttr(doc, el, "name", androidName);
            parent.AppendChild(el);
        }

        private static void SetAndroidAttr(XmlDocument doc, XmlElement el, string localName, string value)
        {
            var attr = doc.CreateAttribute("android", localName, AndroidNs);
            attr.Value = value;
            el.Attributes.Append(attr);
        }
    }
}

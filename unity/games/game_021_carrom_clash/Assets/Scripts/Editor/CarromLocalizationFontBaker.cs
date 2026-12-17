using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Emperor.CarromClash.Core;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace Emperor.CarromClash.Editor
{
    /// <summary>
    /// Static SDF font baker and OpenType shaping cache generator for all 8 Carrom Clash languages
    /// (en, hi, es, pt, fr, id, tr, ar). Generates deva_shaping_data.bytes and statically bakes
    /// extended Latin diacritics, Devanagari (all TTF glyphs via PUA + Unicode), and Arabic
    /// Presentation Forms-B + marks with TMP fallback links and GPOS mark/mkmk features enabled.
    /// </summary>
    public static class CarromLocalizationFontBaker
    {
        public const string DevaTtfPath = "Assets/Fonts/NotoSansDevanagari-Bold.ttf";
        private const string TempDevaPuaTtfPath = "Assets/Fonts/__TempNotoDevaPua.ttf";
        public const string ArabicTtfPath = "Assets/Fonts/NotoNaskhArabic-Bold.ttf";
        public const string DevaCachePath = "Assets/Resources/Localization/deva_shaping_data.bytes";

        public const string OutfitSdfPath = "Assets/Resources/Fonts/Outfit-Black SDF.asset";
        public const string BodySdfPath = "Assets/Resources/Fonts/PlusJakartaSans-Bold SDF.asset";
        public const string MonoSdfPath = "Assets/Resources/Fonts/JetBrainsMono-Bold SDF.asset";
        public const string DevaSdfPath = "Assets/Resources/Fonts/NotoSansDevanagari-Bold SDF.asset";
        public const string ArabicSdfPath = "Assets/Resources/Fonts/NotoNaskhArabic-Bold SDF.asset";

        public const string ExtendedLatinChars =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            " !@#$%^&*()-_=+[]{}|;:'\",.<>?/\\~`" +
            "\u00A0\u00A1\u00BF\u00B7\u00D7\u2013\u2014\u2018\u2019\u201C\u201D\u2022\u2026\u20AC\u00A3\u20B9\u00AB\u00BB" +
            // Spanish, Portuguese, French diacritics
            "\u00C0\u00C1\u00C2\u00C3\u00C4\u00C5\u00C6\u00C7\u00C8\u00C9\u00CA\u00CB\u00CC\u00CD\u00CE\u00CF" +
            "\u00D1\u00D2\u00D3\u00D4\u00D5\u00D6\u00D9\u00DA\u00DB\u00DC\u00DF" +
            "\u00E0\u00E1\u00E2\u00E3\u00E4\u00E5\u00E6\u00E7\u00E8\u00E9\u00EA\u00EB\u00EC\u00ED\u00EE\u00EF" +
            "\u00F1\u00F2\u00F3\u00F4\u00F5\u00F6\u00F9\u00FA\u00FB\u00FC\u00FF" +
            "\u0152\u0153\u0178" +
            // Turkish diacritics
            "\u011E\u011F\u0130\u0131\u015E\u015F";

        [MenuItem("Carrom Clash/Localization/Bake All Language Fonts & OTF Cache")]
        public static void BakeAllLanguageFontsMenu()
        {
            BakeAllLanguageFonts();
            Debug.Log("[CarromLocalizationFontBaker] Successfully baked all 5 static SDF font assets + deva_shaping_data.bytes.");
        }

        public static void BakeAllLanguageFontsBatch()
        {
            BakeAllLanguageFonts();
            Debug.Log("[CarromLocalizationFontBaker] Batch bake & verification PASSED.");
        }

        public static void BakeAllLanguageFonts()
        {
            Directory.CreateDirectory("Assets/Resources/Fonts");
            Directory.CreateDirectory("Assets/Resources/Localization");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Generate compact OpenType shaping cache from NotoSansDevanagari-Bold.ttf
            byte[] devaTtfBytes = File.ReadAllBytes(DevaTtfPath);
            CarromDevanagariOtf otf = CarromDevanagariOtf.BuildFromTtfBytes(devaTtfBytes);
            if (!otf.IsLoaded)
                throw new InvalidOperationException("Failed to parse OpenType tables from " + DevaTtfPath);

            File.WriteAllBytes(DevaCachePath, otf.GetSerializedBytes());
            AssetDatabase.ImportAsset(DevaCachePath, ImportAssetOptions.ForceSynchronousImport);
            CarromScriptShaper.DevanagariEngine = otf;

            // 2. Bake Static SDF font assets
            var outfit = BakeLatinSdf("Assets/Fonts/Outfit-Black.ttf", OutfitSdfPath, 68, 6);
            var body = BakeLatinSdf("Assets/Fonts/PlusJakartaSans-Bold.ttf", BodySdfPath, 68, 6);
            var mono = BakeLatinSdf("Assets/Fonts/JetBrainsMono-Bold.ttf", MonoSdfPath, 68, 6);
            var deva = BakeDevanagariFullPuaSdf(devaTtfBytes, DevaSdfPath, otf);
            var arabic = BakeArabicSdf(ArabicTtfPath, ArabicSdfPath);

            // 3. Wire fallback tables onto every primary studio font
            outfit.fallbackFontAssetTable = new List<TMP_FontAsset> { body, deva, arabic };
            body.fallbackFontAssetTable = new List<TMP_FontAsset> { deva, arabic };
            mono.fallbackFontAssetTable = new List<TMP_FontAsset> { body, deva, arabic };

            EditorUtility.SetDirty(outfit);
            EditorUtility.SetDirty(body);
            EditorUtility.SetDirty(mono);
            EditorUtility.SetDirty(deva);
            EditorUtility.SetDirty(arabic);

            // 4. Configure TMP Settings global fallback fonts & GPOS features (kern, mark, mkmk)
            ConfigureTmpSettings(body, deva, arabic);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 5. Sanity-verify baked glyph coverage on shaped Hindi & Arabic samples
            VerifySampleRendering(outfit, body, deva, arabic);
        }

        private static TMP_FontAsset BakeLatinSdf(string ttfPath, string outAssetPath, int pointSize, int padding)
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
                throw new FileNotFoundException("Missing Latin TTF: " + ttfPath);

            var tmp = TMP_FontAsset.CreateFontAsset(sourceFont, pointSize, padding, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            tmp.TryAddCharacters(ExtendedLatinChars, out string missing, true);
            if (!string.IsNullOrEmpty(missing))
                Debug.Log($"[CarromLocalizationFontBaker] {Path.GetFileName(ttfPath)} deferred glyphs to fallback: '{missing}'");

            FinalizeStaticFontAsset(tmp, null);
            return PersistFontAssetInPlace(tmp, outAssetPath);
        }

        private static TMP_FontAsset BakeDevanagariFullPuaSdf(byte[] devaTtfBytes, string outAssetPath, CarromDevanagariOtf otf)
        {
            // Temporarily emit an extended-cmap copy of NotoSansDevanagari-Bold.ttf that exposes EVERY glyph 0..N-1 at U+E000+gid
            // so TMP's public TryAddCharacters API packs all ligatures, half-forms, Repha, and widened i-matras cleanly!
            byte[] patchedTtf = BuildPuaExtendedCmapTtf(devaTtfBytes, otf);
            File.WriteAllBytes(TempDevaPuaTtfPath, patchedTtf);
            try
            {
                AssetDatabase.ImportAsset(TempDevaPuaTtfPath, ImportAssetOptions.ForceSynchronousImport);
                var puaFont = AssetDatabase.LoadAssetAtPath<Font>(TempDevaPuaTtfPath);
                if (puaFont == null)
                    throw new InvalidOperationException("Failed to import temporary PUA Devanagari font.");

                var codepoints = new List<uint>(otf.GlyphCount + 140) { 0x0020, 0x00A0, 0x200C, 0x200D, 0x25CC };
                for (uint cp = 0x0900; cp <= 0x097F; cp++)
                    if (otf.TryGetGlyphId((int)cp, out _)) codepoints.Add(cp);
                for (uint g = 0; g < (uint)otf.GlyphCount; g++)
                    codepoints.Add((uint)(CarromDevanagariOtf.PuaBase + g));

                int[] sizes = { 48, 44, 40 };
                int[] pads = { 5, 5, 4 };
                TMP_FontAsset chosen = null;

                for (int attempt = 0; attempt < sizes.Length; attempt++)
                {
                    int pt = sizes[attempt];
                    int pad = pads[attempt];
                    var tmp = TMP_FontAsset.CreateFontAsset(puaFont, pt, pad, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                    tmp.TryAddCharacters(codepoints.ToArray(), out uint[] missing, false);

                    if (tmp.atlasTextures.Length > 1 && attempt + 1 < sizes.Length)
                    {
                        DestroyTempFontAsset(tmp);
                        continue;
                    }

                    var realDevaFont = AssetDatabase.LoadAssetAtPath<Font>(DevaTtfPath);
                    FinalizeStaticFontAsset(tmp, realDevaFont);
                    chosen = tmp;
                    Debug.Log($"[CarromLocalizationFontBaker] Devanagari baked at {pt}pt (pad={pad}): glyphs={tmp.glyphTable.Count}/{otf.GlyphCount}, chars={tmp.characterTable.Count}, atlases={tmp.atlasTextures.Length}, missing={(missing == null ? 0 : missing.Length)}");
                    break;
                }

                if (chosen == null)
                    throw new InvalidOperationException("Could not bake Devanagari font asset.");

                return PersistFontAssetInPlace(chosen, outAssetPath);
            }
            finally
            {
                AssetDatabase.DeleteAsset(TempDevaPuaTtfPath);
            }
        }

        private static TMP_FontAsset BakeArabicSdf(string ttfPath, string outAssetPath)
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
                throw new FileNotFoundException("Missing Arabic TTF: " + ttfPath);

            var tmp = TMP_FontAsset.CreateFontAsset(sourceFont, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);

            var codepoints = new List<uint> { 0x0020, 0x00A0, 0x060C, 0x061B, 0x061F, 0x066A, 0x0670, 0x0671, 0xFB50, 0xFB51 };
            for (uint c = 0x0621; c <= 0x065F; c++) codepoints.Add(c);
            for (uint c = 0xFE70; c <= 0xFEFC; c++) codepoints.Add(c);

            tmp.TryAddCharacters(codepoints.ToArray(), out uint[] missing, true);
            FinalizeStaticFontAsset(tmp, sourceFont);
            Debug.Log($"[CarromLocalizationFontBaker] Arabic baked: glyphs={tmp.glyphTable.Count}, chars={tmp.characterTable.Count}, atlases={tmp.atlasTextures.Length}, unmappedSkipped={(missing == null ? 0 : missing.Length)}");

            return PersistFontAssetInPlace(tmp, outAssetPath);
        }

        private static void FinalizeStaticFontAsset(TMP_FontAsset fontAsset, Font displaySourceFont)
        {
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            var so = new SerializedObject(fontAsset);
            var clearProp = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clearProp != null) clearProp.boolValue = false;
            var srcProp = so.FindProperty("m_SourceFontFile");
            if (srcProp != null) srcProp.objectReferenceValue = displaySourceFont;
            var refProp = so.FindProperty("m_SourceFontFile_EditorRef");
            if (refProp != null) refProp.objectReferenceValue = displaySourceFont;
            so.ApplyModifiedPropertiesWithoutUndo();
            fontAsset.ReadFontAssetDefinition();
        }

        private static void DestroyTempFontAsset(TMP_FontAsset tmp)
        {
            if (tmp == null) return;
            if (tmp.atlasTextures != null)
                foreach (var t in tmp.atlasTextures) if (t != null) UnityEngine.Object.DestroyImmediate(t);
            if (tmp.material != null) UnityEngine.Object.DestroyImmediate(tmp.material);
            UnityEngine.Object.DestroyImmediate(tmp);
        }

        private static TMP_FontAsset PersistFontAssetInPlace(TMP_FontAsset fresh, string outAssetPath)
        {
            for (int i = 0; i < fresh.atlasTextures.Length; i++)
            {
                if (fresh.atlasTextures[i] != null)
                    fresh.atlasTextures[i].Apply(false, false);
            }

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, outAssetPath);
                for (int i = 0; i < fresh.atlasTextures.Length; i++)
                {
                    if (fresh.atlasTextures[i] != null)
                        AssetDatabase.AddObjectToAsset(fresh.atlasTextures[i], fresh);
                }
                if (fresh.material != null)
                    AssetDatabase.AddObjectToAsset(fresh.material, fresh);

                EditorUtility.SetDirty(fresh);
                return fresh;
            }

            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(outAssetPath))
            {
                if (sub != null && sub != existing)
                    UnityEngine.Object.DestroyImmediate(sub, true);
            }

            EditorUtility.CopySerialized(fresh, existing);
            for (int i = 0; i < fresh.atlasTextures.Length; i++)
            {
                if (fresh.atlasTextures[i] != null)
                    AssetDatabase.AddObjectToAsset(fresh.atlasTextures[i], existing);
            }
            if (fresh.material != null)
                AssetDatabase.AddObjectToAsset(fresh.material, existing);

            existing.atlasTextures = fresh.atlasTextures;
            existing.material = fresh.material;
            existing.ReadFontAssetDefinition();
            EditorUtility.SetDirty(existing);

            UnityEngine.Object.DestroyImmediate(fresh);
            return existing;
        }

        private static void ConfigureTmpSettings(TMP_FontAsset defaultFont, TMP_FontAsset deva, TMP_FontAsset arabic)
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var defProp = so.FindProperty("m_defaultFontAsset");
            if (defProp != null && defaultFont != null)
                defProp.objectReferenceValue = defaultFont;
            so.ApplyModifiedPropertiesWithoutUndo();

            var fallbacks = TMP_Settings.fallbackFontAssets ?? new List<TMP_FontAsset>();
            if (deva != null && !fallbacks.Contains(deva)) fallbacks.Add(deva);
            if (arabic != null && !fallbacks.Contains(arabic)) fallbacks.Add(arabic);
            TMP_Settings.fallbackFontAssets = fallbacks;

            var features = TMP_Settings.fontFeatures;
            if (features != null)
            {
                if (features.Count == 1 && features[0] == 0) features.Clear();
                if (!features.Contains(OTL_FeatureTag.kern)) features.Add(OTL_FeatureTag.kern);
                if (!features.Contains(OTL_FeatureTag.mark)) features.Add(OTL_FeatureTag.mark);
                if (!features.Contains(OTL_FeatureTag.mkmk)) features.Add(OTL_FeatureTag.mkmk);
            }

            EditorUtility.SetDirty(settings);
        }

        private static void VerifySampleRendering(TMP_FontAsset outfit, TMP_FontAsset body, TMP_FontAsset deva, TMP_FontAsset arabic)
        {
            string[] samples =
            {
                "\u0915\u094D\u0932\u092C \u0938\u0947\u091F\u093F\u0902\u0917\u094D\u0938",
                "\u092A\u094D\u0930\u0948\u0915\u094D\u091F\u093F\u0938 \u092C\u094B\u0930\u094D\u0921",
                "\u091F\u0942\u0930\u094D\u0928\u093E\u092E\u0947\u0902\u091F",
                "\u0935\u093F\u091C\u092F \u0915\u094D\u0937\u0947\u0924\u094D\u0930",
                "\u0627\u0644\u0639\u0628 \u0623\u0648\u0646\u0644\u0627\u064A\u0646 1v1",
                "\u0643\u0648\u062F \u0627\u0644\u063A\u0631\u0641\u0629 CAR-7K9P +500",
                "T\u00FCrk\u00E7e \u011E\u0130\u015E Espa\u00F1ol Portugu\u00EAs Fran\u00E7ais \u0152uvre"
            };

            foreach (string raw in samples)
            {
                string shaped = CarromScriptShaper.ShapeForTmp(raw);
                string stripped = StripTmpTags(shaped);
                if (!body.HasCharacters(stripped, out uint[] missingChars, true, false))
                    throw new InvalidOperationException($"Body font fallback missing {missingChars?.Length} glyph(s) for '{raw}'.");
                if (!outfit.HasCharacters(stripped, out uint[] outfitMissing, true, false))
                    throw new InvalidOperationException($"Outfit font fallback missing {outfitMissing?.Length} glyph(s) for '{raw}'.");
            }
            if (deva.characterTable.Count < 1000 || arabic.characterTable.Count < 150)
                throw new InvalidOperationException($"Unexpected font table counts: deva={deva.characterTable.Count}, arabic={arabic.characterTable.Count}");
        }

        private static string StripTmpTags(string s)
        {
            var sb = new StringBuilder(s.Length);
            int i = 0;
            while (i < s.Length)
            {
                if (s[i] == '<')
                {
                    int c = s.IndexOf('>', i + 1);
                    if (c > i) { i = c + 1; continue; }
                }
                sb.Append(s[i++]);
            }
            return sb.ToString();
        }

        #region SFNT cmap PUA Patch Helper (Zero external tools needed)

        private static byte[] BuildPuaExtendedCmapTtf(byte[] src, CarromDevanagariOtf otf)
        {
            // Collect complete BMP Unicode -> GlyphId map: basic + Devanagari + every glyph index mapped at 0xE000+gid
            var map = new SortedDictionary<ushort, ushort>();
            for (int cp = 0x0000; cp < 0xE000; cp++)
            {
                if (otf.TryGetGlyphId(cp, out ushort gid) && gid != 0)
                    map[(ushort)cp] = gid;
            }
            for (int g = 1; g < otf.GlyphCount; g++)
                map[(ushort)(CarromDevanagariOtf.PuaBase + g)] = (ushort)g;

            // Build contiguous segments where both codepoint and glyphId step by +1
            var starts = new List<ushort>();
            var ends = new List<ushort>();
            var deltas = new List<short>();

            bool inSeg = false;
            ushort segStart = 0, segEnd = 0, segStartGid = 0;
            foreach (var kv in map)
            {
                if (!inSeg)
                {
                    inSeg = true;
                    segStart = kv.Key;
                    segEnd = kv.Key;
                    segStartGid = kv.Value;
                }
                else if (kv.Key == (ushort)(segEnd + 1) && kv.Value == (ushort)(segStartGid + (kv.Key - segStart)))
                {
                    segEnd = kv.Key;
                }
                else
                {
                    starts.Add(segStart);
                    ends.Add(segEnd);
                    deltas.Add((short)((segStartGid - segStart) & 0xFFFF));
                    segStart = kv.Key;
                    segEnd = kv.Key;
                    segStartGid = kv.Value;
                }
            }
            if (inSeg)
            {
                starts.Add(segStart);
                ends.Add(segEnd);
                deltas.Add((short)((segStartGid - segStart) & 0xFFFF));
            }
            // Required closing sentinel
            starts.Add(0xFFFF);
            ends.Add(0xFFFF);
            deltas.Add(1);

            int segCount = starts.Count;
            int segCountX2 = segCount * 2;
            int searchRange = 2 * HighestPowerOfTwo(segCount);
            int entrySelector = Log2Floor(searchRange / 2);
            int rangeShift = segCountX2 - searchRange;

            byte[] fmt4;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                ushort fmt4Len = (ushort)(16 + segCount * 8);
                WriteBE16(bw, 4);               // format
                WriteBE16(bw, fmt4Len);         // length
                WriteBE16(bw, 0);               // language
                WriteBE16(bw, (ushort)segCountX2);
                WriteBE16(bw, (ushort)searchRange);
                WriteBE16(bw, (ushort)entrySelector);
                WriteBE16(bw, (ushort)rangeShift);
                foreach (ushort e in ends) WriteBE16(bw, e);
                WriteBE16(bw, 0);               // reservedPad
                foreach (ushort s in starts) WriteBE16(bw, s);
                foreach (short d in deltas) WriteBE16(bw, (ushort)d);
                for (int i = 0; i < segCount; i++) WriteBE16(bw, 0); // idRangeOffset = 0
                fmt4 = ms.ToArray();
            }

            // Build cmap table with 2 encoding records: (0,3 -> Unicode BMP) & (3,1 -> Windows BMP) pointing to fmt4
            byte[] newCmap;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                WriteBE16(bw, 0);  // version
                WriteBE16(bw, 2);  // numTables
                // Record 0: Unicode BMP
                WriteBE16(bw, 0); WriteBE16(bw, 3); WriteBE32(bw, 20);
                // Record 1: Windows BMP
                WriteBE16(bw, 3); WriteBE16(bw, 1); WriteBE32(bw, 20);
                bw.Write(fmt4);
                while ((ms.Length & 3) != 0) bw.Write((byte)0);
                newCmap = ms.ToArray();
            }

            int padSrcLen = (src.Length + 3) & ~3;
            byte[] outTtf = new byte[padSrcLen + newCmap.Length];
            Buffer.BlockCopy(src, 0, outTtf, 0, src.Length);
            Buffer.BlockCopy(newCmap, 0, outTtf, padSrcLen, newCmap.Length);

            int numTables = (outTtf[4] << 8) | outTtf[5];
            int headOff = -1;
            uint cmapSum = CalcTableChecksum(newCmap, 0, newCmap.Length);

            for (int i = 0; i < numTables; i++)
            {
                int rec = 12 + i * 16;
                string tag = Encoding.ASCII.GetString(outTtf, rec, 4);
                if (tag == "cmap")
                {
                    PutBE32(outTtf, rec + 4, cmapSum);
                    PutBE32(outTtf, rec + 8, (uint)padSrcLen);
                    PutBE32(outTtf, rec + 12, (uint)newCmap.Length);
                }
                else if (tag == "head")
                {
                    headOff = (int)((outTtf[rec + 8] << 24) | (outTtf[rec + 9] << 16) | (outTtf[rec + 10] << 8) | outTtf[rec + 11]);
                }
            }

            if (headOff >= 0)
            {
                PutBE32(outTtf, headOff + 8, 0);
                uint totalSum = CalcTableChecksum(outTtf, 0, outTtf.Length);
                PutBE32(outTtf, headOff + 8, unchecked(0xB1B0AFBAu - totalSum));
            }
            return outTtf;
        }

        private static int HighestPowerOfTwo(int v)
        {
            int p = 1;
            while (p * 2 <= v) p *= 2;
            return p;
        }

        private static int Log2Floor(int v)
        {
            int l = 0;
            while ((1 << (l + 1)) <= v) l++;
            return l;
        }

        private static void WriteBE16(BinaryWriter bw, ushort v) { bw.Write((byte)(v >> 8)); bw.Write((byte)(v & 0xFF)); }
        private static void WriteBE32(BinaryWriter bw, uint v) { bw.Write((byte)(v >> 24)); bw.Write((byte)((v >> 16) & 0xFF)); bw.Write((byte)((v >> 8) & 0xFF)); bw.Write((byte)(v & 0xFF)); }
        private static void PutBE32(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

        private static uint CalcTableChecksum(byte[] b, int off, int len)
        {
            uint sum = 0;
            int n = (len + 3) / 4;
            for (int i = 0; i < n; i++)
            {
                int idx = off + i * 4;
                uint w = ((uint)b[idx] << 24)
                    | (idx + 1 < off + len ? ((uint)b[idx + 1] << 16) : 0u)
                    | (idx + 2 < off + len ? ((uint)b[idx + 2] << 8) : 0u)
                    | (idx + 3 < off + len ? b[idx + 3] : 0u);
                sum = unchecked(sum + w);
            }
            return sum;
        }

        #endregion
    }
}

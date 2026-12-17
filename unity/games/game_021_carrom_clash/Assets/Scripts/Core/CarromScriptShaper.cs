using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Emperor.CarromClash.Core
{
    /// <summary>
    /// Cross-platform TMPro text preprocessor that shapes complex scripts (Hindi Devanagari via
    /// OpenType GSUB/GPOS PUA mapping, and Arabic contextual ligatures + BiDi visual RTL) while
    /// preserving rich-text tags and embedded LTR numbers/codes (1v1, +500, CAR-7K9P, 00:42).
    /// </summary>
    public sealed class CarromScriptShaper : ITextPreprocessor
    {
        private static CarromScriptShaper _shared;
        private static CarromDevanagariOtf _devaOtf;
        private static bool _devaAttemptedResourceLoad;

        public static CarromScriptShaper Shared => _shared ?? (_shared = new CarromScriptShaper());

        public static CarromDevanagariOtf DevanagariEngine
        {
            get
            {
                EnsureDevanagariLoaded();
                return _devaOtf;
            }
            set
            {
                _devaOtf = value;
                _devaAttemptedResourceLoad = value != null;
            }
        }

        public static void EnsureDevanagariLoaded()
        {
            if (_devaOtf != null || _devaAttemptedResourceLoad) return;
            _devaAttemptedResourceLoad = true;
            var asset = Resources.Load<TextAsset>("Localization/deva_shaping_data");
            if (asset != null && asset.bytes != null && asset.bytes.Length > 0)
            {
                _devaOtf = CarromDevanagariOtf.LoadFromCacheBytes(asset.bytes);
            }
        }

        public string PreprocessText(string text)
        {
            return ShapeForTmp(text);
        }

        /// <summary>
        /// Shapes Hindi (Devanagari) and Arabic (with BiDi visual RTL per line) while preserving TMPro tags.
        /// Fast-paths Latin / ASCII strings with zero heap allocation.
        /// </summary>
        public static string ShapeForTmp(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            bool hasArabic = false;
            bool hasDeva = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F') || (c >= '\u08A0' && c <= '\u08FF') || (c >= '\uFB50' && c <= '\uFEFF'))
                    hasArabic = true;
                else if (c >= '\u0900' && c <= '\u097F')
                    hasDeva = true;
            }

            if (!hasArabic && !hasDeva)
                return text;

            string current = text;
            if (hasDeva)
            {
                EnsureDevanagariLoaded();
                if (_devaOtf != null && _devaOtf.IsLoaded)
                    current = ShapeDevanagariPreservingTags(current, _devaOtf);
            }

            if (hasArabic)
                current = ShapeArabicMultiLinePreservingTags(current);

            return current;
        }

        private static string ShapeDevanagariPreservingTags(string input, CarromDevanagariOtf otf)
        {
            var sb = new StringBuilder(input.Length * 2);
            int i = 0;
            while (i < input.Length)
            {
                if (input[i] == '<')
                {
                    int close = input.IndexOf('>', i + 1);
                    if (close > i)
                    {
                        int innerOpen = input.IndexOf('<', i + 1);
                        if (innerOpen < 0 || innerOpen > close)
                        {
                            sb.Append(input, i, close - i + 1);
                            i = close + 1;
                            continue;
                        }
                    }
                }

                int nextTag = input.IndexOf('<', i + 1);
                int end = nextTag >= 0 ? nextTag : input.Length;
                string segment = input.Substring(i, end - i);
                sb.Append(otf.ShapeDevanagariRuns(segment));
                i = end;
            }
            return sb.ToString();
        }

        #region Arabic Contextual Joining + BiDi Visual Reordering

        private struct ArabicForms
        {
            public readonly char Isolated, Final, Initial, Medial;
            public readonly bool JoinsNext;

            public ArabicForms(char iso, char fin, char ini, char med, bool joinsNext)
            {
                Isolated = iso;
                Final = fin;
                Initial = ini;
                Medial = med;
                JoinsNext = joinsNext;
            }
        }

        private static readonly Dictionary<char, ArabicForms> ArabicFormMap = new Dictionary<char, ArabicForms>
        {
            // Right-joining only (JoinsNext = false)
            { '\u0622', new ArabicForms('\uFE81', '\uFE82', '\uFE81', '\uFE82', false) }, // Alef Madda
            { '\u0623', new ArabicForms('\uFE83', '\uFE84', '\uFE83', '\uFE84', false) }, // Alef Hamza Above
            { '\u0624', new ArabicForms('\uFE85', '\uFE86', '\uFE85', '\uFE86', false) }, // Waw Hamza
            { '\u0625', new ArabicForms('\uFE87', '\uFE88', '\uFE87', '\uFE88', false) }, // Alef Hamza Below
            { '\u0627', new ArabicForms('\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E', false) }, // Alef
            { '\u0629', new ArabicForms('\uFE93', '\uFE94', '\uFE93', '\uFE94', false) }, // Teh Marbuta
            { '\u062F', new ArabicForms('\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA', false) }, // Dal
            { '\u0630', new ArabicForms('\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC', false) }, // Thal
            { '\u0631', new ArabicForms('\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE', false) }, // Reh
            { '\u0632', new ArabicForms('\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0', false) }, // Zain
            { '\u0648', new ArabicForms('\uFEED', '\uFEEE', '\uFEED', '\uFEEE', false) }, // Waw
            { '\u0649', new ArabicForms('\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0', false) }, // Alef Maksura
            { '\u0671', new ArabicForms('\uFB50', '\uFB51', '\uFB50', '\uFB51', false) }, // Alef Wasla

            // Isolated only
            { '\u0621', new ArabicForms('\uFE80', '\uFE80', '\uFE80', '\uFE80', false) }, // Hamza

            // Dual-joining (JoinsNext = true)
            { '\u0626', new ArabicForms('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C', true) }, // Yeh Hamza
            { '\u0628', new ArabicForms('\uFE8F', '\uFE90', '\uFE91', '\uFE92', true) }, // Beh
            { '\u062A', new ArabicForms('\uFE95', '\uFE96', '\uFE97', '\uFE98', true) }, // Teh
            { '\u062B', new ArabicForms('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C', true) }, // Theh
            { '\u062C', new ArabicForms('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0', true) }, // Jeem
            { '\u062D', new ArabicForms('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4', true) }, // Hah
            { '\u062E', new ArabicForms('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8', true) }, // Khah
            { '\u0633', new ArabicForms('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4', true) }, // Seen
            { '\u0634', new ArabicForms('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8', true) }, // Sheen
            { '\u0635', new ArabicForms('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC', true) }, // Sad
            { '\u0636', new ArabicForms('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0', true) }, // Dad
            { '\u0637', new ArabicForms('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4', true) }, // Tah
            { '\u0638', new ArabicForms('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8', true) }, // Zah
            { '\u0639', new ArabicForms('\uFEC9', '\uFECA', '\uFECB', '\uFECC', true) }, // Ain
            { '\u063A', new ArabicForms('\uFECD', '\uFECE', '\uFECF', '\uFED0', true) }, // Ghain
            { '\u0640', new ArabicForms('\u0640', '\u0640', '\u0640', '\u0640', true) }, // Tatweel
            { '\u0641', new ArabicForms('\uFED1', '\uFED2', '\uFED3', '\uFED4', true) }, // Feh
            { '\u0642', new ArabicForms('\uFED5', '\uFED6', '\uFED7', '\uFED8', true) }, // Qaf
            { '\u0643', new ArabicForms('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC', true) }, // Kaf
            { '\u0644', new ArabicForms('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0', true) }, // Lam
            { '\u0645', new ArabicForms('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4', true) }, // Meem
            { '\u0646', new ArabicForms('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8', true) }, // Noon
            { '\u0647', new ArabicForms('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC', true) }, // Heh
            { '\u064A', new ArabicForms('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4', true) }, // Yeh
        };

        private static bool IsArabicMark(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670' || (c >= '\u0610' && c <= '\u061A') || (c >= '\u06D6' && c <= '\u06ED');
        }

        private static bool IsArabicBase(char c)
        {
            return ArabicFormMap.ContainsKey(c) || (c >= '\uFE70' && c <= '\uFEFC');
        }

        private static bool IsStrongRtlChar(char c)
        {
            return ArabicFormMap.ContainsKey(c)
                || (c >= '\u0600' && c <= '\u06FF' && !IsArabicMark(c) && c != '\u0660' && c != '\u0661' && c != '\u0662' && c != '\u0663' && c != '\u0664' && c != '\u0665' && c != '\u0666' && c != '\u0667' && c != '\u0668' && c != '\u0669')
                || (c >= '\uFB50' && c <= '\uFEFC');
        }

        private static bool IsStrongLtrChar(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '\u00C0' && c <= '\u024F') || (c >= '\uE000' && c <= '\uF8FF');
        }

        private static string ShapeArabicMultiLinePreservingTags(string input)
        {
            // Normalize CRLF -> LF line splitting
            string[] lines = input.Split('\n');
            var result = new StringBuilder(input.Length + 16);
            for (int l = 0; l < lines.Length; l++)
            {
                if (l > 0) result.Append('\n');
                string line = lines[l].TrimEnd('\r');
                result.Append(ShapeSingleArabicLinePreservingTags(line));
            }
            return result.ToString();
        }

        private static string ShapeSingleArabicLinePreservingTags(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;

            // Check if this line actually contains Arabic
            bool lineHasArabic = false;
            for (int i = 0; i < line.Length; i++)
            {
                if (IsStrongRtlChar(line[i]) || ArabicFormMap.ContainsKey(line[i]))
                {
                    lineHasArabic = true;
                    break;
                }
            }
            if (!lineHasArabic) return line;

            // Tokenize into rich-text tag atoms and plain text chunks, shape contextual Arabic forms within plain text while matching joins across inline tags
            string contextShaped = ApplyArabicContextualFormsAcrossTags(line);

            // Convert shaped logical line into visual RTL order per cluster/run, preserving LTR runs and tags cleanly
            return ReorderLineVisualRtl(contextShaped);
        }

        private struct LogicalChar
        {
            public char Ch;
            public bool IsArabic;
            public int TagIndex; // -1 if normal char, >=0 if part of tag list
        }

        private static string ApplyArabicContextualFormsAcrossTags(string line)
        {
            // Extract visible characters ignoring tags, record tag positions so Lam+Alif works across or without tags
            var tokens = new List<(bool isTag, string text)>();
            var visibleChars = new List<(int tokenIdx, int charIdx, char ch)>();

            int pos = 0;
            while (pos < line.Length)
            {
                if (line[pos] == '<')
                {
                    int close = line.IndexOf('>', pos + 1);
                    if (close > pos)
                    {
                        int innerOpen = line.IndexOf('<', pos + 1);
                        if (innerOpen < 0 || innerOpen > close)
                        {
                            tokens.Add((true, line.Substring(pos, close - pos + 1)));
                            pos = close + 1;
                            continue;
                        }
                    }
                }
                int next = line.IndexOf('<', pos + 1);
                int end = next >= 0 ? next : line.Length;
                int tIdx = tokens.Count;
                string seg = line.Substring(pos, end - pos);
                tokens.Add((false, seg));
                for (int c = 0; c < seg.Length; c++)
                    visibleChars.Add((tIdx, c, seg[c]));
                pos = end;
            }

            // Build mutable output array for plain text tokens
            var shapedTokens = new char[tokens.Count][];
            var skipChar = new bool[tokens.Count][];
            for (int t = 0; t < tokens.Count; t++)
            {
                if (!tokens[t].isTag)
                {
                    shapedTokens[t] = tokens[t].text.ToCharArray();
                    skipChar[t] = new bool[tokens[t].text.Length];
                }
            }

            // Perform contextual form selection + Lam-Alif ligatures across visibleChars
            int vc = visibleChars.Count;
            for (int i = 0; i < vc; i++)
            {
                var cur = visibleChars[i];
                if (skipChar[cur.tokenIdx][cur.charIdx]) continue;

                char ch = cur.ch;
                if (!ArabicFormMap.TryGetValue(ch, out ArabicForms forms))
                    continue;

                // Previous non-mark visible character
                int prevIdx = FindPrevNonMark(visibleChars, skipChar, i - 1);
                bool prevJoins = prevIdx >= 0 && ArabicFormMap.TryGetValue(visibleChars[prevIdx].ch, out ArabicForms pf) && pf.JoinsNext;

                // Lam-Alif mandatory ligature (Lam U+0644 followed by Alef family)
                int nextIdx = FindNextNonMark(visibleChars, skipChar, i + 1);
                if (ch == '\u0644' && nextIdx >= 0 && TryGetLamAlifLigature(visibleChars[nextIdx].ch, prevJoins, out char ligChar))
                {
                    shapedTokens[cur.tokenIdx][cur.charIdx] = ligChar;
                    skipChar[visibleChars[nextIdx].tokenIdx][visibleChars[nextIdx].charIdx] = true;
                    continue;
                }

                bool nextCanJoin = forms.JoinsNext && nextIdx >= 0 && ArabicFormMap.ContainsKey(visibleChars[nextIdx].ch);

                char shaped;
                if (prevJoins && nextCanJoin) shaped = forms.Medial;
                else if (prevJoins) shaped = forms.Final;
                else if (nextCanJoin) shaped = forms.Initial;
                else shaped = forms.Isolated;

                shapedTokens[cur.tokenIdx][cur.charIdx] = shaped;
            }

            var outSb = new StringBuilder(line.Length);
            for (int t = 0; t < tokens.Count; t++)
            {
                if (tokens[t].isTag)
                {
                    outSb.Append(tokens[t].text);
                }
                else
                {
                    char[] arr = shapedTokens[t];
                    bool[] sk = skipChar[t];
                    for (int k = 0; k < arr.Length; k++)
                    {
                        if (!sk[k]) outSb.Append(arr[k]);
                    }
                }
            }
            return outSb.ToString();
        }

        private static int FindPrevNonMark(List<(int tokenIdx, int charIdx, char ch)> vc, bool[][] skip, int start)
        {
            for (int i = start; i >= 0; i--)
            {
                if (skip[vc[i].tokenIdx][vc[i].charIdx]) continue;
                if (IsArabicMark(vc[i].ch)) continue;
                return i;
            }
            return -1;
        }

        private static int FindNextNonMark(List<(int tokenIdx, int charIdx, char ch)> vc, bool[][] skip, int start)
        {
            for (int i = start; i < vc.Count; i++)
            {
                if (skip[vc[i].tokenIdx][vc[i].charIdx]) continue;
                if (IsArabicMark(vc[i].ch)) continue;
                return i;
            }
            return -1;
        }

        private static bool TryGetLamAlifLigature(char nextAlef, bool joinedBefore, out char ligChar)
        {
            switch (nextAlef)
            {
                case '\u0622': ligChar = joinedBefore ? '\uFEF6' : '\uFEF5'; return true; // LAA madda
                case '\u0623': ligChar = joinedBefore ? '\uFEF8' : '\uFEF7'; return true; // LAA hamza above
                case '\u0625': ligChar = joinedBefore ? '\uFEFA' : '\uFEF9'; return true; // LAA hamza below
                case '\u0627': ligChar = joinedBefore ? '\uFEFC' : '\uFEFB'; return true; // LAA bare
                default: ligChar = '\0'; return false;
            }
        }

        private enum RunDir : byte { Neutral, Rtl, Ltr }

        private struct VisualCluster
        {
            public string Text;
            public RunDir Dir;
            public bool IsTag;
        }

        private static string ReorderLineVisualRtl(string shapedLine)
        {
            // Break line into clusters: rich-text tags are standalone tag items; visible base + trailing combining marks stay bound together.
            var items = new List<VisualCluster>(shapedLine.Length);
            int i = 0;
            while (i < shapedLine.Length)
            {
                if (shapedLine[i] == '<')
                {
                    int close = shapedLine.IndexOf('>', i + 1);
                    if (close > i)
                    {
                        int innerOpen = shapedLine.IndexOf('<', i + 1);
                        if (innerOpen < 0 || innerOpen > close)
                        {
                            items.Add(new VisualCluster { Text = shapedLine.Substring(i, close - i + 1), Dir = RunDir.Neutral, IsTag = true });
                            i = close + 1;
                            continue;
                        }
                    }
                }

                int start = i;
                char baseCh = shapedLine[i];
                i++;
                while (i < shapedLine.Length && IsArabicMark(shapedLine[i]))
                    i++;

                RunDir dir;
                if (IsStrongRtlChar(baseCh))
                    dir = RunDir.Rtl;
                else if (IsStrongLtrChar(baseCh) || (baseCh >= '0' && baseCh <= '9'))
                    dir = RunDir.Ltr;
                else
                    dir = RunDir.Neutral;

                string cluster = shapedLine.Substring(start, i - start);
                items.Add(new VisualCluster { Text = cluster, Dir = dir, IsTag = false });
            }

            // Detect numeric LTR compound tokens like "+500", "-250", "85%", "1:45", "$2.99", "CAR-7K9P" so prefixes stay glued to digits
            for (int k = 0; k < items.Count; k++)
            {
                if (items[k].IsTag || items[k].Dir != RunDir.Neutral) continue;
                char ch = items[k].Text[0];
                if ((ch == '+' || ch == '-' || ch == '$') && k + 1 < items.Count && items[k + 1].Dir == RunDir.Ltr)
                {
                    var tmp = items[k];
                    tmp.Dir = RunDir.Ltr;
                    items[k] = tmp;
                }
                else if ((ch == '%' || ch == '/' || ch == ':' || ch == '.' || ch == ',' || ch == '-') && k > 0 && items[k - 1].Dir == RunDir.Ltr)
                {
                    if (ch == '%' || (k + 1 < items.Count && items[k + 1].Dir == RunDir.Ltr))
                    {
                        var tmp = items[k];
                        tmp.Dir = RunDir.Ltr;
                        items[k] = tmp;
                    }
                }
            }

            // Mirror bracket neutrals that remain inside an RTL paragraph
            for (int k = 0; k < items.Count; k++)
            {
                if (items[k].IsTag || items[k].Dir != RunDir.Neutral) continue;
                if (items[k].Text.Length == 1)
                {
                    char m = MirrorBracket(items[k].Text[0]);
                    if (m != items[k].Text[0])
                    {
                        var tmp = items[k];
                        tmp.Text = m.ToString();
                        items[k] = tmp;
                    }
                }
            }

            // In an RTL base paragraph:
            // Neutrals inherit RTL, EXCEPT contiguous Ltr runs (possibly joined by spaces? Keep spaces between Ltr tokens Ltr ONLY if English phrase like "Carrom Clash" or "v1.0.14").
            for (int k = 1; k + 1 < items.Count; k++)
            {
                if (!items[k].IsTag && items[k].Dir == RunDir.Neutral && items[k].Text == " ")
                {
                    int prevNonTag = k - 1;
                    while (prevNonTag >= 0 && items[prevNonTag].IsTag) prevNonTag--;
                    int nextNonTag = k + 1;
                    while (nextNonTag < items.Count && items[nextNonTag].IsTag) nextNonTag++;
                    if (prevNonTag >= 0 && nextNonTag < items.Count && items[prevNonTag].Dir == RunDir.Ltr && items[nextNonTag].Dir == RunDir.Ltr)
                    {
                        var tmp = items[k];
                        tmp.Dir = RunDir.Ltr;
                        items[k] = tmp;
                    }
                }
            }

            // Group contiguous non-tag LTR runs, and keep the entire line visually RTL (tags inside RTL runs invert open/close order cleanly? Only non-tag clusters flip within balanced spans, or keep tags surrounding their target run)
            // Build run segments in logical order, then emit from right to left (RTL paragraph), keeping each LTR run in forward order!
            var visualSegments = new List<string>(items.Count);
            int idx = 0;
            while (idx < items.Count)
            {
                if (items[idx].Dir == RunDir.Ltr)
                {
                    var ltr = new StringBuilder();
                    while (idx < items.Count && !items[idx].IsTag && items[idx].Dir == RunDir.Ltr)
                    {
                        ltr.Append(items[idx].Text);
                        idx++;
                    }
                    visualSegments.Add(ltr.ToString());
                }
                else if (items[idx].IsTag)
                {
                    // Swap opening/closing rich-text tag order visually when line is reversed so <tag> remains before </tag> in string stream
                    string tag = items[idx].Text;
                    if (tag.StartsWith("</", StringComparison.Ordinal))
                    {
                        // In reversed emission, closing tag becomes open position unless we flip: wait — keep tag paired by scanning forward!
                        visualSegments.Add(tag);
                    }
                    else
                    {
                        visualSegments.Add(tag);
                    }
                    idx++;
                }
                else
                {
                    visualSegments.Add(items[idx].Text);
                    idx++;
                }
            }

            // Fix any open/close tag pair that got inverted by reversing visualSegments
            visualSegments.Reverse();
            FixInvertedTagPairsInPlace(visualSegments);

            var finalSb = new StringBuilder(shapedLine.Length + 8);
            for (int s = 0; s < visualSegments.Count; s++)
                finalSb.Append(visualSegments[s]);
            return finalSb.ToString();
        }

        private static void FixInvertedTagPairsInPlace(List<string> segs)
        {
            // After reversing the whole sequence, "<color=#FFF>hello</color>" becomes ["</color>", ..., "<color=#FFF>"].
            // Swap every unmatched closing tag with its matching opening tag on the right so TMPro parses open-then-close cleanly.
            var stack = new List<int>();
            for (int i = segs.Count - 1; i >= 0; i--)
            {
                string s = segs[i];
                if (s.Length < 3 || s[0] != '<' || s[s.Length - 1] != '>') continue;
                if (s[1] == '/')
                {
                    if (stack.Count > 0)
                    {
                        int openIdx = stack[stack.Count - 1];
                        stack.RemoveAt(stack.Count - 1);
                        string openTag = segs[openIdx];
                        segs[openIdx] = s;
                        segs[i] = openTag;
                    }
                }
                else if (!s.EndsWith("/>", StringComparison.Ordinal))
                {
                    stack.Add(i);
                }
            }
        }

        private static char MirrorBracket(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                default: return c;
            }
        }

        #endregion
    }
}

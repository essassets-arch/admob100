using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.Core.UI
{
    public struct EssSocialHudTheme
    {
        public Color PanelBg;
        public Color HeaderBg;
        public Color Accent;
        public Color AccentSecondary;
        public Color TextPrimary;
        public Color TextMuted;
        public Color ButtonBg;
        public Color Danger;
        public string GiftIconResourcePath;
        public string ToggleIconResourcePath;
    }

    /// <summary>
    /// Universal corner-docked `@ess/game-social-hud` live in-match chat, 6-slot approved cultural
    /// audio/meme soundboard, throwable 3D gifts, Under-13 safe toggle, 1-tap Mute & 15-message Report HUD.
    /// Styled per-game via `EssSocialHudTheme` (Dark Walnut/Brass for Carrom vs. Kyoto Washi/Indigo for Nonogram).
    /// Strictly 1 MonoBehaviour per file, zero raw Unicode emojis, zero board overlap when collapsed.
    /// </summary>
    public class EssGameSocialHud : MonoBehaviour
    {
        private EssSocialChatEngine _engine;
        private EssSocialHudTheme _theme;
        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;

        private GameObject _drawerRoot;
        private GameObject _toastPill;
        private TMP_Text _toastText;
        private Image _toastGiftIcon;
        private TMP_Text _toggleBtnLabel;
        private TMP_Text _muteBtnLabel;
        private TMP_Text _safeBtnLabel;
        private TMP_Text _feedText;
        private TMP_InputField _chatInput;
        private GameObject _quickTabRoot;
        private GameObject _audioTabRoot;
        private GameObject _giftTabRoot;
        private Button _openBtn;

        private string _activeRoomId = "table";
        private string _opponentId = "rival";
        private string _localPlayerName = "You";
        private float _toastHideAt = -1f;
        private int _unreadCount = 0;

        public EssSocialChatEngine Engine => _engine;

        public event Action<string, bool> OnSendChatRequested;
        public event Action<string> OnSendAudioMemeRequested;
        public event Action<string> OnSendGiftRequested;
        public event Action<EssSocialReportPayload> OnReportSubmitted;
        public event Action<string> OnPlayLocalAudioClip;

        public void Initialize(
            Transform parent,
            string gameId,
            EssSocialHudTheme theme,
            TMP_FontAsset fontDisplay,
            TMP_FontAsset fontBody,
            TMP_FontAsset fontMono,
            Vector2 cornerAnchorMin,
            Vector2 cornerAnchorMax)
        {
            _engine = new EssSocialChatEngine(gameId);
            _theme = theme;
            _fontDisplay = fontDisplay != null ? fontDisplay : TMP_Settings.defaultFontAsset;
            _fontBody = fontBody != null ? fontBody : _fontDisplay;
            _fontMono = fontMono != null ? fontMono : _fontBody;

            BuildHudHierarchy(parent, cornerAnchorMin, cornerAnchorMax);
            RefreshFeedText();
        }

        public void ConfigureMatchContext(string roomId, string localPlayerName, string opponentId, bool under13SafeChat)
        {
            _activeRoomId = string.IsNullOrEmpty(roomId) ? "table" : roomId;
            _localPlayerName = string.IsNullOrEmpty(localPlayerName) ? "You" : localPlayerName;
            _opponentId = string.IsNullOrEmpty(opponentId) ? "rival" : opponentId;
            if (_engine != null) _engine.IsUnder13SafeChat = under13SafeChat;
            RefreshControlLabels();
            SetDrawerOpen(false);
        }

        public void ApplyRemoteAudioCatalog(List<EssAudioMemeSlot> slots, bool globalKillSwitch)
        {
            if (_engine == null) return;
            _engine.GlobalAudioKillSwitch = globalKillSwitch;
            if (slots == null || slots.Count == 0) return;

            // Merge remote approval/kill-switch state without wiping already-bound built-in soundboard slots!
            for (int i = 0; i < slots.Count; i++)
            {
                var remote = slots[i];
                if (remote == null || string.IsNullOrEmpty(remote.clipId)) continue;
                bool matched = false;
                for (int j = 0; j < _engine.ApprovedAudioSlots.Count; j++)
                {
                    if (_engine.ApprovedAudioSlots[j].clipId == remote.clipId)
                    {
                        _engine.ApprovedAudioSlots[j].approved = remote.approved;
                        _engine.ApprovedAudioSlots[j].killSwitched = remote.killSwitched;
                        if (!string.IsNullOrEmpty(remote.title)) _engine.ApprovedAudioSlots[j].title = remote.title;
                        matched = true;
                        break;
                    }
                }
                if (!matched && _engine.ApprovedAudioSlots.Count < 12)
                {
                    _engine.ApprovedAudioSlots.Add(remote);
                }
            }
        }

        public void ReceiveRemoteChat(string senderId, string senderName, string text, string kind = "chat")
        {
            if (_engine == null || _engine.IsSenderMuted(senderId)) return;
            _engine.RecordEntry(senderId, senderName, text, kind);
            RefreshFeedText();
            if (_drawerRoot == null || !_drawerRoot.activeSelf)
            {
                _unreadCount++;
                RefreshToggleBadge();
            }
            ShowFloatingToast($"{senderName}: {text}", showGiftIcon: kind == "gift");
        }

        public void ReceiveRemoteAudioMeme(string senderId, string senderName, string clipTitle)
        {
            if (_engine == null || _engine.GlobalAudioKillSwitch || _engine.IsSenderMuted(senderId)) return;
            _engine.RecordEntry(senderId, senderName, $"[AUDIO] {clipTitle}", "audio");
            RefreshFeedText();
            ShowFloatingToast($"{senderName} PLAYED: {clipTitle}", showGiftIcon: false);
        }

        public void ReceiveRemoteGift(string senderId, string senderName, string giftLabel)
        {
            if (_engine == null || _engine.IsSenderMuted(senderId)) return;
            _engine.RecordEntry(senderId, senderName, $"SENT GIFT: {giftLabel}", "gift");
            RefreshFeedText();
            ShowFloatingToast($"{senderName} SENT {giftLabel.ToUpperInvariant()}!", showGiftIcon: true);
        }

        public void SetDrawerOpen(bool open)
        {
            if (_drawerRoot != null) _drawerRoot.SetActive(open);
            if (open)
            {
                _unreadCount = 0;
                RefreshToggleBadge();
                RefreshFeedText();
            }
        }

        private void Update()
        {
            if (_toastPill != null && _toastPill.activeSelf && _toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
            {
                _toastPill.SetActive(false);
                _toastHideAt = -1f;
            }
        }

        private void ShowFloatingToast(string msg, bool showGiftIcon)
        {
            if (_toastPill == null || _toastText == null) return;
            _toastText.text = msg;
            if (_toastGiftIcon != null) _toastGiftIcon.gameObject.SetActive(showGiftIcon && _toastGiftIcon.sprite != null);
            _toastPill.SetActive(true);
            _toastHideAt = Time.unscaledTime + 3.2f;
        }

        private void RefreshToggleBadge()
        {
            if (_toggleBtnLabel == null) return;
            _toggleBtnLabel.text = _unreadCount > 0 ? $"CHAT ({_unreadCount})" : "CHAT";
        }

        private void RefreshControlLabels()
        {
            if (_engine == null) return;
            if (_muteBtnLabel != null)
                _muteBtnLabel.text = _engine.IsSenderMuted(_opponentId) ? "UNMUTE" : "MUTE";
            if (_safeBtnLabel != null)
                _safeBtnLabel.text = _engine.IsUnder13SafeChat ? "SAFE: ON" : "SAFE: OFF";
            if (_chatInput != null)
                _chatInput.interactable = !_engine.IsUnder13SafeChat;
        }

        private void RefreshFeedText()
        {
            if (_feedText == null || _engine == null) return;
            if (_engine.History.Count == 0)
            {
                _feedText.text = "LIVE TABLE CHAT · EN/HI/GU FILTER & 1-TAP REPORT ACTIVE";
                return;
            }
            var lines = new List<string>(_engine.History.Count);
            int start = Math.Max(0, _engine.History.Count - 6);
            for (int i = start; i < _engine.History.Count; i++)
            {
                var e = _engine.History[i];
                lines.Add($"{e.senderName}: {e.text}");
            }
            _feedText.text = string.Join("\n", lines);
        }

        private void HandleLocalQuickOrChat(string raw, bool isQuick)
        {
            if (_engine == null) return;
            if (!_engine.TryPrepareChatSend(raw, isQuick, Time.unscaledTime, out string clean, out string reject))
            {
                ShowFloatingToast($"BLOCKED: {reject.Replace('_', ' ')}", false);
                return;
            }
            _engine.RecordEntry("self", _localPlayerName, clean, isQuick ? "quick" : "chat");
            RefreshFeedText();
            ShowFloatingToast($"YOU: {clean}", false);
            OnSendChatRequested?.Invoke(clean, isQuick);
        }

        private void HandleLocalAudioMeme(string clipId)
        {
            if (_engine == null) return;
            if (!_engine.TryTriggerAudioMeme(clipId, Time.unscaledTime, out var slot, out string reject))
            {
                ShowFloatingToast($"AUDIO: {reject.Replace('_', ' ')}", false);
                return;
            }
            _engine.RecordEntry("self", _localPlayerName, $"[AUDIO] {slot.title}", "audio");
            RefreshFeedText();
            ShowFloatingToast($"AUDIO: {slot.title.ToUpperInvariant()} ({slot.language})", false);
            OnPlayLocalAudioClip?.Invoke(slot.clipId);
            OnSendAudioMemeRequested?.Invoke(slot.clipId);
        }

        private void HandleLocalGift(string giftId)
        {
            if (_engine == null) return;
            if (!_engine.TryTriggerGift(giftId, Time.unscaledTime, out var gift, out string reject))
            {
                ShowFloatingToast($"GIFT: {reject.Replace('_', ' ')}", false);
                return;
            }
            _engine.RecordEntry("self", _localPlayerName, $"SENT {gift.label.ToUpperInvariant()}", "gift");
            RefreshFeedText();
            ShowFloatingToast($"THREW {gift.label.ToUpperInvariant()} TO TABLE!", true);
            OnSendGiftRequested?.Invoke(gift.giftId);
        }

        private void BuildHudHierarchy(Transform parent, Vector2 cornerMin, Vector2 cornerMax)
        {
            var rootGo = new GameObject("EssGameSocialHudRoot", typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Corner-Docked Floating Toggle Pill (NEVER covers central game board!)
            _openBtn = MakeButton(rootGo.transform, "SocialHudTogglePill", "CHAT", _theme.HeaderBg, _theme.Accent, _theme.TextPrimary, 18, cornerMin, cornerMax, () =>
            {
                SetDrawerOpen(_drawerRoot == null || !_drawerRoot.activeSelf);
            }, out _toggleBtnLabel);
            if (!string.IsNullOrEmpty(_theme.ToggleIconResourcePath))
            {
                Sprite toggleSp = Resources.Load<Sprite>(_theme.ToggleIconResourcePath);
                if (toggleSp != null)
                {
                    var icGo = new GameObject("ToggleIcon3D", typeof(RectTransform), typeof(Image));
                    icGo.transform.SetParent(_openBtn.transform, false);
                    var irt = icGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.06f, 0.12f);
                    irt.anchorMax = new Vector2(0.36f, 0.88f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                    var img = icGo.GetComponent<Image>();
                    img.sprite = toggleSp;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    var lrt = _toggleBtnLabel.GetComponent<RectTransform>();
                    lrt.anchorMin = new Vector2(0.36f, 0.06f);
                    lrt.anchorMax = new Vector2(0.96f, 0.94f);
                }
            }

            // 2. Non-blocking Floating Message / Gift Toast Banner (top-center under match HUD)
            _toastPill = MakePanel(rootGo.transform, "SocialHudToast", new Vector2(0.10f, 0.785f), new Vector2(0.90f, 0.832f), _theme.HeaderBg, _theme.Accent, raycast: false);
            var giftIconGo = new GameObject("GiftIcon3D", typeof(RectTransform), typeof(Image));
            giftIconGo.transform.SetParent(_toastPill.transform, false);
            var girt = giftIconGo.GetComponent<RectTransform>();
            girt.anchorMin = new Vector2(0.02f, 0.08f);
            girt.anchorMax = new Vector2(0.12f, 0.92f);
            girt.offsetMin = Vector2.zero;
            girt.offsetMax = Vector2.zero;
            _toastGiftIcon = giftIconGo.GetComponent<Image>();
            _toastGiftIcon.preserveAspect = true;
            _toastGiftIcon.raycastTarget = false;
            if (!string.IsNullOrEmpty(_theme.GiftIconResourcePath))
            {
                _toastGiftIcon.sprite = Resources.Load<Sprite>(_theme.GiftIconResourcePath);
            }
            giftIconGo.SetActive(false);
            _toastText = MakeText(_toastPill.transform, "ToastText", "", _fontMono, 18, _theme.TextPrimary, TextAlignmentOptions.Center, new Vector2(0.12f, 0.04f), new Vector2(0.96f, 0.96f));
            _toastPill.SetActive(false);

            // 3. Calm Low-Contrast Glass Social Popover (Soundboard-First, blends cleanly with board!)
            Color softBorder = new Color(_theme.Accent.r, _theme.Accent.g, _theme.Accent.b, 0.30f);
            Color softTabBg = new Color(_theme.ButtonBg.r, _theme.ButtonBg.g, _theme.ButtonBg.b, 0.72f);
            _drawerRoot = MakePanel(rootGo.transform, "SocialHudDrawer", new Vector2(0.035f, 0.024f), new Vector2(0.965f, 0.435f), _theme.PanelBg, softBorder, raycast: true);

            // Header Row: Title + Mute + Safe + Report + Close (low-contrast muted chrome)
            var head = MakePanel(_drawerRoot.transform, "DrawerHead", new Vector2(0.015f, 0.840f), new Vector2(0.985f, 0.980f), _theme.HeaderBg, Color.clear, raycast: false);
            MakeText(head.transform, "HeadTitle", "SOUND & CHAT", _fontDisplay, 19, _theme.TextPrimary, TextAlignmentOptions.MidlineLeft, new Vector2(0.025f, 0f), new Vector2(0.40f, 1f));

            MakeButton(head.transform, "MuteBtn", "MUTE", softTabBg, softBorder, _theme.TextPrimary, 14, new Vector2(0.42f, 0.16f), new Vector2(0.57f, 0.84f), () =>
            {
                bool muted = _engine.ToggleMuteSender(_opponentId);
                RefreshControlLabels();
                ShowFloatingToast(muted ? "OPPONENT MUTED" : "OPPONENT UNMUTED", false);
            }, out _muteBtnLabel);

            MakeButton(head.transform, "SafeBtn", "SAFE: OFF", softTabBg, softBorder, _theme.TextPrimary, 13, new Vector2(0.58f, 0.16f), new Vector2(0.74f, 0.84f), () =>
            {
                _engine.IsUnder13SafeChat = !_engine.IsUnder13SafeChat;
                RefreshControlLabels();
            }, out _safeBtnLabel);

            MakeButton(head.transform, "ReportBtn", "REPORT", new Color(_theme.Danger.r, _theme.Danger.g, _theme.Danger.b, 0.68f), Color.clear, _theme.TextPrimary, 13, new Vector2(0.75f, 0.16f), new Vector2(0.89f, 0.84f), () =>
            {
                var snap = _engine.BuildReportSnapshot(_activeRoomId, _opponentId, "in_match_report");
                OnReportSubmitted?.Invoke(snap);
                ShowFloatingToast($"REPORT FILED ({snap.last15Messages.Count} MSGS SNAPSHOTTED)", false);
            }, out _);

            MakeButton(head.transform, "CloseBtn", "X", softTabBg, softBorder, _theme.TextPrimary, 16, new Vector2(0.90f, 0.16f), new Vector2(0.985f, 0.84f), () => SetDrawerOpen(false), out _);

            // Live Compact Feed Strip (subtle translucent strip)
            var feedBox = MakePanel(_drawerRoot.transform, "FeedBox", new Vector2(0.02f, 0.665f), new Vector2(0.98f, 0.825f), new Color(_theme.HeaderBg.r, _theme.HeaderBg.g, _theme.HeaderBg.b, 0.55f), Color.clear, raycast: false);
            _feedText = MakeText(feedBox.transform, "FeedTxt", "", _fontBody, 15, _theme.TextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0.025f, 0.06f), new Vector2(0.975f, 0.94f));
            _feedText.textWrappingMode = TextWrappingModes.Normal;

            // 3 Calm Tabs (SOUNDBOARD FIRST -> QUICK CHAT -> GIFTS)
            MakeButton(_drawerRoot.transform, "TabAudio", "SOUNDS (12)", softTabBg, softBorder, _theme.Accent, 15, new Vector2(0.02f, 0.555f), new Vector2(0.355f, 0.650f), () => SwitchDrawerTab(1), out _);
            MakeButton(_drawerRoot.transform, "TabQuick", "QUICK CHAT", softTabBg, softBorder, _theme.TextPrimary, 15, new Vector2(0.370f, 0.555f), new Vector2(0.680f, 0.650f), () => SwitchDrawerTab(0), out _);
            MakeButton(_drawerRoot.transform, "TabGifts", "GIFTS", softTabBg, softBorder, _theme.TextPrimary, 15, new Vector2(0.695f, 0.555f), new Vector2(0.980f, 0.650f), () => SwitchDrawerTab(2), out _);

            // Tab 0: 6 Quick-Chat Preset Chips + Compact Free-Text Bar
            _quickTabRoot = MakeContainer(_drawerRoot.transform, "QuickTab", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.540f));
            for (int i = 0; i < Math.Min(6, _engine.QuickChatPresets.Length); i++)
            {
                string preset = _engine.QuickChatPresets[i];
                int col = i % 3;
                int row = i / 3;
                float x0 = col * 0.338f;
                float y0 = row == 0 ? 0.68f : 0.36f;
                MakeButton(_quickTabRoot.transform, $"Quick_{i}", preset, softTabBg, softBorder, _theme.TextPrimary, 15,
                    new Vector2(x0, y0), new Vector2(x0 + 0.322f, y0 + 0.28f), () => HandleLocalQuickOrChat(preset, isQuick: true), out _);
            }

            // Free-text input row
            var inpBg = MakePanel(_quickTabRoot.transform, "ChatInputBg", new Vector2(0f, 0.02f), new Vector2(0.76f, 0.30f), _theme.HeaderBg, softBorder, raycast: true);
            _chatInput = inpBg.AddComponent<TMP_InputField>();
            var textArea = MakeContainer(inpBg.transform, "TextArea", new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            textArea.AddComponent<RectMask2D>();
            var ph = MakeText(textArea.transform, "Placeholder", "Say something nice...", _fontBody, 16, _theme.TextMuted, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);
            var txt = MakeText(textArea.transform, "Text", "", _fontBody, 17, _theme.TextPrimary, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);
            _chatInput.textViewport = textArea.GetComponent<RectTransform>();
            _chatInput.textComponent = txt;
            _chatInput.placeholder = ph;
            _chatInput.characterLimit = 120;
            _chatInput.targetGraphic = inpBg.GetComponent<Image>();

            MakeButton(_quickTabRoot.transform, "SendBtn", "SEND", new Color(_theme.AccentSecondary.r, _theme.AccentSecondary.g, _theme.AccentSecondary.b, 0.85f), Color.clear, Color.white, 16, new Vector2(0.78f, 0.02f), new Vector2(1f, 0.30f), () =>
            {
                if (_chatInput == null) return;
                string v = _chatInput.text;
                _chatInput.text = "";
                HandleLocalQuickOrChat(v, isQuick: false);
            }, out _);
            _quickTabRoot.SetActive(false);

            // Tab 1 (DEFAULT OPEN): 12-Slot Soundboard Grid (4 cols x 3 rows — Voice Memes + Studio Sound Stingers!)
            _audioTabRoot = MakeContainer(_drawerRoot.transform, "AudioTab", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.540f));
            int audioCount = Math.Min(12, _engine.ApprovedAudioSlots.Count);
            int cols = audioCount > 6 ? 4 : 3;
            int rows = audioCount > 6 ? 3 : 2;
            float cellW = (1f - (cols - 1) * 0.016f) / cols;
            float cellH = (1f - (rows - 1) * 0.035f) / rows;
            for (int i = 0; i < audioCount; i++)
            {
                var slot = _engine.ApprovedAudioSlots[i];
                int col = i % cols;
                int row = i / cols;
                float x0 = col * (cellW + 0.016f);
                float y1 = 1f - row * (cellH + 0.035f);
                float y0 = y1 - cellH;
                string cid = slot.clipId;
                Color slotBorder = slot.language == "SFX"
                    ? new Color(_theme.AccentSecondary.r, _theme.AccentSecondary.g, _theme.AccentSecondary.b, 0.35f)
                    : softBorder;
                MakeButton(_audioTabRoot.transform, $"Audio_{i}", slot.title, softTabBg, slotBorder, _theme.TextPrimary, 13,
                    new Vector2(x0, y0), new Vector2(x0 + cellW, y1), () => HandleLocalAudioMeme(cid), out _);
            }
            _audioTabRoot.SetActive(true);

            // Tab 2: 3 Throwable 3D Table Gifts
            _giftTabRoot = MakeContainer(_drawerRoot.transform, "GiftTab", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.540f));
            for (int i = 0; i < Math.Min(3, _engine.GiftCatalog.Count); i++)
            {
                var gift = _engine.GiftCatalog[i];
                float x0 = i * 0.338f;
                string gid = gift.giftId;
                var btn = MakeButton(_giftTabRoot.transform, $"Gift_{i}", $"{gift.label}\n{gift.coinCost} COINS", _theme.ButtonBg, _theme.Accent, _theme.TextPrimary, 16,
                    new Vector2(x0, 0.10f), new Vector2(x0 + 0.322f, 0.90f), () => HandleLocalGift(gid), out _);
                if (!string.IsNullOrEmpty(gift.iconResourcePath))
                {
                    Sprite sp = Resources.Load<Sprite>(gift.iconResourcePath);
                    if (sp != null)
                    {
                        var ic = new GameObject("Gift3D", typeof(RectTransform), typeof(Image));
                        ic.transform.SetParent(btn.transform, false);
                        var irt = ic.GetComponent<RectTransform>();
                        irt.anchorMin = new Vector2(0.22f, 0.46f);
                        irt.anchorMax = new Vector2(0.78f, 0.95f);
                        irt.offsetMin = Vector2.zero;
                        irt.offsetMax = Vector2.zero;
                        var img = ic.GetComponent<Image>();
                        img.sprite = sp;
                        img.preserveAspect = true;
                        img.raycastTarget = false;
                        var lbl = btn.GetComponentInChildren<TMP_Text>();
                        if (lbl != null)
                        {
                            var lrt = lbl.GetComponent<RectTransform>();
                            lrt.anchorMin = new Vector2(0.04f, 0.04f);
                            lrt.anchorMax = new Vector2(0.96f, 0.48f);
                        }
                    }
                }
            }
            _giftTabRoot.SetActive(false);

            _drawerRoot.SetActive(false);
        }

        private void SwitchDrawerTab(int tabIdx)
        {
            if (_quickTabRoot != null) _quickTabRoot.SetActive(tabIdx == 0);
            if (_audioTabRoot != null) _audioTabRoot.SetActive(tabIdx == 1);
            if (_giftTabRoot != null) _giftTabRoot.SetActive(tabIdx == 2);
        }

        private static GameObject MakeContainer(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 min, Vector2 max, Color bg, Color outlineColor, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = bg;
            img.raycastTarget = raycast;
            if (outlineColor.a > 0.01f)
            {
                var ol = go.AddComponent<Outline>();
                ol.effectColor = outlineColor;
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return go;
        }

        private TMP_Text MakeText(Transform parent, string name, string content, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(Transform parent, string name, string label, Color bg, Color border, Color fg, float fontSize, Vector2 min, Vector2 max, Action onClick, out TMP_Text outLabel)
        {
            var go = MakePanel(parent, name, min, max, bg, border, raycast: true);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            outLabel = MakeText(go.transform, "Lbl", label, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            return btn;
        }
    }
}

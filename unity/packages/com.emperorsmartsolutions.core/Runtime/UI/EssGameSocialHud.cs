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
    /// Luxury Rounded Corner-Docked `@ess/game-social-hud` live in-match chat, paged 2x3 studio
    /// voice pack drawer, throwable 3D gifts, 1-tap Mute & 15-message Report HUD.
    /// Zero sharp rectangle outlines, zero cramped 4x3 overflow, full RectMask2D + Ellipsis protection.
    /// </summary>
    public class EssGameSocialHud : MonoBehaviour
    {
        private EssSocialChatEngine _engine;
        private EssSocialHudTheme _theme;
        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;
        private Sprite _roundedSprite;
        private Sprite _circleSprite;

        private GameObject _drawerBackdrop;
        private GameObject _drawerRoot;
        private GameObject _toastPill;
        private TMP_Text _toastText;
        private Image _toastGiftIcon;
        private TMP_Text _toggleBtnLabel;
        private TMP_Text _muteBtnLabel;
        private TMP_Text _feedText;
        private TMP_InputField _chatInput;
        private GameObject _quickTabRoot;
        private GameObject _audioTabRoot;
        private GameObject _giftTabRoot;
        private Button _openBtn;

        private readonly Image[] _tabBgImages = new Image[3];
        private readonly TMP_Text[] _tabLabels = new TMP_Text[3];
        private readonly Button[] _audioSlotButtons = new Button[6];
        private readonly TMP_Text[] _audioSlotLabels = new TMP_Text[6];
        private readonly string[] _audioSlotClipIds = new string[6];
        private TMP_Text _audioPageLabel;
        private GameObject _audioPagerRow;
        private int _audioPageIndex = 0;
        private int _activeTabIdx = 0;

        private string _activeRoomId = "table";
        private string _opponentId = "rival";
        private string _localPlayerName = "You";
        private float _toastHideAt = -1f;
        private int _unreadCount = 0;
        private CanvasGroup _drawerCg;
        private RectTransform _drawerRt;
        private Coroutine _drawerAnimCo;

        public EssSocialChatEngine Engine => _engine;
        public bool IsToastVisible => _toastPill != null && _toastPill.activeSelf;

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

            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard") ?? BuildProceduralRoundedSprite(64, 16);
            _circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot") ?? BuildProceduralRoundedSprite(64, 31);

            BuildHudHierarchy(parent, cornerAnchorMin, cornerAnchorMax);
            RefreshFeedText();
            RefreshAudioSlotPage();
            SwitchDrawerTab(0);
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
            RefreshAudioSlotPage();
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
            _engine.RecordEntry(senderId, senderName, $"Voice: {clipTitle}", "audio");
            RefreshFeedText();
            ShowFloatingToast($"{senderName} PLAYED: {clipTitle}", showGiftIcon: false);
        }

        public void ReceiveRemoteGift(string senderId, string senderName, string giftLabel)
        {
            if (_engine == null || _engine.IsSenderMuted(senderId)) return;
            _engine.RecordEntry(senderId, senderName, $"Sent Gift: {giftLabel}", "gift");
            RefreshFeedText();
            ShowFloatingToast($"{senderName} SENT {giftLabel.ToUpperInvariant()}!", showGiftIcon: true);
        }

        public void DismissFloatingToast()
        {
            if (_toastPill != null) _toastPill.SetActive(false);
            _toastHideAt = -1f;
        }

        public void SetDrawerOpen(bool open) => SetDrawerOpen(open, false);

        public void SetDrawerOpen(bool open, bool immediate)
        {
            if (_drawerAnimCo != null)
            {
                StopCoroutine(_drawerAnimCo);
                _drawerAnimCo = null;
            }
            if (_drawerBackdrop != null) _drawerBackdrop.SetActive(open);
            if (_drawerRoot != null) _drawerRoot.SetActive(open);
            if (open)
            {
                _unreadCount = 0;
                RefreshToggleBadge();
                RefreshFeedText();
                RefreshAudioSlotPage();

                if (_drawerRt != null && _drawerCg != null)
                {
                    if (immediate || !isActiveAndEnabled)
                    {
                        _drawerRt.anchoredPosition = Vector2.zero;
                        _drawerCg.alpha = 1f;
                    }
                    else
                    {
                        _drawerAnimCo = StartCoroutine(AnimateDrawerSlideInRoutine());
                    }
                }
            }
            else if (_drawerRt != null && _drawerCg != null)
            {
                _drawerRt.anchoredPosition = Vector2.zero;
                _drawerCg.alpha = 1f;
            }
        }

        private System.Collections.IEnumerator AnimateDrawerSlideInRoutine()
        {
            const float dur = 0.18f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                if (_drawerCg != null) _drawerCg.alpha = ease;
                if (_drawerRt != null) _drawerRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-68f, 0f, ease));
                yield return null;
            }
            if (_drawerCg != null) _drawerCg.alpha = 1f;
            if (_drawerRt != null) _drawerRt.anchoredPosition = Vector2.zero;
            _drawerAnimCo = null;
        }

        public void SetDrawerOpenForQa(bool open, int tabIdx = 0)
        {
            SwitchDrawerTab(Mathf.Clamp(tabIdx, 0, 2));
            SetDrawerOpen(open, immediate: true);
        }

        private void Update()
        {
            if (_toastPill != null && _toastPill.activeSelf && _toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
            {
                _toastPill.SetActive(false);
                _toastHideAt = -1f;
            }
        }

        private EssSocialHudLocalization _loc = EssSocialHudLocalization.DefaultEnglish;
        private ITextPreprocessor _textPreprocessor;
        private TMP_Text _headTitleLabel;
        private TMP_Text _reportBtnLabel;
        private TMP_Text _inputPlaceholderLabel;
        private TMP_Text _sendBtnLabel;
        private TMP_Text _prevPackBtnLabel;
        private TMP_Text _nextPackBtnLabel;
        private readonly Button[] _quickButtons = new Button[6];
        private readonly TMP_Text[] _quickLabels = new TMP_Text[6];
        private readonly string[] _quickMessages = new string[6];
        private readonly TMP_Text[] _giftLabels = new TMP_Text[3];

        public void ApplyLocalization(EssSocialHudLocalization loc, ITextPreprocessor preprocessor = null)
        {
            _loc = loc ?? EssSocialHudLocalization.DefaultEnglish;
            if (preprocessor != null) _textPreprocessor = preprocessor;

            if (_textPreprocessor != null && transform != null)
            {
                foreach (var tmp in GetComponentsInChildren<TMP_Text>(true))
                {
                    if (tmp != null)
                    {
                        tmp.textPreprocessor = _textPreprocessor;
                        tmp.isRightToLeftText = false;
                        tmp.SetAllDirty();
                    }
                }
            }

            if (_headTitleLabel != null) _headTitleLabel.text = _loc.ClubChatTitle;
            if (_reportBtnLabel != null) _reportBtnLabel.text = _loc.ReportButton;
            if (_tabLabels[0] != null) _tabLabels[0].text = _loc.TabQuickChat;
            if (_tabLabels[1] != null) _tabLabels[1].text = _loc.TabVoicePacks;
            if (_tabLabels[2] != null) _tabLabels[2].text = _loc.TabGifts;
            if (_inputPlaceholderLabel != null) _inputPlaceholderLabel.text = _loc.InputPlaceholder;
            if (_sendBtnLabel != null) _sendBtnLabel.text = _loc.SendButton;
            if (_prevPackBtnLabel != null) _prevPackBtnLabel.text = _loc.PrevButton;
            if (_nextPackBtnLabel != null) _nextPackBtnLabel.text = _loc.NextButton;

            if (_loc.QuickChatLabels != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (i >= _loc.QuickChatLabels.Length || string.IsNullOrEmpty(_loc.QuickChatLabels[i])) continue;
                    _quickMessages[i] = _loc.QuickChatLabels[i];
                    if (_quickLabels[i] != null) _quickLabels[i].text = _quickMessages[i];
                }
            }

            if (_engine != null)
            {
                for (int i = 0; i < Math.Min(3, _engine.GiftCatalog.Count); i++)
                {
                    if (_giftLabels[i] == null) continue;
                    var gift = _engine.GiftCatalog[i];
                    string gLabel = (_loc.GiftNames != null && i < _loc.GiftNames.Length && !string.IsNullOrEmpty(_loc.GiftNames[i])) ? _loc.GiftNames[i] : gift.label;
                    _giftLabels[i].text = $"{gLabel}\n<color=#E0B96A>{gift.coinCost} {_loc.CoinsUnit}</color>";
                }
            }

            RefreshToggleBadge();
            RefreshControlLabels();
            RefreshFeedText();
            RefreshAudioSlotPage();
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
            _toggleBtnLabel.text = _unreadCount > 0 ? $"{_loc.ChatBadge} ({_unreadCount})" : _loc.ChatBadge;
        }

        private void RefreshControlLabels()
        {
            if (_engine == null) return;
            if (_muteBtnLabel != null)
                _muteBtnLabel.text = _engine.IsSenderMuted(_opponentId) ? _loc.UnmuteButton : _loc.MuteButton;
            if (_chatInput != null)
                _chatInput.interactable = !_engine.IsUnder13SafeChat;
        }

        private void RefreshFeedText()
        {
            if (_feedText == null || _engine == null) return;
            if (_engine.History.Count == 0)
            {
                _feedText.text = _loc.EmptyFeedPrompt;
                _feedText.color = _theme.TextMuted;
                return;
            }
            _feedText.color = _theme.TextPrimary;
            var lines = new List<string>(2);
            int start = Math.Max(0, _engine.History.Count - 2);
            for (int i = start; i < _engine.History.Count; i++)
            {
                var e = _engine.History[i];
                lines.Add($"<b>{e.senderName}:</b> {e.text}");
            }
            _feedText.text = string.Join("\n", lines);
        }

        private void RefreshAudioSlotPage()
        {
            if (_engine == null) return;
            int total = _engine.ApprovedAudioSlots.Count;
            int pageCount = Math.Max(1, (total + 5) / 6);
            _audioPageIndex = Mathf.Clamp(_audioPageIndex, 0, pageCount - 1);

            for (int i = 0; i < 6; i++)
            {
                int slotIdx = _audioPageIndex * 6 + i;
                bool valid = slotIdx < total;
                if (_audioSlotButtons[i] != null) _audioSlotButtons[i].gameObject.SetActive(valid);
                if (!valid) continue;
                var slot = _engine.ApprovedAudioSlots[slotIdx];
                _audioSlotClipIds[i] = slot.clipId;
                if (_audioSlotLabels[i] != null) _audioSlotLabels[i].text = slot.title;
            }

            if (_audioPagerRow != null) _audioPagerRow.SetActive(pageCount > 1);
            if (_audioPageLabel != null) _audioPageLabel.text = $"{_loc.PackWord} {_audioPageIndex + 1} / {pageCount}";
        }

        private void HandleLocalQuickOrChat(string raw, bool isQuick)
        {
            if (_engine == null) return;
            if (!_engine.TryPrepareChatSend(raw, isQuick, Time.unscaledTime, out string clean, out string reject))
            {
                ShowFloatingToast($"{_loc.BlockedPrefix}: {reject.Replace('_', ' ')}", false);
                return;
            }
            _engine.RecordEntry("self", _localPlayerName, clean, isQuick ? "quick" : "chat");
            RefreshFeedText();
            ShowFloatingToast($"{_loc.YouPrefix}: {clean}", false);
            OnSendChatRequested?.Invoke(clean, isQuick);
        }

        private void HandleLocalAudioMeme(string clipId)
        {
            if (_engine == null || string.IsNullOrEmpty(clipId)) return;
            if (!_engine.TryTriggerAudioMeme(clipId, Time.unscaledTime, out var slot, out string reject))
            {
                ShowFloatingToast($"{_loc.VoicePrefix}: {reject.Replace('_', ' ')}", false);
                return;
            }
            _engine.RecordEntry("self", _localPlayerName, $"{_loc.VoiceWord}: {slot.title}", "audio");
            RefreshFeedText();
            ShowFloatingToast($"{_loc.PlayedPrefix}: {slot.title.ToUpperInvariant()}", false);
            OnPlayLocalAudioClip?.Invoke(slot.clipId);
            OnSendAudioMemeRequested?.Invoke(slot.clipId);
        }

        private void HandleLocalGift(string giftId)
        {
            if (_engine == null) return;
            if (!_engine.TryTriggerGift(giftId, Time.unscaledTime, out var gift, out string reject))
            {
                ShowFloatingToast($"{_loc.GiftPrefix}: {reject.Replace('_', ' ')}", false);
                return;
            }
            _engine.RecordEntry("self", _localPlayerName, $"{_loc.SentGiftPrefix}: {gift.label}", "gift");
            RefreshFeedText();
            ShowFloatingToast(string.Format(_loc.SentToTableFormat, gift.label.ToUpperInvariant()), true);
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

            Color cardSurface = _theme.PanelBg;
            Color headerSurface = _theme.HeaderBg;
            Color chipBg = _theme.ButtonBg;
            Color subtleTrack = new Color(cardSurface.r * 0.65f, cardSurface.g * 0.65f, cardSurface.b * 0.68f, 0.96f);

            // 1. Corner-Docked Floating Toggle Pill (Clean rounded Obsidian pill, zero board collision)
            _openBtn = MakeRoundedButton(rootGo.transform, "SocialHudTogglePill", "CHAT", headerSurface, _theme.TextPrimary, 17, cornerMin, cornerMax, () =>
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
                    irt.anchorMin = new Vector2(0.08f, 0.14f);
                    irt.anchorMax = new Vector2(0.36f, 0.86f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                    var img = icGo.GetComponent<Image>();
                    img.sprite = toggleSp;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    var lrt = _toggleBtnLabel.GetComponent<RectTransform>();
                    lrt.anchorMin = new Vector2(0.38f, 0.06f);
                    lrt.anchorMax = new Vector2(0.94f, 0.94f);
                }
            }

            // 2. Non-blocking Floating Message / Gift Toast Banner
            _toastPill = MakeRoundedPanel(rootGo.transform, "SocialHudToast", new Vector2(0.10f, 0.785f), new Vector2(0.90f, 0.832f), headerSurface, raycast: false);
            var giftIconGo = new GameObject("GiftIcon3D", typeof(RectTransform), typeof(Image));
            giftIconGo.transform.SetParent(_toastPill.transform, false);
            var girt = giftIconGo.GetComponent<RectTransform>();
            girt.anchorMin = new Vector2(0.03f, 0.10f);
            girt.anchorMax = new Vector2(0.13f, 0.90f);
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
            _toastText = MakeText(_toastPill.transform, "ToastText", "", _fontDisplay, 20, _theme.TextPrimary, TextAlignmentOptions.Center, new Vector2(0.12f, 0.04f), new Vector2(0.96f, 0.96f), autoSize: true, minSize: 14, maxSize: 20);
            _toastPill.SetActive(false);

            // 3. Full-Screen Dim Scrim (Tap outside sheet to dismiss cleanly)
            _drawerBackdrop = new GameObject("SocialDrawerBackdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            _drawerBackdrop.transform.SetParent(rootGo.transform, false);
            var bdRt = _drawerBackdrop.GetComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            var bdImg = _drawerBackdrop.GetComponent<Image>();
            bdImg.color = new Color(0.01f, 0.01f, 0.015f, 0.62f);
            _drawerBackdrop.GetComponent<Button>().onClick.AddListener(() => SetDrawerOpen(false));
            _drawerBackdrop.SetActive(false);

            // 4. Luxury Rounded Bottom-Sheet Chat & Studio Voice Drawer (ZERO sharp rectangles, ZERO overflowing grids!)
            var drawerOuter = MakeRoundedPanel(rootGo.transform, "SocialHudDrawer", new Vector2(0.030f, 0.024f), new Vector2(0.970f, 0.515f), new Color(_theme.Accent.r, _theme.Accent.g, _theme.Accent.b, 0.34f), raycast: true);
            _drawerRoot = drawerOuter;
            _drawerRt = drawerOuter.GetComponent<RectTransform>();
            _drawerCg = drawerOuter.AddComponent<CanvasGroup>();
            var drawerInner = MakeRoundedPanel(drawerOuter.transform, "DrawerInner", Vector2.zero, Vector2.one, cardSurface, raycast: true, pixelInset: 2f);

            // 4a. Clean Uncluttered Header Row (CLUB CHAT + MUTE + REPORT + Perfect Circular X)
            var head = MakeRoundedPanel(drawerInner.transform, "DrawerHead", new Vector2(0.025f, 0.848f), new Vector2(0.975f, 0.972f), headerSurface, raycast: false);
            _headTitleLabel = MakeText(head.transform, "HeadTitle", _loc.ClubChatTitle, _fontDisplay, 24, _theme.Accent, TextAlignmentOptions.MidlineLeft, new Vector2(0.04f, 0.05f), new Vector2(0.45f, 0.95f), autoSize: true, minSize: 17, maxSize: 24);

            MakeRoundedButton(head.transform, "MuteBtn", _loc.MuteButton, chipBg, _theme.TextPrimary, 15, new Vector2(0.46f, 0.16f), new Vector2(0.635f, 0.84f), () =>
            {
                bool muted = _engine.ToggleMuteSender(_opponentId);
                RefreshControlLabels();
                ShowFloatingToast(muted ? _loc.OpponentMuted : _loc.OpponentUnmuted, false);
            }, out _muteBtnLabel);

            MakeRoundedButton(head.transform, "ReportBtn", _loc.ReportButton, _theme.Danger, Color.white, 15, new Vector2(0.655f, 0.16f), new Vector2(0.835f, 0.84f), () =>
            {
                var snap = _engine.BuildReportSnapshot(_activeRoomId, _opponentId, "in_match_report");
                OnReportSubmitted?.Invoke(snap);
                ShowFloatingToast(string.Format(_loc.ReportFiledFormat, snap.last15Messages.Count), false);
            }, out _reportBtnLabel);

            // Perfectly Circular 1:1 Close X Button pinned cleanly to far right (NO AspectRatioFitter centering override!)
            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(head.transform, false);
            var crt = closeGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 0.5f);
            crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.sizeDelta = new Vector2(56f, 56f);
            crt.anchoredPosition = new Vector2(-14f, 0f);
            var cImg = closeGo.GetComponent<Image>();
            cImg.sprite = _circleSprite;
            cImg.color = chipBg;
            closeGo.GetComponent<Button>().onClick.AddListener(() => SetDrawerOpen(false));
            var xIcoGo = new GameObject("CloseXVector", typeof(RectTransform), typeof(Image));
            xIcoGo.transform.SetParent(closeGo.transform, false);
            var xrt = xIcoGo.GetComponent<RectTransform>();
            xrt.anchorMin = new Vector2(0.28f, 0.28f);
            xrt.anchorMax = new Vector2(0.72f, 0.72f);
            xrt.offsetMin = Vector2.zero;
            xrt.offsetMax = Vector2.zero;
            var xImg = xIcoGo.GetComponent<Image>();
            xImg.sprite = BuildCloseXSprite(48);
            xImg.color = _theme.TextPrimary;
            xImg.preserveAspect = true;
            xImg.raycastTarget = false;

            // 4b. Clean 2-Line Wrapped Live Message Feed (RectMask2D prevents ANY vertical bleed!)
            var feedBox = MakeRoundedPanel(drawerInner.transform, "FeedBox", new Vector2(0.025f, 0.692f), new Vector2(0.975f, 0.830f), subtleTrack, raycast: false);
            feedBox.AddComponent<RectMask2D>();
            _feedText = MakeText(feedBox.transform, "FeedTxt", "", _fontBody, 17, _theme.TextPrimary, TextAlignmentOptions.MidlineLeft, new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), autoSize: false);
            _feedText.textWrappingMode = TextWrappingModes.Normal;
            _feedText.overflowMode = TextOverflowModes.Ellipsis;
            _feedText.maxVisibleLines = 2;

            // 4c. Sleek Segmented Pill Tabs (QUICK CHAT default -> VOICE PACKS -> 3D GIFTS)
            var tabStrip = MakeRoundedPanel(drawerInner.transform, "TabStrip", new Vector2(0.025f, 0.568f), new Vector2(0.975f, 0.672f), subtleTrack, raycast: false);
            string[] tabTitles = { _loc.TabQuickChat, _loc.TabVoicePacks, _loc.TabGifts };
            for (int t = 0; t < 3; t++)
            {
                int captured = t;
                float x0 = 0.012f + t * 0.328f;
                var tb = MakeRoundedButton(tabStrip.transform, $"Tab_{t}", tabTitles[t], chipBg, _theme.TextMuted, 17, new Vector2(x0, 0.11f), new Vector2(x0 + 0.318f, 0.89f), () => SwitchDrawerTab(captured), out TMP_Text tLbl);
                _tabBgImages[t] = tb.GetComponent<Image>();
                _tabLabels[t] = tLbl;
            }

            // 4d. Tab 0 (DEFAULT OPEN): 6 Spacious Rounded Quick-Chat Chips (2x3) + Clean Rounded Input Bar
            _quickTabRoot = MakeContainer(drawerInner.transform, "QuickTab", new Vector2(0.025f, 0.028f), new Vector2(0.975f, 0.546f));
            for (int i = 0; i < Math.Min(6, _engine.QuickChatPresets.Length); i++)
            {
                int capturedIdx = i;
                string preset = (_loc.QuickChatLabels != null && i < _loc.QuickChatLabels.Length && !string.IsNullOrEmpty(_loc.QuickChatLabels[i]))
                    ? _loc.QuickChatLabels[i]
                    : _engine.QuickChatPresets[i];
                _quickMessages[i] = preset;
                int col = i % 2;
                int row = i / 2;
                float x0 = col == 0 ? 0f : 0.512f;
                float y1 = 0.99f - row * 0.245f;
                float y0 = y1 - 0.215f;
                _quickButtons[i] = MakeRoundedButton(_quickTabRoot.transform, $"Quick_{i}", preset, chipBg, _theme.TextPrimary, 17,
                    new Vector2(x0, y0), new Vector2(x0 + 0.488f, y1), () => HandleLocalQuickOrChat(_quickMessages[capturedIdx], isQuick: true), out _quickLabels[i]);
            }

            // Clean rounded message input + Emerald SEND pill
            var inpBg = MakeRoundedPanel(_quickTabRoot.transform, "ChatInputBg", new Vector2(0f, 0.01f), new Vector2(0.755f, 0.225f), subtleTrack, raycast: true);
            _chatInput = inpBg.AddComponent<TMP_InputField>();
            var textArea = MakeContainer(inpBg.transform, "TextArea", new Vector2(0.045f, 0.10f), new Vector2(0.955f, 0.90f));
            textArea.AddComponent<RectMask2D>();
            var ph = MakeText(textArea.transform, "Placeholder", _loc.InputPlaceholder, _fontBody, 17, _theme.TextMuted, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, autoSize: false);
            _inputPlaceholderLabel = ph;
            var txt = MakeText(textArea.transform, "Text", "", _fontBody, 18, _theme.TextPrimary, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, autoSize: false);
            _chatInput.textViewport = textArea.GetComponent<RectTransform>();
            _chatInput.textComponent = txt;
            _chatInput.placeholder = ph;
            _chatInput.characterLimit = 120;
            _chatInput.targetGraphic = inpBg.GetComponent<Image>();

            MakeRoundedButton(_quickTabRoot.transform, "SendBtn", _loc.SendButton, _theme.AccentSecondary, Color.white, 18, new Vector2(0.775f, 0.01f), new Vector2(1f, 0.225f), () =>
            {
                if (_chatInput == null) return;
                string v = _chatInput.text;
                _chatInput.text = "";
                HandleLocalQuickOrChat(v, isQuick: false);
            }, out _sendBtnLabel);

            // 4e. Tab 1: Clean Paged 2x3 Studio Voice Pack Cards (6 roomy cards per page — ZERO text overlap!)
            _audioTabRoot = MakeContainer(drawerInner.transform, "AudioTab", new Vector2(0.025f, 0.028f), new Vector2(0.975f, 0.546f));
            for (int i = 0; i < 6; i++)
            {
                int capturedIdx = i;
                int col = i % 2;
                int row = i / 2;
                float x0 = col == 0 ? 0f : 0.512f;
                float y1 = 0.99f - row * 0.252f;
                float y0 = y1 - 0.222f;
                var btn = MakeRoundedButton(_audioTabRoot.transform, $"AudioSlot_{i}", "", chipBg, _theme.TextPrimary, 17,
                    new Vector2(x0, y0), new Vector2(x0 + 0.488f, y1), () => HandleLocalAudioMeme(_audioSlotClipIds[capturedIdx]), out TMP_Text aLbl);
                _audioSlotButtons[i] = btn;
                _audioSlotLabels[i] = aLbl;
            }
            _audioPagerRow = MakeContainer(_audioTabRoot.transform, "AudioPager", new Vector2(0f, 0.01f), new Vector2(1f, 0.205f));
            MakeRoundedButton(_audioPagerRow.transform, "PrevPackBtn", _loc.PrevButton, subtleTrack, _theme.TextPrimary, 16, new Vector2(0f, 0.05f), new Vector2(0.28f, 0.95f), () =>
            {
                _audioPageIndex = Math.Max(0, _audioPageIndex - 1);
                RefreshAudioSlotPage();
            }, out _prevPackBtnLabel);
            _audioPageLabel = MakeText(_audioPagerRow.transform, "PackPageTxt", "PACK 1 / 2", _fontMono, 16, _theme.Accent, TextAlignmentOptions.Center, new Vector2(0.30f, 0.05f), new Vector2(0.70f, 0.95f), autoSize: false);
            MakeRoundedButton(_audioPagerRow.transform, "NextPackBtn", _loc.NextButton, subtleTrack, _theme.TextPrimary, 16, new Vector2(0.72f, 0.05f), new Vector2(1f, 0.95f), () =>
            {
                int pageCount = Math.Max(1, (_engine.ApprovedAudioSlots.Count + 5) / 6);
                _audioPageIndex = Math.Min(pageCount - 1, _audioPageIndex + 1);
                RefreshAudioSlotPage();
            }, out _nextPackBtnLabel);

            // 4f. Tab 2: 3 Luxury Rounded 3D Table Gift Cards
            _giftTabRoot = MakeContainer(drawerInner.transform, "GiftTab", new Vector2(0.025f, 0.028f), new Vector2(0.975f, 0.546f));
            for (int i = 0; i < Math.Min(3, _engine.GiftCatalog.Count); i++)
            {
                var gift = _engine.GiftCatalog[i];
                float x0 = i * 0.340f;
                string gid = gift.giftId;
                var btn = MakeRoundedButton(_giftTabRoot.transform, $"Gift_{i}", $"{gift.label}\n<color=#E0B96A>{gift.coinCost} {_loc.CoinsUnit}</color>", chipBg, _theme.TextPrimary, 16,
                    new Vector2(x0, 0.08f), new Vector2(x0 + 0.320f, 0.94f), () => HandleLocalGift(gid), out TMP_Text gLbl);
                _giftLabels[i] = gLbl;
                if (!string.IsNullOrEmpty(gift.iconResourcePath))
                {
                    Sprite sp = Resources.Load<Sprite>(gift.iconResourcePath);
                    if (sp != null)
                    {
                        var ic = new GameObject("Gift3D", typeof(RectTransform), typeof(Image));
                        ic.transform.SetParent(btn.transform, false);
                        var irt = ic.GetComponent<RectTransform>();
                        irt.anchorMin = new Vector2(0.18f, 0.44f);
                        irt.anchorMax = new Vector2(0.82f, 0.92f);
                        irt.offsetMin = Vector2.zero;
                        irt.offsetMax = Vector2.zero;
                        var img = ic.GetComponent<Image>();
                        img.sprite = sp;
                        img.preserveAspect = true;
                        img.raycastTarget = false;
                        if (gLbl != null)
                        {
                            var lrt = gLbl.GetComponent<RectTransform>();
                            lrt.anchorMin = new Vector2(0.05f, 0.05f);
                            lrt.anchorMax = new Vector2(0.95f, 0.44f);
                        }
                    }
                }
            }

            _drawerRoot.SetActive(false);
        }

        private void SwitchDrawerTab(int tabIdx)
        {
            _activeTabIdx = Mathf.Clamp(tabIdx, 0, 2);
            if (_quickTabRoot != null) _quickTabRoot.SetActive(_activeTabIdx == 0);
            if (_audioTabRoot != null) _audioTabRoot.SetActive(_activeTabIdx == 1);
            if (_giftTabRoot != null) _giftTabRoot.SetActive(_activeTabIdx == 2);

            Color activeBg = new Color(_theme.Accent.r * 0.28f + _theme.HeaderBg.r * 0.72f, _theme.Accent.g * 0.24f + _theme.HeaderBg.g * 0.76f, _theme.Accent.b * 0.18f + _theme.HeaderBg.b * 0.82f, 0.98f);
            Color idleBg = new Color(0f, 0f, 0f, 0.01f);
            for (int i = 0; i < 3; i++)
            {
                bool active = i == _activeTabIdx;
                if (_tabBgImages[i] != null) _tabBgImages[i].color = active ? activeBg : idleBg;
                if (_tabLabels[i] != null) _tabLabels[i].color = active ? _theme.Accent : _theme.TextMuted;
            }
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

        private GameObject MakeRoundedPanel(Transform parent, string name, Vector2 min, Vector2 max, Color bg, bool raycast, float pixelInset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = new Vector2(pixelInset, pixelInset);
            rt.offsetMax = new Vector2(-pixelInset, -pixelInset);
            var img = go.GetComponent<Image>();
            if (_roundedSprite != null)
            {
                img.sprite = _roundedSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = bg;
            img.raycastTarget = raycast;
            return go;
        }

        private TMP_Text MakeText(Transform parent, string name, string content, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max, bool autoSize = true, float minSize = 13f, float maxSize = 20f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            if (_textPreprocessor != null) t.textPreprocessor = _textPreprocessor;
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.enableAutoSizing = autoSize;
            if (autoSize)
            {
                t.fontSizeMin = minSize;
                t.fontSizeMax = Mathf.Max(minSize, maxSize);
            }
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeRoundedButton(Transform parent, string name, string label, Color bg, Color fg, float fontSize, Vector2 min, Vector2 max, Action onClick, out TMP_Text outLabel)
        {
            var go = MakeRoundedPanel(parent, name, min, max, bg, raycast: true);
            go.AddComponent<RectMask2D>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            outLabel = MakeText(go.transform, "Lbl", label, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), autoSize: true, minSize: 13f, maxSize: fontSize);
            return btn;
        }

        private static Sprite BuildCloseXSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    // Distance to two crisp rounded diagonal segments from (-0.62,-0.62)..(0.62,0.62) and (-0.62,0.62)..(0.62,-0.62)
                    float d1 = DistanceToSegment(nx, ny, -0.62f, -0.62f, 0.62f, 0.62f);
                    float d2 = DistanceToSegment(nx, ny, -0.62f, 0.62f, 0.62f, -0.62f);
                    float d = Mathf.Min(d1, d2) - 0.135f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d * size * 0.45f) * 255f);
                    cols[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay;
            float wx = px - ax, wy = py - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / Mathf.Max(0.0001f, vx * vx + vy * vy));
            float dx = px - (ax + t * vx);
            float dy = py - (ay + t * vy);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Sprite BuildProceduralRoundedSprite(int size, int radiusPx)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float r = Mathf.Clamp(radiusPx, 2, size / 2 - 1);
            float half = (size - 1) * 0.5f;
            float bx = half - r;
            float by = half - r;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x - half) - bx;
                    float py = Mathf.Abs(y - half) - by;
                    float d = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    cols[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            Vector4 border = new Vector4(r, r, r, r);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }

    public sealed class EssSocialHudLocalization
    {
        public static readonly EssSocialHudLocalization DefaultEnglish = new EssSocialHudLocalization();

        public string ChatBadge = "CHAT";
        public string ClubChatTitle = "CLUB CHAT";
        public string MuteButton = "MUTE";
        public string UnmuteButton = "UNMUTE";
        public string ReportButton = "REPORT";
        public string OpponentMuted = "OPPONENT MUTED";
        public string OpponentUnmuted = "OPPONENT UNMUTED";
        public string ReportFiledFormat = "REPORT FILED ({0} MSGS)";
        public string EmptyFeedPrompt = "Tap a Quick Chat or send a club greeting below.";
        public string TabQuickChat = "QUICK CHAT";
        public string TabVoicePacks = "VOICE PACKS";
        public string TabGifts = "3D GIFTS";
        public string InputPlaceholder = "Write a friendly message...";
        public string SendButton = "SEND";
        public string PrevButton = "< PREV";
        public string NextButton = "NEXT >";
        public string PackWord = "PACK";
        public string CoinsUnit = "COINS";
        public string BlockedPrefix = "BLOCKED";
        public string YouPrefix = "YOU";
        public string VoicePrefix = "VOICE";
        public string VoiceWord = "Voice";
        public string PlayedPrefix = "PLAYED";
        public string GiftPrefix = "GIFT";
        public string SentGiftPrefix = "Sent Gift";
        public string SentToTableFormat = "SENT {0} TO TABLE!";
        public string[] QuickChatLabels = null;
        public string[] GiftNames = null;
    }
}

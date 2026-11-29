mergeInto(LibraryManager.library, {
  CarromWsConnect: function (goNamePtr, urlPtr) {
    var goName = UTF8ToString(goNamePtr);
    var url = UTF8ToString(urlPtr);
    try {
      if (window.__carromClashWs) {
        try { window.__carromClashWs.close(); } catch (e) {}
        window.__carromClashWs = null;
      }
      var ws = new WebSocket(url);
      window.__carromClashWs = ws;
      ws.onopen = function () {
        if (window.__carromClashWs === ws) {
          SendMessage(goName, "OnJsWsOpen", "");
        }
      };
      ws.onmessage = function (ev) {
        if (window.__carromClashWs === ws && typeof ev.data === "string") {
          SendMessage(goName, "OnJsWsMessage", ev.data);
        }
      };
      ws.onerror = function () {
        if (window.__carromClashWs === ws) {
          SendMessage(goName, "OnJsWsError", "WebSocket transport error");
        }
      };
      ws.onclose = function (ev) {
        if (window.__carromClashWs === ws) {
          window.__carromClashWs = null;
          SendMessage(goName, "OnJsWsClose", "code=" + ev.code + " reason=" + (ev.reason || ""));
        }
      };
    } catch (err) {
      SendMessage(goName, "OnJsWsError", String(err));
    }
  },

  CarromWsSend: function (jsonPtr) {
    var payload = UTF8ToString(jsonPtr);
    try {
      if (window.__carromClashWs && window.__carromClashWs.readyState === 1) {
        window.__carromClashWs.send(payload);
      }
    } catch (err) {
      console.warn("[CarromWS] Send failed:", err);
    }
  },

  CarromWsClose: function () {
    try {
      if (window.__carromClashWs) {
        var ws = window.__carromClashWs;
        window.__carromClashWs = null;
        ws.close(1000, "Client closed");
      }
    } catch (err) {}
  },

  CarromCopyText: function (textPtr) {
    var text = UTF8ToString(textPtr);
    try {
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).catch(function () {});
        return;
      }
    } catch (e) {}
    try {
      var ta = document.createElement("textarea");
      ta.value = text;
      ta.style.position = "fixed";
      ta.style.opacity = "0";
      document.body.appendChild(ta);
      ta.select();
      document.execCommand("copy");
      document.body.removeChild(ta);
    } catch (e) {}
  },

  CarromUnlockWebAudio: function () {
    try {
      if (window.__carromUnlockAudio) window.__carromUnlockAudio();
    } catch (e) {}
  },

  CarromPlayWebSfx: function (cueId, volume, pitch) {
    try {
      if (window.__carromPlaySfx) window.__carromPlaySfx(cueId | 0, volume, pitch);
    } catch (e) {}
  },

  CarromPlayWebVoiceMeme: function (clipIdPtr, volume) {
    try {
      var clipId = UTF8ToString(clipIdPtr);
      if (window.__carromPlayVoiceMeme) window.__carromPlayVoiceMeme(clipId, volume);
    } catch (e) {}
  },

  CarromGetSafeInsetTop: function () {
    try {
      return window.__carromGetSafeInsets ? (window.__carromGetSafeInsets().top || 0) : 0;
    } catch (e) { return 0; }
  },

  CarromGetSafeInsetBottom: function () {
    try {
      return window.__carromGetSafeInsets ? (window.__carromGetSafeInsets().bottom || 0) : 0;
    } catch (e) { return 0; }
  },

  CarromGetSafeInsetLeft: function () {
    try {
      return window.__carromGetSafeInsets ? (window.__carromGetSafeInsets().left || 0) : 0;
    } catch (e) { return 0; }
  },

  CarromGetSafeInsetRight: function () {
    try {
      return window.__carromGetSafeInsets ? (window.__carromGetSafeInsets().right || 0) : 0;
    } catch (e) { return 0; }
  },

  CarromSharePngCard: function (fileNamePtr, base64PngPtr, shareTextPtr, width, height) {
    var fileName = UTF8ToString(fileNamePtr);
    var b64 = UTF8ToString(base64PngPtr);
    var shareText = UTF8ToString(shareTextPtr);
    try {
      var bin = atob(b64);
      var arr = new Uint8Array(bin.length);
      for (var i = 0; i < bin.length; i++) arr[i] = bin.charCodeAt(i);
      var blob = new Blob([arr], { type: "image/png" });

      var pngW = width || 0;
      var pngH = height || 0;
      if (arr.length >= 24 && arr[0] === 0x89 && arr[1] === 0x50 && arr[2] === 0x4E && arr[3] === 0x47) {
        pngW = ((arr[16] << 24) | (arr[17] << 16) | (arr[18] << 8) | arr[19]) >>> 0;
        pngH = ((arr[20] << 24) | (arr[21] << 16) | (arr[22] << 8) | arr[23]) >>> 0;
      }
      window.__carromClashLastShareCard = {
        fileName: fileName,
        byteLength: arr.length,
        width: pngW,
        height: pngH,
        isPngMagic: arr.length >= 4 && arr[0] === 0x89 && arr[1] === 0x50 && arr[2] === 0x4E && arr[3] === 0x47,
        shareText: shareText
      };

      if (navigator.canShare && typeof File !== "undefined") {
        var file = new File([blob], fileName, { type: "image/png" });
        if (navigator.canShare({ files: [file] })) {
          navigator.share({ files: [file], title: "Carrom Clash Victory", text: shareText }).catch(function () {});
          return;
        }
      }

      var url = URL.createObjectURL(blob);
      var a = document.createElement("a");
      a.href = url;
      a.download = fileName;
      a.style.display = "none";
      document.body.appendChild(a);
      a.click();
      setTimeout(function () {
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
      }, 1000);
    } catch (err) {
      console.warn("[CarromShare] PNG share fallback warning:", err);
    }
  }
});

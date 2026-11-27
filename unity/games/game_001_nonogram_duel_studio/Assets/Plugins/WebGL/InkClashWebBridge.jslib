mergeInto(LibraryManager.library, {
  InkClashWsConnect: function (goNamePtr, urlPtr) {
    var goName = UTF8ToString(goNamePtr);
    var url = UTF8ToString(urlPtr);
    try {
      if (window.__inkClashWs) {
        try { window.__inkClashWs.close(); } catch (e) {}
        window.__inkClashWs = null;
      }
      var ws = new WebSocket(url);
      window.__inkClashWs = ws;
      ws.onopen = function () {
        if (window.__inkClashWs === ws) {
          SendMessage(goName, "OnJsWsOpen", "");
        }
      };
      ws.onmessage = function (ev) {
        if (window.__inkClashWs === ws && typeof ev.data === "string") {
          SendMessage(goName, "OnJsWsMessage", ev.data);
        }
      };
      ws.onerror = function () {
        if (window.__inkClashWs === ws) {
          SendMessage(goName, "OnJsWsError", "WebSocket transport error");
        }
      };
      ws.onclose = function (ev) {
        if (window.__inkClashWs === ws) {
          window.__inkClashWs = null;
          SendMessage(goName, "OnJsWsClose", "code=" + ev.code + " reason=" + (ev.reason || ""));
        }
      };
    } catch (err) {
      SendMessage(goName, "OnJsWsError", String(err));
    }
  },

  InkClashWsSend: function (jsonPtr) {
    var payload = UTF8ToString(jsonPtr);
    try {
      if (window.__inkClashWs && window.__inkClashWs.readyState === 1) {
        window.__inkClashWs.send(payload);
      }
    } catch (err) {
      console.warn("[InkClashWS] Send failed:", err);
    }
  },

  InkClashWsClose: function () {
    try {
      if (window.__inkClashWs) {
        var ws = window.__inkClashWs;
        window.__inkClashWs = null;
        ws.close(1000, "Client closed");
      }
    } catch (err) {}
  },

  InkClashCopyText: function (textPtr) {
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

  InkClashSharePngCard: function (fileNamePtr, base64PngPtr, shareTextPtr, width, height) {
    var fileName = UTF8ToString(fileNamePtr);
    var b64 = UTF8ToString(base64PngPtr);
    var shareText = UTF8ToString(shareTextPtr);
    try {
      var bin = atob(b64);
      var arr = new Uint8Array(bin.length);
      for (var i = 0; i < bin.length; i++) arr[i] = bin.charCodeAt(i);
      var blob = new Blob([arr], { type: "image/png" });

      // Parse exact PNG IHDR width/height for runtime diagnostics & E2E verification
      var pngW = width || 0;
      var pngH = height || 0;
      if (arr.length >= 24 && arr[0] === 0x89 && arr[1] === 0x50 && arr[2] === 0x4E && arr[3] === 0x47) {
        pngW = ((arr[16] << 24) | (arr[17] << 16) | (arr[18] << 8) | arr[19]) >>> 0;
        pngH = ((arr[20] << 24) | (arr[21] << 16) | (arr[22] << 8) | arr[23]) >>> 0;
      }
      window.__inkClashLastShareCard = {
        fileName: fileName,
        byteLength: arr.length,
        width: pngW,
        height: pngH,
        isPngMagic: arr.length >= 4 && arr[0] === 0x89 && arr[1] === 0x50 && arr[2] === 0x4E && arr[3] === 0x47,
        shareText: shareText,
        base64: b64
      };

      if (navigator.canShare && typeof File !== "undefined") {
        var file = new File([blob], fileName, { type: "image/png" });
        if (navigator.canShare({ files: [file] })) {
          navigator.share({ files: [file], title: "InkClash Brain Speed", text: shareText }).catch(function () {});
          return;
        }
      }

      // Clean desktop/preview PNG card download fallback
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
      console.warn("[InkClashShare] PNG share fallback warning:", err);
    }
  }
});

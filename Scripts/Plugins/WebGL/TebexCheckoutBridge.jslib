mergeInto(LibraryManager.library, {
  TebexOpenPopupCheckout: function (identPtr, fallbackUrlPtr, goNamePtr) {
    var ident = UTF8ToString(identPtr) || "";
    var fallbackUrl = UTF8ToString(fallbackUrlPtr) || "";
    var goName = UTF8ToString(goNamePtr) || "CoinStoreIAPManager";

    if (!/^[A-Za-z0-9\-_]+$/.test(ident)) return;

    function launchFallback() {
      if (fallbackUrl && /^https:\/\//i.test(fallbackUrl)) {
        window.open(fallbackUrl, "_blank", "noopener,noreferrer");
      }
    }

    function startTebexModal() {
      try {
        if (!window.Tebex || !window.Tebex.checkout) {
          launchFallback();
          return;
        }
        window.Tebex.checkout.init({
          ident: ident,
          theme: "dark"
        });
        window.Tebex.checkout.on("payment:complete", function () {
          try { SendMessage(goName, "OnWebGlTebexPaymentComplete", ident); } catch (e) {}
        });
        window.Tebex.checkout.on("close", function () {
          try { SendMessage(goName, "OnWebGlTebexClosed", ident); } catch (e) {}
        });
        window.Tebex.checkout.launch();
      } catch (err) {
        launchFallback();
      }
    }

    if (window.Tebex && window.Tebex.checkout) {
      startTebexModal();
      return;
    }

    var existing = document.getElementById("tebex-js-sdk");
    if (existing) {
      existing.addEventListener("load", startTebexModal, { once: true });
      existing.addEventListener("error", launchFallback, { once: true });
      return;
    }

    var s = document.createElement("script");
    s.id = "tebex-js-sdk";
    s.src = "https://js.tebex.io/v/1.js";
    s.async = true;
    s.onload = startTebexModal;
    s.onerror = launchFallback;
    document.head.appendChild(s);
  }
});

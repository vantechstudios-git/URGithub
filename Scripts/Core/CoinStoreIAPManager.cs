using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_IAP_5_ENABLED
using UnityEngine.Purchasing;
#endif

namespace CircleRoyale
{
    [Serializable]
    public struct CoinPackDefinition
    {
        public string productId;
        public string titleDe;
        public string titleEn;
        public int coins;
        public string bonusDe;
        public string bonusEn;
        public string badgeDe;
        public string badgeEn;
        public string fallbackPriceEur;
        public string fallbackPriceUsd;
        public Color accentColor;
    }

    [Serializable]
    public class CoinStoreTebexConfig
    {
        // Public Headless Store Token from Tebex Creator Dashboard -> Integrations / API Keys
        public string tebexPublicToken = "";
        // Optional fallback Tebex Webstore URL (e.g. https://yourgame.tebex.io)
        public string tebexStoreUrl = "";
        // Optional return URL after browser checkout completes
        public string tebexCompleteUrl = "";
        // Optional cancel URL if player cancels browser checkout
        public string tebexCancelUrl = "";
        // Enable only if distributing Desktop builds specifically via Mac App Store / Windows MS Store
        public bool useNativeStoreOnDesktop = false;
        // Tebex Package IDs mapped 1:1 to Packs[0..5] (500 .. 50,000 Coins)
        public string[] tebexPackageIds = new string[6];

        public void Normalize(int packCount)
        {
            tebexPublicToken = (tebexPublicToken ?? "").Trim();
            tebexStoreUrl = (tebexStoreUrl ?? "").Trim();
            tebexCompleteUrl = (tebexCompleteUrl ?? "").Trim();
            tebexCancelUrl = (tebexCancelUrl ?? "").Trim();
            if (tebexPackageIds == null || tebexPackageIds.Length != packCount)
            {
                var next = new string[packCount];
                if (tebexPackageIds != null)
                    Array.Copy(tebexPackageIds, next, Mathf.Min(tebexPackageIds.Length, packCount));
                tebexPackageIds = next;
            }
            for (int i = 0; i < tebexPackageIds.Length; i++)
                tebexPackageIds[i] = (tebexPackageIds[i] ?? "").Trim();
        }
    }

    /// <summary>
    /// Unified Real-Money Coin Store:
    /// - Desktop (Windows, macOS, Linux Standalone) &amp; Browser (WebGL): Tebex Headless API + Tebex.js WebGL Popup + optional Tebex SDK QR Checkout.
    /// - Mobile / App Store builds (Android, iOS, UWP): Unity In-App Purchasing 5.6+ (StoreController).
    /// </summary>
    public class CoinStoreIAPManager : MonoBehaviour
    {
        public static CoinStoreIAPManager Instance { get; private set; }

        public static readonly CoinPackDefinition[] Packs =
        {
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.1200",
                titleDe = "Starter-Beutel",
                titleEn = "Starter Pouch",
                coins = 1200,
                bonusDe = "Sofort-Guthaben",
                bonusEn = "Instant Balance",
                badgeDe = "",
                badgeEn = "",
                fallbackPriceEur = "1,49 €",
                fallbackPriceUsd = "$1.49",
                accentColor = new Color(0.42f, 0.78f, 0.96f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.2800",
                titleDe = "Kupfer-Kiste",
                titleEn = "Copper Crate",
                coins = 2800,
                bonusDe = "+16% Bonus-Coins",
                bonusEn = "+16% Bonus Coins",
                badgeDe = "",
                badgeEn = "",
                fallbackPriceEur = "2,99 €",
                fallbackPriceUsd = "$2.99",
                accentColor = new Color(0.32f, 0.86f, 0.56f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.5200",
                titleDe = "Silber-Tresor",
                titleEn = "Silver Vault",
                coins = 5200,
                bonusDe = "+29% Bonus-Coins",
                bonusEn = "+29% Bonus Coins",
                badgeDe = "BELIEBT",
                badgeEn = "POPULAR",
                fallbackPriceEur = "4,99 €",
                fallbackPriceUsd = "$4.99",
                accentColor = new Color(0.96f, 0.78f, 0.24f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.12000",
                titleDe = "Gold-Schatz",
                titleEn = "Gold Hoard",
                coins = 12000,
                bonusDe = "+49% Bonus-Coins",
                bonusEn = "+49% Bonus Coins",
                badgeDe = "",
                badgeEn = "",
                fallbackPriceEur = "9,99 €",
                fallbackPriceUsd = "$9.99",
                accentColor = new Color(0.98f, 0.58f, 0.18f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.28000",
                titleDe = "Kristall-Depot",
                titleEn = "Crystal Depot",
                coins = 28000,
                bonusDe = "+74% Bonus-Coins",
                bonusEn = "+74% Bonus Coins",
                badgeDe = "BESTER WERT",
                badgeEn = "BEST VALUE",
                fallbackPriceEur = "19,99 €",
                fallbackPriceUsd = "$19.99",
                accentColor = new Color(0.76f, 0.42f, 0.98f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.65000",
                titleDe = "Relikt-Tresor",
                titleEn = "Relic Vault",
                coins = 65000,
                bonusDe = "+102% Bonus-Coins",
                bonusEn = "+102% Bonus Coins",
                badgeDe = "MEGA",
                badgeEn = "MEGA",
                fallbackPriceEur = "39,99 €",
                fallbackPriceUsd = "$39.99",
                accentColor = new Color(0.98f, 0.34f, 0.44f)
            }
        };

        /// <summary>
        /// Optional server-side receipt verification callback for Unity IAP: (productId, receiptJson) => valid.
        /// </summary>
        public static Func<string, string, bool> CustomReceiptValidator;

        public event Action<string, bool> OnStatusChanged;
        public event Action<int, string> OnPurchaseSucceeded;
        public event Action<Texture2D, string, int> OnCheckoutQrChanged;

        public bool IsStoreInitialized { get; private set; }
        public bool IsPurchasing { get; private set; }
        public string LastStatusMessage { get; private set; } = "";
        public bool LastStatusIsError { get; private set; }
        public Texture2D ActiveQrTexture { get; private set; }
        public string ActiveCheckoutUrl { get; private set; } = "";

        private const string TebexApiBase = "https://headless.tebex.io/api";
        private const string ProcessedTxPrefKey = "CR_IAP_ProcessedTx";
        private const string InstallIdPrefKey = "CR_IAP_InstallId";
        private const string PendingBasketPrefKey = "CR_Tebex_PendingBasket";
        private const float PollIntervalSeconds = 3.5f;
        private const float MaxPollDurationSeconds = 600f;

        private readonly HashSet<string> _processedTxIds = new HashSet<string>();
        private readonly Dictionary<string, string> _tebexLivePrices = new Dictionary<string, string>();
        private CoinStoreTebexConfig _config;
        private string _installId;
        private Coroutine _tebexPollCoroutine;
        private bool _forceImmediatePoll;
        private bool _tebexPackagesFetched;

        private static bool _qrReflectionScanned;
        private static MethodInfo _qrEncodeMethod;
        private static MethodInfo _qrToTextureMethod;
        private static int _qrToTextureArgCount;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void TebexOpenPopupCheckout(string ident, string fallbackUrl, string gameObjectName);
#endif

#if UNITY_IAP_5_ENABLED
        private StoreController _storeController;
        private readonly Dictionary<string, Product> _fetchedProducts = new Dictionary<string, Product>();
        private bool _iapEventsSubscribed;
        private bool _isConnectingIap;
#endif

        [Serializable]
        private class PendingTebexBasket
        {
            public string basketIdent;
            public string productId;
            public string packageId;
            public int coins;
        }

        [Serializable]
        private class TebexCustomMeta
        {
            public string product_id;
            public int coins;
            public string install_id;
        }

        [Serializable]
        private class TebexCreateBasketRequest
        {
            public string complete_url;
            public string cancel_url;
            public bool complete_auto_redirect;
            public TebexCustomMeta custom;
        }

        [Serializable]
        private class TebexAddPackageRequest
        {
            public string package_id;
            public int quantity;
        }

        [Serializable]
        private class TebexLinks
        {
            public string payment;
            public string checkout;
        }

        [Serializable]
        private class TebexBasketPackage
        {
            public int id;
            public string name;
        }

        [Serializable]
        private class TebexBasketData
        {
            public int id;
            public string ident;
            public bool complete;
            public float total_price;
            public string currency;
            public TebexBasketPackage[] packages;
            public TebexLinks links;
        }

        [Serializable]
        private class TebexBasketResponse
        {
            public TebexBasketData data;
            public string detail;
            public string title;
        }

        [Serializable]
        private class TebexPackageEntry
        {
            public int id;
            public string name;
            public float base_price;
            public float total_price;
            public string currency;
        }

        [Serializable]
        private class TebexPackageListResponse
        {
            public TebexPackageEntry[] data;
        }

        public bool UseNativeStoreIap
        {
            get
            {
#if UNITY_IAP_5_ENABLED && (UNITY_ANDROID || UNITY_IOS || UNITY_WSA)
                return true;
#elif UNITY_IAP_5_ENABLED && (UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN)
                return _config != null && _config.useNativeStoreOnDesktop;
#else
                return false;
#endif
            }
        }

        public bool HasTebexConfigured
        {
            get
            {
                if (_config == null || string.IsNullOrEmpty(_config.tebexPublicToken))
                    return false;
                if (_config.tebexPackageIds != null)
                {
                    for (int i = 0; i < _config.tebexPackageIds.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(_config.tebexPackageIds[i]))
                            return true;
                    }
                }
                return IsValidHttpUrl(_config.tebexStoreUrl);
            }
        }

        public static CoinStoreIAPManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<CoinStoreIAPManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }
            GameObject go = new GameObject("CoinStoreIAPManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<CoinStoreIAPManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _installId = GetOrCreateInstallId();
            ReloadConfig();
            LoadProcessedTransactions();
            InitializeStore();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _tebexPollCoroutine != null)
                _forceImmediatePoll = true;
        }

        private void OnDestroy()
        {
#if UNITY_IAP_5_ENABLED
            UnsubscribeIap5Events();
#endif
            if (Instance == this)
                Instance = null;
        }

        public void ReloadConfig()
        {
            _config = null;
            var asset = Resources.Load<TextAsset>("coin_store_config");
            if (asset != null && !string.IsNullOrEmpty(asset.text))
            {
                try
                {
                    _config = JsonUtility.FromJson<CoinStoreTebexConfig>(asset.text);
                }
                catch
                {
                    _config = null;
                }
            }
            if (_config == null)
                _config = new CoinStoreTebexConfig();
            _config.Normalize(Packs.Length);
            _tebexPackagesFetched = false;
            _tebexLivePrices.Clear();
        }

        private static string GetOrCreateInstallId()
        {
            string id = PlayerPrefs.GetString(InstallIdPrefKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(InstallIdPrefKey, id);
                PlayerPrefs.Save();
            }
            return id;
        }

        private void LoadProcessedTransactions()
        {
            _processedTxIds.Clear();
            string raw = PlayerPrefs.GetString(ProcessedTxPrefKey, "");
            if (string.IsNullOrEmpty(raw)) return;
            string[] parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrEmpty(parts[i]))
                    _processedTxIds.Add(parts[i]);
            }
        }

        private void SaveProcessedTransaction(string txId)
        {
            if (string.IsNullOrEmpty(txId)) return;
            _processedTxIds.Add(txId);
            var list = new List<string>(_processedTxIds);
            if (list.Count > 96)
                list.RemoveRange(0, list.Count - 96);
            PlayerPrefs.SetString(ProcessedTxPrefKey, string.Join("|", list));
            PlayerPrefs.Save();
        }

        private static void SavePendingBasket(PendingTebexBasket pending)
        {
            if (pending == null || string.IsNullOrEmpty(pending.basketIdent))
                PlayerPrefs.DeleteKey(PendingBasketPrefKey);
            else
                PlayerPrefs.SetString(PendingBasketPrefKey, JsonUtility.ToJson(pending));
            PlayerPrefs.Save();
        }

        private static PendingTebexBasket LoadPendingBasket()
        {
            string raw = PlayerPrefs.GetString(PendingBasketPrefKey, "");
            if (string.IsNullOrEmpty(raw)) return null;
            try
            {
                var p = JsonUtility.FromJson<PendingTebexBasket>(raw);
                return p != null && !string.IsNullOrEmpty(p.basketIdent) ? p : null;
            }
            catch
            {
                return null;
            }
        }

        public static bool IsValidHttpUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return false;
            return uri.Scheme == Uri.UriSchemeHttps;
        }

        public void InitializeStore()
        {
            if (UseNativeStoreIap)
            {
#if UNITY_IAP_5_ENABLED
                if (IsStoreInitialized || _isConnectingIap) return;
                _ = InitializeIap5Async();
#endif
                return;
            }

            // Desktop & Browser (WebGL): Tebex Headless Store
            IsStoreInitialized = true;
            if (_config != null && !string.IsNullOrEmpty(_config.tebexPublicToken))
            {
                if (!_tebexPackagesFetched)
                    StartCoroutine(FetchTebexPackagesCoroutine());

                var pending = LoadPendingBasket();
                if (pending != null && _tebexPollCoroutine == null)
                    _tebexPollCoroutine = StartCoroutine(PollTebexBasketCoroutine(pending, maxDuration: 15f));

                SetStatus(Loc.T("Tebex-Shop bereit • Sichere Zahlung im Browser / QR-Checkout.", "Tebex Store ready • Secure Browser / QR Checkout."), false);
            }
            else if (_config != null && IsValidHttpUrl(_config.tebexStoreUrl))
            {
                SetStatus(Loc.T("Tebex Webstore bereit.", "Tebex Webstore ready."), false);
            }
            else
            {
#if UNITY_EDITOR
                SetStatus(Loc.T("Editor-Sandbox aktiv • Tebex unter Simple Royale -> Shop konfigurieren.", "Editor Sandbox active • Configure Tebex via Simple Royale -> Shop."), false);
#else
                SetStatus(Loc.T("Tebex noch nicht konfiguriert (Public Token fehlt).", "Tebex not configured yet (Public Token missing)."), false);
#endif
            }
        }

        public string GetLocalizedPrice(int packIndex)
        {
            if (packIndex < 0 || packIndex >= Packs.Length) return "";
            var pack = Packs[packIndex];
#if UNITY_IAP_5_ENABLED
            if (UseNativeStoreIap && IsStoreInitialized && _fetchedProducts.TryGetValue(pack.productId, out var prod))
            {
                if (prod != null && prod.metadata != null && !string.IsNullOrEmpty(prod.metadata.localizedPriceString))
                    return prod.metadata.localizedPriceString;
            }
#endif
            if (_config != null && _config.tebexPackageIds != null && packIndex < _config.tebexPackageIds.Length)
            {
                string pkgId = _config.tebexPackageIds[packIndex];
                if (!string.IsNullOrEmpty(pkgId) && _tebexLivePrices.TryGetValue(pkgId, out string livePrice))
                    return livePrice;
            }
            return Loc.IsGerman ? pack.fallbackPriceEur : pack.fallbackPriceUsd;
        }

        public string GetProviderBannerText()
        {
            if (UseNativeStoreIap)
            {
                return IsStoreInitialized
                    ? Loc.T("Sichere Zahlung über Store (Google Play / App Store / Microsoft Store)", "Secure checkout via Store (Google Play / App Store / Microsoft Store)")
                    : Loc.T("Store wird initialisiert...", "Initializing Store...");
            }

            if (_config != null && !string.IsNullOrEmpty(_config.tebexPublicToken))
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return Loc.T("Tebex In-Game Popup Checkout • Karte, PayPal, Apple/Google Pay, Paysafecard", "Tebex In-Game Popup Checkout • Card, PayPal, Apple/Google Pay, Paysafecard");
#else
                return Loc.T("Tebex Desktop Checkout • Karte, PayPal, Apple/Google Pay, Paysafecard & QR", "Tebex Desktop Checkout • Card, PayPal, Apple/Google Pay, Paysafecard & QR");
#endif
            }

            if (_config != null && IsValidHttpUrl(_config.tebexStoreUrl))
                return Loc.T("Tebex Webstore Checkout", "Tebex Webstore Checkout");

#if UNITY_EDITOR
            return Loc.T("Tebex Sandbox • Im Menü 'Simple Royale -> Shop -> Tebex Setup' einrichten", "Tebex Sandbox • Configure in 'Simple Royale -> Shop -> Tebex Setup'");
#else
            return Loc.T("Tebex Shop • Bitte Public Token & Paket-IDs im Editor hinterlegen", "Tebex Shop • Please configure Public Token & Package IDs");
#endif
        }

        public void ClearActiveCheckoutQr()
        {
            if (ActiveQrTexture != null)
            {
                Destroy(ActiveQrTexture);
                ActiveQrTexture = null;
            }
            ActiveCheckoutUrl = "";
            OnCheckoutQrChanged?.Invoke(null, "", 0);
        }

        public void BuyPack(int packIndex)
        {
            if (packIndex < 0 || packIndex >= Packs.Length) return;
            var pack = Packs[packIndex];

            if (UseNativeStoreIap)
            {
#if UNITY_IAP_5_ENABLED
                if (IsPurchasing)
                {
                    SetStatus(Loc.T("Kauf läuft bereits...", "Purchase already in progress..."), false);
                    return;
                }
                if (!IsStoreInitialized || _storeController == null || !_fetchedProducts.TryGetValue(pack.productId, out var product))
                {
                    InitializeStore();
                    SetStatus(Loc.T("Store nicht bereit – verbinde erneut...", "Store not ready – reconnecting..."), true);
                    SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                    return;
                }
                if (!product.availableToPurchase)
                {
                    SetStatus(Loc.T("Paket derzeit im Store nicht verfügbar.", "Pack is currently unavailable in the store."), true);
                    SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                    return;
                }
                IsPurchasing = true;
                SetStatus(Loc.T($"Starte Zahlung für {pack.coins:N0} Coins...", $"Starting checkout for {pack.coins:N0} Coins..."), false);
                _storeController.PurchaseProduct(product);
#endif
                return;
            }

            // Tebex Desktop & Browser Flow
            string pkgId = (_config != null && _config.tebexPackageIds != null && packIndex < _config.tebexPackageIds.Length)
                ? _config.tebexPackageIds[packIndex]
                : "";

            if (_config != null && !string.IsNullOrEmpty(_config.tebexPublicToken) && !string.IsNullOrEmpty(pkgId))
            {
                if (IsPurchasing)
                {
                    SetStatus(Loc.T("Erstelle Tebex-Checkout...", "Creating Tebex checkout..."), false);
                    return;
                }
                if (_tebexPollCoroutine != null)
                {
                    StopCoroutine(_tebexPollCoroutine);
                    _tebexPollCoroutine = null;
                }
                ClearActiveCheckoutQr();
                StartCoroutine(CreateAndLaunchTebexCheckoutCoroutine(pack, pkgId));
                return;
            }

            if (_config != null && IsValidHttpUrl(_config.tebexStoreUrl))
            {
                Application.OpenURL(_config.tebexStoreUrl);
                SoundLibrary.PlayUi("crate_tick", 0.35f, 0.02f);
                SetStatus(Loc.T("Tebex Webstore im Browser geöffnet.", "Opened Tebex Webstore in browser."), false);
                return;
            }

#if UNITY_EDITOR
            string sandboxTx = $"EDITOR_{pack.productId}_{DateTime.UtcNow.Ticks}";
            GrantCoinsAmount(pack.coins, pack.productId, sandboxTx);
            SetStatus(Loc.T($"[Editor-Test] +{pack.coins:N0} Coins gutgeschrieben!", $"[Editor Test] +{pack.coins:N0} Coins credited!"), false);
#else
            SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
            SetStatus(Loc.T("Tebex Public Token oder Paket-ID nicht konfiguriert.", "Tebex Public Token or Package ID not configured."), true);
#endif
        }

        public void RestorePurchases()
        {
            if (UseNativeStoreIap)
            {
#if UNITY_IAP_5_ENABLED
                if (!IsStoreInitialized || _storeController == null)
                {
                    SetStatus(Loc.T("Store nicht verbunden.", "Store not connected."), true);
                    return;
                }
                SetStatus(Loc.T("Prüfe & stelle Käufe wieder her...", "Checking & restoring purchases..."), false);
                _storeController.FetchPurchases();
#endif
                return;
            }

            var pending = LoadPendingBasket();
            if (pending != null && _config != null && !string.IsNullOrEmpty(_config.tebexPublicToken))
            {
                if (_tebexPollCoroutine != null)
                {
                    _forceImmediatePoll = true;
                    SetStatus(Loc.T("Prüfe offene Tebex-Zahlung...", "Checking pending Tebex payment..."), false);
                }
                else
                {
                    _tebexPollCoroutine = StartCoroutine(PollTebexBasketCoroutine(pending, maxDuration: 15f));
                }
            }
            else
            {
                SetStatus(Loc.T("Keine offene Tebex-Zahlung gefunden • Gekaufte Coins sind gespeichert.", "No pending Tebex checkout found • Purchased Coins are saved."), false);
            }
        }

        // Called from WebGL Tebex.js popup events via SendMessage
        public void OnWebGlTebexPaymentComplete(string basketIdent)
        {
            _forceImmediatePoll = true;
            SetStatus(Loc.T("Zahlung abgeschlossen – bestätige Coins mit Tebex...", "Payment completed — verifying Coins with Tebex..."), false);
        }

        public void OnWebGlTebexClosed(string basketIdent)
        {
            _forceImmediatePoll = true;
        }

        private IEnumerator FetchTebexPackagesCoroutine()
        {
            _tebexPackagesFetched = true;
            string url = $"{TebexApiBase}/accounts/{Uri.EscapeDataString(_config.tebexPublicToken)}/packages";
            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("Accept", "application/json");
                req.timeout = 12;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                    yield break;

                TebexPackageListResponse list = null;
                try { list = JsonUtility.FromJson<TebexPackageListResponse>(req.downloadHandler.text); } catch { list = null; }
                if (list == null || list.data == null) yield break;

                _tebexLivePrices.Clear();
                for (int i = 0; i < list.data.Length; i++)
                {
                    var pkg = list.data[i];
                    if (pkg != null && pkg.id > 0)
                        _tebexLivePrices[pkg.id.ToString()] = FormatTebexCurrency(pkg.total_price, pkg.currency);
                }
                OnStatusChanged?.Invoke(LastStatusMessage, LastStatusIsError);
            }
        }

        private static string FormatTebexCurrency(float amount, string currency)
        {
            string code = (currency ?? "EUR").Trim().ToUpperInvariant();
            string num = Loc.IsGerman
                ? amount.ToString("0.00", CultureInfo.GetCultureInfo("de-DE"))
                : amount.ToString("0.00", CultureInfo.InvariantCulture);

            return code switch
            {
                "EUR" => Loc.IsGerman ? $"{num} €" : $"€{num}",
                "USD" => $"${num}",
                "GBP" => $"£{num}",
                _ => $"{num} {code}"
            };
        }

        private IEnumerator CreateAndLaunchTebexCheckoutCoroutine(CoinPackDefinition pack, string pkgId)
        {
            IsPurchasing = true;
            SetStatus(Loc.T($"Erstelle Tebex-Warenkorb für {pack.coins:N0} Coins...", $"Creating Tebex basket for {pack.coins:N0} Coins..."), false);

            // 1. Create Basket
            string createUrl = $"{TebexApiBase}/accounts/{Uri.EscapeDataString(_config.tebexPublicToken)}/baskets";
            var createBody = new TebexCreateBasketRequest
            {
                complete_url = IsValidHttpUrl(_config.tebexCompleteUrl) ? _config.tebexCompleteUrl : null,
                cancel_url = IsValidHttpUrl(_config.tebexCancelUrl) ? _config.tebexCancelUrl : null,
                complete_auto_redirect = true,
                custom = new TebexCustomMeta
                {
                    product_id = pack.productId,
                    coins = pack.coins,
                    install_id = _installId
                }
            };

            string basketIdent = null;
            using (var createReq = BuildJsonPost(createUrl, JsonUtility.ToJson(createBody)))
            {
                createReq.timeout = 15;
                yield return createReq.SendWebRequest();

                if (createReq.result != UnityWebRequest.Result.Success)
                {
                    IsPurchasing = false;
                    SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                    SetStatus(Loc.T("Tebex nicht erreichbar. Bitte später erneut versuchen.", "Tebex unreachable. Please try again shortly."), true);
                    yield break;
                }

                TebexBasketResponse basketResp = null;
                try { basketResp = JsonUtility.FromJson<TebexBasketResponse>(createReq.downloadHandler.text); } catch { basketResp = null; }
                basketIdent = basketResp?.data?.ident;
                if (string.IsNullOrEmpty(basketIdent))
                {
                    IsPurchasing = false;
                    SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                    string err = !string.IsNullOrEmpty(basketResp?.detail) ? basketResp.detail : "Basket error";
                    SetStatus(Loc.T($"Tebex-Warenkorb fehlgeschlagen: {err}", $"Tebex basket failed: {err}"), true);
                    yield break;
                }
            }

            // 2. Add Package to Basket
            string addUrl = $"{TebexApiBase}/baskets/{Uri.EscapeDataString(basketIdent)}/packages";
            var addBody = new TebexAddPackageRequest
            {
                package_id = pkgId,
                quantity = 1
            };

            string checkoutUrl = "";
            using (var addReq = BuildJsonPost(addUrl, JsonUtility.ToJson(addBody)))
            {
                addReq.timeout = 15;
                yield return addReq.SendWebRequest();

                if (addReq.result != UnityWebRequest.Result.Success)
                {
                    IsPurchasing = false;
                    SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                    SetStatus(Loc.T("Tebex-Paket konnte nicht hinzugefügt werden.", "Failed to add package to Tebex basket."), true);
                    yield break;
                }

                TebexBasketResponse addResp = null;
                try { addResp = JsonUtility.FromJson<TebexBasketResponse>(addReq.downloadHandler.text); } catch { addResp = null; }
                checkoutUrl = addResp?.data?.links?.checkout ?? "";
                if (string.IsNullOrEmpty(checkoutUrl))
                    checkoutUrl = $"https://checkout.tebex.io/checkout/{basketIdent}";
            }

            if (!IsValidHttpUrl(checkoutUrl))
            {
                IsPurchasing = false;
                SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                SetStatus(Loc.T("Ungültige Tebex-Checkout-URL.", "Invalid Tebex checkout URL."), true);
                yield break;
            }

            var pending = new PendingTebexBasket
            {
                basketIdent = basketIdent,
                productId = pack.productId,
                packageId = pkgId,
                coins = pack.coins
            };
            SavePendingBasket(pending);
            ActiveCheckoutUrl = checkoutUrl;
            IsPurchasing = false;

#if UNITY_WEBGL && !UNITY_EDITOR
            TebexOpenPopupCheckout(basketIdent, checkoutUrl, gameObject.name);
            SetStatus(Loc.T("Tebex-Popup geöffnet – warte auf Zahlungsbestätigung...", "Tebex popup opened — waiting for payment confirmation..."), false);
#else
            Texture2D qrTex = TryGenerateTebexQrTexture(checkoutUrl);
            if (qrTex != null)
            {
                ActiveQrTexture = qrTex;
                OnCheckoutQrChanged?.Invoke(qrTex, checkoutUrl, pack.coins);
            }
            Application.OpenURL(checkoutUrl);
            SetStatus(qrTex != null
                ? Loc.T("Checkout im Browser & als QR-Code bereit – warte auf Zahlung...", "Checkout open in browser & as QR code — awaiting payment...")
                : Loc.T("Tebex-Checkout im Browser geöffnet – warte auf Bestätigung...", "Tebex checkout opened in browser — awaiting confirmation..."), false);
#endif

            _tebexPollCoroutine = StartCoroutine(PollTebexBasketCoroutine(pending, MaxPollDurationSeconds));
        }

        private IEnumerator PollTebexBasketCoroutine(PendingTebexBasket pending, float maxDuration)
        {
            float elapsed = 0f;
            float waitTimer = 1.2f;

            while (elapsed < maxDuration)
            {
                if (_forceImmediatePoll)
                {
                    _forceImmediatePoll = false;
                    waitTimer = 0f;
                }

                if (waitTimer > 0f)
                {
                    waitTimer -= Time.unscaledDeltaTime;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                    continue;
                }

                string checkUrl = $"{TebexApiBase}/accounts/{Uri.EscapeDataString(_config.tebexPublicToken)}/baskets/{Uri.EscapeDataString(pending.basketIdent)}";
                using (var req = UnityWebRequest.Get(checkUrl))
                {
                    req.SetRequestHeader("Accept", "application/json");
                    req.timeout = 12;
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        TebexBasketResponse resp = null;
                        try { resp = JsonUtility.FromJson<TebexBasketResponse>(req.downloadHandler.text); } catch { resp = null; }

                        if (resp != null && resp.data != null && resp.data.complete &&
                            string.Equals(resp.data.ident, pending.basketIdent, StringComparison.Ordinal))
                        {
                            if (BasketContainsPackage(resp.data, pending.packageId))
                            {
                                SavePendingBasket(null);
                                ClearActiveCheckoutQr();
                                _tebexPollCoroutine = null;
                                GrantCoinsAmount(pending.coins, pending.productId, $"TBX_{pending.basketIdent}");
                                SetStatus(Loc.T($"Tebex-Zahlung bestätigt! +{pending.coins:N0} Coins erhalten!", $"Tebex payment confirmed! +{pending.coins:N0} Coins received!"), false);
                                yield break;
                            }
                        }
                    }
                    else if (req.responseCode == 404)
                    {
                        SavePendingBasket(null);
                        _tebexPollCoroutine = null;
                        yield break;
                    }
                }

                waitTimer = PollIntervalSeconds;
            }

            _tebexPollCoroutine = null;
            SetStatus(Loc.T("Wartezeit überschritten – falls bezahlt, klicke 'Zahlung prüfen'.", "Timed out — if you completed payment, click 'Verify Payment'."), false);
        }

        private static bool BasketContainsPackage(TebexBasketData data, string expectedPkgId)
        {
            if (data == null || data.packages == null || data.packages.Length == 0)
                return false;
            if (!int.TryParse(expectedPkgId, out int expectedId))
                return data.packages.Length > 0;
            for (int i = 0; i < data.packages.Length; i++)
            {
                if (data.packages[i] != null && data.packages[i].id == expectedId)
                    return true;
            }
            return false;
        }

        private static Texture2D TryGenerateTebexQrTexture(string checkoutUrl)
        {
            if (string.IsNullOrEmpty(checkoutUrl)) return null;
            EnsureQrReflectionMethods();
            if (_qrEncodeMethod == null || _qrToTextureMethod == null) return null;

            try
            {
                object qrObj = _qrEncodeMethod.Invoke(null, new object[] { checkoutUrl });
                if (qrObj == null) return null;
                object texObj = _qrToTextureArgCount == 3
                    ? _qrToTextureMethod.Invoke(null, new object[] { qrObj, 8, 2 })
                    : _qrToTextureMethod.Invoke(null, new object[] { qrObj });
                return texObj as Texture2D;
            }
            catch
            {
                return null;
            }
        }

        private static void EnsureQrReflectionMethods()
        {
            if (_qrReflectionScanned) return;
            _qrReflectionScanned = true;

            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                Type qrCodeType = null;
                Type utilsType = null;

                for (int a = 0; a < assemblies.Length; a++)
                {
                    string asmName = assemblies[a].GetName().Name ?? "";
                    bool isTebexAsm = asmName.IndexOf("Tebex", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isTebexAsm && asmName != "Assembly-CSharp") continue;

                    Type[] types;
                    try { types = assemblies[a].GetTypes(); } catch { continue; }
                    for (int t = 0; t < types.Length; t++)
                    {
                        var tp = types[t];
                        if (tp.Name == "QrCode")
                        {
                            var enc = tp.GetMethod("Encode", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null)
                                ?? tp.GetMethod("EncodeText", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                            if (enc != null)
                            {
                                qrCodeType = tp;
                                _qrEncodeMethod = enc;
                            }
                        }
                        else if (tp.Name == "Utilities")
                        {
                            var methods = tp.GetMethods(BindingFlags.Public | BindingFlags.Static);
                            for (int m = 0; m < methods.Length; m++)
                            {
                                if (methods[m].Name != "QrToTexture") continue;
                                var ps = methods[m].GetParameters();
                                if (ps.Length == 3 && ps[1].ParameterType == typeof(int) && ps[2].ParameterType == typeof(int))
                                {
                                    utilsType = tp;
                                    _qrToTextureMethod = methods[m];
                                    _qrToTextureArgCount = 3;
                                    break;
                                }
                                if (ps.Length == 1 && _qrToTextureMethod == null)
                                {
                                    utilsType = tp;
                                    _qrToTextureMethod = methods[m];
                                    _qrToTextureArgCount = 1;
                                }
                            }
                        }
                    }
                }

                if (qrCodeType == null || utilsType == null)
                {
                    _qrEncodeMethod = null;
                    _qrToTextureMethod = null;
                }
            }
            catch
            {
                _qrEncodeMethod = null;
                _qrToTextureMethod = null;
            }
        }

        private static UnityWebRequest BuildJsonPost(string url, string jsonBody)
        {
            var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            req.SetRequestHeader("Accept", "application/json");
            return req;
        }

        private void GrantCoinsAmount(int coins, string productId, string transactionId)
        {
            if (coins <= 0) return;
            if (!string.IsNullOrEmpty(transactionId) && _processedTxIds.Contains(transactionId))
                return;

            SaveProcessedTransaction(transactionId);
            CosmeticShopSystem.AddCoins(coins);
            SoundLibrary.PlayUi("rank_up", 0.72f, 0.02f);
            OnPurchaseSucceeded?.Invoke(coins, productId);
        }

        private void SetStatus(string msg, bool isError)
        {
            LastStatusMessage = msg;
            LastStatusIsError = isError;
            OnStatusChanged?.Invoke(msg, isError);
        }

        private static bool TryFindPack(string productId, out CoinPackDefinition found)
        {
            for (int i = 0; i < Packs.Length; i++)
            {
                if (Packs[i].productId == productId)
                {
                    found = Packs[i];
                    return true;
                }
            }
            found = default;
            return false;
        }

#if UNITY_IAP_5_ENABLED
        private async System.Threading.Tasks.Task InitializeIap5Async()
        {
            _isConnectingIap = true;
            try
            {
                _storeController = UnityIAPServices.StoreController();
                if (_storeController == null)
                {
                    SetStatus(Loc.T("StoreController nicht verfügbar.", "StoreController unavailable."), true);
                    return;
                }

                SubscribeIap5Events();
                SetStatus(Loc.T("Verbinde mit Store...", "Connecting to Store..."), false);
                await _storeController.Connect();

                var defs = new List<ProductDefinition>(Packs.Length);
                for (int i = 0; i < Packs.Length; i++)
                    defs.Add(new ProductDefinition(Packs[i].productId, ProductType.Consumable));

                _storeController.FetchProducts(defs);
            }
            catch (Exception ex)
            {
                IsStoreInitialized = false;
                SetStatus(Loc.T($"Store-Init fehlgeschlagen: {ex.Message}", $"Store init failed: {ex.Message}"), true);
            }
            finally
            {
                _isConnectingIap = false;
            }
        }

        private void SubscribeIap5Events()
        {
            if (_storeController == null || _iapEventsSubscribed) return;
            _storeController.OnProductsFetched += OnIap5ProductsFetched;
            _storeController.OnProductsFetchFailed += OnIap5ProductsFetchFailed;
            _storeController.OnPurchasePending += OnIap5PurchasePending;
            _storeController.OnPurchaseConfirmed += OnIap5PurchaseConfirmed;
            _storeController.OnPurchaseFailed += OnIap5PurchaseFailed;
            _storeController.OnPurchasesFetched += OnIap5PurchasesFetched;
            _storeController.OnStoreDisconnected += OnIap5StoreDisconnected;
            _iapEventsSubscribed = true;
        }

        private void UnsubscribeIap5Events()
        {
            if (_storeController == null || !_iapEventsSubscribed) return;
            _storeController.OnProductsFetched -= OnIap5ProductsFetched;
            _storeController.OnProductsFetchFailed -= OnIap5ProductsFetchFailed;
            _storeController.OnPurchasePending -= OnIap5PurchasePending;
            _storeController.OnPurchaseConfirmed -= OnIap5PurchaseConfirmed;
            _storeController.OnPurchaseFailed -= OnIap5PurchaseFailed;
            _storeController.OnPurchasesFetched -= OnIap5PurchasesFetched;
            _storeController.OnStoreDisconnected -= OnIap5StoreDisconnected;
            _iapEventsSubscribed = false;
        }

        private void OnIap5ProductsFetched(List<Product> products)
        {
            _fetchedProducts.Clear();
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    var p = products[i];
                    if (p != null && p.definition != null && !string.IsNullOrEmpty(p.definition.id))
                        _fetchedProducts[p.definition.id] = p;
                }
            }
            IsStoreInitialized = true;
            SetStatus(Loc.T("Store bereit.", "Store ready."), false);
            _storeController?.FetchPurchases();
        }

        private void OnIap5ProductsFetchFailed(ProductFetchFailed failed)
        {
            IsStoreInitialized = false;
            string reason = failed != null ? failed.FailureReason.ToString() : "Unknown";
            SetStatus(Loc.T($"Produkte konnten nicht geladen werden ({reason}).", $"Failed to fetch store products ({reason})."), true);
        }

        private void OnIap5StoreDisconnected(StoreConnectionFailureDescription description)
        {
            IsStoreInitialized = false;
            IsPurchasing = false;
            SetStatus(Loc.T("Store-Verbindung getrennt.", "Store disconnected."), true);
        }

        private void OnIap5PurchasePending(PendingOrder pendingOrder)
        {
            IsPurchasing = false;
            if (pendingOrder == null) return;

            string txId = pendingOrder.Info != null ? (pendingOrder.Info.TransactionID ?? "") : "";
            string receipt = pendingOrder.Info != null ? (pendingOrder.Info.Receipt ?? "") : "";

            bool grantedAny = false;
            if (pendingOrder.CartOrdered != null)
            {
                foreach (var cartItem in pendingOrder.CartOrdered.Items())
                {
                    string pid = cartItem?.Product?.definition?.id ?? "";
                    if (string.IsNullOrEmpty(pid)) continue;

                    if (CustomReceiptValidator != null && !CustomReceiptValidator(pid, receipt))
                    {
                        SetStatus(Loc.T("Beleg-Prüfung fehlgeschlagen.", "Receipt verification failed."), true);
                        SoundLibrary.PlayUi("empty_click", 0.52f, 0.04f);
                        return;
                    }

                    if (TryFindPack(pid, out var pack))
                    {
                        string uniqueTx = string.IsNullOrEmpty(txId) ? $"IAP5_{pid}_{DateTime.UtcNow.Ticks}" : $"{txId}_{pid}";
                        GrantCoinsAmount(pack.coins, pack.productId, uniqueTx);
                        SetStatus(Loc.T($"Kauf erfolgreich! +{pack.coins:N0} Coins erhalten!", $"Purchase successful! +{pack.coins:N0} Coins received!"), false);
                        grantedAny = true;
                    }
                    else
                    {
                        SetStatus(Loc.T($"Unbekanntes Produkt: {pid}", $"Unknown product: {pid}"), true);
                    }
                }
            }

            if (grantedAny)
                _storeController?.ConfirmPurchase(pendingOrder);
        }

        private void OnIap5PurchaseConfirmed(Order order)
        {
            IsPurchasing = false;
            if (order is FailedOrder failed)
            {
                SetStatus(Loc.T($"Bestätigung fehlgeschlagen: {failed.FailureReason}", $"Confirmation failed: {failed.FailureReason}"), true);
                SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
            }
        }

        private void OnIap5PurchaseFailed(FailedOrder failedOrder)
        {
            IsPurchasing = false;
            if (failedOrder == null)
            {
                SetStatus(Loc.T("Kauf fehlgeschlagen.", "Purchase failed."), true);
                return;
            }
            if (failedOrder.FailureReason == PurchaseFailureReason.UserCancelled)
            {
                SetStatus(Loc.T("Kauf abgebrochen.", "Purchase cancelled."), false);
                return;
            }
            string detail = string.IsNullOrEmpty(failedOrder.Details)
                ? failedOrder.FailureReason.ToString()
                : $"{failedOrder.FailureReason}: {failedOrder.Details}";
            SetStatus(Loc.T($"Kauf fehlgeschlagen: {detail}", $"Purchase failed: {detail}"), true);
            SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
        }

        private void OnIap5PurchasesFetched(Orders orders)
        {
            if (orders == null) return;
            if (orders.PendingOrders != null)
            {
                foreach (var po in orders.PendingOrders)
                    OnIap5PurchasePending(po);
            }
        }
#endif
    }
}

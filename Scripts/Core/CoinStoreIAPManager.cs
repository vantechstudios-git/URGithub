using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IAP_ENABLED
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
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

    /// <summary>
    /// Cross-platform Real-Money Coin Store powered by Unity In-App Purchasing (Google Play, Apple App Store, Microsoft Store).
    /// Install &amp; enable via menu: Simple Royale -> Shop -> Install Unity IAP (Echtgeld-Shop).
    /// Includes duplicate transaction protection, localized store prices, Apple Restore Purchases,
    /// optional server receipt validator hook, and Unity Editor sandbox testing.
    /// </summary>
    public class CoinStoreIAPManager : MonoBehaviour
#if UNITY_IAP_ENABLED
        , IDetailedStoreListener
#endif
    {
        public static CoinStoreIAPManager Instance { get; private set; }

        public static readonly CoinPackDefinition[] Packs =
        {
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.500",
                titleDe = "Starter-Beutel",
                titleEn = "Starter Pouch",
                coins = 500,
                bonusDe = "Sofort-Guthaben",
                bonusEn = "Instant Balance",
                badgeDe = "",
                badgeEn = "",
                fallbackPriceEur = "0,99 €",
                fallbackPriceUsd = "$0.99",
                accentColor = new Color(0.42f, 0.78f, 0.96f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.1400",
                titleDe = "Kupfer-Kiste",
                titleEn = "Copper Crate",
                coins = 1400,
                bonusDe = "+12% Bonus-Coins",
                bonusEn = "+12% Bonus Coins",
                badgeDe = "",
                badgeEn = "",
                fallbackPriceEur = "2,49 €",
                fallbackPriceUsd = "$2.49",
                accentColor = new Color(0.32f, 0.86f, 0.56f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.3200",
                titleDe = "Silber-Tresor",
                titleEn = "Silver Vault",
                coins = 3200,
                bonusDe = "+28% Bonus-Coins",
                bonusEn = "+28% Bonus Coins",
                badgeDe = "BELIEBT",
                badgeEn = "POPULAR",
                fallbackPriceEur = "4,99 €",
                fallbackPriceUsd = "$4.99",
                accentColor = new Color(0.96f, 0.78f, 0.24f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.7500",
                titleDe = "Gold-Schatz",
                titleEn = "Gold Hoard",
                coins = 7500,
                bonusDe = "+50% Bonus-Coins",
                bonusEn = "+50% Bonus Coins",
                badgeDe = "",
                badgeEn = "",
                fallbackPriceEur = "9,99 €",
                fallbackPriceUsd = "$9.99",
                accentColor = new Color(0.98f, 0.58f, 0.18f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.18000",
                titleDe = "Kristall-Depot",
                titleEn = "Crystal Depot",
                coins = 18000,
                bonusDe = "+80% Bonus-Coins",
                bonusEn = "+80% Bonus Coins",
                badgeDe = "BESTER WERT",
                badgeEn = "BEST VALUE",
                fallbackPriceEur = "19,99 €",
                fallbackPriceUsd = "$19.99",
                accentColor = new Color(0.76f, 0.42f, 0.98f)
            },
            new CoinPackDefinition
            {
                productId = "com.simpleroyale.coins.50000",
                titleDe = "Relikt-Tresor",
                titleEn = "Relic Vault",
                coins = 50000,
                bonusDe = "+100% Bonus-Coins",
                bonusEn = "+100% Bonus Coins",
                badgeDe = "MEGA",
                badgeEn = "MEGA",
                fallbackPriceEur = "49,99 €",
                fallbackPriceUsd = "$49.99",
                accentColor = new Color(0.98f, 0.34f, 0.44f)
            }
        };

        /// <summary>
        /// Optional server-side receipt verification callback: (productId, receiptJson) => valid.
        /// If null, Unity IAP store confirmation is accepted directly.
        /// </summary>
        public static Func<string, string, bool> CustomReceiptValidator;

        public event Action<string, bool> OnStatusChanged;
        public event Action<int, string> OnPurchaseSucceeded;

        public bool IsStoreInitialized { get; private set; }
        public bool IsPurchasing { get; private set; }
        public string LastStatusMessage { get; private set; } = "";
        public bool LastStatusIsError { get; private set; }

        private const string ProcessedTxPrefKey = "CR_IAP_ProcessedTx";
        private readonly HashSet<string> _processedTxIds = new HashSet<string>();

#if UNITY_IAP_ENABLED
        private IStoreController _storeController;
        private IExtensionProvider _storeExtensions;
#endif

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
            LoadProcessedTransactions();
            InitializeStore();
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
            if (list.Count > 64)
                list.RemoveRange(0, list.Count - 64);
            PlayerPrefs.SetString(ProcessedTxPrefKey, string.Join("|", list));
            PlayerPrefs.Save();
        }

        public void InitializeStore()
        {
#if UNITY_IAP_ENABLED
            if (IsStoreInitialized) return;
            try
            {
                var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                for (int i = 0; i < Packs.Length; i++)
                    builder.AddProduct(Packs[i].productId, ProductType.Consumable);
                UnityPurchasing.Initialize(this, builder);
                SetStatus(Loc.T("Verbinde mit Unity IAP Store...", "Connecting to Unity IAP Store..."), false);
            }
            catch (Exception ex)
            {
                SetStatus(Loc.T($"Store-Init fehlgeschlagen: {ex.Message}", $"Store init failed: {ex.Message}"), true);
            }
#else
#if UNITY_EDITOR
            IsStoreInitialized = true;
            SetStatus(Loc.T("Unity Editor Test-Modus aktiv (Unity IAP über Menü aktivierbar)", "Unity Editor Test Mode active (enable Unity IAP via menu)"), false);
#else
            IsStoreInitialized = false;
            SetStatus(Loc.T("Unity IAP Store noch nicht verbunden", "Unity IAP Store not yet connected"), false);
#endif
#endif
        }

        public string GetLocalizedPrice(int packIndex)
        {
            if (packIndex < 0 || packIndex >= Packs.Length) return "";
            var pack = Packs[packIndex];
#if UNITY_IAP_ENABLED
            if (IsStoreInitialized && _storeController != null)
            {
                var prod = _storeController.products.WithID(pack.productId);
                if (prod != null && prod.metadata != null && !string.IsNullOrEmpty(prod.metadata.localizedPriceString))
                    return prod.metadata.localizedPriceString;
            }
#endif
            return Loc.IsGerman ? pack.fallbackPriceEur : pack.fallbackPriceUsd;
        }

        public string GetProviderBannerText()
        {
#if UNITY_IAP_ENABLED
            return IsStoreInitialized
                ? Loc.T("Sichere Zahlung über Unity IAP (Google Play / App Store / Store)", "Secure checkout via Unity IAP (Google Play / App Store / Store)")
                : Loc.T("Unity IAP wird initialisiert...", "Initializing Unity IAP...");
#elif UNITY_EDITOR
            return Loc.T("Unity IAP (Editor-Sandbox) • Für Release: Simple Royale -> Shop -> Install Unity IAP", "Unity IAP (Editor Sandbox) • For release: Simple Royale -> Shop -> Install Unity IAP");
#else
            return Loc.T("Zahlungsanbieter: Unity IAP (im Build aktivieren)", "Payment Provider: Unity IAP (enable in build)");
#endif
        }

        public void BuyPack(int packIndex)
        {
            if (packIndex < 0 || packIndex >= Packs.Length) return;
            if (IsPurchasing)
            {
                SetStatus(Loc.T("Kauf läuft bereits...", "Purchase already in progress..."), false);
                return;
            }

            var pack = Packs[packIndex];

#if UNITY_IAP_ENABLED
            if (!IsStoreInitialized || _storeController == null)
            {
                InitializeStore();
                SetStatus(Loc.T("Store nicht bereit – verbinde erneut...", "Store not ready – reconnecting..."), true);
                SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                return;
            }

            var product = _storeController.products.WithID(pack.productId);
            if (product == null || !product.availableToPurchase)
            {
                SetStatus(Loc.T("Paket derzeit im Store nicht verfügbar.", "Pack is currently unavailable in the store."), true);
                SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                return;
            }

            IsPurchasing = true;
            SetStatus(Loc.T($"Starte Zahlung für {pack.coins:N0} Coins...", $"Starting checkout for {pack.coins:N0} Coins..."), false);
            _storeController.InitiatePurchase(product);
#else
#if UNITY_EDITOR
            // Safe Unity Editor sandbox simulation so the developer can test coin pack purchases immediately
            string sandboxTx = $"EDITOR_{pack.productId}_{DateTime.UtcNow.Ticks}";
            GrantPackCoins(pack, sandboxTx);
            SetStatus(Loc.T($"[Editor-Test] +{pack.coins:N0} Coins gutgeschrieben!", $"[Editor Test] +{pack.coins:N0} Coins credited!"), false);
#else
            SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
            SetStatus(Loc.T("Echtgeld-Käufe erfordern aktiviertes Unity IAP im Store-Build.", "Real-money purchases require Unity IAP enabled in a store build."), true);
#endif
#endif
        }

        public void RestorePurchases()
        {
#if UNITY_IAP_ENABLED
            if (!IsStoreInitialized || _storeExtensions == null)
            {
                SetStatus(Loc.T("Store nicht verbunden.", "Store not connected."), true);
                return;
            }
#if UNITY_IOS || UNITY_STANDALONE_OSX
            var apple = _storeExtensions.GetExtension<IAppleExtensions>();
            SetStatus(Loc.T("Stelle Käufe wieder her...", "Restoring purchases..."), false);
            apple.RestoreTransactions((result, msg) =>
            {
                SetStatus(result
                    ? Loc.T("Käufe überprüft & wiederhergestellt.", "Purchases verified & restored.")
                    : Loc.T($"Wiederherstellung fehlgeschlagen: {msg}", $"Restore failed: {msg}"), !result);
            });
#else
            SetStatus(Loc.T("Käufe sind auf dieser Plattform automatisch synchronisiert.", "Purchases sync automatically on this platform."), false);
#endif
#else
            SetStatus(Loc.T("Käufe sind automatisch gespeichert (Unity IAP aktivieren für Store-Sync).", "Purchases are saved locally (enable Unity IAP for store sync)."), false);
#endif
        }

        private void GrantPackCoins(CoinPackDefinition pack, string transactionId)
        {
            if (!string.IsNullOrEmpty(transactionId) && _processedTxIds.Contains(transactionId))
                return;

            SaveProcessedTransaction(transactionId);
            CosmeticShopSystem.AddCoins(pack.coins);
            SoundLibrary.PlayUi("rank_up", 0.72f, 0.02f);
            OnPurchaseSucceeded?.Invoke(pack.coins, pack.productId);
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

#if UNITY_IAP_ENABLED
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _storeController = controller;
            _storeExtensions = extensions;
            IsStoreInitialized = true;
            SetStatus(Loc.T("Unity IAP Store bereit.", "Unity IAP Store ready."), false);
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            OnInitializeFailed(error, "");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            IsStoreInitialized = false;
            SetStatus(Loc.T($"Store-Verbindung fehlgeschlagen ({error}).", $"Store connection failed ({error})."), true);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            IsPurchasing = false;
            string pid = args.purchasedProduct?.definition?.id ?? "";
            string txId = args.purchasedProduct?.transactionID ?? "";
            string receipt = args.purchasedProduct?.receipt ?? "";

            if (CustomReceiptValidator != null && !CustomReceiptValidator(pid, receipt))
            {
                SetStatus(Loc.T("Beleg-Prüfung fehlgeschlagen.", "Receipt verification failed."), true);
                SoundLibrary.PlayUi("empty_click", 0.52f, 0.04f);
                return PurchaseProcessingResult.Complete;
            }

            if (TryFindPack(pid, out var pack))
            {
                GrantPackCoins(pack, txId);
                SetStatus(Loc.T($"Kauf erfolgreich! +{pack.coins:N0} Coins erhalten!", $"Purchase successful! +{pack.coins:N0} Coins received!"), false);
            }
            else
            {
                SetStatus(Loc.T($"Unbekanntes Produkt: {pid}", $"Unknown product: {pid}"), true);
            }

            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            IsPurchasing = false;
            if (failureReason == PurchaseFailureReason.UserCancelled)
            {
                SetStatus(Loc.T("Kauf abgebrochen.", "Purchase cancelled."), false);
                return;
            }
            SetStatus(Loc.T($"Kauf fehlgeschlagen: {failureReason}", $"Purchase failed: {failureReason}"), true);
            SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            IsPurchasing = false;
            if (failureDescription != null && failureDescription.reason == PurchaseFailureReason.UserCancelled)
            {
                SetStatus(Loc.T("Kauf abgebrochen.", "Purchase cancelled."), false);
                return;
            }
            string detail = failureDescription != null ? failureDescription.message : "Error";
            SetStatus(Loc.T($"Kauf fehlgeschlagen: {detail}", $"Purchase failed: {detail}"), true);
            SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
        }
#endif
    }
}

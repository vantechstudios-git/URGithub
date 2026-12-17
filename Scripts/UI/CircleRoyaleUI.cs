using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CircleRoyale
{
    public class CircleRoyaleUI : MonoBehaviour
    {
        private Font _font;
        private Canvas _canvas;

        // Panels
        private GameObject _lobbyPanel;
        private GameObject _guidePanel;
        private GameObject _lobbyBrowserPanel;
        private GameObject _itemCustomPanel;
        private GameObject _mainOptionsPanel;
        private Text _mainOptVolLbl;
        private Text _mainOptFpsLbl;
        private Text _mainOptCtrlSensLbl;
        private Slider _mainOptCtrlSensSlider;
        private bool _syncingMainOptSlider;
        private GameObject _keybindPanel;
        private bool _keybindTabIsController;
        private Image _kbTabKbmImg;
        private Image _kbTabCtrlImg;
        private ScrollRect _keybindScrollRect;
        private RectTransform _keybindContentRt;
        private Text _keybindStatusText;
        private BindableAction? _capturingKeybindAction;
        private bool _capturingKeybindForController;
        private float _keybindCaptureArmTime;
        private readonly Dictionary<BindableAction, (Image btnBg, Text btnTxt)> _keybindRowButtons = new Dictionary<BindableAction, (Image, Text)>();
        private Text _itemCustomSummaryText;
        private Text _itemCustomWarnText;
        private Transform _itemCustomWeaponsContent;
        private ScrollRect _itemCustomScrollRect;
        private readonly Image[] _rarityToggleBg = new Image[8];
        private readonly Image[] _rarityToggleStatusBg = new Image[8];
        private readonly Text[] _rarityToggleStatusTxt = new Text[8];
        private readonly Image[] _itemCatTabImgs = new Image[8];
        private int _itemCustomCatFilter;
        private struct WeaponToggleRowUi
        {
            public string weaponId;
            public Image bg;
            public Image statusBg;
            public Text statusTxt;
            public Text nameTxt;
        }
        private readonly List<WeaponToggleRowUi> _weaponToggleRows = new List<WeaponToggleRowUi>();
        private Transform _lobbyBrowserRowsRoot;
        private Text _lobbyBrowserEmptyText;
        private InputField _browserCodeInput;
        private GameObject _hudPanel;
        private GameObject _inventoryPanel;
        private GameObject _globalMapPanel;
        private GameObject _pausePanel;
        private GameObject _endPanel;
        private Text _fpsText;
        private bool _showFps;
        private float _fpsTimer;
        private int _fpsFrames;

        // Cached HUD dirty-check values to avoid per-frame string GC allocations
        private PlayerController _boundPlayerController;
        private int _lastDispHp = -1;
        private bool _lastDispDowned;
        private int _lastDispShield = -1;
        private int _lastDispOv = -1;
        private int _lastDispOvSec = -1;
        private int _lastDispAlive = -1;
        private int _lastDispKills = -1;
        private int _lastDispAssists = -1;
        private float _lastKillBannerTime = -99f;
        private int _lastDispZoneSec = -1;
        private int _lastDispZonePhase = -1;
        private bool _lastDispZoneRevealed;
        private bool _lastDispZoneShrinking;
        private string _lastInteractPrompt;

        // Lobby Controls
        private const float MainMenuUiScale = 1.22f;
        private InputField _nameInput;
        private Text _careerStatsText;
        private BotDifficulty _selectedDifficulty = BotDifficulty.Normal;
        private TeamMode _selectedTeamMode = TeamMode.Solo;
        private MatchModeType _selectedMatchMode = MatchModeType.Royale;
        private bool _selectedFfaMode;
        private int _selectedTdmTeams;
        private bool _selectedDominationMode;
        private readonly Image[] _diffBtnImgs = new Image[6];
        private readonly Image[] _teamBtnImgs = new Image[12];
        private Text _diffDescText;
        private ScrollRect _guideScrollRect;
        private RectTransform _guideContentRt;

        // Right-side Stats, Ranked & Online Tabs
        private GameObject _statsTabContent;
        private GameObject _rankedTabContent;
        private GameObject _onlineTabContent;
        private Image _statsTabBtnImg;
        private Image _rankedTabBtnImg;
        private Image _onlineTabBtnImg;
        private Image _onlinePublicBtnImg;
        private Text _onlinePublicBtnText;
        private Text _rankedTierText;
        private Text _rankedPointsText;
        private Image _rankedProgressFill;
        private Text _rankedDetailsText;
        private Text _cosmeticBtnText;
        private InputField _joinCodeInput;
        private Text _onlineStatusText;
        private Text _lobbyBrowserSubText;
        private RectTransform _lobbyCardRt;
        private RectTransform _sidePanelRt;
        private RectTransform _leftShopPanelRt;
        private Text _shopCoinsText;
        private Image _shopPreviewCircle;
        private Image _shopPreviewAcc;
        private int _shopBrowseCategory; // 0..6 (CosmeticCategory)
        private readonly int[] _shopBrowseIndices = new int[7];
        private GameObject _leftShopTabContent;
        private GameObject _leftCratesTabContent;
        private GameObject _leftBetsTabContent;
        private Image _leftTabShopBtnImg;
        private Image _leftTabCratesBtnImg;
        private Image _leftTabBetsBtnImg;
        private readonly Image[] _shopCatPillImgs = new Image[7];
        private Image _shopPreviewFxIcon;
        private GameObject _shopPreviewPlayerGroup;
        private Text _shopCatHeaderText;
        private Text _shopItemNameText;
        private Text _shopItemDescText;
        private Text _shopItemActionText;
        private Image _shopItemActionImg;
        private Text _shopLoadoutSummaryText;
        private Text _crateResultText;
        private Text _gambleStakeText;
        private Text _gambleResultText;
        private int _gambleStakeIdx = 2; // 250 Coins default
        private Text _boosterStatusText;
        private Text _boosterToggleBtnText;
        private Text _betStakeText;
        private Text _betGoalText;
        private Text _betSummaryText;
        private Coroutine _lobbyFlyInCoroutine;

        // CS:GO Case Opening Roulette Modal
        private GameObject _crateModalOverlay;
        private RectTransform _crateModalCardRt;
        private Text _crateModalTitleText;
        private Text _crateModalSubText;
        private RectTransform _crateReelStrip;
        private RectTransform _crateNeedleRt;
        private GameObject _crateCelebrateBox;
        private RectTransform _crateCelebrateCardRt;
        private Image _crateCelebrateGlowImg;
        private Image _crateCelebrateShineImg;
        private Image _crateWinIconOutline;
        private Image _crateWinIconFill;
        private Image _crateWinIconSprite;
        private Text _crateWinStatusText;
        private Text _crateWinTitleText;
        private Text _crateWinDetailText;
        private GameObject _crateSkipBtnObj;
        private GameObject _crateOkayBtnObj;
        private GameObject _crateEquipCloseBtnObj;
        private Text _crateEquipCloseBtnText;
        private GameObject _crateReopenBtnObj;
        private Text _crateReopenBtnText;
        private Image _crateReopenBtnImg;
        private Transform _crateConfettiRoot;
        private Coroutine _crateSpinCoroutine;
        private bool _crateSpinInProgress;
        private bool _crateSkipRequested;
        private int _crateLastOpenedIdx;
        private CrateRollResult _crateLastResult;
        private struct CrateConfettiItem
        {
            public RectTransform rt;
            public Image img;
            public Vector2 vel;
            public float rotSpeed;
            public float age;
            public float life;
        }
        private readonly List<CrateConfettiItem> _crateConfetti = new List<CrateConfettiItem>();

        // Real-Money Coin Store Modal (Unity IAP & Tebex Desktop / WebGL Checkout)
        private GameObject _coinStorePanel;
        private Text _coinStoreCoinsText;
        private Text _coinStoreProviderText;
        private Text _coinStoreStatusText;
        private Text _coinStoreRestoreBtnText;
        private GameObject _coinStoreQrBox;
        private RawImage _coinStoreQrImg;
        private Text _coinStoreQrInfoText;
        private Text[] _coinStoreTitleTexts;
        private Text[] _coinStoreBonusTexts;
        private Text[] _coinStorePriceTexts;
        private Text[] _coinStoreBadgeTexts;
        private GameObject[] _coinStoreBadgeObjs;

        // Full-Game Auto-Localization
        private Text _guideBodyText;
        private Text _mainOptLangLbl;
        private struct LocCacheEntry
        {
            public string raw;
            public string translated;
        }
        private readonly Dictionary<Text, LocCacheEntry> _uiLocCache = new Dictionary<Text, LocCacheEntry>(256);
        private readonly Dictionary<TextMesh, LocCacheEntry> _worldLocCache = new Dictionary<TextMesh, LocCacheEntry>(64);
        private readonly List<Text> _uiLocTextBuf = new List<Text>(256);
        private readonly List<Text> _deadUiLocKeys = new List<Text>(32);
        private float _worldLocScanTimer;
        private bool _lastLocEnglish;

        // HUD Controls
        private Image _hpFill;
        private Image _shieldFill;
        private Image _overshieldFill;
        private Text _hpText;
        private Text _shieldText;
        private Text _aliveText;
        private Text _killsText;
        private Text _zoneTimerText;
        private GameObject _zoneInfoBox;
        private GameObject _ffaScoreboardBox;
        private Text _ffaScoreHeaderText;
        private Text _ffaScoreBodyText;
        private float _ffaScoreRefreshTimer;
        private readonly List<CharacterEntity> _ffaSortBuffer = new List<CharacterEntity>(32);
        private readonly System.Text.StringBuilder _ffaSb = new System.Text.StringBuilder(256);
        private Text _interactPromptText;
        private GameObject _interactPromptBox;
        private Image _actionBarFill;
        private Text _actionBarText;
        private GameObject _actionBarRoot;
        private Text _killFeedText;
        private MinimapRenderer _minimap;

        // Combat Feedback UI
        private Image _damageVignetteImg;
        private Color _vignetteColor = new Color(0.88f, 0.10f, 0.10f, 0f);
        private float _vignetteAlpha;
        private Image _fireVignetteImg;
        private float _fireOverlayAlpha;
        private Image _vitalsBgImg;
        private float _vitalsFlashTimer;
        private GameObject _augmentQueuedBadgeObj;
        private Text _augmentQueuedBadgeText;
        private float _augmentCombatReopenAt;
        private Image _hitmarkerImg;
        private float _hitmarkerTimer;
        private float _hitmarkerDuration = 0.18f;
        private RectTransform _damageDirRt;
        private Image _damageDirImg;
        private float _damageDirTimer;
        private Vector2 _damageSourceWorldPos;
        private Text _dashStatusText;
        private GameObject _bushBadgeObj;
        private GameObject _spectatorBannerObj;
        private Text _spectatorBannerText;
        private GameObject _shootingRangeBar;
        private Text _rangeWeaponLabel;
        private int _rangeWeaponIdx;
        private int _rangeRarityIdx = (int)ItemRarity.Legendary;
        private Text _endAccValText;
        private Text _endChestsValText;
        private GameObject _endSpectateBtn;
        private GameObject _endRetryBtn;
        private GameObject _endBackLobbyBtn;
        private Coroutine _endlessTransitionCoroutine;
        private GameObject _endRankedRoot;
        private Image _endRankedFill;
        private Text _endRankedLabel;
        private GameObject _endXpRoot;
        private Image _endXpFill;
        private Text _endXpLabel;
        private Text _endXpLevelUpText;

        // Player Level & Quests UI
        private Text _lobbyLevelBadgeText;
        private Image _lobbyXpFill;
        private Text _lobbyXpText;
        private Text _lobbyNextRewardText;
        private Text _lobbyQuestsBtnText;
        private Image _lobbyQuestsBtnImg;
        private GameObject _questsPanel;
        private Text _questsLevelHeaderText;
        private Text _questsLevelSubText;
        private Image _questsLevelXpFill;
        private Text _questsWeeklyTimerText;
        private Text _questsDailyTimerText;
        private struct QuestCardUi
        {
            public Image bg;
            public Outline outline;
            public Text titleTxt;
            public Text descTxt;
            public Text rewardTxt;
            public Image rewardBg;
            public Image progressFill;
            public Text progressTxt;
        }
        private readonly QuestCardUi[] _weeklyQuestCards = new QuestCardUi[ProgressionQuestSystem.WeeklyQuestCount];
        private readonly QuestCardUi[] _dailyQuestCards = new QuestCardUi[ProgressionQuestSystem.DailyQuestCount];
        private GameObject _augmentPickerPanel;
        private RectTransform _augmentPickerRt;
        private Text _augHeaderText;
        private readonly Image[] _augCardBg = new Image[5];
        private readonly RectTransform[] _augCardRt = new RectTransform[5];
        private readonly RectTransform[] _augKeyBadgeRt = new RectTransform[5];
        private readonly Text[] _augKeyLabel = new Text[5];
        private readonly Text[] _augTitleText = new Text[5];
        private readonly Text[] _augDescText = new Text[5];
        private readonly Text[] _augRankText = new Text[5];
        private GameObject _augCtrlFooterObj;
        private Text _augCtrlFooterText;
        private Text _invAugmentsText;
        private Text _invTitleText;
        private Text _invHintText;
        public bool IsAugmentPickerOpen => _augmentPickerPanel != null && _augmentPickerPanel.activeSelf;
        private GameObject _tdmStreakBarObj;
        private Text _tdmStreakCountText;
        private Text _tdmStreakHintText;
        private readonly Image[] _tdmStreakSlotBg = new Image[5];
        private readonly Outline[] _tdmStreakSlotOutline = new Outline[5];
        private readonly Text[] _tdmStreakSlotReqText = new Text[5];
        private readonly Text[] _tdmStreakSlotNameText = new Text[5];
        private GameObject _orbitalMapPanel;
        public bool IsOrbitalMapOpen => _orbitalMapPanel != null && _orbitalMapPanel.activeSelf;
        private RawImage _orbitalMapRaw;
        private RectTransform _orbitalMapRect;
        private Text _orbitalSubtitleText;
        private Text _orbitalConfirmBtnText;
        private Button _orbitalConfirmBtn;
        private GameObject _orbitalCursorObj;
        private RectTransform _orbitalCursorRt;
        private readonly List<Vector2> _orbitalSelectedTargets = new List<Vector2>(3);
        private readonly GameObject[] _orbitalMarkerObjs = new GameObject[3];
        private readonly RectTransform[] _orbitalMarkerRts = new RectTransform[3];
        private Vector2 _orbitalCursorNorm = new Vector2(0.5f, 0.5f);
        private CharacterEntity _orbitalCaller;
        private float _orbitalAutoLaunchTimer = -1f;
        private const float OrbitalMapSizePx = 500f;
        private GameObject _killBannerObj;
        private RectTransform _killBannerRt;
        private CanvasGroup _killBannerCg;
        private Image _killBannerBg;
        private Text _killBannerTitleText;
        private Text _killBannerSubText;
        private Coroutine _killBannerCoroutine;
        private Color _hitmarkerColor = Color.white;
        private float _hitmarkerBaseScale = 1.25f;

        // Dynamic Crosshair
        private RectTransform _crosshairRoot;
        private RectTransform _chTop;
        private RectTransform _chBottom;
        private RectTransform _chLeft;
        private RectTransform _chRight;
        private Image _chDotImg;
        private Image _chRingImg;
        private readonly Image[] _chTickImgs = new Image[4];
        private float _crosshairRecoil;
        private float _crosshairCurrentGap = 10f;
        private float _crosshairHitTintTimer;
        private Color _crosshairHitTintCol = Color.white;

        // Drop-In Transition UI
        private Image _dropFadeCurtain;
        private GameObject _dropBannerRoot;
        private Text _dropTitleText;
        private Text _dropAltitudeText;
        private Coroutine _dropFadeOutCoroutine;
        private GameObject _earthShaftRoot;
        private readonly RectTransform[] _earthStrataRts = new RectTransform[6];
        private CanvasGroup _earthShaftCg;

        // Hotbar Slots & Active Readout
        private readonly Image[] _slotBg = new Image[InventorySystem.SlotCount];
        private readonly Image[] _slotRarityBar = new Image[InventorySystem.SlotCount];
        private readonly Image[] _slotRarityAura = new Image[InventorySystem.SlotCount];
        private readonly Outline[] _slotOutline = new Outline[InventorySystem.SlotCount];
        private readonly Image[] _slotIcon = new Image[InventorySystem.SlotCount];
        private readonly Text[] _slotAmmoText = new Text[InventorySystem.SlotCount];
        private readonly Text[] _slotNameText = new Text[InventorySystem.SlotCount];
        private readonly RectTransform[] _slotRts = new RectTransform[InventorySystem.SlotCount];
        private readonly GameObject[] _slotKeyChipObjs = new GameObject[InventorySystem.SlotCount];
        private readonly Text[] _slotKeyChipTexts = new Text[InventorySystem.SlotCount];
        private GameObject _hotbarCtrlBarObj;
        private Text _hotbarCtrlBarText;
        private GameObject _ctrlHudHintBarObj;
        private Text _ctrlHudHintBarText;
        private GameObject _rangeCtrlHintObj;
        private Text _rangeCtrlHintText;
        private Text _globalMapTitleText;
        private Text _orbitalCancelBtnText;
        private RectTransform _pausePanelRt;
        private RectTransform _pauseTopGroupRt;
        private Text _pauseVolLbl;
        private GameObject _pauseCtrlSensGroup;
        private Text _pauseCtrlSensLabel;
        private Slider _pauseCtrlSensSlider;
        private Text _pauseCtrlLegendText;
        private RectTransform _pauseKeybindsBtnRt;
        private RectTransform _pauseFpsBtnRt;
        private RectTransform _pauseResumeBtnRt;
        private RectTransform _pauseLeaveBtnRt;
        private Text _pauseResumeBtnText;
        public bool IsPauseOpen => _pausePanel != null && _pausePanel.activeSelf;
        private bool _lastUiIsController;
        private bool _lastPauseCtrlAvailable;
        private bool _syncingCtrlSlider;

        // Controller Menu Navigation & Focus Ring Overlay
        private RectTransform _canvasRt;
        private GameObject _lobbyCtrlHintObj;
        private GameObject _uiFocusRingObj;
        private RectTransform _uiFocusRingRt;
        private Image _uiFocusRingImg;
        private GameObject _uiFocusBadgeObj;
        private Text _uiFocusBadgeText;
        private Selectable _currentMenuFocus;
        private Selectable _savedLobbyFocus;
        private GameObject _lastActiveMenuRoot;
        private bool _lastCrateRevealState;
        private Vector2 _uiNavHeldDir;
        private float _uiNavRepeatTimer;
        private readonly List<Selectable> _menuSelectableBuf = new List<Selectable>(96);
        private readonly Vector3[] _focusWorldCorners = new Vector3[4];
        private GameObject _activeWeaponPill;
        private Image _activeWeaponRarityDot;
        private Text _activeWeaponNameText;
        private Text _activeWeaponAmmoText;
        private int _lastActiveAmmo = -1;
        private int _lastActiveReserve = -1;
        private string _lastActiveId;

        // Top-Left Squad Roster (Duo / Trio / Squad)
        private readonly GameObject[] _mateCards = new GameObject[3];
        private readonly Text[] _mateNames = new Text[3];
        private readonly Image[] _mateHpFills = new Image[3];
        private readonly Image[] _mateShieldFills = new Image[3];
        private float _mateHudRefreshTimer;

        // Inventory Overlay
        private readonly Image[] _invSlotBg = new Image[InventorySystem.SlotCount];
        private readonly Image[] _invSlotIcon = new Image[InventorySystem.SlotCount];
        private readonly Text[] _invSlotLabel = new Text[InventorySystem.SlotCount];
        private Text _invAmmoSummaryText;
        private Text _invWeaponStatsText;
        private int _selectedSwapIndex = -1;

        // End Screen (Pop-in + Shine)
        private Text _endTitleText;
        private Text _endSubtitleText;
        private Text _endKillsValText;
        private Text _endDmgValText;
        private Text _endTimeValText;
        private Image _endBannerImg;
        private RectTransform _endCardRt;
        private CanvasGroup _endCardCg;
        private GameObject _endVictoryCrown;
        private Image _endVictoryGlow;
        private RectTransform _endShineRt;
        private Coroutine _endAnimCoroutine;

        private readonly List<string> _killFeedLines = new List<string>();
        private CharacterEntity _boundPlayer;

        public MinimapRenderer Minimap => _minimap;

        public void Initialize()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _lastLocEnglish = Loc.IsEnglish;
            EnsureEventSystem();
            var iap = CoinStoreIAPManager.EnsureInstance();
            iap.OnStatusChanged += OnCoinStoreStatusChanged;
            iap.OnPurchaseSucceeded += OnCoinStorePurchaseSucceeded;
            iap.OnCheckoutQrChanged += OnCoinStoreQrChanged;
            Loc.OnLanguageChanged += OnLanguageChanged;

            BuildCanvas();
            BuildLobbyScreen();
            BuildCoinStorePanel();
            BuildHud();
            BuildInventoryPanel();
            BuildGlobalMapAndPause();
            BuildKeybindPanel();
            BuildEndScreen();
            BuildFocusRingOverlay();

            ShowLobby();
        }

        private void OnDestroy()
        {
            Loc.OnLanguageChanged -= OnLanguageChanged;
            if (CoinStoreIAPManager.Instance != null)
            {
                CoinStoreIAPManager.Instance.OnStatusChanged -= OnCoinStoreStatusChanged;
                CoinStoreIAPManager.Instance.OnPurchaseSucceeded -= OnCoinStorePurchaseSucceeded;
                CoinStoreIAPManager.Instance.OnCheckoutQrChanged -= OnCoinStoreQrChanged;
            }
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var uiMod = es.AddComponent<InputSystemUIInputModule>();
            uiMod.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCanvas()
        {
            GameObject cObj = new GameObject("CircleRoyaleCanvas");
            cObj.transform.SetParent(transform);
            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            _canvasRt = cObj.GetComponent<RectTransform>();

            var scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            cObj.AddComponent<GraphicRaycaster>();
        }

        // =====================================================================
        // SIMPLE, HUMAN-FEELING LOBBY SCREEN
        // =====================================================================
        private void BuildLobbyScreen()
        {
            _lobbyPanel = CreatePanel("LobbyPanel", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.05f, 0.32f));

            _selectedDifficulty = (BotDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("CR_Difficulty", (int)BotDifficulty.Normal), 0, 5);
            int savedTeam = PlayerPrefs.GetInt("CR_TeamMode", 1);
            _selectedTeamMode = savedTeam == 4 ? TeamMode.Squad : (savedTeam == 3 ? TeamMode.Trio : (savedTeam == 2 ? TeamMode.Duo : TeamMode.Solo));
            if (PlayerPrefs.HasKey("CR_MatchMode"))
            {
                _selectedMatchMode = (MatchModeType)Mathf.Clamp(PlayerPrefs.GetInt("CR_MatchMode", 0), 0, (int)MatchModeType.Domination);
            }
            else
            {
                bool legacyDom = PlayerPrefs.GetInt("CR_DomMode", 0) == 1;
                int legacyTdm = PlayerPrefs.GetInt("CR_TdmTeams", 0);
                bool legacyFfa = !legacyDom && legacyTdm == 0 && PlayerPrefs.GetInt("CR_FfaMode", 0) == 1;
                _selectedMatchMode = GameManager.DeriveMatchMode(legacyFfa, legacyTdm, legacyDom);
            }
            SyncDerivedSelectedModeFlags();

            // Underground Cavern Basalt Card framed as a Mineshaft Entrance (centered so Left Shop & Right Tabs flank it cleanly)
            GameObject card = CreateRoundedBox("LobbyCard", _lobbyPanel.transform, new Vector2(0f, 0f), new Vector2(564f, 692f), new Color(0.08f, 0.09f, 0.12f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            _lobbyCardRt = card.GetComponent<RectTransform>();
            DecorateMineshaftBox(card.transform, new Vector2(564f, 692f), includeLanterns: true);
            CreateRoundedBox("CardTopAccent", card.transform, new Vector2(0f, 332f), new Vector2(180f, 5f), new Color(0.30f, 0.84f, 0.94f, 0.96f), ProceduralAssetFactory.UiRoundedPillSprite);

            var titleTxt = CreateText("Title", card.transform, new Vector2(0, 262), new Vector2(520, 58), "UNDERGROUND ROYALE", 38, FontStyle.Bold, new Color(0.97f, 0.98f, 1.0f), TextAnchor.MiddleCenter);
            var titleShadow = titleTxt.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            titleShadow.effectDistance = new Vector2(0f, -3f);

            // Player Level & XP Bar + Quests Button (sits cleanly between Title & NameLbl)
            GameObject lvlStrip = CreateRoundedBox("LobbyLevelStrip", card.transform, new Vector2(-76f, 212f), new Vector2(308f, 34f), new Color(0.05f, 0.07f, 0.10f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f);
            GameObject lvlPill = CreateRoundedBox("LvPill", lvlStrip.transform, new Vector2(-119f, 0f), new Vector2(62f, 24f), new Color(0.14f, 0.36f, 0.56f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            _lobbyLevelBadgeText = CreateText("LvTxt", lvlPill.transform, Vector2.zero, new Vector2(58f, 22f), "LV. 1", 12, FontStyle.Bold, new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _lobbyXpText = CreateText("LobbyXpTxt", lvlStrip.transform, new Vector2(-4f, 7f), new Vector2(136f, 14f), "0 / 100 XP", 10, FontStyle.Bold, new Color(0.86f, 0.92f, 0.98f), TextAnchor.MiddleLeft);
            _lobbyXpText.resizeTextForBestFit = true;
            _lobbyXpText.resizeTextMinSize = 8;
            _lobbyXpText.resizeTextMaxSize = 10;
            _lobbyNextRewardText = CreateText("LobbyNextRewTxt", lvlStrip.transform, new Vector2(104f, 7f), new Vector2(80f, 14f), "+35 Coins", 9, FontStyle.Bold, new Color(1f, 0.84f, 0.30f), TextAnchor.MiddleRight);
            _lobbyNextRewardText.resizeTextForBestFit = true;
            _lobbyNextRewardText.resizeTextMinSize = 7;
            _lobbyNextRewardText.resizeTextMaxSize = 9;
            GameObject lvlBarBg = CreateRoundedBox("LobbyXpBarBg", lvlStrip.transform, new Vector2(31f, -8f), new Vector2(226f, 8f), new Color(0.02f, 0.03f, 0.05f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            lvlBarBg.AddComponent<Mask>().showMaskGraphic = true;
            _lobbyXpFill = CreateFillBar(lvlBarBg.transform, new Color(0.32f, 0.84f, 0.96f));

            var questsBtn = CreateButton("QuestsBtn", card.transform, new Vector2(157f, 212f), new Vector2(146f, 34f), "Quests (0/8)", 12, new Color(0.24f, 0.44f, 0.72f), Color.white, OpenQuestsPanel);
            _lobbyQuestsBtnImg = questsBtn.GetComponent<Image>();
            _lobbyQuestsBtnText = questsBtn.GetComponentInChildren<Text>();

            // Player Name Label & Rounded Input
            CreateText("NameLbl", card.transform, new Vector2(-115, 174), new Vector2(230, 22), "Dein Spielername:", 15, FontStyle.Bold, new Color(0.82f, 0.86f, 0.92f), TextAnchor.MiddleLeft);
            _nameInput = CreateInputField("NameInput", card.transform, new Vector2(0, 138), new Vector2(460, 42), PlayerPrefs.GetString("CR_PlayerName", "Spieler_1"), "Spielername eingeben...");
            _nameInput.onEndEdit.AddListener(val =>
            {
                string clean = string.IsNullOrWhiteSpace(val) ? "Spieler_1" : val.Trim();
                NetworkSessionManager.Instance?.NotifyLocalProfileUpdated(clean);
            });

            // Bot Difficulty Selector (2 rows x 3 rounded pill buttons)
            CreateText("DiffLbl", card.transform, new Vector2(-115, 94), new Vector2(230, 22), "Bot-Schwierigkeit:", 15, FontStyle.Bold, new Color(0.82f, 0.86f, 0.92f), TextAnchor.MiddleLeft);
            string[] diffNames = { "Entspannt", "Normal", "Schwitzer", "Pro", "Mixed", "Ranked" };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int col = i % 3;
                int row = i / 3;
                float bx = (col - 1) * 156f;
                float by = row == 0 ? 60f : 22f;
                var btn = CreateButton($"Diff_{i}", card.transform, new Vector2(bx, by), new Vector2(148, 32), diffNames[i], 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
                {
                    _selectedDifficulty = (BotDifficulty)idx;
                    PlayerPrefs.SetInt("CR_Difficulty", idx);
                    PlayerPrefs.Save();
                    RefreshDifficultyButtons();
                });
                _diffBtnImgs[i] = btn.GetComponent<Image>();
            }
            _diffDescText = CreateText("DiffDesc", card.transform, new Vector2(0, -6), new Vector2(460, 22), "", 12, FontStyle.Normal, new Color(0.68f, 0.74f, 0.82f), TextAnchor.MiddleCenter);
            RefreshDifficultyButtons();

            // Mode Selector (3 rows x 4 buttons)
            // Row 1: Solo / Duo / Trio / Squad
            // Row 2: FFA Endlos / FFA 100 / FFA 300 / Gungame
            // Row 3: TDM (2er) / TDM (4er) / Zonen (A/B/C) / Endlos-Royale
            CreateText("TeamLbl", card.transform, new Vector2(-115, -34), new Vector2(230, 22), "Spielmodus:", 15, FontStyle.Bold, new Color(0.82f, 0.86f, 0.92f), TextAnchor.MiddleLeft);
            string[] brLabels = { "Solo (1er)", "Duo (2er)", "Trio (3er)", "Squad (4er)" };
            TeamMode[] brModes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Trio, TeamMode.Squad };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float bx = (i - 1.5f) * 116f;
                var tBtn = CreateButton($"Team_{i}", card.transform, new Vector2(bx, -62), new Vector2(110, 30), brLabels[i], 12, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
                {
                    _selectedMatchMode = MatchModeType.Royale;
                    _selectedTeamMode = brModes[idx];
                    SaveAndSyncSelectedMode();
                });
                _teamBtnImgs[i] = tBtn.GetComponent<Image>();
            }

            string[] ffaLabels = { "FFA Endlos", "FFA 100", "FFA 300", "Gungame" };
            MatchModeType[] ffaModes = { MatchModeType.FfaEndless, MatchModeType.Ffa100, MatchModeType.Ffa300, MatchModeType.GunGame };
            for (int j = 0; j < 4; j++)
            {
                MatchModeType targetMode = ffaModes[j];
                float bx = (j - 1.5f) * 116f;
                var fBtn = CreateButton($"Team_{4 + j}", card.transform, new Vector2(bx, -96), new Vector2(110, 30), ffaLabels[j], 11, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
                {
                    _selectedMatchMode = targetMode;
                    SaveAndSyncSelectedMode();
                });
                _teamBtnImgs[4 + j] = fBtn.GetComponent<Image>();
            }

            string[] row3Labels = { "TDM (2er)", "TDM (4er)", "Zonen (A/B/C)", "Endlos-Royale" };
            MatchModeType[] row3Modes = { MatchModeType.Tdm2, MatchModeType.Tdm4, MatchModeType.Domination, MatchModeType.EndlessRoyale };
            for (int k = 0; k < 4; k++)
            {
                MatchModeType targetMode = row3Modes[k];
                float bx = (k - 1.5f) * 116f;
                var mBtn = CreateButton($"Team_{8 + k}", card.transform, new Vector2(bx, -130), new Vector2(110, 30), row3Labels[k], 11, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
                {
                    _selectedMatchMode = targetMode;
                    SaveAndSyncSelectedMode();
                });
                _teamBtnImgs[8 + k] = mBtn.GetComponent<Image>();
            }
            RefreshTeamButtons();

            // Left-Side Panel: Customization & Coin Shop
            BuildLeftShopPanel();

            // Right-Side Panel: 3 Rounded Tabs (Stats / Ranked / Online) in dark cavern basalt + mineshaft beams
            GameObject sidePanel = CreateRoundedBox("SideStatsRankedPanel", _lobbyPanel.transform, new Vector2(468f, 0f), new Vector2(316f, 488f), new Color(0.08f, 0.09f, 0.12f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            _sidePanelRt = sidePanel.GetComponent<RectTransform>();
            DecorateMineshaftBox(sidePanel.transform, new Vector2(326f, 488f), includeLanterns: false);
            var tabStatsBtn = CreateButton("TabStatsBtn", sidePanel.transform, new Vector2(-98f, 212f), new Vector2(93f, 36f), "Stats", 14, new Color(0.28f, 0.56f, 0.86f), Color.white, () => SwitchSideTab(0));
            var tabRankedBtn = CreateButton("TabRankedBtn", sidePanel.transform, new Vector2(0f, 212f), new Vector2(93f, 36f), "Ranked", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () => SwitchSideTab(1));
            var tabOnlineBtn = CreateButton("TabOnlineBtn", sidePanel.transform, new Vector2(98f, 212f), new Vector2(93f, 36f), "Online", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () => SwitchSideTab(2));
            _statsTabBtnImg = tabStatsBtn.GetComponent<Image>();
            _rankedTabBtnImg = tabRankedBtn.GetComponent<Image>();
            _onlineTabBtnImg = tabOnlineBtn.GetComponent<Image>();

            _statsTabContent = CreateRoundedBox("StatsTabContent", sidePanel.transform, new Vector2(0f, -22f), new Vector2(296f, 404f), new Color(0.08f, 0.10f, 0.14f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);
            CreateText("StatsHeader", _statsTabContent.transform, new Vector2(0f, 166f), new Vector2(266f, 30f), "KARRIERE-STATS", 18, FontStyle.Bold, new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleCenter);
            _careerStatsText = CreateText("CareerText", _statsTabContent.transform, new Vector2(0f, 10f), new Vector2(260f, 250f), "", 16, FontStyle.Normal, new Color(0.84f, 0.88f, 0.92f), TextAnchor.UpperCenter);

            _rankedTabContent = CreateRoundedBox("RankedTabContent", sidePanel.transform, new Vector2(0f, -22f), new Vector2(296f, 404f), new Color(0.08f, 0.10f, 0.14f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);
            CreateText("RankedHeader", _rankedTabContent.transform, new Vector2(0f, 166f), new Vector2(266f, 30f), "RANKED FORTSCHRITT", 17, FontStyle.Bold, new Color(0.95f, 0.82f, 0.35f), TextAnchor.MiddleCenter);
            _rankedTierText = CreateText("RankedTier", _rankedTabContent.transform, new Vector2(0f, 112f), new Vector2(260f, 38f), "Holz", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _rankedPointsText = CreateText("RankedPts", _rankedTabContent.transform, new Vector2(0f, 74f), new Vector2(260f, 24f), "0 / 100 Punkte", 15, FontStyle.Bold, new Color(0.86f, 0.88f, 0.92f), TextAnchor.MiddleCenter);
            GameObject rBarBg = CreateRoundedBox("RankedBarBg", _rankedTabContent.transform, new Vector2(0f, 44f), new Vector2(244f, 18f), new Color(0.05f, 0.07f, 0.10f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            rBarBg.AddComponent<Mask>().showMaskGraphic = true;
            _rankedProgressFill = CreateFillBar(rBarBg.transform, new Color(0.96f, 0.76f, 0.22f));
            _rankedDetailsText = CreateText("RankedDetails", _rankedTabContent.transform, new Vector2(0f, -54f), new Vector2(260f, 150f), "", 13, FontStyle.Normal, new Color(0.78f, 0.82f, 0.86f), TextAnchor.UpperCenter);
            var cosBtn = CreateButton("CosmeticCycleBtn", _rankedTabContent.transform, new Vector2(0f, -162f), new Vector2(252f, 34f), "Ring: Standard", 13, new Color(0.22f, 0.27f, 0.36f), Color.white, CycleRankedCosmetic);
            _cosmeticBtnText = cosBtn.GetComponentInChildren<Text>();
            _rankedTabContent.SetActive(false);

            _onlineTabContent = CreateRoundedBox("OnlineTabContent", sidePanel.transform, new Vector2(0f, -22f), new Vector2(296f, 404f), new Color(0.08f, 0.10f, 0.14f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);
            CreateText("OnlineHeader", _onlineTabContent.transform, new Vector2(0f, 166f), new Vector2(266f, 30f), "ONLINE MULTIPLAYER", 16, FontStyle.Bold, new Color(0.42f, 0.88f, 0.98f), TextAnchor.MiddleCenter);
            CreateButton("HostRelayBtn", _onlineTabContent.transform, new Vector2(-46f, 114f), new Vector2(160f, 40f), "Lobby Hosten", 14, new Color(0.20f, 0.64f, 0.44f), Color.white, async () =>
            {
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                if (NetworkSessionManager.Instance != null)
                    await NetworkSessionManager.Instance.StartHostRelayAsync(pname, _selectedTeamMode, _selectedFfaMode, _selectedTdmTeams, _selectedDominationMode, _selectedMatchMode);
                RefreshOnlinePanel();
            });
            var pubBtn = CreateButton("PublicLobbyBtn", _onlineTabContent.transform, new Vector2(84f, 114f), new Vector2(84f, 40f), "Öffentlich", 11, new Color(0.20f, 0.48f, 0.72f), Color.white, () =>
            {
                var net = NetworkSessionManager.Instance;
                if (net != null) net.SetPublicLobby(!net.IsPublicLobby);
                RefreshOnlinePanel();
            });
            _onlinePublicBtnImg = pubBtn.GetComponent<Image>();
            _onlinePublicBtnText = pubBtn.GetComponentInChildren<Text>();
            _joinCodeInput = CreateInputField("JoinCodeInput", _onlineTabContent.transform, new Vector2(0f, 48f), new Vector2(252f, 38f), "", "Join-Code (z. B. AB12CD)");
            CreateText("JoinLbl", _onlineTabContent.transform, new Vector2(0f, 76f), new Vector2(252f, 18f), "Join-Code eingeben:", 12, FontStyle.Normal, new Color(0.74f, 0.78f, 0.84f), TextAnchor.MiddleLeft);
            CreateButton("JoinRelayBtn", _onlineTabContent.transform, new Vector2(0f, 0f), new Vector2(252f, 36f), "Per Code Beitreten", 14, new Color(0.26f, 0.54f, 0.88f), Color.white, async () =>
            {
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                PlayerPrefs.SetString("CR_PlayerName", pname);
                PlayerPrefs.Save();
                if (NetworkSessionManager.Instance != null)
                    await NetworkSessionManager.Instance.JoinClientRelayAsync(pname, _joinCodeInput.text);
                RefreshOnlinePanel();
            });
            CreateButton("LeaveRelayBtn", _onlineTabContent.transform, new Vector2(0f, -44f), new Vector2(252f, 32f), "Verbindung trennen", 12, new Color(0.48f, 0.22f, 0.24f), Color.white, () =>
            {
                NetworkSessionManager.Instance?.Disconnect();
                RefreshOnlinePanel();
            });
            _onlineStatusText = CreateText("OnlineStatus", _onlineTabContent.transform, new Vector2(0f, -126f), new Vector2(260f, 108f), "", 12, FontStyle.Normal, new Color(0.84f, 0.88f, 0.92f), TextAnchor.UpperCenter);
            _onlineTabContent.SetActive(false);

            RefreshCareerStats();
            RefreshRankedPanel();
            RefreshOnlinePanel();
            RefreshLeftShopPanel();
            if (NetworkSessionManager.Instance != null)
                NetworkSessionManager.Instance.OnSessionStateChanged += RefreshOnlinePanel;

            // Primary Start Button (sleek rounded gold CTA)
            CreateButton("PlayBtn", card.transform, new Vector2(0, -194), new Vector2(460, 50), "SPIEL STARTEN", 23, new Color(0.94f, 0.66f, 0.16f), new Color(0.09f, 0.10f, 0.13f), () =>
            {
                if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client)
                {
                    SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
                    if (_onlineStatusText != null)
                        _onlineStatusText.text = "Du bist als Client verbunden.\nDer Host startet das Match (oder 'Verbindung trennen').";
                    return;
                }
                SoundLibrary.PlayUi("pickup", 0.52f, 0.02f);
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                PlayerPrefs.SetString("CR_PlayerName", pname);
                PlayerPrefs.Save();
                GameManager.Instance.StartMatch(pname, _selectedDifficulty, _selectedTeamMode, _selectedFfaMode, _selectedTdmTeams, _selectedDominationMode, _selectedMatchMode);
            }, playClickSfx: false);

            // Secondary Action Row: Shooting Range, Item Customization, Lobby Browser, Options & Guide
            CreateButton("RangeBtn", card.transform, new Vector2(-188f, -256), new Vector2(88, 40), "Schießstand", 11, new Color(0.20f, 0.44f, 0.56f), Color.white, () =>
            {
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                PlayerPrefs.SetString("CR_PlayerName", pname);
                PlayerPrefs.Save();
                GameManager.Instance.StartShootingRange();
            });
            CreateButton("ItemCustomBtn", card.transform, new Vector2(-94f, -256), new Vector2(88, 40), "Item-Setup", 11, new Color(0.46f, 0.34f, 0.68f), Color.white, OpenItemCustomizationPanel);
            CreateButton("BrowserBtn", card.transform, new Vector2(0f, -256), new Vector2(88, 40), "Lobbys", 12, new Color(0.22f, 0.48f, 0.36f), Color.white, OpenLobbyBrowser);
            CreateButton("MainOptionsBtn", card.transform, new Vector2(94f, -256), new Vector2(88, 40), "Optionen", 12, new Color(0.24f, 0.38f, 0.58f), Color.white, OpenMainOptionsPanel);
            CreateButton("GuideBtn", card.transform, new Vector2(188f, -256), new Vector2(88, 40), "Anleitung", 12, new Color(0.20f, 0.23f, 0.29f), new Color(0.90f, 0.92f, 0.96f), () =>
            {
                if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.SetActive(false);
                if (_itemCustomPanel != null) _itemCustomPanel.SetActive(false);
                if (_questsPanel != null) _questsPanel.SetActive(false);
                if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
                CloseKeybindPanel();
                if (_guidePanel != null)
                {
                    bool nextActive = !_guidePanel.activeSelf;
                    if (nextActive) _guidePanel.transform.SetAsLastSibling();
                    _guidePanel.SetActive(nextActive);
                    if (nextActive)
                    {
                        if (_guideContentRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_guideContentRt);
                        if (_guideScrollRect != null) _guideScrollRect.verticalNormalizedPosition = 1f;
                    }
                }
            });

            BuildLobbyBrowserPanel();
            BuildItemCustomizationPanel();
            BuildQuestsPanel();
            BuildMainOptionsPanel();

            // Scrollable Mineshaft-framed Guide Popover
            _guidePanel = CreateRoundedBox("GuidePanel", _lobbyPanel.transform, new Vector2(0, 0), new Vector2(780, 596), new Color(0.08f, 0.09f, 0.13f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            DecorateMineshaftBox(_guidePanel.transform, new Vector2(780f, 596f), includeLanterns: false);
            CreateText("GuideTitle", _guidePanel.transform, new Vector2(0, 260), new Vector2(700, 36), "ANLEITUNG", 24, FontStyle.Bold, new Color(0.98f, 0.82f, 0.32f), TextAnchor.MiddleCenter);
            CreateText("GuideSub", _guidePanel.transform, new Vector2(0, 232), new Vector2(700, 22), "Steuerung, Modi & Coins", 12, FontStyle.Bold, new Color(0.58f, 0.82f, 0.92f), TextAnchor.MiddleCenter);

            GameObject guideScrollBg = CreateRoundedBox("GuideScrollView", _guidePanel.transform, new Vector2(-8f, -12f), new Vector2(704f, 442f), new Color(0.05f, 0.06f, 0.09f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            guideScrollBg.AddComponent<RectMask2D>();
            _guideScrollRect = guideScrollBg.AddComponent<ScrollRect>();
            _guideScrollRect.horizontal = false;
            _guideScrollRect.vertical = true;
            _guideScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _guideScrollRect.scrollSensitivity = 38f;

            GameObject gContentGo = new GameObject("GuideContent");
            gContentGo.transform.SetParent(guideScrollBg.transform, false);
            _guideContentRt = gContentGo.AddComponent<RectTransform>();
            _guideContentRt.anchorMin = new Vector2(0.5f, 1f);
            _guideContentRt.anchorMax = new Vector2(0.5f, 1f);
            _guideContentRt.pivot = new Vector2(0.5f, 1f);
            _guideContentRt.anchoredPosition = Vector2.zero;
            _guideContentRt.sizeDelta = new Vector2(688f, 442f);

            var gVlg = gContentGo.AddComponent<VerticalLayoutGroup>();
            gVlg.padding = new RectOffset(18, 18, 14, 18);
            gVlg.childControlWidth = true;
            gVlg.childControlHeight = true;
            gVlg.childForceExpandWidth = true;
            gVlg.childForceExpandHeight = false;
            var gCsf = gContentGo.AddComponent<ContentSizeFitter>();
            gCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            gCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _guideScrollRect.content = _guideContentRt;
            _guideScrollRect.viewport = guideScrollBg.GetComponent<RectTransform>();

            GameObject gSbGo = CreateRoundedBox("GuideScrollbar", _guidePanel.transform, new Vector2(354f, -12f), new Vector2(12f, 442f), new Color(0.12f, 0.14f, 0.18f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            GameObject gSbHandle = CreateRoundedBox("Handle", gSbGo.transform, Vector2.zero, Vector2.zero, new Color(0.42f, 0.56f, 0.78f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            var gSbHandleRt = gSbHandle.GetComponent<RectTransform>();
            gSbHandleRt.anchorMin = Vector2.zero;
            gSbHandleRt.anchorMax = Vector2.one;
            gSbHandleRt.offsetMin = Vector2.zero;
            gSbHandleRt.offsetMax = Vector2.zero;
            var gScrollbar = gSbGo.AddComponent<Scrollbar>();
            gScrollbar.direction = Scrollbar.Direction.BottomToTop;
            gScrollbar.targetGraphic = gSbHandle.GetComponent<Image>();
            gScrollbar.handleRect = gSbHandleRt;
            _guideScrollRect.verticalScrollbar = gScrollbar;
            _guideScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            _guideBodyText = CreateText("GuideBody", gContentGo.transform, Vector2.zero, new Vector2(652f, 800f), Loc.GetGuideText(), 13, FontStyle.Normal, new Color(0.87f, 0.90f, 0.95f), TextAnchor.UpperLeft);
            _guideBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _guideBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _guideBodyText.lineSpacing = 1.15f;

            CreateButton("CloseGuide", _guidePanel.transform, new Vector2(0, -262), new Vector2(220, 42), "Schließen", 16, new Color(0.30f, 0.34f, 0.40f), Color.white, () => _guidePanel.SetActive(false));
            _guidePanel.SetActive(false);

            _lobbyCtrlHintObj = CreateRoundedBox("LobbyCtrlHint", _lobbyPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(700f, 30f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedPillSprite, borderAlpha: 0.16f);
            _lobbyCtrlHintObj.GetComponent<Image>().raycastTarget = false;
            CreateText("LobbyCtrlHintTxt", _lobbyCtrlHintObj.transform, Vector2.zero, new Vector2(680f, 24f), "Controller:  [Stick / D-Pad] Navigieren   •   [A] Auswählen   •   [B] Zurück   •   [LB / RB] Bereich wechseln", 12, FontStyle.Bold, new Color(0.54f, 0.90f, 1f), TextAnchor.MiddleCenter);
            _lobbyCtrlHintObj.SetActive(InputAdapter.IsControllerAvailable);

            ScalePanelCrisp(_lobbyCardRt, MainMenuUiScale);
            ScalePanelCrisp(_leftShopPanelRt, MainMenuUiScale);
            ScalePanelCrisp(_sidePanelRt, MainMenuUiScale);
            if (_guidePanel != null) ScalePanelCrisp(_guidePanel.GetComponent<RectTransform>(), MainMenuUiScale);
            if (_lobbyBrowserPanel != null) ScalePanelCrisp(_lobbyBrowserPanel.GetComponent<RectTransform>(), MainMenuUiScale);
            if (_itemCustomPanel != null) ScalePanelCrisp(_itemCustomPanel.GetComponent<RectTransform>(), MainMenuUiScale);
            if (_questsPanel != null) ScalePanelCrisp(_questsPanel.GetComponent<RectTransform>(), MainMenuUiScale);
            if (_mainOptionsPanel != null) ScalePanelCrisp(_mainOptionsPanel.GetComponent<RectTransform>(), MainMenuUiScale);
        }

        private void SyncDerivedSelectedModeFlags()
        {
            _selectedDominationMode = _selectedMatchMode == MatchModeType.Domination;
            _selectedTdmTeams = _selectedDominationMode ? 2 : (_selectedMatchMode == MatchModeType.Tdm2 ? 2 : (_selectedMatchMode == MatchModeType.Tdm4 ? 4 : 0));
            _selectedFfaMode = _selectedMatchMode == MatchModeType.FfaEndless
                || _selectedMatchMode == MatchModeType.Ffa100
                || _selectedMatchMode == MatchModeType.Ffa300
                || _selectedMatchMode == MatchModeType.GunGame;
        }

        private void SaveAndSyncSelectedMode()
        {
            SyncDerivedSelectedModeFlags();
            PlayerPrefs.SetInt("CR_MatchMode", (int)_selectedMatchMode);
            PlayerPrefs.SetInt("CR_TeamMode", (int)_selectedTeamMode);
            PlayerPrefs.SetInt("CR_FfaMode", _selectedFfaMode ? 1 : 0);
            PlayerPrefs.SetInt("CR_TdmTeams", _selectedTdmTeams);
            PlayerPrefs.SetInt("CR_DomMode", _selectedDominationMode ? 1 : 0);
            PlayerPrefs.Save();
            NetworkSessionManager.Instance?.SetHostedMode(_selectedTeamMode, _selectedFfaMode, _selectedTdmTeams, _selectedDominationMode, _selectedMatchMode);
            RefreshTeamButtons();
            RefreshLeftShopPanel();
        }

        private void RefreshTeamButtons()
        {
            TeamMode[] modes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Trio, TeamMode.Squad };
            for (int i = 0; i < 4; i++)
            {
                if (_teamBtnImgs[i] == null) continue;
                bool active = _selectedMatchMode == MatchModeType.Royale && _selectedTeamMode == modes[i];
                _teamBtnImgs[i].color = active ? new Color(0.18f, 0.62f, 0.54f) : new Color(0.22f, 0.25f, 0.30f);
            }
            if (_teamBtnImgs[4] != null)
                _teamBtnImgs[4].color = _selectedMatchMode == MatchModeType.FfaEndless ? new Color(0.90f, 0.50f, 0.16f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[5] != null)
                _teamBtnImgs[5].color = _selectedMatchMode == MatchModeType.Ffa100 ? new Color(0.94f, 0.42f, 0.20f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[6] != null)
                _teamBtnImgs[6].color = _selectedMatchMode == MatchModeType.Ffa300 ? new Color(0.88f, 0.30f, 0.24f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[7] != null)
                _teamBtnImgs[7].color = _selectedMatchMode == MatchModeType.GunGame ? new Color(0.94f, 0.72f, 0.18f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[8] != null)
                _teamBtnImgs[8].color = _selectedMatchMode == MatchModeType.Tdm2 ? new Color(0.24f, 0.56f, 0.94f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[9] != null)
                _teamBtnImgs[9].color = _selectedMatchMode == MatchModeType.Tdm4 ? new Color(0.68f, 0.34f, 0.90f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[10] != null)
                _teamBtnImgs[10].color = _selectedMatchMode == MatchModeType.Domination ? new Color(0.16f, 0.72f, 0.64f) : new Color(0.22f, 0.25f, 0.30f);
            if (_teamBtnImgs[11] != null)
                _teamBtnImgs[11].color = _selectedMatchMode == MatchModeType.EndlessRoyale ? new Color(0.24f, 0.74f, 0.42f) : new Color(0.22f, 0.25f, 0.30f);
            RefreshDifficultyButtons();
        }

        private void SwitchSideTab(int tabIndex)
        {
            bool showStats = tabIndex == 0;
            bool showRanked = tabIndex == 1;
            bool showOnline = tabIndex == 2;
            if (_statsTabContent != null) _statsTabContent.SetActive(showStats);
            if (_rankedTabContent != null) _rankedTabContent.SetActive(showRanked);
            if (_onlineTabContent != null) _onlineTabContent.SetActive(showOnline);
            if (_statsTabBtnImg != null) _statsTabBtnImg.color = showStats ? new Color(0.28f, 0.56f, 0.86f) : new Color(0.22f, 0.25f, 0.30f);
            if (_rankedTabBtnImg != null) _rankedTabBtnImg.color = showRanked ? new Color(0.86f, 0.52f, 0.18f) : new Color(0.22f, 0.25f, 0.30f);
            if (_onlineTabBtnImg != null) _onlineTabBtnImg.color = showOnline ? new Color(0.22f, 0.68f, 0.58f) : new Color(0.22f, 0.25f, 0.30f);
            if (showOnline) RefreshOnlinePanel();
        }

        private static readonly int[] _gambleStakePresets = { 50, 100, 250, 500, 1000, 2500, 5000 };
        private static readonly int[] _matchBetPresets = { 0, 100, 250, 500, 1000, 2500 };

        private void BuildLeftShopPanel()
        {
            GameObject leftPanel = CreateRoundedBox("LeftShopPanel", _lobbyPanel.transform, new Vector2(-468f, 0f), new Vector2(316f, 528f), new Color(0.08f, 0.09f, 0.12f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            _leftShopPanelRt = leftPanel.GetComponent<RectTransform>();
            DecorateMineshaftBox(leftPanel.transform, new Vector2(326f, 528f), includeLanterns: false);

            GameObject coinPill = CreateRoundedBox("CoinPill", leftPanel.transform, new Vector2(-46f, 236f), new Vector2(188f, 24f), new Color(0.96f, 0.72f, 0.16f, 0.18f), ProceduralAssetFactory.UiRoundedPillSprite);
            _shopCoinsText = CreateText("CoinsTxt", coinPill.transform, Vector2.zero, new Vector2(176f, 22f), "COINS: 0", 13, FontStyle.Bold, new Color(1f, 0.84f, 0.28f), TextAnchor.MiddleCenter);
            CreateButton("OpenCoinStoreBtn", leftPanel.transform, new Vector2(96f, 236f), new Vector2(88f, 24f), "+ Coins", 11, new Color(0.92f, 0.66f, 0.14f), new Color(0.08f, 0.09f, 0.12f), OpenCoinStorePanel);

            var tabShopBtn = CreateButton("LeftTabShopBtn", leftPanel.transform, new Vector2(-98f, 198f), new Vector2(93f, 34f), "Shop", 13, new Color(0.28f, 0.56f, 0.86f), Color.white, () => SwitchLeftTab(0));
            var tabCratesBtn = CreateButton("LeftTabCratesBtn", leftPanel.transform, new Vector2(0f, 198f), new Vector2(93f, 34f), "Kisten", 13, new Color(0.20f, 0.23f, 0.29f), Color.white, () => SwitchLeftTab(1));
            var tabBetsBtn = CreateButton("LeftTabBetsBtn", leftPanel.transform, new Vector2(98f, 198f), new Vector2(93f, 34f), "Wetten", 13, new Color(0.20f, 0.23f, 0.29f), Color.white, () => SwitchLeftTab(2));
            _leftTabShopBtnImg = tabShopBtn.GetComponent<Image>();
            _leftTabCratesBtnImg = tabCratesBtn.GetComponent<Image>();
            _leftTabBetsBtnImg = tabBetsBtn.GetComponent<Image>();

            // ---------------------------------------------------------------
            // TAB 0: SHOP (7 Kosmetik-Kategorien)
            // ---------------------------------------------------------------
            _leftShopTabContent = CreateRoundedBox("LeftShopTabContent", leftPanel.transform, new Vector2(0f, -32f), new Vector2(296f, 424f), new Color(0.08f, 0.10f, 0.14f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);

            GameObject prevBg = CreateRoundedBox("PreviewBg", _leftShopTabContent.transform, new Vector2(0f, 162f), new Vector2(84f, 84f), new Color(0.05f, 0.06f, 0.09f, 0.95f), ProceduralAssetFactory.UiRoundedCardSprite);
            _shopPreviewPlayerGroup = new GameObject("PlayerPrevGrp");
            _shopPreviewPlayerGroup.transform.SetParent(prevBg.transform, false);
            var prevOut = CreateBox("PrevOut", _shopPreviewPlayerGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f), new Color(0.10f, 0.10f, 0.12f)).GetComponent<Image>();
            prevOut.sprite = ProceduralAssetFactory.CircleSprite;
            _shopPreviewCircle = CreateBox("PrevCircle", _shopPreviewPlayerGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f), Color.white).GetComponent<Image>();
            _shopPreviewCircle.sprite = ProceduralAssetFactory.CircleSprite;
            _shopPreviewAcc = CreateBox("PrevAcc", _shopPreviewPlayerGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(36f, 36f), Color.white).GetComponent<Image>();
            _shopPreviewAcc.preserveAspect = true;
            _shopPreviewAcc.sprite = ProceduralAssetFactory.GetAccessoryPreviewSprite(5);

            _shopPreviewFxIcon = CreateBox("PrevFxIcon", prevBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f), Color.white).GetComponent<Image>();
            _shopPreviewFxIcon.enabled = false;

            string[] catLabels = { "Farbe", "Acc", "Kill-FX", "Trail", "Dash", "Kreuz", "Tracer" };
            for (int c = 0; c < 4; c++)
            {
                int catIdx = c;
                float cx = -105f + c * 70f;
                var cBtn = CreateButton($"ShopCat_{c}", _leftShopTabContent.transform, new Vector2(cx, 100f), new Vector2(65f, 22f), catLabels[c], 10, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
                {
                    _shopBrowseCategory = catIdx;
                    RefreshLeftShopPanel();
                });
                _shopCatPillImgs[c] = cBtn.GetComponent<Image>();
            }
            for (int c = 4; c < 7; c++)
            {
                int catIdx = c;
                float cx = -93f + (c - 4) * 93f;
                var cBtn = CreateButton($"ShopCat_{c}", _leftShopTabContent.transform, new Vector2(cx, 74f), new Vector2(88f, 22f), catLabels[c], 10, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
                {
                    _shopBrowseCategory = catIdx;
                    RefreshLeftShopPanel();
                });
                _shopCatPillImgs[c] = cBtn.GetComponent<Image>();
            }

            _shopCatHeaderText = CreateText("ShopCatHdr", _leftShopTabContent.transform, new Vector2(0f, 44f), new Vector2(268f, 20f), "FARBE (1 / 35)", 11, FontStyle.Bold, new Color(0.76f, 0.84f, 0.92f), TextAnchor.MiddleCenter);
            CreateButton("ShopItemPrev", _leftShopTabContent.transform, new Vector2(-114f, 14f), new Vector2(36f, 30f), "<", 15, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                var cat = (CosmeticCategory)_shopBrowseCategory;
                int cnt = CosmeticShopSystem.GetCategoryCount(cat);
                if (cnt > 0) _shopBrowseIndices[_shopBrowseCategory] = (_shopBrowseIndices[_shopBrowseCategory] - 1 + cnt) % cnt;
                RefreshLeftShopPanel();
            });
            _shopItemNameText = CreateText("ShopItemName", _leftShopTabContent.transform, new Vector2(0f, 14f), new Vector2(182f, 28f), "Kobalt-Blau", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _shopItemNameText.resizeTextForBestFit = true;
            _shopItemNameText.resizeTextMinSize = 9;
            _shopItemNameText.resizeTextMaxSize = 13;
            CreateButton("ShopItemNext", _leftShopTabContent.transform, new Vector2(114f, 14f), new Vector2(36f, 30f), ">", 15, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                var cat = (CosmeticCategory)_shopBrowseCategory;
                int cnt = CosmeticShopSystem.GetCategoryCount(cat);
                if (cnt > 0) _shopBrowseIndices[_shopBrowseCategory] = (_shopBrowseIndices[_shopBrowseCategory] + 1) % cnt;
                RefreshLeftShopPanel();
            });

            _shopItemDescText = CreateText("ShopItemDesc", _leftShopTabContent.transform, new Vector2(0f, -18f), new Vector2(272f, 24f), "", 10, FontStyle.Normal, new Color(0.74f, 0.80f, 0.88f), TextAnchor.MiddleCenter);

            var itemActBtn = CreateButton("ShopItemAction", _leftShopTabContent.transform, new Vector2(0f, -54f), new Vector2(254f, 36f), "Ausgerüstet", 13, new Color(0.20f, 0.52f, 0.36f), Color.white, () =>
            {
                var cat = (CosmeticCategory)_shopBrowseCategory;
                int idx = _shopBrowseIndices[_shopBrowseCategory];
                if (CosmeticShopSystem.TryBuyOrSelect(cat, idx))
                {
                    string pname = _nameInput != null && !string.IsNullOrWhiteSpace(_nameInput.text) ? _nameInput.text.Trim() : PlayerPrefs.GetString("CR_PlayerName", "Spieler_1");
                    NetworkSessionManager.Instance?.NotifyLocalProfileUpdated(pname);
                }
                RefreshLeftShopPanel();
            }, playClickSfx: false);
            _shopItemActionImg = itemActBtn.GetComponent<Image>();
            _shopItemActionText = itemActBtn.GetComponentInChildren<Text>();

            GameObject loadoutBox = CreateRoundedBox("LoadoutSummaryBg", _leftShopTabContent.transform, new Vector2(0f, -118f), new Vector2(274f, 68f), new Color(0.05f, 0.06f, 0.09f, 0.88f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);
            _shopLoadoutSummaryText = CreateText("LoadoutSumTxt", loadoutBox.transform, Vector2.zero, new Vector2(260f, 60f), "", 10, FontStyle.Normal, new Color(0.78f, 0.84f, 0.90f), TextAnchor.MiddleCenter);

            CreateText("CoinInfo", _leftShopTabContent.transform, new Vector2(0f, -180f), new Vector2(274f, 38f), "BR: 2x Coins (Sieg +90) • GunGame Sieg +120\nFFA 100/300 Sieg +100/+300 • Kills je nach Bots", 10, FontStyle.Normal, new Color(0.62f, 0.68f, 0.76f), TextAnchor.MiddleCenter);

            // ---------------------------------------------------------------
            // TAB 1: KISTEN & GAMBLING
            // ---------------------------------------------------------------
            _leftCratesTabContent = CreateRoundedBox("LeftCratesTabContent", leftPanel.transform, new Vector2(0f, -32f), new Vector2(296f, 424f), new Color(0.08f, 0.10f, 0.14f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);
            CreateText("CratesHdr", _leftCratesTabContent.transform, new Vector2(0f, 186f), new Vector2(270f, 24f), "KISTEN", 13, FontStyle.Bold, new Color(0.96f, 0.80f, 0.32f), TextAnchor.MiddleCenter);

            for (int k = 0; k < CosmeticShopSystem.Crates.Length; k++)
            {
                int crateIdx = k;
                var cr = CosmeticShopSystem.Crates[k];
                float cy = 144f - k * 42f;
                Color bgCol = Color.Lerp(new Color(0.14f, 0.16f, 0.22f), cr.accentColor, 0.26f);
                CreateButton($"CrateBtn_{k}", _leftCratesTabContent.transform, new Vector2(0f, cy), new Vector2(270f, 36f), $"{cr.name}  ({cr.price} Coins)", 12, bgCol, Color.white, () =>
                {
                    LaunchCrateOpening(crateIdx);
                }, playClickSfx: false);
            }

            GameObject crateResBg = CreateRoundedBox("CrateResBg", _leftCratesTabContent.transform, new Vector2(0f, 6f), new Vector2(270f, 54f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.08f);
            _crateResultText = CreateText("CrateResTxt", crateResBg.transform, Vector2.zero, new Vector2(258f, 48f), "Zufalls-Item (Duplikat: 45% Coins)", 11, FontStyle.Bold, new Color(0.80f, 0.86f, 0.92f), TextAnchor.MiddleCenter);

            CreateText("GambleHdr", _leftCratesTabContent.transform, new Vector2(0f, -42f), new Vector2(270f, 22f), "GAMBLING", 13, FontStyle.Bold, new Color(0.42f, 0.90f, 1f), TextAnchor.MiddleCenter);
            CreateButton("GambleStakePrev", _leftCratesTabContent.transform, new Vector2(-112f, -76f), new Vector2(36f, 30f), "<", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                _gambleStakeIdx = (_gambleStakeIdx - 1 + _gambleStakePresets.Length) % _gambleStakePresets.Length;
                RefreshLeftShopPanel();
            });
            _gambleStakeText = CreateText("GambleStakeTxt", _leftCratesTabContent.transform, new Vector2(0f, -76f), new Vector2(180f, 26f), "Einsatz: 250 Coins", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            CreateButton("GambleStakeNext", _leftCratesTabContent.transform, new Vector2(112f, -76f), new Vector2(36f, 30f), ">", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                _gambleStakeIdx = (_gambleStakeIdx + 1) % _gambleStakePresets.Length;
                RefreshLeftShopPanel();
            });

            CreateButton("CoinFlipBtn", _leftCratesTabContent.transform, new Vector2(-69f, -118f), new Vector2(130f, 36f), "Münzwurf (2x)", 12, new Color(0.22f, 0.50f, 0.80f), Color.white, () =>
            {
                int stake = _gambleStakePresets[_gambleStakeIdx];
                if (CosmeticShopSystem.TryPlayCoinFlip(stake, out bool won, out int delta))
                {
                    _gambleResultText.text = won
                        ? $"KOPF! Gewonnen: +{delta} Coins!"
                        : $"ZAHL! Verloren: {delta} Coins.";
                    _gambleResultText.color = won ? new Color(0.38f, 0.96f, 0.58f) : new Color(1f, 0.42f, 0.38f);
                }
                else
                {
                    SoundLibrary.PlayUi("empty_click", 0.48f, 0.04f);
                    _gambleResultText.text = $"Nicht genug Coins für {stake} Einsatz!";
                    _gambleResultText.color = new Color(1f, 0.56f, 0.32f);
                }
                RefreshLeftShopPanel();
            }, playClickSfx: false);
            CreateButton("VaultSpinBtn", _leftCratesTabContent.transform, new Vector2(69f, -118f), new Vector2(130f, 36f), "Tresor (3.5x)", 12, new Color(0.68f, 0.32f, 0.84f), Color.white, () =>
            {
                int stake = _gambleStakePresets[_gambleStakeIdx];
                if (CosmeticShopSystem.TryPlayVaultSpin(stake, out int multX10, out int delta))
                {
                    if (multX10 == 35)
                    {
                        _gambleResultText.text = $"JACKPOT 3.5x! +{delta} Coins!";
                        _gambleResultText.color = new Color(1f, 0.86f, 0.28f);
                    }
                    else if (multX10 == 15)
                    {
                        _gambleResultText.text = $"TREFFER 1.5x! +{delta} Coins!";
                        _gambleResultText.color = new Color(0.42f, 0.94f, 0.62f);
                    }
                    else
                    {
                        _gambleResultText.text = $"TRESOR LEER! {delta} Coins.";
                        _gambleResultText.color = new Color(1f, 0.42f, 0.38f);
                    }
                }
                else
                {
                    SoundLibrary.PlayUi("empty_click", 0.48f, 0.04f);
                    _gambleResultText.text = $"Nicht genug Coins für {stake} Einsatz!";
                    _gambleResultText.color = new Color(1f, 0.56f, 0.32f);
                }
                RefreshLeftShopPanel();
            }, playClickSfx: false);

            GameObject gamResBg = CreateRoundedBox("GambleResBg", _leftCratesTabContent.transform, new Vector2(0f, -170f), new Vector2(270f, 48f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.08f);
            _gambleResultText = CreateText("GambleResTxt", gamResBg.transform, Vector2.zero, new Vector2(258f, 42f), "Münzwurf: 50% auf 2x\nTresor: 22% 3.5x • 28% 1.5x", 10, FontStyle.Bold, new Color(0.76f, 0.82f, 0.90f), TextAnchor.MiddleCenter);
            _leftCratesTabContent.SetActive(false);

            // ---------------------------------------------------------------
            // TAB 2: COIN-BOOSTER & MATCH-WETTEN
            // ---------------------------------------------------------------
            _leftBetsTabContent = CreateRoundedBox("LeftBetsTabContent", leftPanel.transform, new Vector2(0f, -32f), new Vector2(296f, 424f), new Color(0.08f, 0.10f, 0.14f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.06f);
            CreateText("BoosterHdr", _leftBetsTabContent.transform, new Vector2(0f, 186f), new Vector2(270f, 22f), "COIN-BOOSTER", 13, FontStyle.Bold, new Color(0.42f, 0.94f, 0.68f), TextAnchor.MiddleCenter);
            _boosterStatusText = CreateText("BoosterStatTxt", _leftBetsTabContent.transform, new Vector2(0f, 156f), new Vector2(270f, 26f), "", 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            CreateButton("BuyBoost2xBtn", _leftBetsTabContent.transform, new Vector2(0f, 118f), new Vector2(268f, 34f), $"2x Booster ({CosmeticShopSystem.Booster2xPrice} Coins)", 12, new Color(0.18f, 0.54f, 0.42f), Color.white, () =>
            {
                CosmeticShopSystem.TryBuyBooster(2);
                RefreshLeftShopPanel();
            }, playClickSfx: false);
            CreateButton("BuyBoost3xBtn", _leftBetsTabContent.transform, new Vector2(0f, 78f), new Vector2(268f, 34f), $"3x Booster ({CosmeticShopSystem.Booster3xPrice} Coins)", 12, new Color(0.68f, 0.44f, 0.14f), Color.white, () =>
            {
                CosmeticShopSystem.TryBuyBooster(3);
                RefreshLeftShopPanel();
            }, playClickSfx: false);
            var boostToggleBtn = CreateButton("ToggleBoostBtn", _leftBetsTabContent.transform, new Vector2(0f, 38f), new Vector2(268f, 30f), "Booster wechseln", 11, new Color(0.22f, 0.26f, 0.34f), Color.white, () =>
            {
                CosmeticShopSystem.CycleActiveBooster();
                RefreshLeftShopPanel();
            }, playClickSfx: false);
            _boosterToggleBtnText = boostToggleBtn.GetComponentInChildren<Text>();

            CreateText("MatchBetHdr", _leftBetsTabContent.transform, new Vector2(0f, -6f), new Vector2(270f, 22f), "MATCH-WETTE", 13, FontStyle.Bold, new Color(1f, 0.80f, 0.28f), TextAnchor.MiddleCenter);

            CreateButton("BetStakePrev", _leftBetsTabContent.transform, new Vector2(-112f, -40f), new Vector2(36f, 30f), "<", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                int cur = CosmeticShopSystem.Data.matchBetAmount;
                int idx = System.Array.IndexOf(_matchBetPresets, cur);
                if (idx < 0) idx = 0;
                idx = (idx - 1 + _matchBetPresets.Length) % _matchBetPresets.Length;
                CosmeticShopSystem.SetMatchBet(_matchBetPresets[idx], CosmeticShopSystem.Data.matchBetGoal);
                RefreshLeftShopPanel();
            });
            _betStakeText = CreateText("BetStakeTxt", _leftBetsTabContent.transform, new Vector2(0f, -40f), new Vector2(180f, 26f), "Einsatz: Aus", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            CreateButton("BetStakeNext", _leftBetsTabContent.transform, new Vector2(112f, -40f), new Vector2(36f, 30f), ">", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                int cur = CosmeticShopSystem.Data.matchBetAmount;
                int idx = System.Array.IndexOf(_matchBetPresets, cur);
                if (idx < 0) idx = 0;
                idx = (idx + 1) % _matchBetPresets.Length;
                CosmeticShopSystem.SetMatchBet(_matchBetPresets[idx], CosmeticShopSystem.Data.matchBetGoal);
                RefreshLeftShopPanel();
            });

            CreateButton("BetGoalPrev", _leftBetsTabContent.transform, new Vector2(-112f, -80f), new Vector2(36f, 30f), "<", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                int g = (CosmeticShopSystem.Data.matchBetGoal - 1 + 4) % 4;
                CosmeticShopSystem.SetMatchBet(CosmeticShopSystem.Data.matchBetAmount, g);
                RefreshLeftShopPanel();
            });
            _betGoalText = CreateText("BetGoalTxt", _leftBetsTabContent.transform, new Vector2(0f, -80f), new Vector2(180f, 26f), "Ziel: Sieg / #1 (2.5x)", 12, FontStyle.Bold, new Color(0.46f, 0.90f, 1f), TextAnchor.MiddleCenter);
            CreateButton("BetGoalNext", _leftBetsTabContent.transform, new Vector2(112f, -80f), new Vector2(36f, 30f), ">", 14, new Color(0.20f, 0.23f, 0.29f), Color.white, () =>
            {
                int g = (CosmeticShopSystem.Data.matchBetGoal + 1) % 4;
                CosmeticShopSystem.SetMatchBet(CosmeticShopSystem.Data.matchBetAmount, g);
                RefreshLeftShopPanel();
            });

            GameObject betSumBg = CreateRoundedBox("BetSummaryBg", _leftBetsTabContent.transform, new Vector2(0f, -148f), new Vector2(270f, 78f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.08f);
            _betSummaryText = CreateText("BetSumTxt", betSumBg.transform, Vector2.zero, new Vector2(256f, 70f), "", 10, FontStyle.Normal, new Color(0.82f, 0.88f, 0.94f), TextAnchor.MiddleCenter);
            _leftBetsTabContent.SetActive(false);

            for (int c = 0; c < 7; c++)
                _shopBrowseIndices[c] = CosmeticShopSystem.GetSelectedIndex((CosmeticCategory)c);
        }

        private void SwitchLeftTab(int tabIndex)
        {
            bool showShop = tabIndex == 0;
            bool showCrates = tabIndex == 1;
            bool showBets = tabIndex == 2;
            if (_leftShopTabContent != null) _leftShopTabContent.SetActive(showShop);
            if (_leftCratesTabContent != null) _leftCratesTabContent.SetActive(showCrates);
            if (_leftBetsTabContent != null) _leftBetsTabContent.SetActive(showBets);
            if (_leftTabShopBtnImg != null) _leftTabShopBtnImg.color = showShop ? new Color(0.28f, 0.56f, 0.86f) : new Color(0.20f, 0.23f, 0.29f);
            if (_leftTabCratesBtnImg != null) _leftTabCratesBtnImg.color = showCrates ? new Color(0.76f, 0.42f, 0.90f) : new Color(0.20f, 0.23f, 0.29f);
            if (_leftTabBetsBtnImg != null) _leftTabBetsBtnImg.color = showBets ? new Color(0.90f, 0.60f, 0.16f) : new Color(0.20f, 0.23f, 0.29f);
            RefreshLeftShopPanel();
        }

        private void RefreshLeftShopPanel()
        {
            if (_shopCoinsText == null) return;
            var data = CosmeticShopSystem.Data;
            _shopCoinsText.text = $"COINS: {data.coins}";

            // Tab 0: Shop
            for (int c = 0; c < _shopCatPillImgs.Length; c++)
            {
                if (_shopCatPillImgs[c] != null)
                    _shopCatPillImgs[c].color = _shopBrowseCategory == c ? new Color(0.28f, 0.58f, 0.88f) : new Color(0.18f, 0.21f, 0.27f);
            }

            CosmeticCategory cat = (CosmeticCategory)Mathf.Clamp(_shopBrowseCategory, 0, 6);
            int total = CosmeticShopSystem.GetCategoryCount(cat);
            int idx = total > 0 ? Mathf.Clamp(_shopBrowseIndices[_shopBrowseCategory], 0, total - 1) : 0;
            _shopBrowseIndices[_shopBrowseCategory] = idx;
            var opt = CosmeticShopSystem.GetOption(cat, idx);

            if (_shopCatHeaderText != null)
                _shopCatHeaderText.text = $"{CosmeticShopSystem.GetCategoryDisplayName(cat).ToUpper()}  ({idx + 1} / {total})";

            if (_shopItemNameText != null)
            {
                _shopItemNameText.text = opt.name;
                _shopItemNameText.color = opt.primaryColor;
            }
            if (_shopItemDescText != null)
                _shopItemDescText.text = opt.description;

            bool showPlayerPreview = cat == CosmeticCategory.Color || cat == CosmeticCategory.Accessory;
            if (_shopPreviewPlayerGroup != null) _shopPreviewPlayerGroup.SetActive(showPlayerPreview);
            if (_shopPreviewFxIcon != null) _shopPreviewFxIcon.enabled = !showPlayerPreview;

            if (showPlayerPreview)
            {
                int prevColorIdx = cat == CosmeticCategory.Color ? idx : data.selectedColorIndex;
                int prevAccIdx = cat == CosmeticCategory.Accessory ? idx : CosmeticShopSystem.GetSelectedAccessoryIndex();
                int clampedPrevCol = Mathf.Clamp(prevColorIdx, 0, CosmeticShopSystem.Colors.Length - 1);
                if (_shopPreviewCircle != null)
                {
                    if (ProceduralAssetFactory.TryGetPlayerColorSkinSprite(clampedPrevCol, out var skinSp))
                    {
                        _shopPreviewCircle.sprite = skinSp;
                        _shopPreviewCircle.color = Color.white;
                    }
                    else
                    {
                        _shopPreviewCircle.sprite = ProceduralAssetFactory.CircleSprite;
                        _shopPreviewCircle.color = CosmeticShopSystem.Colors[clampedPrevCol].color;
                    }
                }
                if (_shopPreviewAcc != null)
                {
                    _shopPreviewAcc.enabled = prevAccIdx > 0;
                    _shopPreviewAcc.color = Color.white;
                    if (prevAccIdx > 0)
                        _shopPreviewAcc.sprite = ProceduralAssetFactory.GetAccessoryPreviewSprite(prevAccIdx);
                    RectTransform rt = _shopPreviewAcc.rectTransform;
                    rt.localRotation = Quaternion.identity;
                    if (_browseIdxIsFullAura(prevAccIdx))
                    {
                        rt.anchoredPosition = Vector2.zero;
                        rt.sizeDelta = new Vector2(62f, 62f) * MainMenuUiScale;
                    }
                    else if (prevAccIdx == 1 || prevAccIdx == 2 || prevAccIdx == 8 || prevAccIdx == 11 || prevAccIdx == 22 || prevAccIdx == 30)
                    {
                        rt.anchoredPosition = new Vector2(0f, 6f) * MainMenuUiScale;
                        rt.sizeDelta = new Vector2(34f, 34f) * MainMenuUiScale;
                    }
                    else if (prevAccIdx == 3 || prevAccIdx == 28 || prevAccIdx == 40 || prevAccIdx == 42)
                    {
                        rt.anchoredPosition = new Vector2(0f, 12f) * MainMenuUiScale;
                        rt.sizeDelta = new Vector2(38f, 38f) * MainMenuUiScale;
                    }
                    else if (prevAccIdx == 4 || prevAccIdx == 35)
                    {
                        rt.anchoredPosition = new Vector2(0f, 22f) * MainMenuUiScale;
                        rt.sizeDelta = new Vector2(38f, 38f) * MainMenuUiScale;
                    }
                    else
                    {
                        rt.anchoredPosition = new Vector2(0f, 18f) * MainMenuUiScale;
                        rt.sizeDelta = new Vector2(36f, 36f) * MainMenuUiScale;
                    }
                }
            }
            else if (_shopPreviewFxIcon != null)
            {
                _shopPreviewFxIcon.sprite = ProceduralAssetFactory.GetCosmeticPreviewSprite(cat, idx);
                _shopPreviewFxIcon.color = Color.white;
            }

            bool owned = CosmeticShopSystem.IsUnlocked(cat, idx);
            bool equipped = CosmeticShopSystem.GetSelectedIndex(cat) == idx;
            if (_shopItemActionText != null && _shopItemActionImg != null)
            {
                if (equipped) { _shopItemActionText.text = "Ausgerüstet"; _shopItemActionImg.color = new Color(0.18f, 0.54f, 0.38f); }
                else if (owned) { _shopItemActionText.text = "Auswählen"; _shopItemActionImg.color = new Color(0.26f, 0.50f, 0.82f); }
                else
                {
                    _shopItemActionText.text = $"Kaufen ({opt.price} Coins)";
                    _shopItemActionImg.color = data.coins >= opt.price ? new Color(0.84f, 0.58f, 0.16f) : new Color(0.32f, 0.24f, 0.24f);
                }
            }

            if (_shopLoadoutSummaryText != null)
            {
                string colN = CosmeticShopSystem.GetOption(CosmeticCategory.Color, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.Color)).name;
                string accN = CosmeticShopSystem.GetOption(CosmeticCategory.Accessory, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.Accessory)).name;
                string kfxN = CosmeticShopSystem.GetOption(CosmeticCategory.KillFx, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.KillFx)).name;
                string trlN = CosmeticShopSystem.GetOption(CosmeticCategory.RunTrail, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.RunTrail)).name;
                string dshN = CosmeticShopSystem.GetOption(CosmeticCategory.DashTrail, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.DashTrail)).name;
                string chN = CosmeticShopSystem.GetOption(CosmeticCategory.Crosshair, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.Crosshair)).name;
                string trcN = CosmeticShopSystem.GetOption(CosmeticCategory.Tracer, CosmeticShopSystem.GetSelectedIndex(CosmeticCategory.Tracer)).name;
                _shopLoadoutSummaryText.text = $"Aktiv: {colN} • {accN}\nKill: {kfxN} • Trail: {trlN}\nDash: {dshN} • Kreuz: {chN}\nTracer: {trcN}";
            }

            // Tab 1: Gambling stake
            if (_gambleStakeText != null)
            {
                int stake = _gambleStakePresets[Mathf.Clamp(_gambleStakeIdx, 0, _gambleStakePresets.Length - 1)];
                _gambleStakeText.text = $"Einsatz: {stake} Coins";
                _gambleStakeText.color = data.coins >= stake ? Color.white : new Color(1f, 0.45f, 0.40f);
            }

            // Tab 2: Boosters & Match Bet
            if (_boosterStatusText != null)
            {
                int activeMult = CosmeticShopSystem.GetEffectiveBoosterMultiplier();
                string activeLabel = activeMult > 1 ? $"{activeMult}x AKTIV" : "Aus";
                _boosterStatusText.text = $"{activeLabel}  •  {data.booster2xCharges}x (2x)  |  {data.booster3xCharges}x (3x)";
                _boosterStatusText.color = activeMult == 3 ? new Color(1f, 0.84f, 0.28f) : (activeMult == 2 ? new Color(0.42f, 0.96f, 0.68f) : new Color(0.84f, 0.88f, 0.92f));
            }
            if (_boosterToggleBtnText != null)
            {
                int activeMult = CosmeticShopSystem.GetEffectiveBoosterMultiplier();
                _boosterToggleBtnText.text = activeMult > 1 ? $"Aktiv: {activeMult}x (Wechseln)" : "Booster aktivieren";
            }

            if (_betStakeText != null)
            {
                int bet = data.matchBetAmount;
                _betStakeText.text = bet > 0 ? $"Einsatz: {bet} Coins" : "Einsatz: Aus";
                _betStakeText.color = bet == 0 ? new Color(0.76f, 0.80f, 0.86f) : (data.coins >= bet ? new Color(1f, 0.86f, 0.30f) : new Color(1f, 0.42f, 0.38f));
            }
            if (_betGoalText != null)
                _betGoalText.text = $"Ziel: {CosmeticShopSystem.GetBetGoalLabel(data.matchBetGoal)}";

            if (_betSummaryText != null)
            {
                int bet = data.matchBetAmount;
                bool isTdm = _selectedTdmTeams == 2 || _selectedTdmTeams == 4 || _selectedDominationMode;
                if (bet <= 0)
                {
                    _betSummaryText.text = "Keine Wette aktiv";
                    _betSummaryText.color = new Color(0.74f, 0.80f, 0.88f);
                }
                else if (data.coins < bet)
                {
                    _betSummaryText.text = $"Nicht genug Coins ({bet})";
                    _betSummaryText.color = new Color(1f, 0.45f, 0.40f);
                }
                else
                {
                    float mult = CosmeticShopSystem.GetBetMultiplier(data.matchBetGoal, isTdm);
                    int payout = Mathf.RoundToInt(bet * mult);
                    _betSummaryText.text = $"Einsatz {bet}  ->  Gewinn {payout} Coins ({mult:0.0}x)";
                    _betSummaryText.color = new Color(0.46f, 0.96f, 0.66f);
                }
            }
        }

        private static bool _browseIdxIsFullAura(int idx)
        {
            return idx == 6 || idx == 9 || idx == 15 || idx == 16 || idx == 17 ||
                   idx == 18 || idx == 21 || idx == 23 || idx == 24 || idx == 26 || idx == 27 ||
                   idx == 29 || idx == 32 || idx == 34 || idx == 36 || idx == 38 || idx == 39 ||
                   idx == 41 || idx == 43 || idx == 44 || idx == 45 || idx == 47;
        }

        private void LaunchCrateOpening(int crateIdx)
        {
            if (_crateSpinInProgress) return;
            if (crateIdx < 0 || crateIdx >= CosmeticShopSystem.Crates.Length) return;
            var cr = CosmeticShopSystem.Crates[crateIdx];

            if (!CosmeticShopSystem.TryOpenCrate(crateIdx, out var res, playSound: false))
            {
                if (_crateResultText != null)
                {
                    _crateResultText.text = $"Zu wenig Coins für {cr.name} ({cr.price})!";
                    _crateResultText.color = new Color(1f, 0.42f, 0.38f);
                }
                if (_crateModalOverlay != null && _crateModalOverlay.activeSelf && _crateModalSubText != null)
                    _crateModalSubText.text = $"Zu wenig Coins für {cr.name} ({cr.price} Coins)!";
                SoundLibrary.PlayUi("empty_click", 0.55f, 0.04f);
                RefreshLeftShopPanel();
                return;
            }

            if (_crateSpinCoroutine != null)
            {
                StopCoroutine(_crateSpinCoroutine);
                _crateSpinCoroutine = null;
            }

            _crateLastOpenedIdx = crateIdx;
            _crateLastResult = res;
            _lastCrateRevealState = false;

            string catLbl = CosmeticShopSystem.GetCategoryDisplayName(res.category);
            if (_crateResultText != null)
            {
                if (res.isDuplicate)
                {
                    _crateResultText.text = $"DUPLIKAT: {res.itemName}\n+{res.refundCoins} Coins";
                    _crateResultText.color = new Color(0.96f, 0.78f, 0.34f);
                }
                else
                {
                    _crateResultText.text = $"NEU: {res.itemName} ({catLbl})\n{res.itemPrice} Coins";
                    _crateResultText.color = new Color(0.38f, 0.96f, 0.62f);
                    _shopBrowseCategory = (int)res.category;
                    _shopBrowseIndices[_shopBrowseCategory] = res.itemIndex;
                }
            }

            RefreshLeftShopPanel();
            EnsureCrateModal();

            _crateModalOverlay.SetActive(true);
            _crateModalOverlay.transform.SetAsLastSibling();
            _crateSpinInProgress = true;
            _crateSpinCoroutine = StartCoroutine(AnimateCrateSpinCoroutine(crateIdx, res));
        }

        private void EnsureCrateModal()
        {
            if (_crateModalOverlay != null) return;

            _crateModalOverlay = CreatePanel("CrateOpeningOverlay", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.06f, 0.88f));
            var cardObj = CreateRoundedBox("CrateModalCard", _crateModalOverlay.transform, Vector2.zero, new Vector2(780f, 464f), new Color(0.07f, 0.08f, 0.12f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.22f, addShadow: true);
            _crateModalCardRt = cardObj.GetComponent<RectTransform>();
            DecorateMineshaftBox(cardObj.transform, new Vector2(790f, 464f), includeLanterns: false);

            _crateModalTitleText = CreateText("CrateModalHdr", cardObj.transform, new Vector2(0f, 198f), new Vector2(720f, 34f), "KISTE WIRD GEÖFFNET...", 22, FontStyle.Bold, new Color(0.98f, 0.82f, 0.30f), TextAnchor.MiddleCenter);
            _crateModalSubText = CreateText("CrateModalSub", cardObj.transform, new Vector2(0f, 168f), new Vector2(720f, 22f), "Selten (Blau)  •  Episch (Lila)  •  Mythisch (Pink)  •  Covert (Rot)  •  Gold", 11, FontStyle.Bold, new Color(0.68f, 0.74f, 0.84f), TextAnchor.MiddleCenter);

            // CS:GO Roulette Track Viewport (masked)
            GameObject viewport = CreateRoundedBox("CrateReelViewport", cardObj.transform, new Vector2(0f, 76f), new Vector2(704f, 152f), new Color(0.04f, 0.05f, 0.08f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f);
            viewport.AddComponent<Mask>().showMaskGraphic = true;

            GameObject stripObj = new GameObject("CrateReelStrip");
            stripObj.transform.SetParent(viewport.transform, false);
            _crateReelStrip = stripObj.AddComponent<RectTransform>();
            _crateReelStrip.anchorMin = new Vector2(0.5f, 0.5f);
            _crateReelStrip.anchorMax = new Vector2(0.5f, 0.5f);
            _crateReelStrip.anchoredPosition = Vector2.zero;
            _crateReelStrip.sizeDelta = Vector2.zero;

            // Center Gold/White Selector Needle
            GameObject needleObj = CreateBox("CrateCenterNeedle", cardObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 76f), new Vector2(4f, 166f), new Color(1f, 0.86f, 0.24f, 0.98f));
            _crateNeedleRt = needleObj.GetComponent<RectTransform>();
            needleObj.GetComponent<Image>().raycastTarget = false;
            var topCap = CreateBox("NeedleTopCap", needleObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(18f, 10f), new Color(1f, 0.92f, 0.42f)).GetComponent<Image>();
            topCap.sprite = ProceduralAssetFactory.UiRoundedPillSprite;
            topCap.raycastTarget = false;
            var botCap = CreateBox("NeedleBotCap", needleObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(18f, 10f), new Color(1f, 0.92f, 0.42f)).GetComponent<Image>();
            botCap.sprite = ProceduralAssetFactory.UiRoundedPillSprite;
            botCap.raycastTarget = false;

            // Celebration Showcase Container (hidden during spin)
            _crateCelebrateBox = new GameObject("CrateCelebrateBox");
            _crateCelebrateBox.transform.SetParent(cardObj.transform, false);
            _crateCelebrateCardRt = _crateCelebrateBox.AddComponent<RectTransform>();
            _crateCelebrateCardRt.anchoredPosition = new Vector2(0f, -84f);
            _crateCelebrateCardRt.sizeDelta = new Vector2(560f, 134f);

            var glowObj = CreateBox("CelebrateGlow", _crateCelebrateBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 240f), new Color(1f, 0.82f, 0.25f, 0.35f));
            _crateCelebrateGlowImg = glowObj.GetComponent<Image>();
            _crateCelebrateGlowImg.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _crateCelebrateGlowImg.raycastTarget = false;

            var shineObj = CreateBox("CelebrateShine", _crateCelebrateBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 320f), new Color(1f, 1f, 1f, 0.20f));
            _crateCelebrateShineImg = shineObj.GetComponent<Image>();
            _crateCelebrateShineImg.sprite = ProceduralAssetFactory.UiShineSweepSprite;
            _crateCelebrateShineImg.raycastTarget = false;

            GameObject badgeBg = CreateRoundedBox("CelebrateBadge", _crateCelebrateBox.transform, Vector2.zero, new Vector2(552f, 126f), new Color(0.06f, 0.08f, 0.12f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.24f, addShadow: true);

            GameObject iconSlot = CreateRoundedBox("WinIconSlot", badgeBg.transform, new Vector2(-202f, 0f), new Vector2(96f, 96f), new Color(0.04f, 0.05f, 0.08f, 1f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f);
            _crateWinIconOutline = CreateBox("WinOut", iconSlot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f), new Color(0.10f, 0.10f, 0.12f)).GetComponent<Image>();
            _crateWinIconOutline.sprite = ProceduralAssetFactory.CircleSprite;
            _crateWinIconFill = CreateBox("WinFill", iconSlot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f), Color.white).GetComponent<Image>();
            _crateWinIconFill.sprite = ProceduralAssetFactory.CircleSprite;
            _crateWinIconSprite = CreateBox("WinSprite", iconSlot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f), Color.white).GetComponent<Image>();
            _crateWinIconSprite.preserveAspect = true;

            _crateWinStatusText = CreateText("WinStatus", badgeBg.transform, new Vector2(48f, 38f), new Vector2(390f, 24f), "NEU FREIGESCHALTET!", 13, FontStyle.Bold, new Color(0.38f, 0.96f, 0.62f), TextAnchor.MiddleLeft);
            _crateWinTitleText = CreateText("WinTitle", badgeBg.transform, new Vector2(48f, 4f), new Vector2(390f, 36f), "Gold-Aura", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            _crateWinTitleText.resizeTextForBestFit = true;
            _crateWinTitleText.resizeTextMinSize = 14;
            _crateWinTitleText.resizeTextMaxSize = 22;
            _crateWinDetailText = CreateText("WinDetail", badgeBg.transform, new Vector2(48f, -32f), new Vector2(390f, 24f), "Accessoire • Wert: 5.000 Coins", 13, FontStyle.Normal, new Color(0.78f, 0.84f, 0.92f), TextAnchor.MiddleLeft);

            // Confetti layer
            GameObject confRoot = new GameObject("CrateConfettiRoot");
            confRoot.transform.SetParent(cardObj.transform, false);
            var confRt = confRoot.AddComponent<RectTransform>();
            confRt.anchoredPosition = Vector2.zero;
            confRt.sizeDelta = new Vector2(780f, 464f);
            _crateConfettiRoot = confRoot.transform;

            // Action Buttons
            var skipBtn = CreateButton("CrateSkipBtn", cardObj.transform, new Vector2(0f, -188f), new Vector2(240f, 40f), "Überspringen", 13, new Color(0.22f, 0.25f, 0.32f), Color.white, () =>
            {
                _crateSkipRequested = true;
            });
            _crateSkipBtnObj = skipBtn.gameObject;

            var okayBtn = CreateButton("CrateOkayBtn", cardObj.transform, new Vector2(-236f, -188f), new Vector2(188f, 42f), "Okay", 13, new Color(0.24f, 0.28f, 0.36f), Color.white, () =>
            {
                HideCrateModal();
                RefreshLeftShopPanel();
            });
            _crateOkayBtnObj = okayBtn.gameObject;

            var closeBtn = CreateButton("CrateEquipCloseBtn", cardObj.transform, new Vector2(-12f, -188f), new Vector2(228f, 42f), "Ausrüsten", 13, new Color(0.20f, 0.62f, 0.42f), Color.white, () =>
            {
                if (!_crateLastResult.isDuplicate)
                {
                    CosmeticShopSystem.TryBuyOrSelect(_crateLastResult.category, _crateLastResult.itemIndex);
                    string pname = _nameInput != null && !string.IsNullOrWhiteSpace(_nameInput.text) ? _nameInput.text.Trim() : PlayerPrefs.GetString("CR_PlayerName", "Spieler_1");
                    NetworkSessionManager.Instance?.NotifyLocalProfileUpdated(pname);
                }
                HideCrateModal();
                RefreshLeftShopPanel();
            });
            _crateEquipCloseBtnObj = closeBtn.gameObject;
            _crateEquipCloseBtnText = closeBtn.GetComponentInChildren<Text>();

            var reopenBtn = CreateButton("CrateReopenBtn", cardObj.transform, new Vector2(226f, -188f), new Vector2(224f, 42f), "Nochmal öffnen", 13, new Color(0.62f, 0.36f, 0.84f), Color.white, () =>
            {
                if (_crateSpinInProgress) return;
                int reopenIdx = _crateLastOpenedIdx;
                if (reopenIdx >= 0 && reopenIdx < CosmeticShopSystem.Crates.Length &&
                    CosmeticShopSystem.Data.coins >= CosmeticShopSystem.Crates[reopenIdx].price)
                {
                    LaunchCrateOpening(reopenIdx);
                }
                else
                {
                    if (_crateModalSubText != null && reopenIdx >= 0 && reopenIdx < CosmeticShopSystem.Crates.Length)
                        _crateModalSubText.text = $"Nicht genug Coins ({CosmeticShopSystem.Data.coins} / {CosmeticShopSystem.Crates[reopenIdx].price})!";
                    SoundLibrary.PlayUi("empty_click", 0.48f, 0.04f);
                }
            }, playClickSfx: false);
            _crateReopenBtnObj = reopenBtn.gameObject;
            _crateReopenBtnText = reopenBtn.GetComponentInChildren<Text>();
            _crateReopenBtnImg = reopenBtn.GetComponent<Image>();

            _crateModalOverlay.SetActive(false);
        }

        private void ClearCrateConfetti()
        {
            for (int i = 0; i < _crateConfetti.Count; i++)
            {
                if (_crateConfetti[i].rt != null)
                    Destroy(_crateConfetti[i].rt.gameObject);
            }
            _crateConfetti.Clear();
        }

        private void SpawnCrateConfettiBurst(Color rarityCol)
        {
            ClearCrateConfetti();
            if (_crateConfettiRoot == null) return;

            for (int i = 0; i < 28; i++)
            {
                float ang = (i / 28f) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                float spd = Random.Range(140f, 340f);
                Color col = (i % 3 == 0) ? rarityCol : (i % 3 == 1 ? new Color(1f, 0.88f, 0.32f) : Color.white);
                GameObject p = CreateBox($"Confetti_{i}", _crateConfettiRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -72f), new Vector2(Random.Range(7f, 13f), Random.Range(5f, 9f)), col);
                p.GetComponent<Image>().raycastTarget = false;
                var rt = p.GetComponent<RectTransform>();
                rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                _crateConfetti.Add(new CrateConfettiItem
                {
                    rt = rt,
                    img = p.GetComponent<Image>(),
                    vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.78f + 90f),
                    rotSpeed = Random.Range(-480f, 480f),
                    age = 0f,
                    life = Random.Range(1.05f, 1.70f)
                });
            }
        }

        private void StepCrateConfetti(float dt)
        {
            for (int i = _crateConfetti.Count - 1; i >= 0; i--)
            {
                var c = _crateConfetti[i];
                if (c.rt == null) { _crateConfetti.RemoveAt(i); continue; }
                c.age += dt;
                if (c.age >= c.life)
                {
                    Destroy(c.rt.gameObject);
                    _crateConfetti.RemoveAt(i);
                    continue;
                }
                c.vel.y -= 380f * dt;
                c.vel *= Mathf.Clamp01(1f - 1.4f * dt);
                c.rt.anchoredPosition += c.vel * dt;
                c.rt.Rotate(0f, 0f, c.rotSpeed * dt);
                Color col = c.img.color;
                col.a = Mathf.Clamp01(1f - c.age / c.life);
                c.img.color = col;
                _crateConfetti[i] = c;
            }
        }

        private RectTransform BuildCrateReelSlot(int slotIdx, CosmeticCategory cat, int itemIdx, ShopCosmeticOption opt, float pitch)
        {
            Color rarityCol = CosmeticShopSystem.GetRarityColor(opt.price);
            Color cardBg = Color.Lerp(new Color(0.10f, 0.11f, 0.16f, 0.98f), rarityCol, 0.16f);
            GameObject card = CreateRoundedBox($"ReelSlot_{slotIdx}", _crateReelStrip, new Vector2(slotIdx * pitch, 0f), new Vector2(126f, 134f), cardBg, ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            var cardRt = card.GetComponent<RectTransform>();
            card.GetComponent<Image>().raycastTarget = false;

            // Rarity bottom accent bar + top hairline
            var bar = CreateBox("RarityBar", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(122f, 7f), rarityCol).GetComponent<Image>();
            bar.raycastTarget = false;
            var topLine = CreateBox("RarityTop", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(118f, 3f), new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.72f)).GetComponent<Image>();
            topLine.raycastTarget = false;

            // Category header tag
            string catShort = CosmeticShopSystem.GetCategoryDisplayName(cat).ToUpper();
            CreateText("SlotCat", card.transform, new Vector2(0f, 52f), new Vector2(116f, 16f), catShort, 9, FontStyle.Bold, new Color(0.70f, 0.76f, 0.86f), TextAnchor.MiddleCenter);

            // Preview visual
            if (cat == CosmeticCategory.Color)
            {
                var outImg = CreateBox("ColOut", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(48f, 48f), new Color(0.08f, 0.09f, 0.12f)).GetComponent<Image>();
                outImg.sprite = ProceduralAssetFactory.CircleSprite;
                outImg.raycastTarget = false;
                var colImg = CreateBox("ColFill", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(40f, 40f), opt.primaryColor).GetComponent<Image>();
                if (ProceduralAssetFactory.TryGetPlayerColorSkinSprite(itemIdx, out var slotSkinSp))
                {
                    colImg.sprite = slotSkinSp;
                    colImg.color = Color.white;
                }
                else
                {
                    colImg.sprite = ProceduralAssetFactory.CircleSprite;
                    colImg.color = opt.primaryColor;
                }
                colImg.raycastTarget = false;
            }
            else if (cat == CosmeticCategory.Accessory)
            {
                var accBg = CreateBox("AccBg", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(46f, 46f), new Color(0.14f, 0.16f, 0.22f)).GetComponent<Image>();
                accBg.sprite = ProceduralAssetFactory.CircleSprite;
                accBg.raycastTarget = false;
                var accImg = CreateBox("AccIco", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(48f, 48f), Color.white).GetComponent<Image>();
                accImg.sprite = ProceduralAssetFactory.GetAccessoryPreviewSprite(itemIdx);
                accImg.preserveAspect = true;
                accImg.raycastTarget = false;
            }
            else
            {
                var fxImg = CreateBox("FxIco", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(54f, 54f), Color.white).GetComponent<Image>();
                fxImg.sprite = ProceduralAssetFactory.GetCosmeticPreviewSprite(cat, itemIdx);
                fxImg.raycastTarget = false;
            }

            var nameTxt = CreateText("SlotName", card.transform, new Vector2(0f, -31f), new Vector2(114f, 22f), opt.name, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 8;
            nameTxt.resizeTextMaxSize = 11;

            CreateText("SlotVal", card.transform, new Vector2(0f, -49f), new Vector2(114f, 16f), $"{opt.price} C", 9, FontStyle.Bold, rarityCol, TextAnchor.MiddleCenter);
            return cardRt;
        }

        private void ApplyWinShowcaseVisuals(CrateRollResult res)
        {
            Color rarityCol = CosmeticShopSystem.GetRarityColor(res.itemPrice);
            string rarName = CosmeticShopSystem.GetRarityName(res.itemPrice);
            string catName = CosmeticShopSystem.GetCategoryDisplayName(res.category);

            bool isColor = res.category == CosmeticCategory.Color;
            bool isAcc = res.category == CosmeticCategory.Accessory;

            if (_crateWinIconOutline != null) _crateWinIconOutline.enabled = isColor || isAcc;
            if (_crateWinIconFill != null)
            {
                _crateWinIconFill.enabled = isColor;
                if (isColor && ProceduralAssetFactory.TryGetPlayerColorSkinSprite(res.itemIndex, out var winSkinSp))
                {
                    _crateWinIconFill.sprite = winSkinSp;
                    _crateWinIconFill.color = Color.white;
                }
                else
                {
                    _crateWinIconFill.sprite = ProceduralAssetFactory.CircleSprite;
                    _crateWinIconFill.color = res.itemColor;
                }
            }
            if (_crateWinIconSprite != null)
            {
                _crateWinIconSprite.enabled = !isColor;
                if (isAcc)
                    _crateWinIconSprite.sprite = ProceduralAssetFactory.GetAccessoryPreviewSprite(res.itemIndex);
                else if (!isColor)
                    _crateWinIconSprite.sprite = ProceduralAssetFactory.GetCosmeticPreviewSprite(res.category, res.itemIndex);
                _crateWinIconSprite.color = Color.white;
            }

            if (_crateCelebrateGlowImg != null)
                _crateCelebrateGlowImg.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.42f);
            if (_crateCelebrateShineImg != null)
                _crateCelebrateShineImg.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.24f);

            if (_crateWinStatusText != null)
            {
                _crateWinStatusText.text = res.isDuplicate
                    ? $"DUPLIKAT ({rarName}) • +{res.refundCoins} Coins"
                    : $"NEU FREIGESCHALTET [{rarName}]";
                _crateWinStatusText.color = res.isDuplicate ? new Color(1f, 0.82f, 0.28f) : new Color(0.38f, 0.96f, 0.62f);
            }
            if (_crateWinTitleText != null)
            {
                _crateWinTitleText.text = res.itemName;
                _crateWinTitleText.color = rarityCol;
            }
            if (_crateWinDetailText != null)
            {
                _crateWinDetailText.text = $"{catName}  •  Shop-Wert: {res.itemPrice} Coins";
            }
        }

        private System.Collections.IEnumerator AnimateCrateSpinCoroutine(int crateIdx, CrateRollResult res)
        {
            const int totalSlots = 44;
            const int winSlot = 36;
            const float pitch = 138f;

            var crate = CosmeticShopSystem.Crates[crateIdx];
            var pool = CosmeticShopSystem.GetCrateCandidatePool(crateIdx);
            Color winRarityCol = CosmeticShopSystem.GetRarityColor(res.itemPrice);

            _crateSkipRequested = false;
            ClearCrateConfetti();
            _crateCelebrateBox.SetActive(false);
            _crateSkipBtnObj.SetActive(true);
            _crateOkayBtnObj?.SetActive(false);
            _crateEquipCloseBtnObj.SetActive(false);
            _crateReopenBtnObj.SetActive(false);

            if (_crateModalTitleText != null)
            {
                _crateModalTitleText.text = $"{crate.name.ToUpper()} WIRD GEÖFFNET...";
                _crateModalTitleText.color = crate.accentColor;
            }
            if (_crateModalSubText != null)
                _crateModalSubText.text = "";

            // Rebuild 44 cards on the strip with the true prize anchored at winSlot
            for (int i = _crateReelStrip.childCount - 1; i >= 0; i--)
                Destroy(_crateReelStrip.GetChild(i).gameObject);

            RectTransform winCardRt = null;
            var winOpt = CosmeticShopSystem.GetOption(res.category, res.itemIndex);
            for (int i = 0; i < totalSlots; i++)
            {
                if (i == winSlot)
                {
                    winCardRt = BuildCrateReelSlot(i, res.category, res.itemIndex, winOpt, pitch);
                }
                else if (pool.Count > 0)
                {
                    var sample = pool[Random.Range(0, pool.Count)];
                    BuildCrateReelSlot(i, sample.category, sample.itemIndex, sample.option, pitch);
                }
                else
                {
                    BuildCrateReelSlot(i, res.category, res.itemIndex, winOpt, pitch);
                }
            }

            float startX = -2f * pitch;
            float nearMissOffset = Random.Range(-46f, 46f);
            float landX = -winSlot * pitch + nearMissOffset;
            float exactCenterX = -winSlot * pitch;

            _crateReelStrip.anchoredPosition = new Vector2(startX, 0f);
            _crateModalCardRt.localScale = new Vector3(0.92f, 0.92f, 1f);
            SoundLibrary.PlayUi("chest_open", 0.56f, 0.04f);

            int lastTickSlot = Mathf.RoundToInt(-startX / pitch);
            float duration = 4.45f;
            float elapsed = 0f;

            while (elapsed < duration && !_crateSkipRequested)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / duration);

                // Smooth modal pop-in during initial 0.2s
                float popT = Mathf.Clamp01(elapsed / 0.18f);
                _crateModalCardRt.localScale = Vector3.Lerp(new Vector3(0.92f, 0.92f, 1f), Vector3.one, popT);

                // Quartic/Quintic CS:GO-style ease-out deceleration
                float ease = 1f - Mathf.Pow(1f - u, 4.2f);
                float curX = Mathf.Lerp(startX, landX, ease);
                _crateReelStrip.anchoredPosition = new Vector2(curX, 0f);

                int curSlot = Mathf.RoundToInt(-curX / pitch);
                if (curSlot != lastTickSlot)
                {
                    lastTickSlot = curSlot;
                    float tickVol = Mathf.Lerp(0.28f, 0.50f, u);
                    float tickPitch = Mathf.Lerp(0.08f, 0.01f, u);
                    SoundLibrary.PlayUi("crate_tick", tickVol, tickPitch);
                    if (_crateNeedleRt != null)
                        _crateNeedleRt.localScale = new Vector3(1.45f, 1.08f, 1f);
                }

                if (_crateNeedleRt != null)
                    _crateNeedleRt.localScale = Vector3.Lerp(_crateNeedleRt.localScale, Vector3.one, dt * 16f);

                yield return null;
            }

            _crateModalCardRt.localScale = Vector3.one;
            if (_crateNeedleRt != null) _crateNeedleRt.localScale = Vector3.one;

            // Snap cleanly to dead-center on the winning slot
            if (!_crateSkipRequested)
            {
                float snapElapsed = 0f;
                const float snapDur = 0.22f;
                float fromX = _crateReelStrip.anchoredPosition.x;
                while (snapElapsed < snapDur && !_crateSkipRequested)
                {
                    snapElapsed += Time.unscaledDeltaTime;
                    float st = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(snapElapsed / snapDur));
                    _crateReelStrip.anchoredPosition = new Vector2(Mathf.Lerp(fromX, exactCenterX, st), 0f);
                    yield return null;
                }
            }
            _crateReelStrip.anchoredPosition = new Vector2(exactCenterX, 0f);

            // Celebration Reveal!
            _crateSpinInProgress = false;
            _crateSkipBtnObj.SetActive(false);
            _crateCelebrateBox.SetActive(true);
            ApplyWinShowcaseVisuals(res);

            if (res.isDuplicate)
                SoundLibrary.PlayUi("ammo_pickup", 0.72f, 0.03f);
            else if (res.itemPrice >= 3000)
                SoundLibrary.PlayUi("rank_up", 0.78f, 0.02f);
            else
                SoundLibrary.PlayUi("crate_win", 0.76f, 0.02f);

            if (_crateModalTitleText != null)
            {
                _crateModalTitleText.text = res.isDuplicate
                    ? "DUPLIKAT"
                    : (res.itemPrice >= 3000 ? "SELTENER DROP!" : "FREIGESCHALTET!");
                _crateModalTitleText.color = winRarityCol;
            }
            if (_crateModalSubText != null)
                _crateModalSubText.text = $"{res.itemName}  ({CosmeticShopSystem.GetRarityName(res.itemPrice)})";

            SpawnCrateConfettiBurst(winRarityCol);

            // Configure post-reveal buttons (Okay = schließen ohne Ausrüsten)
            _crateOkayBtnObj?.SetActive(true);
            if (_crateOkayBtnObj != null)
            {
                var okRt = _crateOkayBtnObj.GetComponent<RectTransform>();
                okRt.anchoredPosition = new Vector2(res.isDuplicate ? -140f : -236f, -188f);
                okRt.sizeDelta = new Vector2(res.isDuplicate ? 256f : 188f, 42f);
            }

            _crateEquipCloseBtnObj.SetActive(!res.isDuplicate);
            if (!res.isDuplicate)
            {
                var eqRt = _crateEquipCloseBtnObj.GetComponent<RectTransform>();
                eqRt.anchoredPosition = new Vector2(-12f, -188f);
                eqRt.sizeDelta = new Vector2(228f, 42f);
                if (_crateEquipCloseBtnText != null)
                    _crateEquipCloseBtnText.text = "Ausrüsten";
            }

            _crateReopenBtnObj.SetActive(true);
            var roRt = _crateReopenBtnObj.GetComponent<RectTransform>();
            roRt.anchoredPosition = new Vector2(res.isDuplicate ? 140f : 226f, -188f);
            roRt.sizeDelta = new Vector2(res.isDuplicate ? 256f : 224f, 42f);
            bool canReopen = CosmeticShopSystem.Data.coins >= crate.price;
            if (_crateReopenBtnText != null)
                _crateReopenBtnText.text = $"Nochmal ({crate.price} C)";
            if (_crateReopenBtnImg != null)
                _crateReopenBtnImg.color = canReopen ? new Color(0.62f, 0.36f, 0.84f) : new Color(0.24f, 0.26f, 0.30f);

            // Animate winning card pulse, rotating halo & confetti while open
            float celebTime = 0f;
            while (_crateModalOverlay != null && _crateModalOverlay.activeSelf)
            {
                float dt = Time.unscaledDeltaTime;
                celebTime += dt;

                if (winCardRt != null)
                {
                    float cardPulse = celebTime < 0.25f
                        ? Mathf.Lerp(1.0f, 1.15f, celebTime / 0.25f)
                        : 1.09f + Mathf.Sin(celebTime * 4.5f) * 0.035f;
                    winCardRt.localScale = new Vector3(cardPulse, cardPulse, 1f);
                }

                if (_crateCelebrateCardRt != null)
                {
                    float badgeScale = celebTime < 0.22f
                        ? Mathf.Lerp(0.72f, 1.06f, celebTime / 0.22f)
                        : (celebTime < 0.36f ? Mathf.Lerp(1.06f, 1.0f, (celebTime - 0.22f) / 0.14f) : 1.0f);
                    _crateCelebrateCardRt.localScale = new Vector3(badgeScale, badgeScale, 1f);
                }

                if (_crateCelebrateShineImg != null)
                    _crateCelebrateShineImg.rectTransform.Rotate(0f, 0f, -38f * dt);

                if (_crateCelebrateGlowImg != null)
                {
                    float gPulse = 0.28f + 0.16f * (0.5f + 0.5f * Mathf.Sin(celebTime * 5f));
                    _crateCelebrateGlowImg.color = new Color(winRarityCol.r, winRarityCol.g, winRarityCol.b, gPulse);
                }

                StepCrateConfetti(dt);
                yield return null;
            }

            _crateSpinInProgress = false;
            _crateSpinCoroutine = null;
        }

        private void HideCrateModal()
        {
            _crateSpinInProgress = false;
            if (_crateSpinCoroutine != null)
            {
                StopCoroutine(_crateSpinCoroutine);
                _crateSpinCoroutine = null;
            }
            ClearCrateConfetti();
            if (_crateModalOverlay != null)
                _crateModalOverlay.SetActive(false);
        }

        private void RefreshOnlinePanel()
        {
            if (_onlineStatusText == null) return;
            var net = NetworkSessionManager.Instance;
            if (net == null)
            {
                _onlineStatusText.text = "Status: Offline";
                return;
            }
            if (_onlinePublicBtnImg != null && _onlinePublicBtnText != null)
            {
                bool pub = net.IsPublicLobby;
                _onlinePublicBtnImg.color = pub ? new Color(0.20f, 0.54f, 0.78f) : new Color(0.24f, 0.26f, 0.32f);
                _onlinePublicBtnText.text = pub ? "Öffentlich" : "Privat";
            }

            MatchModeType effectiveMatch = net.Role == NetSessionRole.Client ? net.SyncedMatchMode : _selectedMatchMode;
            TeamMode effectiveMode = net.Role == NetSessionRole.Client ? net.SyncedTeamMode : _selectedTeamMode;
            if (net.Role == NetSessionRole.Client && (_selectedMatchMode != net.SyncedMatchMode || _selectedTeamMode != net.SyncedTeamMode))
            {
                _selectedMatchMode = net.SyncedMatchMode;
                _selectedTeamMode = net.SyncedTeamMode;
                SyncDerivedSelectedModeFlags();
                RefreshTeamButtons();
                RefreshLeftShopPanel();
            }
            string modeStr = GameManager.GetMatchModeDisplayName(effectiveMatch, effectiveMode);
            string membersStr = net.LobbyMembers.Count > 0 ? "\nSpieler: " + string.Join(", ", net.LobbyMembers) : "";
            _onlineStatusText.text =
                $"{net.StatusMessage}\n" +
                $"Rolle: {net.Role}  •  {modeStr}  •  {net.ConnectedPlayersCount} verb.{membersStr}";
            if (_lobbyBrowserPanel != null && _lobbyBrowserPanel.activeSelf)
                RefreshLobbyBrowserList();
        }

        private void CycleRankedCosmetic()
        {
            int cur = RankedSystem.Data.selectedCosmeticTier;
            for (int step = 1; step <= 8; step++)
            {
                int next = ((cur + 1 + step - 1) % 8) - 1; // -1..6
                if (RankedSystem.IsCosmeticUnlocked(next))
                {
                    RankedSystem.SelectCosmetic(next);
                    string pname = _nameInput != null && !string.IsNullOrWhiteSpace(_nameInput.text) ? _nameInput.text.Trim() : PlayerPrefs.GetString("CR_PlayerName", "Spieler_1");
                    NetworkSessionManager.Instance?.NotifyLocalProfileUpdated(pname);
                    RefreshRankedPanel();
                    return;
                }
            }
        }

        private void BuildLobbyBrowserPanel()
        {
            _lobbyBrowserPanel = CreateRoundedBox("LobbyBrowserPanel", _lobbyPanel.transform, Vector2.zero, new Vector2(640f, 500f), new Color(0.10f, 0.12f, 0.17f, 0.97f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f, addShadow: true);
            CreateText("BrowserTitle", _lobbyBrowserPanel.transform, new Vector2(0f, 214f), new Vector2(580f, 34f), "GLOBALER LOBBY-BROWSER", 20, FontStyle.Bold, new Color(0.42f, 0.88f, 0.98f), TextAnchor.MiddleCenter);
            _lobbyBrowserSubText = CreateText("BrowserSub", _lobbyBrowserPanel.transform, new Vector2(0f, 184f), new Vector2(580f, 22f), "Globale Relay-Lobbys & lokales Netzwerk (LAN)", 12, FontStyle.Normal, new Color(0.70f, 0.78f, 0.88f), TextAnchor.MiddleCenter);

            var rowsGo = new GameObject("LobbyRows");
            rowsGo.transform.SetParent(_lobbyBrowserPanel.transform, false);
            var rRt = rowsGo.AddComponent<RectTransform>();
            rRt.anchoredPosition = new Vector2(0f, 30f);
            rRt.sizeDelta = new Vector2(580f, 240f);
            _lobbyBrowserRowsRoot = rowsGo.transform;

            _lobbyBrowserEmptyText = CreateText("EmptyLbl", _lobbyBrowserPanel.transform, new Vector2(0f, 30f), new Vector2(540f, 64f), "Keine aktiven Lobbys gefunden.\nUnten per Join-Code beitreten oder 'Aktualisieren' drücken.", 14, FontStyle.Normal, new Color(0.70f, 0.76f, 0.84f), TextAnchor.MiddleCenter);

            _browserCodeInput = CreateInputField("BrowserCodeInput", _lobbyBrowserPanel.transform, new Vector2(-84f, -134f), new Vector2(348f, 40f), "", "Join-Code eingeben...");
            CreateButton("BrowserJoinCodeBtn", _lobbyBrowserPanel.transform, new Vector2(188f, -134f), new Vector2(166f, 40f), "Per Code Joinen", 14, new Color(0.24f, 0.56f, 0.88f), Color.white, async () =>
            {
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                PlayerPrefs.SetString("CR_PlayerName", pname);
                PlayerPrefs.Save();
                if (NetworkSessionManager.Instance != null)
                    await NetworkSessionManager.Instance.JoinClientRelayAsync(pname, _browserCodeInput.text);
                _lobbyBrowserPanel.SetActive(false);
                SwitchSideTab(2);
                RefreshOnlinePanel();
            });

            CreateButton("RefreshBrowserBtn", _lobbyBrowserPanel.transform, new Vector2(-124f, -196f), new Vector2(206f, 38f), "Aktualisieren", 14, new Color(0.22f, 0.48f, 0.36f), Color.white, () =>
            {
                RefreshLobbyBrowserList();
                _ = NetworkSessionManager.Instance?.RefreshGlobalLobbiesAsync();
            });
            CreateButton("CloseBrowserBtn", _lobbyBrowserPanel.transform, new Vector2(124f, -196f), new Vector2(206f, 38f), "Schließen", 14, new Color(0.32f, 0.36f, 0.44f), Color.white, () => _lobbyBrowserPanel.SetActive(false));
            _lobbyBrowserPanel.SetActive(false);
        }

        private void OpenLobbyBrowser()
        {
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (_itemCustomPanel != null) _itemCustomPanel.SetActive(false);
            if (_questsPanel != null) _questsPanel.SetActive(false);
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            CloseKeybindPanel();
            NetworkSessionManager.Instance?.StartLanListener();
            _lobbyBrowserPanel.transform.SetAsLastSibling();
            _lobbyBrowserPanel.SetActive(true);
            RefreshLobbyBrowserList();
            _ = NetworkSessionManager.Instance?.RefreshGlobalLobbiesAsync();
        }

        private void BuildItemCustomizationPanel()
        {
            _itemCustomPanel = CreateRoundedBox("ItemCustomPanel", _lobbyPanel.transform, Vector2.zero, new Vector2(960f, 624f), new Color(0.08f, 0.09f, 0.12f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            DecorateMineshaftBox(_itemCustomPanel.transform, new Vector2(960f, 624f), includeLanterns: false);

            CreateText("ItemCustomTitle", _itemCustomPanel.transform, new Vector2(0f, 282f), new Vector2(880f, 34f), "ITEM-SETUP", 21, FontStyle.Bold, new Color(0.96f, 0.80f, 0.34f), TextAnchor.MiddleCenter);
            _itemCustomSummaryText = CreateText("ItemCustomSummary", _itemCustomPanel.transform, new Vector2(0f, 255f), new Vector2(880f, 22f), "", 13, FontStyle.Bold, new Color(0.76f, 0.88f, 0.96f), TextAnchor.MiddleCenter);
            _itemCustomWarnText = CreateText("ItemCustomWarn", _itemCustomPanel.transform, new Vector2(0f, -256f), new Vector2(880f, 20f), "", 12, FontStyle.Bold, new Color(1f, 0.56f, 0.32f), TextAnchor.MiddleCenter);

            // Global Rarity Section
            CreateText("RaritySecLbl", _itemCustomPanel.transform, new Vector2(-190f, 224f), new Vector2(520f, 22f), "SELTENHEITEN:", 12, FontStyle.Bold, new Color(0.84f, 0.88f, 0.94f), TextAnchor.MiddleLeft);
            CreateButton("AllRaritiesOnBtn", _itemCustomPanel.transform, new Vector2(344f, 224f), new Vector2(188f, 24f), "Alle Seltenheiten AN", 11, new Color(0.20f, 0.48f, 0.38f), Color.white, () =>
            {
                ItemCustomizationSystem.EnableAllRarities();
                if (_itemCustomWarnText != null) _itemCustomWarnText.text = "";
                RefreshItemCustomizationVisuals();
            });

            string[] rarityTags = { "Grau", "Blau", "Grün", "Gelb", "Rot", "Lila", "S/W", "Relikt" };
            for (int i = 0; i < 8; i++)
            {
                int rarIdx = i;
                ItemRarity rar = (ItemRarity)rarIdx;
                Color rCol = RarityUtility.GetColor(rar);
                float bx = (i - 3.5f) * 110f;
                var rBtn = CreateButton($"RarityToggle_{i}", _itemCustomPanel.transform, new Vector2(bx, 182f), new Vector2(104f, 48f), "", 11, new Color(0.14f, 0.16f, 0.21f), Color.white, () =>
                {
                    bool ok = ItemCustomizationSystem.ToggleRarity((ItemRarity)rarIdx);
                    if (_itemCustomWarnText != null)
                        _itemCustomWarnText.text = ok ? "" : "Mindestens 1 Seltenheit muss aktiv bleiben!";
                    RefreshItemCustomizationVisuals();
                });
                _rarityToggleBg[i] = rBtn.GetComponent<Image>();

                var dot = CreateBox($"Swatch_{i}", rBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-39f, 10f), new Vector2(10f, 10f), rCol).GetComponent<Image>();
                dot.sprite = ProceduralAssetFactory.CircleSprite;
                dot.raycastTarget = false;

                var rNameTxt = CreateText($"Name_{i}", rBtn.transform, new Vector2(8f, 10f), new Vector2(78f, 18f), RarityUtility.GetGermanName(rar), 10, FontStyle.Bold, rCol, TextAnchor.MiddleLeft);
                rNameTxt.resizeTextForBestFit = true;
                rNameTxt.resizeTextMinSize = 8;
                rNameTxt.resizeTextMaxSize = 11;

                var rSubTxt = CreateText($"Sub_{i}", rBtn.transform, new Vector2(-17f, -10f), new Vector2(62f, 16f), $"{rarityTags[i]} ({RarityUtility.GetDamageMultiplier(rar):0.##}x)", 9, FontStyle.Normal, new Color(0.74f, 0.78f, 0.84f), TextAnchor.MiddleLeft);
                rSubTxt.resizeTextForBestFit = true;
                rSubTxt.resizeTextMinSize = 7;
                rSubTxt.resizeTextMaxSize = 9;

                var stGo = CreateRoundedBox($"Stat_{i}", rBtn.transform, new Vector2(31f, -10f), new Vector2(32f, 16f), new Color(0.18f, 0.54f, 0.36f), ProceduralAssetFactory.UiRoundedPillSprite);
                _rarityToggleStatusBg[i] = stGo.GetComponent<Image>();
                _rarityToggleStatusBg[i].raycastTarget = false;
                _rarityToggleStatusTxt[i] = CreateText($"StatTxt_{i}", stGo.transform, Vector2.zero, new Vector2(32f, 16f), "AN", 10, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            }

            // Weapon Section Header & Bulk Buttons
            CreateText("WeaponSecLbl", _itemCustomPanel.transform, new Vector2(-220f, 132f), new Vector2(460f, 22f), "WAFFEN:", 12, FontStyle.Bold, new Color(0.84f, 0.88f, 0.94f), TextAnchor.MiddleLeft);
            CreateButton("AllWeaponsOnBtn", _itemCustomPanel.transform, new Vector2(124f, 132f), new Vector2(128f, 25f), "Alle Waffen AN", 11, new Color(0.20f, 0.52f, 0.36f), Color.white, () =>
            {
                ItemCustomizationSystem.SetAllWeaponsEnabled(WeaponDatabase.Instance.weapons, true);
                if (_itemCustomWarnText != null) _itemCustomWarnText.text = "";
                RefreshItemCustomizationVisuals();
            });
            CreateButton("AllWeaponsOffBtn", _itemCustomPanel.transform, new Vector2(260f, 132f), new Vector2(128f, 25f), "Alle Waffen AUS", 11, new Color(0.56f, 0.22f, 0.24f), Color.white, () =>
            {
                ItemCustomizationSystem.SetAllWeaponsEnabled(WeaponDatabase.Instance.weapons, false);
                if (_itemCustomWarnText != null) _itemCustomWarnText.text = "Alle Waffen deaktiviert (nur Heil-Items & Munition).";
                RefreshItemCustomizationVisuals();
            });
            CreateButton("ResetItemCustomBtn", _itemCustomPanel.transform, new Vector2(384f, 132f), new Vector2(106f, 25f), "Reset", 11, new Color(0.24f, 0.36f, 0.56f), Color.white, () =>
            {
                ItemCustomizationSystem.ResetAll(WeaponDatabase.Instance.weapons);
                if (_itemCustomWarnText != null) _itemCustomWarnText.text = "";
                RefreshItemCustomizationVisuals();
            });

            // Category Filter Tabs
            string[] catTabs = { "Alle", "Pistolen", "SMG / AR", "MG / Mini", "Präzision", "Schrot", "Spezial", "Granaten/Nah" };
            for (int c = 0; c < catTabs.Length; c++)
            {
                int catIdx = c;
                float cx = (c - 3.5f) * 111.5f;
                var cBtn = CreateButton($"ItemCat_{c}", _itemCustomPanel.transform, new Vector2(cx, 98f), new Vector2(105f, 26f), catTabs[c], 11, new Color(0.18f, 0.21f, 0.27f), Color.white, () =>
                {
                    _itemCustomCatFilter = catIdx;
                    RebuildItemCustomWeaponGrid();
                    RefreshItemCustomizationVisuals();
                });
                _itemCatTabImgs[c] = cBtn.GetComponent<Image>();
            }

            // Scrollable Weapon Viewport
            GameObject scrollBg = CreateRoundedBox("WeaponScrollView", _itemCustomPanel.transform, new Vector2(-8f, -84f), new Vector2(880f, 326f), new Color(0.05f, 0.06f, 0.09f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            scrollBg.AddComponent<RectMask2D>();
            _itemCustomScrollRect = scrollBg.AddComponent<ScrollRect>();
            _itemCustomScrollRect.horizontal = false;
            _itemCustomScrollRect.vertical = true;
            _itemCustomScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _itemCustomScrollRect.scrollSensitivity = 36f;

            GameObject contentGo = new GameObject("WeaponsContent");
            contentGo.transform.SetParent(scrollBg.transform, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.5f, 1f);
            contentRt.anchorMax = new Vector2(0.5f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(864f, 400f);
            _itemCustomWeaponsContent = contentGo.transform;
            _itemCustomScrollRect.content = contentRt;
            _itemCustomScrollRect.viewport = scrollBg.GetComponent<RectTransform>();

            // Vertical Scrollbar alongside viewport
            GameObject sbGo = CreateRoundedBox("WeaponScrollbar", _itemCustomPanel.transform, new Vector2(442f, -84f), new Vector2(12f, 326f), new Color(0.12f, 0.14f, 0.18f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            GameObject sbHandle = CreateRoundedBox("Handle", sbGo.transform, Vector2.zero, Vector2.zero, new Color(0.42f, 0.56f, 0.78f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            var sbHandleRt = sbHandle.GetComponent<RectTransform>();
            sbHandleRt.anchorMin = Vector2.zero;
            sbHandleRt.anchorMax = Vector2.one;
            sbHandleRt.offsetMin = Vector2.zero;
            sbHandleRt.offsetMax = Vector2.zero;
            var scrollbar = sbGo.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.targetGraphic = sbHandle.GetComponent<Image>();
            scrollbar.handleRect = sbHandleRt;
            _itemCustomScrollRect.verticalScrollbar = scrollbar;
            _itemCustomScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            CreateButton("CloseItemCustomBtn", _itemCustomPanel.transform, new Vector2(0f, -284f), new Vector2(240f, 38f), "Speichern & Schließen", 15, new Color(0.24f, 0.44f, 0.68f), Color.white, () => _itemCustomPanel.SetActive(false));
            _itemCustomPanel.SetActive(false);
        }

        private void OpenItemCustomizationPanel()
        {
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.SetActive(false);
            if (_questsPanel != null) _questsPanel.SetActive(false);
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            CloseKeybindPanel();
            if (_itemCustomWarnText != null) _itemCustomWarnText.text = "";
            RebuildItemCustomWeaponGrid();
            RefreshItemCustomizationVisuals();
            if (_itemCustomPanel != null)
            {
                _itemCustomPanel.transform.SetAsLastSibling();
                _itemCustomPanel.SetActive(true);
            }
        }

        private void BuildQuestsPanel()
        {
            _questsPanel = CreateRoundedBox("QuestsPanel", _lobbyPanel.transform, Vector2.zero, new Vector2(860f, 610f), new Color(0.08f, 0.09f, 0.13f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            DecorateMineshaftBox(_questsPanel.transform, new Vector2(860f, 610f), includeLanterns: false);

            CreateText("QuestsTitle", _questsPanel.transform, new Vector2(0f, 274f), new Vector2(780f, 34f), "SPIELERLEVEL & QUESTS", 22, FontStyle.Bold, new Color(0.98f, 0.82f, 0.34f), TextAnchor.MiddleCenter);

            // Top Level Summary Card
            GameObject lvlBox = CreateRoundedBox("QuestsLevelBox", _questsPanel.transform, new Vector2(0f, 224f), new Vector2(800f, 54f), new Color(0.05f, 0.07f, 0.10f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f);
            _questsLevelHeaderText = CreateText("QuestsLvlHdr", lvlBox.transform, new Vector2(-286f, 0f), new Vector2(190f, 32f), "LEVEL 1", 20, FontStyle.Bold, new Color(0.42f, 0.90f, 1f), TextAnchor.MiddleLeft);
            _questsLevelSubText = CreateText("QuestsLvlSub", lvlBox.transform, new Vector2(96f, 11f), new Vector2(560f, 18f), "0 / 100 XP   •   Nächstes Level: +35 Coins", 12, FontStyle.Bold, new Color(0.90f, 0.94f, 0.98f), TextAnchor.MiddleLeft);
            GameObject lvlBarBg = CreateRoundedBox("QuestsLvlBarBg", lvlBox.transform, new Vector2(96f, -10f), new Vector2(560f, 12f), new Color(0.02f, 0.03f, 0.06f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            lvlBarBg.AddComponent<Mask>().showMaskGraphic = true;
            _questsLevelXpFill = CreateFillBar(lvlBarBg.transform, new Color(0.30f, 0.84f, 0.96f));

            // Left Column: 3 Weekly Quests (large XP)
            CreateText("WeeklySecHdr", _questsPanel.transform, new Vector2(-276f, 174f), new Vector2(246f, 22f), "WÖCHENTLICHE QUESTS (3)", 13, FontStyle.Bold, new Color(1f, 0.80f, 0.30f), TextAnchor.MiddleLeft);
            _questsWeeklyTimerText = CreateText("WeeklyTimer", _questsPanel.transform, new Vector2(-84f, 174f), new Vector2(138f, 20f), "Reset: 0d 00h", 11, FontStyle.Bold, new Color(0.68f, 0.78f, 0.88f), TextAnchor.MiddleRight);

            for (int i = 0; i < ProgressionQuestSystem.WeeklyQuestCount; i++)
            {
                float cy = 102f - i * 108f;
                _weeklyQuestCards[i] = CreateQuestCard(_questsPanel.transform, $"WeeklyQuest_{i}", new Vector2(-204f, cy), new Vector2(390f, 98f), isWeekly: true);
            }

            GameObject tipBox = CreateRoundedBox("QuestsTipBox", _questsPanel.transform, new Vector2(-204f, -206f), new Vector2(390f, 50f), new Color(0.05f, 0.07f, 0.11f, 0.88f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.08f);
            CreateText("QuestsTipTxt", tipBox.transform, Vector2.zero, new Vector2(368f, 44f), "XP gibt es für alle Match-Aktionen (wie Coins) sowie über\nWöchentliche & Tägliche Quests. Jedes Level-Up gibt Coins!", 11, FontStyle.Normal, new Color(0.76f, 0.84f, 0.92f), TextAnchor.MiddleCenter);

            // Right Column: 5 Daily Quests
            CreateText("DailySecHdr", _questsPanel.transform, new Vector2(132f, 174f), new Vector2(246f, 22f), "TÄGLICHE QUESTS (5)", 13, FontStyle.Bold, new Color(0.46f, 0.92f, 0.98f), TextAnchor.MiddleLeft);
            _questsDailyTimerText = CreateText("DailyTimer", _questsPanel.transform, new Vector2(324f, 174f), new Vector2(138f, 20f), "Reset: 0h 00m", 11, FontStyle.Bold, new Color(0.68f, 0.78f, 0.88f), TextAnchor.MiddleRight);

            for (int i = 0; i < ProgressionQuestSystem.DailyQuestCount; i++)
            {
                float cy = 115f - i * 80f;
                _dailyQuestCards[i] = CreateQuestCard(_questsPanel.transform, $"DailyQuest_{i}", new Vector2(204f, cy), new Vector2(390f, 72f), isWeekly: false);
            }

            CreateButton("CloseQuestsBtn", _questsPanel.transform, new Vector2(0f, -274f), new Vector2(220f, 38f), "Schließen", 15, new Color(0.28f, 0.34f, 0.42f), Color.white, () => _questsPanel.SetActive(false));
            _questsPanel.SetActive(false);
        }

        private QuestCardUi CreateQuestCard(Transform parent, string name, Vector2 pos, Vector2 size, bool isWeekly)
        {
            Color baseBg = isWeekly ? new Color(0.12f, 0.11f, 0.16f, 0.95f) : new Color(0.09f, 0.11f, 0.15f, 0.95f);
            GameObject box = CreateRoundedBox(name, parent, pos, size, baseBg, ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: isWeekly ? 0.18f : 0.12f);
            var outline = box.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, isWeekly ? 0.18f : 0.12f);
            outline.effectDistance = new Vector2(1.2f, 1.2f);

            float halfH = size.y * 0.5f;
            float titleY = halfH - 17f;
            float descY = isWeekly ? 4f : -1f;
            float barY = -halfH + 14f;

            Text titleTxt = CreateText("Title", box.transform, new Vector2(-48f, titleY), new Vector2(268f, 20f), "Quest", isWeekly ? 14 : 12, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            titleTxt.resizeTextForBestFit = true;
            titleTxt.resizeTextMinSize = 9;
            titleTxt.resizeTextMaxSize = isWeekly ? 14 : 12;

            Color pillCol = isWeekly ? new Color(0.76f, 0.52f, 0.14f, 0.95f) : new Color(0.18f, 0.46f, 0.68f, 0.95f);
            GameObject rewPill = CreateRoundedBox("RewardPill", box.transform, new Vector2(138f, titleY), new Vector2(90f, 20f), pillCol, ProceduralAssetFactory.UiRoundedPillSprite);
            Text rewTxt = CreateText("RewardTxt", rewPill.transform, Vector2.zero, new Vector2(86f, 18f), "+100 XP", 10, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            Text descTxt = CreateText("Desc", box.transform, new Vector2(0f, descY), new Vector2(364f, isWeekly ? 34f : 18f), "", isWeekly ? 12 : 10, FontStyle.Normal, new Color(0.78f, 0.84f, 0.90f), TextAnchor.MiddleLeft);
            descTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            descTxt.resizeTextForBestFit = true;
            descTxt.resizeTextMinSize = 8;
            descTxt.resizeTextMaxSize = isWeekly ? 12 : 10;

            GameObject pBg = CreateRoundedBox("ProgBg", box.transform, new Vector2(-42f, barY), new Vector2(278f, isWeekly ? 11f : 9f), new Color(0.03f, 0.04f, 0.07f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            pBg.AddComponent<Mask>().showMaskGraphic = true;
            Image pFill = CreateFillBar(pBg.transform, isWeekly ? new Color(0.96f, 0.74f, 0.22f) : new Color(0.32f, 0.86f, 0.96f));
            Text pTxt = CreateText("ProgTxt", box.transform, new Vector2(142f, barY), new Vector2(78f, 18f), "0 / 1", 10, FontStyle.Bold, new Color(0.88f, 0.92f, 0.96f), TextAnchor.MiddleRight);

            return new QuestCardUi
            {
                bg = box.GetComponent<Image>(),
                outline = outline,
                titleTxt = titleTxt,
                descTxt = descTxt,
                rewardTxt = rewTxt,
                rewardBg = rewPill.GetComponent<Image>(),
                progressFill = pFill,
                progressTxt = pTxt
            };
        }

        private void OpenQuestsPanel()
        {
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.SetActive(false);
            if (_itemCustomPanel != null) _itemCustomPanel.SetActive(false);
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            CloseKeybindPanel();
            RefreshQuestsPanel();
            if (_questsPanel != null)
            {
                _questsPanel.transform.SetAsLastSibling();
                _questsPanel.SetActive(true);
            }
        }

        private void BuildMainOptionsPanel()
        {
            _mainOptionsPanel = CreateRoundedBox("MainOptionsPanel", _lobbyPanel.transform, Vector2.zero, new Vector2(440f, 482f), new Color(0.08f, 0.09f, 0.13f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.18f, addShadow: true);
            DecorateMineshaftBox(_mainOptionsPanel.transform, new Vector2(440f, 482f), includeLanterns: false);
            CreateText("MainOptTitle", _mainOptionsPanel.transform, new Vector2(0f, 206f), new Vector2(390f, 34f), "OPTIONEN", 22, FontStyle.Bold, new Color(0.44f, 0.88f, 1f), TextAnchor.MiddleCenter);

            float savedVol = PlayerPrefs.GetFloat("CR_Volume", 1f);
            _mainOptVolLbl = CreateText("MainVolLbl", _mainOptionsPanel.transform, new Vector2(0f, 154f), new Vector2(340f, 24f), $"Lautstärke: {Mathf.RoundToInt(savedVol * 100f)}%", 14, FontStyle.Bold, new Color(0.88f, 0.92f, 0.96f), TextAnchor.MiddleCenter);
            CreateButton("MainVolDown", _mainOptionsPanel.transform, new Vector2(-102f, 120f), new Vector2(96f, 32f), "- 15%", 13, new Color(0.22f, 0.26f, 0.34f), Color.white, () =>
            {
                float v = Mathf.Clamp01(AudioListener.volume - 0.15f);
                AudioListener.volume = v;
                PlayerPrefs.SetFloat("CR_Volume", v);
                PlayerPrefs.Save();
                RefreshOptionsValueLabels();
            });
            CreateButton("MainVolUp", _mainOptionsPanel.transform, new Vector2(102f, 120f), new Vector2(96f, 32f), "+ 15%", 13, new Color(0.22f, 0.26f, 0.34f), Color.white, () =>
            {
                float v = Mathf.Clamp01(AudioListener.volume + 0.15f);
                AudioListener.volume = v;
                PlayerPrefs.SetFloat("CR_Volume", v);
                PlayerPrefs.Save();
                RefreshOptionsValueLabels();
            });

            GameObject sensBox = CreateRoundedBox("MainSensBox", _mainOptionsPanel.transform, new Vector2(0f, 48f), new Vector2(364f, 78f), new Color(0.05f, 0.07f, 0.11f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            float savedSens = InputAdapter.ControllerSensitivity;
            _mainOptCtrlSensLbl = CreateText("MainSensLbl", sensBox.transform, new Vector2(0f, 20f), new Vector2(330f, 22f), $"Controller-Sens: {Mathf.RoundToInt(savedSens * 100f)}%", 13, FontStyle.Bold, new Color(0.46f, 0.90f, 1f), TextAnchor.MiddleCenter);
            CreateButton("MainSensDown", sensBox.transform, new Vector2(-138f, -12f), new Vector2(46f, 24f), "-10%", 11, new Color(0.22f, 0.26f, 0.34f), Color.white, () => StepControllerSens(-0.10f));
            _mainOptCtrlSensSlider = CreateUiSlider("MainSensSlider", sensBox.transform, new Vector2(0f, -12f), new Vector2(210f, 20f), InputAdapter.MinControllerSensitivity, InputAdapter.MaxControllerSensitivity, savedSens, val =>
            {
                if (_syncingMainOptSlider) return;
                InputAdapter.SetControllerSensitivity(val);
                RefreshOptionsValueLabels();
            });
            CreateButton("MainSensUp", sensBox.transform, new Vector2(138f, -12f), new Vector2(46f, 24f), "+10%", 11, new Color(0.22f, 0.26f, 0.34f), Color.white, () => StepControllerSens(0.10f));

            var fpsBtn = CreateButton("MainFpsToggle", _mainOptionsPanel.transform, new Vector2(0f, -20f), new Vector2(304f, 34f), _showFps ? "FPS-Anzeige: AN" : "FPS-Anzeige: AUS", 13, new Color(0.20f, 0.24f, 0.32f), Color.white, () =>
            {
                _showFps = !_showFps;
                PlayerPrefs.SetInt("CR_ShowFps", _showFps ? 1 : 0);
                PlayerPrefs.Save();
                if (_fpsText != null) _fpsText.transform.parent.gameObject.SetActive(_showFps);
                RefreshOptionsValueLabels();
            });
            _mainOptFpsLbl = fpsBtn.GetComponentInChildren<Text>();

            var langBtn = CreateButton("MainLangToggle", _mainOptionsPanel.transform, new Vector2(0f, -64f), new Vector2(304f, 34f), Loc.GetLanguageButtonLabel(), 13, new Color(0.20f, 0.32f, 0.44f), Color.white, () =>
            {
                Loc.CycleLanguage();
                RefreshOptionsValueLabels();
            });
            _mainOptLangLbl = langBtn.GetComponentInChildren<Text>();

            CreateButton("MainKeybindsBtn", _mainOptionsPanel.transform, new Vector2(0f, -118f), new Vector2(304f, 42f), "Tastenbelegung (Tastatur & Controller)", 13, new Color(0.22f, 0.48f, 0.78f), Color.white, () =>
            {
                OpenKeybindPanel(InputAdapter.IsUsingController);
            });

            CreateButton("CloseMainOptionsBtn", _mainOptionsPanel.transform, new Vector2(0f, -186f), new Vector2(210f, 40f), "Schließen", 15, new Color(0.30f, 0.34f, 0.42f), Color.white, () => _mainOptionsPanel.SetActive(false));
            _mainOptionsPanel.SetActive(false);
        }

        private void OpenMainOptionsPanel()
        {
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.SetActive(false);
            if (_itemCustomPanel != null) _itemCustomPanel.SetActive(false);
            if (_questsPanel != null) _questsPanel.SetActive(false);
            CloseCoinStorePanel();
            CloseKeybindPanel();
            RefreshOptionsValueLabels();
            if (_mainOptionsPanel != null)
            {
                _mainOptionsPanel.transform.SetAsLastSibling();
                _mainOptionsPanel.SetActive(true);
            }
        }

        private void RefreshOptionsValueLabels()
        {
            int volPct = Mathf.RoundToInt(AudioListener.volume * 100f);
            if (_mainOptVolLbl != null) _mainOptVolLbl.text = $"Lautstärke: {volPct}%";
            if (_pauseVolLbl != null) _pauseVolLbl.text = $"Lautstärke: {volPct}%";
            if (_mainOptFpsLbl != null) _mainOptFpsLbl.text = _showFps ? "FPS-Anzeige: AN" : "FPS-Anzeige: AUS";
            if (_mainOptLangLbl != null) _mainOptLangLbl.text = Loc.GetLanguageButtonLabel();

            float s = InputAdapter.ControllerSensitivity;
            if (_mainOptCtrlSensLbl != null)
                _mainOptCtrlSensLbl.text = $"Controller-Sens: {Mathf.RoundToInt(s * 100f)}%";
            if (_mainOptCtrlSensSlider != null)
            {
                _syncingMainOptSlider = true;
                _mainOptCtrlSensSlider.SetValueWithoutNotify(s);
                _syncingMainOptSlider = false;
            }
        }

        // =====================================================================
        // REAL-MONEY COIN STORE MODAL (MOBILE IAP + TEBEX DESKTOP / WEBGL)
        // =====================================================================
        private void BuildCoinStorePanel()
        {
            _coinStorePanel = CreatePanel("CoinStoreOverlay", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.05f, 0.78f));
            GameObject card = CreateRoundedBox("CoinStoreCard", _coinStorePanel.transform, Vector2.zero, new Vector2(780f, 552f), new Color(0.08f, 0.09f, 0.13f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.22f, addShadow: true);
            DecorateMineshaftBox(card.transform, new Vector2(780f, 552f), includeLanterns: false);

            CreateText("CoinStoreTitle", card.transform, new Vector2(-120f, 236f), new Vector2(420f, 34f), "COIN-SHOP", 24, FontStyle.Bold, new Color(1f, 0.84f, 0.28f), TextAnchor.MiddleLeft);
            GameObject balPill = CreateRoundedBox("CoinStoreBalPill", card.transform, new Vector2(236f, 236f), new Vector2(230f, 32f), new Color(0.96f, 0.72f, 0.16f, 0.20f), ProceduralAssetFactory.UiRoundedPillSprite);
            _coinStoreCoinsText = CreateText("CoinStoreBalTxt", balPill.transform, Vector2.zero, new Vector2(216f, 28f), "COINS: 0", 15, FontStyle.Bold, new Color(1f, 0.88f, 0.34f), TextAnchor.MiddleCenter);

            _coinStoreProviderText = CreateText("CoinStoreProvider", card.transform, new Vector2(0f, 200f), new Vector2(720f, 22f), "", 11, FontStyle.Bold, new Color(0.56f, 0.86f, 0.98f), TextAnchor.MiddleCenter);

            var packs = CoinStoreIAPManager.Packs;
            _coinStoreTitleTexts = new Text[packs.Length];
            _coinStoreBonusTexts = new Text[packs.Length];
            _coinStorePriceTexts = new Text[packs.Length];
            _coinStoreBadgeTexts = new Text[packs.Length];
            _coinStoreBadgeObjs = new GameObject[packs.Length];

            for (int i = 0; i < packs.Length; i++)
            {
                int idx = i;
                var p = packs[i];
                int col = i % 3;
                int row = i / 3;
                float cx = (col - 1) * 238f;
                float cy = row == 0 ? 96f : -66f;

                Color tileBg = Color.Lerp(new Color(0.10f, 0.12f, 0.17f, 0.96f), p.accentColor, 0.12f);
                GameObject tile = CreateRoundedBox($"CoinPackTile_{i}", card.transform, new Vector2(cx, cy), new Vector2(222f, 146f), tileBg, ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.20f);
                var topAccent = CreateBox("PackTopBar", tile.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(204f, 4f), p.accentColor).GetComponent<Image>();
                topAccent.raycastTarget = false;

                GameObject badgeObj = CreateRoundedBox("PackBadge", tile.transform, new Vector2(0f, 64f), new Vector2(116f, 20f), p.accentColor, ProceduralAssetFactory.UiRoundedPillSprite);
                badgeObj.GetComponent<Image>().raycastTarget = false;
                _coinStoreBadgeObjs[i] = badgeObj;
                _coinStoreBadgeTexts[i] = CreateText("PackBadgeTxt", badgeObj.transform, Vector2.zero, new Vector2(110f, 18f), "", 9, FontStyle.Bold, new Color(0.06f, 0.07f, 0.10f), TextAnchor.MiddleCenter);

                _coinStoreTitleTexts[i] = CreateText("PackTitle", tile.transform, new Vector2(0f, 40f), new Vector2(204f, 22f), p.titleDe, 13, FontStyle.Bold, new Color(0.90f, 0.94f, 0.98f), TextAnchor.MiddleCenter);
                CreateText("PackCoins", tile.transform, new Vector2(0f, 10f), new Vector2(204f, 34f), $"{p.coins:N0} COINS", 20, FontStyle.Bold, new Color(1f, 0.86f, 0.28f), TextAnchor.MiddleCenter);
                _coinStoreBonusTexts[i] = CreateText("PackBonus", tile.transform, new Vector2(0f, -16f), new Vector2(204f, 18f), p.bonusDe, 11, FontStyle.Bold, p.accentColor, TextAnchor.MiddleCenter);

                var buyBtn = CreateButton($"CoinPackBuyBtn_{i}", tile.transform, new Vector2(0f, -48f), new Vector2(184f, 34f), p.fallbackPriceEur, 14, new Color(0.18f, 0.62f, 0.40f), Color.white, () =>
                {
                    CoinStoreIAPManager.EnsureInstance().BuyPack(idx);
                    RefreshCoinStorePanel();
                    RefreshLeftShopPanel();
                }, playClickSfx: false);
                _coinStorePriceTexts[i] = buyBtn.GetComponentInChildren<Text>();
            }

            GameObject statBg = CreateRoundedBox("CoinStoreStatBg", card.transform, new Vector2(0f, -172f), new Vector2(704f, 34f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            _coinStoreStatusText = CreateText("CoinStoreStatTxt", statBg.transform, Vector2.zero, new Vector2(686f, 28f), "", 12, FontStyle.Bold, new Color(0.76f, 0.88f, 0.96f), TextAnchor.MiddleCenter);

            var restoreBtn = CreateButton("CoinStoreRestoreBtn", card.transform, new Vector2(-150f, -226f), new Vector2(256f, 42f), "Zahlung prüfen / Restore", 13, new Color(0.22f, 0.34f, 0.50f), Color.white, () =>
            {
                CoinStoreIAPManager.EnsureInstance().RestorePurchases();
                RefreshCoinStorePanel();
            });
            _coinStoreRestoreBtnText = restoreBtn.GetComponentInChildren<Text>();
            CreateButton("CloseCoinStoreBtn", card.transform, new Vector2(150f, -226f), new Vector2(236f, 42f), "Schließen", 14, new Color(0.30f, 0.34f, 0.42f), Color.white, CloseCoinStorePanel);

            // Optional Tebex SDK In-Game QR Checkout Overlay
            _coinStoreQrBox = CreateRoundedBox("CoinStoreQrOverlay", card.transform, Vector2.zero, new Vector2(360f, 354f), new Color(0.06f, 0.08f, 0.12f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.34f, addShadow: true);
            CreateText("CoinStoreQrTitle", _coinStoreQrBox.transform, new Vector2(0f, 144f), new Vector2(320f, 28f), "TEBEX QR-CHECKOUT", 16, FontStyle.Bold, new Color(1f, 0.84f, 0.28f), TextAnchor.MiddleCenter);
            GameObject qrFrame = CreateRoundedBox("CoinStoreQrFrame", _coinStoreQrBox.transform, new Vector2(0f, 26f), new Vector2(188f, 188f), Color.white, ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            GameObject qrRawObj = new GameObject("CoinStoreQrRaw");
            qrRawObj.transform.SetParent(qrFrame.transform, false);
            var qrRt = qrRawObj.AddComponent<RectTransform>();
            qrRt.anchorMin = new Vector2(0.5f, 0.5f);
            qrRt.anchorMax = new Vector2(0.5f, 0.5f);
            qrRt.pivot = new Vector2(0.5f, 0.5f);
            qrRt.anchoredPosition = Vector2.zero;
            qrRt.sizeDelta = new Vector2(170f, 170f);
            _coinStoreQrImg = qrRawObj.AddComponent<RawImage>();
            _coinStoreQrImg.raycastTarget = false;
            _coinStoreQrInfoText = CreateText("CoinStoreQrInfo", _coinStoreQrBox.transform, new Vector2(0f, -84f), new Vector2(320f, 34f), "QR-Code mit Handy scannen oder im Browser zahlen", 11, FontStyle.Bold, new Color(0.84f, 0.92f, 0.98f), TextAnchor.MiddleCenter);

            CreateButton("CoinStoreQrBrowserBtn", _coinStoreQrBox.transform, new Vector2(-78f, -132f), new Vector2(146f, 34f), "Im Browser öffnen", 11, new Color(0.18f, 0.56f, 0.38f), Color.white, () =>
            {
                var iap = CoinStoreIAPManager.EnsureInstance();
                if (CoinStoreIAPManager.IsValidHttpUrl(iap.ActiveCheckoutUrl))
                    Application.OpenURL(iap.ActiveCheckoutUrl);
            });
            CreateButton("CoinStoreQrCloseBtn", _coinStoreQrBox.transform, new Vector2(78f, -132f), new Vector2(146f, 34f), "QR schließen", 11, new Color(0.32f, 0.36f, 0.44f), Color.white, () =>
            {
                CoinStoreIAPManager.EnsureInstance().ClearActiveCheckoutQr();
            });
            _coinStoreQrBox.SetActive(false);

            _coinStorePanel.SetActive(false);
        }

        private void OpenCoinStorePanel()
        {
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.SetActive(false);
            if (_itemCustomPanel != null) _itemCustomPanel.SetActive(false);
            if (_questsPanel != null) _questsPanel.SetActive(false);
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            CloseKeybindPanel();
            var iap = CoinStoreIAPManager.EnsureInstance();
            if (!iap.IsStoreInitialized) iap.InitializeStore();
            RefreshCoinStorePanel();
            if (_coinStorePanel != null)
            {
                _coinStorePanel.transform.SetAsLastSibling();
                _coinStorePanel.SetActive(true);
            }
        }

        private void CloseCoinStorePanel()
        {
            if (CoinStoreIAPManager.Instance != null)
                CoinStoreIAPManager.Instance.ClearActiveCheckoutQr();
            if (_coinStoreQrBox != null)
                _coinStoreQrBox.SetActive(false);
            if (_coinStorePanel != null && _coinStorePanel.activeSelf)
                _coinStorePanel.SetActive(false);
        }

        private void RefreshCoinStorePanel()
        {
            if (_coinStorePanel == null) return;
            var iap = CoinStoreIAPManager.EnsureInstance();
            if (_coinStoreCoinsText != null)
                _coinStoreCoinsText.text = $"COINS: {CosmeticShopSystem.Data.coins:N0}";
            if (_coinStoreProviderText != null)
                _coinStoreProviderText.text = iap.GetProviderBannerText();
            if (_coinStoreRestoreBtnText != null)
            {
                _coinStoreRestoreBtnText.text = iap.UseNativeStoreIap
                    ? Loc.T("Käufe wiederherstellen", "Restore Purchases")
                    : Loc.T("Zahlung prüfen / Restore", "Verify Payment / Restore");
            }
            if (_coinStoreStatusText != null)
            {
                _coinStoreStatusText.text = string.IsNullOrEmpty(iap.LastStatusMessage)
                    ? Loc.T("Wähle ein Coin-Paket – sofortige Gutschrift nach Zahlung.", "Pick a Coin Pack — instant credit upon payment.")
                    : iap.LastStatusMessage;
                _coinStoreStatusText.color = iap.LastStatusIsError ? new Color(1f, 0.44f, 0.38f) : new Color(0.46f, 0.94f, 0.68f);
            }

            var packs = CoinStoreIAPManager.Packs;
            for (int i = 0; i < packs.Length; i++)
            {
                var p = packs[i];
                if (_coinStoreTitleTexts != null && i < _coinStoreTitleTexts.Length && _coinStoreTitleTexts[i] != null)
                    _coinStoreTitleTexts[i].text = Loc.IsGerman ? p.titleDe : p.titleEn;
                if (_coinStoreBonusTexts != null && i < _coinStoreBonusTexts.Length && _coinStoreBonusTexts[i] != null)
                    _coinStoreBonusTexts[i].text = Loc.IsGerman ? p.bonusDe : p.bonusEn;
                if (_coinStorePriceTexts != null && i < _coinStorePriceTexts.Length && _coinStorePriceTexts[i] != null)
                    _coinStorePriceTexts[i].text = iap.GetLocalizedPrice(i);
                string badge = Loc.IsGerman ? p.badgeDe : p.badgeEn;
                bool hasBadge = !string.IsNullOrEmpty(badge);
                if (_coinStoreBadgeObjs != null && i < _coinStoreBadgeObjs.Length && _coinStoreBadgeObjs[i] != null)
                    _coinStoreBadgeObjs[i].SetActive(hasBadge);
                if (hasBadge && _coinStoreBadgeTexts != null && i < _coinStoreBadgeTexts.Length && _coinStoreBadgeTexts[i] != null)
                    _coinStoreBadgeTexts[i].text = badge;
            }
        }

        private void OnCoinStoreQrChanged(Texture2D qrTex, string checkoutUrl, int coins)
        {
            if (_coinStoreQrBox == null) return;
            bool show = qrTex != null;
            if (_coinStoreQrImg != null)
                _coinStoreQrImg.texture = qrTex;
            if (_coinStoreQrInfoText != null && show)
            {
                _coinStoreQrInfoText.text = Loc.T(
                    $"{coins:N0} Coins • QR-Code mit Handy scannen oder im Browser zahlen",
                    $"{coins:N0} Coins • Scan QR code with phone or pay in browser");
            }
            _coinStoreQrBox.SetActive(show);
            if (show) _coinStoreQrBox.transform.SetAsLastSibling();
        }

        private void OnCoinStoreStatusChanged(string msg, bool isError)
        {
            RefreshCoinStorePanel();
        }

        private void OnCoinStorePurchaseSucceeded(int coins, string productId)
        {
            if (_coinStoreQrBox != null)
                _coinStoreQrBox.SetActive(false);
            RefreshLeftShopPanel();
            RefreshCoinStorePanel();
        }

        private void OnLanguageChanged()
        {
            if (_guideBodyText != null)
                _guideBodyText.text = Loc.GetGuideText();
            RefreshOptionsValueLabels();
            RefreshCoinStorePanel();
            RefreshLeftShopPanel();
            RefreshDifficultyButtons();
            RefreshRankedPanel();
            RefreshCareerStats();
            RefreshLobbyProgressionStrip();
            ApplyFullGameLocalizationPass(forceWorldScan: true);
        }

        private void BuildKeybindPanel()
        {
            _keybindPanel = CreatePanel("KeybindOverlay", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.04f, 0.72f));
            GameObject card = CreateRoundedBox("KeybindCard", _keybindPanel.transform, Vector2.zero, new Vector2(740f, 608f), new Color(0.08f, 0.09f, 0.13f, 0.98f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.20f, addShadow: true);
            DecorateMineshaftBox(card.transform, new Vector2(740f, 608f), includeLanterns: false);

            CreateText("KbTitle", card.transform, new Vector2(0f, 270f), new Vector2(680f, 32f), "TASTENBELEGUNG", 22, FontStyle.Bold, new Color(0.98f, 0.82f, 0.32f), TextAnchor.MiddleCenter);

            var tabKbmBtn = CreateButton("KbTabKbmBtn", card.transform, new Vector2(-128f, 224f), new Vector2(236f, 34f), "Tastatur & Maus", 14, new Color(0.24f, 0.54f, 0.84f), Color.white, () =>
            {
                CancelKeybindCapture();
                _keybindTabIsController = false;
                RebuildKeybindRows();
            });
            _kbTabKbmImg = tabKbmBtn.GetComponent<Image>();

            var tabCtrlBtn = CreateButton("KbTabCtrlBtn", card.transform, new Vector2(128f, 224f), new Vector2(236f, 34f), "Controller", 14, new Color(0.18f, 0.21f, 0.27f), Color.white, () =>
            {
                CancelKeybindCapture();
                _keybindTabIsController = true;
                RebuildKeybindRows();
            });
            _kbTabCtrlImg = tabCtrlBtn.GetComponent<Image>();

            _keybindStatusText = CreateText("KbStatus", card.transform, new Vector2(0f, 188f), new Vector2(680f, 22f), "Button anklicken zum Ändern • Doppelbelegungen tauschen automatisch • Speichert in Datei", 12, FontStyle.Bold, new Color(0.68f, 0.84f, 0.96f), TextAnchor.MiddleCenter);

            GameObject scrollBg = CreateRoundedBox("KbScrollView", card.transform, new Vector2(-8f, -20f), new Vector2(674f, 386f), new Color(0.05f, 0.06f, 0.09f, 0.95f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f);
            scrollBg.AddComponent<RectMask2D>();
            _keybindScrollRect = scrollBg.AddComponent<ScrollRect>();
            _keybindScrollRect.horizontal = false;
            _keybindScrollRect.vertical = true;
            _keybindScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _keybindScrollRect.scrollSensitivity = 38f;

            GameObject contentGo = new GameObject("KbContent");
            contentGo.transform.SetParent(scrollBg.transform, false);
            _keybindContentRt = contentGo.AddComponent<RectTransform>();
            _keybindContentRt.anchorMin = new Vector2(0.5f, 1f);
            _keybindContentRt.anchorMax = new Vector2(0.5f, 1f);
            _keybindContentRt.pivot = new Vector2(0.5f, 1f);
            _keybindContentRt.anchoredPosition = Vector2.zero;
            _keybindContentRt.sizeDelta = new Vector2(656f, 400f);
            _keybindScrollRect.content = _keybindContentRt;
            _keybindScrollRect.viewport = scrollBg.GetComponent<RectTransform>();

            GameObject sbGo = CreateRoundedBox("KbScrollbar", card.transform, new Vector2(340f, -20f), new Vector2(12f, 386f), new Color(0.12f, 0.14f, 0.18f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            GameObject sbHandle = CreateRoundedBox("Handle", sbGo.transform, Vector2.zero, Vector2.zero, new Color(0.42f, 0.58f, 0.82f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            var sbHandleRt = sbHandle.GetComponent<RectTransform>();
            sbHandleRt.anchorMin = Vector2.zero;
            sbHandleRt.anchorMax = Vector2.one;
            sbHandleRt.offsetMin = Vector2.zero;
            sbHandleRt.offsetMax = Vector2.zero;
            var scrollbar = sbGo.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.targetGraphic = sbHandle.GetComponent<Image>();
            scrollbar.handleRect = sbHandleRt;
            _keybindScrollRect.verticalScrollbar = scrollbar;
            _keybindScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            CreateButton("KbResetBtn", card.transform, new Vector2(-156f, -252f), new Vector2(216f, 40f), "Standardwerte", 14, new Color(0.48f, 0.24f, 0.24f), Color.white, () =>
            {
                CancelKeybindCapture();
                InputAdapter.ResetKeybindsToDefault(kbm: !_keybindTabIsController, controller: _keybindTabIsController);
                RefreshKeybindRowLabels();
                RefreshKeybindPrompts();
                if (_keybindStatusText != null)
                {
                    _keybindStatusText.text = "Standard-Tastenbelegung wiederhergestellt & gespeichert.";
                    _keybindStatusText.color = new Color(0.45f, 0.95f, 0.65f);
                }
            });

            CreateButton("KbSaveCloseBtn", card.transform, new Vector2(156f, -252f), new Vector2(236f, 40f), "Speichern & Schließen", 14, new Color(0.22f, 0.58f, 0.38f), Color.white, () =>
            {
                CancelKeybindCapture();
                InputAdapter.SaveKeybindsToFile();
                RefreshKeybindPrompts();
                CloseKeybindPanel();
            });

            _keybindPanel.SetActive(false);
        }

        private void OpenKeybindPanel(bool preferControllerTab)
        {
            if (_keybindPanel == null) return;
            CancelKeybindCapture();
            _keybindTabIsController = preferControllerTab;
            _keybindPanel.transform.SetAsLastSibling();
            _keybindPanel.SetActive(true);
            RebuildKeybindRows();
        }

        private void CloseKeybindPanel()
        {
            CancelKeybindCapture();
            if (_keybindPanel != null && _keybindPanel.activeSelf)
                _keybindPanel.SetActive(false);
        }

        private void CancelKeybindCapture()
        {
            _capturingKeybindAction = null;
            InputAdapter.IsCapturingKeybind = false;
            RefreshKeybindRowLabels();
        }

        private void RebuildKeybindRows()
        {
            if (_keybindContentRt == null) return;
            for (int i = _keybindContentRt.childCount - 1; i >= 0; i--)
                Destroy(_keybindContentRt.GetChild(i).gameObject);
            _keybindRowButtons.Clear();

            if (_kbTabKbmImg != null)
                _kbTabKbmImg.color = !_keybindTabIsController ? new Color(0.24f, 0.54f, 0.84f) : new Color(0.18f, 0.21f, 0.27f);
            if (_kbTabCtrlImg != null)
                _kbTabCtrlImg.color = _keybindTabIsController ? new Color(0.24f, 0.54f, 0.84f) : new Color(0.18f, 0.21f, 0.27f);

            var all = InputAdapter.AllBindableActions;
            var list = new List<InputAdapter.ActionMeta>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                bool supported = _keybindTabIsController ? all[i].supportsController : all[i].supportsKbm;
                if (supported) list.Add(all[i]);
            }

            const float rowH = 38f;
            const float pitch = 44f;
            float contentH = Mathf.Max(380f, list.Count * pitch + 16f);
            _keybindContentRt.sizeDelta = new Vector2(656f, contentH);

            for (int i = 0; i < list.Count; i++)
            {
                var meta = list[i];
                float ry = -26f - i * pitch;
                GameObject row = CreateRoundedBox($"KbRow_{meta.action}", _keybindContentRt, new Vector2(0f, ry), new Vector2(636f, rowH), new Color(0.11f, 0.13f, 0.18f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.08f);
                var rowRt = row.GetComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0.5f, 1f);
                rowRt.anchorMax = new Vector2(0.5f, 1f);
                rowRt.anchoredPosition = new Vector2(0f, ry);

                CreateText("ActLbl", row.transform, new Vector2(-104f, 0f), new Vector2(390f, 30f), meta.displayName, 14, FontStyle.Bold, new Color(0.92f, 0.95f, 0.98f), TextAnchor.MiddleLeft);

                BindableAction capturedAct = meta.action;
                string lbl = InputAdapter.GetBindingLabel(capturedAct, _keybindTabIsController);
                var btn = CreateButton($"KbBtn_{capturedAct}", row.transform, new Vector2(210f, 0f), new Vector2(182f, 28f), lbl, 13, new Color(0.20f, 0.25f, 0.34f), Color.white, () =>
                {
                    StartKeybindCapture(capturedAct);
                });
                _keybindRowButtons[capturedAct] = (btn.GetComponent<Image>(), btn.GetComponentInChildren<Text>());
            }

            RefreshKeybindRowLabels();
            if (_keybindScrollRect != null)
                _keybindScrollRect.verticalNormalizedPosition = 1f;
            if (_keybindStatusText != null)
            {
                _keybindStatusText.text = _keybindTabIsController
                    ? "Controller-Taste wählen (Zielen bleibt auf dem rechten Stick) • Speichert in Datei"
                    : "Tastatur-/Maustaste anklicken zum Ändern • ESC bricht Eingabe ab • Speichert in Datei";
                _keybindStatusText.color = new Color(0.68f, 0.84f, 0.96f);
            }
        }

        private void StartKeybindCapture(BindableAction action)
        {
            _capturingKeybindAction = action;
            _capturingKeybindForController = _keybindTabIsController;
            _keybindCaptureArmTime = Time.unscaledTime + 0.18f;
            InputAdapter.IsCapturingKeybind = true;
            RefreshKeybindRowLabels();

            if (_keybindStatusText != null)
            {
                string actName = action.ToString();
                for (int i = 0; i < InputAdapter.AllBindableActions.Length; i++)
                {
                    if (InputAdapter.AllBindableActions[i].action == action)
                    {
                        actName = InputAdapter.AllBindableActions[i].displayName;
                        break;
                    }
                }
                _keybindStatusText.text = $"Neue Taste für \"{actName}\" drücken...  (ESC = Abbrechen)";
                _keybindStatusText.color = new Color(1f, 0.84f, 0.26f);
            }
        }

        private void RefreshKeybindRowLabels()
        {
            foreach (var kvp in _keybindRowButtons)
            {
                BindableAction act = kvp.Key;
                Image bg = kvp.Value.btnBg;
                Text txt = kvp.Value.btnTxt;
                bool capturingThis = _capturingKeybindAction.HasValue && _capturingKeybindAction.Value == act && _capturingKeybindForController == _keybindTabIsController;
                if (txt != null)
                    txt.text = capturingThis ? "Taste drücken..." : InputAdapter.GetBindingLabel(act, _keybindTabIsController);
                if (bg != null)
                    bg.color = capturingThis ? new Color(0.84f, 0.56f, 0.14f) : new Color(0.20f, 0.25f, 0.34f);
            }
        }

        private void HandleKeybindCaptureTick()
        {
            if (!_capturingKeybindAction.HasValue) return;
            if (_keybindPanel == null || !_keybindPanel.activeSelf)
            {
                CancelKeybindCapture();
                return;
            }
            if (Time.unscaledTime < _keybindCaptureArmTime) return;

            bool got = _capturingKeybindForController
                ? InputAdapter.TryCaptureControllerBind(out string token, out bool cancelled)
                : InputAdapter.TryCaptureKeyboardMouseBind(out token, out cancelled);
            if (!got) return;

            BindableAction act = _capturingKeybindAction.Value;
            bool forCtrl = _capturingKeybindForController;
            _capturingKeybindAction = null;
            InputAdapter.IsCapturingKeybind = false;

            if (!cancelled && !string.IsNullOrEmpty(token))
            {
                InputAdapter.SetBindingToken(act, forCtrl, token);
                SoundLibrary.PlayUi("pickup", 0.44f, 0.05f);
                RefreshKeybindPrompts();
                if (_keybindStatusText != null)
                {
                    string lbl = InputAdapter.GetBindingLabel(act, forCtrl);
                    _keybindStatusText.text = $"Gespeichert: [{lbl}]  ({InputAdapter.KeybindsFilePath})";
                    _keybindStatusText.color = new Color(0.45f, 0.95f, 0.65f);
                }
            }
            else if (_keybindStatusText != null)
            {
                _keybindStatusText.text = "Eingabe abgebrochen.";
                _keybindStatusText.color = new Color(0.84f, 0.62f, 0.52f);
            }
            RefreshKeybindRowLabels();
        }

        private void RefreshKeybindPrompts()
        {
            for (int i = 0; i < _slotKeyChipTexts.Length; i++)
            {
                if (_slotKeyChipTexts[i] == null) continue;
                BindableAction slotAct = (BindableAction)((int)BindableAction.Slot1 + i);
                _slotKeyChipTexts[i].text = InputAdapter.GetBindingLabel(slotAct, false);
            }

            if (_ctrlHudHintBarText != null)
            {
                string lInt = InputAdapter.GetBindingLabel(BindableAction.Interact, true);
                string lDrop = InputAdapter.GetBindingLabel(BindableAction.Drop, true);
                string lInv = InputAdapter.GetBindingLabel(BindableAction.Inventory, true);
                string lPing = InputAdapter.GetBindingLabel(BindableAction.Ping, true);
                string lMap = InputAdapter.GetBindingLabel(BindableAction.Map, true);
                _ctrlHudHintBarText.text = $"[{lInt}] Aufheben • [{lDrop}] Drop • [{lInv}] Inv • [{lPing}] Ping • [{lMap}/Sel] Karte";
            }

            if (_hotbarCtrlBarText != null)
            {
                string lPrev = InputAdapter.GetBindingLabel(BindableAction.SlotPrev, true);
                string lNext = InputAdapter.GetBindingLabel(BindableAction.SlotNext, true);
                string lRel = InputAdapter.GetBindingLabel(BindableAction.Reload, true);
                _hotbarCtrlBarText.text = $"[{lPrev}/{lNext}] Slot  •  [{lRel}] Nachl.";
            }

            if (_rangeCtrlHintText != null)
            {
                string lDash = InputAdapter.GetBindingLabel(BindableAction.Dash, true);
                string lInt = InputAdapter.GetBindingLabel(BindableAction.Interact, true);
                string lRel = InputAdapter.GetBindingLabel(BindableAction.Reload, true);
                string lPrev = InputAdapter.GetBindingLabel(BindableAction.SlotPrev, true);
                string lNext = InputAdapter.GetBindingLabel(BindableAction.SlotNext, true);
                string lPause = InputAdapter.GetBindingLabel(BindableAction.Pause, true);
                _rangeCtrlHintText.text = $"Controller: [{lDash}] Dash • [{lInt}] Aufheben • [{lRel}] Reload • [{lPrev}/{lNext}] Slot • [{lPause}] Pause";
            }

            if (_pauseCtrlLegendText != null)
            {
                string lDash = InputAdapter.GetBindingLabel(BindableAction.Dash, true);
                string lInt = InputAdapter.GetBindingLabel(BindableAction.Interact, true);
                string lRel = InputAdapter.GetBindingLabel(BindableAction.Reload, true);
                string lInv = InputAdapter.GetBindingLabel(BindableAction.Inventory, true);
                _pauseCtrlLegendText.text = $"[{lDash}] Dash • [{lInt}] Aufheben • [{lRel}] Nachladen • [{lInv}] Inventar";
            }

            if (_globalMapTitleText != null)
            {
                bool isCtrl = InputAdapter.IsUsingController;
                string lMap = InputAdapter.GetBindingLabel(BindableAction.Map, isCtrl);
                _globalMapTitleText.text = isCtrl ? $"KARTE ([{lMap} / Select / B] Schließen)" : $"KARTE ({lMap})";
            }

            if (_inventoryPanel != null && _inventoryPanel.activeSelf)
                RefreshInventoryModal();
            if (_tdmStreakBarObj != null && _tdmStreakBarObj.activeSelf)
                RefreshTdmStreakBar();
        }

        private void RefreshLobbyProgressionStrip()
        {
            var data = ProgressionQuestSystem.Data;
            int req = ProgressionQuestSystem.GetXpRequiredForLevel(data.level);
            int nextRew = ProgressionQuestSystem.GetLevelUpCoinReward(data.level + 1);
            if (_lobbyLevelBadgeText != null) _lobbyLevelBadgeText.text = $"LV. {data.level}";
            if (_lobbyXpText != null) _lobbyXpText.text = $"{data.xpIntoLevel} / {req} XP";
            if (_lobbyNextRewardText != null) _lobbyNextRewardText.text = $"+{nextRew} Coins";
            if (_lobbyXpFill != null) _lobbyXpFill.fillAmount = req > 0 ? Mathf.Clamp01(data.xpIntoLevel / (float)req) : 0f;

            int done = ProgressionQuestSystem.GetCompletedQuestCount();
            int total = ProgressionQuestSystem.GetTotalActiveQuestCount();
            if (_lobbyQuestsBtnText != null)
                _lobbyQuestsBtnText.text = $"Quests ({done}/{total})";
            if (_lobbyQuestsBtnImg != null)
                _lobbyQuestsBtnImg.color = done >= total && total > 0 ? new Color(0.18f, 0.56f, 0.36f) : new Color(0.24f, 0.44f, 0.72f);
        }

        private void RefreshQuestsPanel()
        {
            var data = ProgressionQuestSystem.Data;
            int req = ProgressionQuestSystem.GetXpRequiredForLevel(data.level);
            int nextCoins = ProgressionQuestSystem.GetLevelUpCoinReward(data.level + 1);

            if (_questsLevelHeaderText != null) _questsLevelHeaderText.text = $"LEVEL {data.level}";
            if (_questsLevelSubText != null) _questsLevelSubText.text = $"{data.xpIntoLevel} / {req} XP   •   Nächstes Level: +{nextCoins} Coins   •   Gesamt: {data.totalXpEarned} XP";
            if (_questsLevelXpFill != null) _questsLevelXpFill.fillAmount = req > 0 ? Mathf.Clamp01(data.xpIntoLevel / (float)req) : 0f;
            if (_questsWeeklyTimerText != null) _questsWeeklyTimerText.text = $"Reset: {ProgressionQuestSystem.GetTimeUntilWeeklyResetText()}";
            if (_questsDailyTimerText != null) _questsDailyTimerText.text = $"Reset: {ProgressionQuestSystem.GetTimeUntilDailyResetText()}";

            for (int i = 0; i < _weeklyQuestCards.Length; i++)
            {
                var q = i < data.weeklyQuests.Count ? data.weeklyQuests[i] : null;
                ApplyQuestCardData(_weeklyQuestCards[i], q, isWeekly: true);
            }
            for (int i = 0; i < _dailyQuestCards.Length; i++)
            {
                var q = i < data.dailyQuests.Count ? data.dailyQuests[i] : null;
                ApplyQuestCardData(_dailyQuestCards[i], q, isWeekly: false);
            }
        }

        private static void ApplyQuestCardData(QuestCardUi card, ActiveQuestEntry q, bool isWeekly)
        {
            if (q == null) return;
            bool done = q.completed;
            if (card.titleTxt != null)
            {
                card.titleTxt.text = q.title;
                card.titleTxt.color = done ? new Color(0.56f, 0.96f, 0.66f) : Color.white;
            }
            if (card.descTxt != null)
                card.descTxt.text = q.description;
            if (card.rewardTxt != null)
                card.rewardTxt.text = done ? "ERLEDIGT" : $"+{q.xpReward} XP";
            if (card.rewardBg != null)
                card.rewardBg.color = done ? new Color(0.18f, 0.56f, 0.34f, 0.95f) : (isWeekly ? new Color(0.76f, 0.52f, 0.14f, 0.95f) : new Color(0.18f, 0.46f, 0.68f, 0.95f));
            if (card.progressFill != null)
            {
                card.progressFill.fillAmount = q.target > 0 ? Mathf.Clamp01(q.progress / (float)q.target) : 0f;
                card.progressFill.color = done ? new Color(0.28f, 0.86f, 0.46f) : (isWeekly ? new Color(0.96f, 0.74f, 0.22f) : new Color(0.32f, 0.86f, 0.96f));
            }
            if (card.progressTxt != null)
            {
                card.progressTxt.text = done ? $"{q.target} / {q.target}" : $"{q.progress} / {q.target}";
                card.progressTxt.color = done ? new Color(0.56f, 0.96f, 0.66f) : new Color(0.88f, 0.92f, 0.96f);
            }
            if (card.bg != null)
                card.bg.color = done ? new Color(0.08f, 0.16f, 0.12f, 0.96f) : (isWeekly ? new Color(0.12f, 0.11f, 0.16f, 0.95f) : new Color(0.09f, 0.11f, 0.15f, 0.95f));
            if (card.outline != null)
                card.outline.effectColor = done ? new Color(0.28f, 0.86f, 0.46f, 0.42f) : new Color(1f, 1f, 1f, isWeekly ? 0.18f : 0.12f);
        }

        private bool MatchesItemCategoryFilter(WeaponCategory cat, int filter)
        {
            return filter switch
            {
                1 => cat == WeaponCategory.Pistol || cat == WeaponCategory.HeavyPistol || cat == WeaponCategory.AutoPistol,
                2 => cat == WeaponCategory.SMG || cat == WeaponCategory.AssaultRifle || cat == WeaponCategory.SingleShotRifle,
                3 => cat == WeaponCategory.LMG || cat == WeaponCategory.Minigun,
                4 => cat == WeaponCategory.DMR || cat == WeaponCategory.SniperRifle,
                5 => cat == WeaponCategory.Shotgun,
                6 => cat == WeaponCategory.GrenadeLauncher || cat == WeaponCategory.RocketLauncher || cat == WeaponCategory.Flamethrower,
                7 => cat == WeaponCategory.Grenade || cat == WeaponCategory.Placeable || cat == WeaponCategory.Melee || cat == WeaponCategory.HandShield,
                _ => true
            };
        }

        private void RebuildItemCustomWeaponGrid()
        {
            if (_itemCustomWeaponsContent == null) return;
            for (int i = _itemCustomWeaponsContent.childCount - 1; i >= 0; i--)
                Destroy(_itemCustomWeaponsContent.GetChild(i).gameObject);
            _weaponToggleRows.Clear();

            var all = WeaponDatabase.Instance.weapons;
            var filtered = new List<WeaponDefinition>();
            for (int i = 0; i < all.Count; i++)
            {
                var w = all[i];
                if (w != null && MatchesItemCategoryFilter(w.category, _itemCustomCatFilter))
                    filtered.Add(w);
            }

            float s = MainMenuUiScale;
            const int cols = 3;
            float cardW = 276f * s;
            float cardH = 44f * s;
            float pitchX = 286f * s;
            float pitchY = 50f * s;
            int rows = Mathf.CeilToInt(filtered.Count / (float)cols);
            float contentH = Mathf.Max(320f * s, rows * pitchY + 16f * s);
            var contentRt = _itemCustomWeaponsContent as RectTransform;
            if (contentRt != null)
                contentRt.sizeDelta = new Vector2(864f * s, contentH);

            for (int idx = 0; idx < filtered.Count; idx++)
            {
                var def = filtered[idx];
                string wId = def.id;
                int col = idx % cols;
                int row = idx / cols;
                float px = (col - 1f) * pitchX;
                float py = -30f * s - row * pitchY;

                var btn = CreateButton($"WepRow_{wId}", _itemCustomWeaponsContent, new Vector2(px, py), new Vector2(cardW, cardH), "", Mathf.RoundToInt(11 * s), new Color(0.13f, 0.16f, 0.22f), Color.white, () =>
                {
                    ItemCustomizationSystem.ToggleWeapon(wId);
                    if (_itemCustomWarnText != null) _itemCustomWarnText.text = "";
                    RefreshItemCustomizationVisuals();
                });
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(px, py);

                var iconImg = CreateBox("Icon", btn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-112f * s, 0f), new Vector2(36f * s, 24f * s), Color.white).GetComponent<Image>();
                iconImg.sprite = ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                Text nameTxt = CreateText("Name", btn.transform, new Vector2(-9f * s, 8f * s), new Vector2(160f * s, 19f * s), def.displayName, Mathf.RoundToInt(11 * s), FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = Mathf.RoundToInt(8 * s);
                nameTxt.resizeTextMaxSize = Mathf.RoundToInt(11 * s);
                CreateText("Cat", btn.transform, new Vector2(-9f * s, -10f * s), new Vector2(160f * s, 15f * s), ItemCustomizationSystem.GetCategoryGermanName(def.category), Mathf.RoundToInt(9 * s), FontStyle.Normal, new Color(0.62f, 0.70f, 0.80f), TextAnchor.MiddleLeft);

                var stGo = CreateRoundedBox("Status", btn.transform, new Vector2(102f * s, 0f), new Vector2(48f * s, 24f * s), new Color(0.18f, 0.54f, 0.36f), ProceduralAssetFactory.UiRoundedPillSprite);
                var stImg = stGo.GetComponent<Image>();
                stImg.raycastTarget = false;
                Text stTxt = CreateText("StatusTxt", stGo.transform, Vector2.zero, new Vector2(48f * s, 24f * s), "AN", Mathf.RoundToInt(10 * s), FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

                _weaponToggleRows.Add(new WeaponToggleRowUi
                {
                    weaponId = wId,
                    bg = btn.GetComponent<Image>(),
                    statusBg = stImg,
                    statusTxt = stTxt,
                    nameTxt = nameTxt
                });
            }

            if (_itemCustomScrollRect != null)
                _itemCustomScrollRect.verticalNormalizedPosition = 1f;
        }

        private void RefreshItemCustomizationVisuals()
        {
            var all = WeaponDatabase.Instance.weapons;
            int enabledW = ItemCustomizationSystem.CountEnabledWeapons(all, localOnly: true);
            int enabledR = ItemCustomizationSystem.CountEnabledRarities(localOnly: true);
            if (_itemCustomSummaryText != null)
            {
                _itemCustomSummaryText.text = $"Waffen: {enabledW}/{all.Count}   •   Seltenheiten: {enabledR}/8";
            }

            for (int c = 0; c < _itemCatTabImgs.Length; c++)
            {
                if (_itemCatTabImgs[c] != null)
                    _itemCatTabImgs[c].color = _itemCustomCatFilter == c ? new Color(0.26f, 0.54f, 0.84f) : new Color(0.18f, 0.21f, 0.27f);
            }

            for (int i = 0; i < 8; i++)
            {
                bool en = ItemCustomizationSystem.IsRarityEnabledLocal((ItemRarity)i);
                if (_rarityToggleBg[i] != null)
                    _rarityToggleBg[i].color = en ? new Color(0.16f, 0.20f, 0.27f) : new Color(0.10f, 0.11f, 0.14f);
                if (_rarityToggleStatusBg[i] != null)
                    _rarityToggleStatusBg[i].color = en ? new Color(0.18f, 0.56f, 0.36f) : new Color(0.42f, 0.18f, 0.20f);
                if (_rarityToggleStatusTxt[i] != null)
                    _rarityToggleStatusTxt[i].text = en ? "AN" : "AUS";
            }

            for (int i = 0; i < _weaponToggleRows.Count; i++)
            {
                var row = _weaponToggleRows[i];
                bool en = ItemCustomizationSystem.IsWeaponEnabledLocal(row.weaponId);
                if (row.bg != null)
                    row.bg.color = en ? new Color(0.14f, 0.18f, 0.24f) : new Color(0.09f, 0.10f, 0.13f);
                if (row.statusBg != null)
                    row.statusBg.color = en ? new Color(0.18f, 0.56f, 0.36f) : new Color(0.46f, 0.18f, 0.20f);
                if (row.statusTxt != null)
                    row.statusTxt.text = en ? "AN" : "AUS";
                if (row.nameTxt != null)
                    row.nameTxt.color = en ? Color.white : new Color(0.55f, 0.58f, 0.64f);
            }
        }

        private void RefreshLobbyBrowserList()
        {
            if (_lobbyBrowserRowsRoot == null) return;
            for (int i = _lobbyBrowserRowsRoot.childCount - 1; i >= 0; i--)
                Destroy(_lobbyBrowserRowsRoot.GetChild(i).gameObject);

            var net = NetworkSessionManager.Instance;
            if (_lobbyBrowserSubText != null)
            {
                _lobbyBrowserSubText.text = net != null && !string.IsNullOrEmpty(net.GlobalBrowserStatus)
                    ? net.GlobalBrowserStatus
                    : "Globale Relay-Lobbys & lokales Netzwerk (LAN)";
            }

            var list = net != null ? net.DiscoveredLobbies : null;
            bool empty = list == null || list.Count == 0;
            if (_lobbyBrowserEmptyText != null) _lobbyBrowserEmptyText.gameObject.SetActive(empty);
            if (empty) return;

            int max = Mathf.Min(list.Count, 5);
            for (int i = 0; i < max; i++)
            {
                var lobby = list[i];
                float s = MainMenuUiScale;
                float y = (92f - i * 46f) * s;
                GameObject row = CreateRoundedBox($"LobbyRow_{i}", _lobbyBrowserRowsRoot, new Vector2(0f, y), new Vector2(564f * s, 40f * s), new Color(0.14f, 0.17f, 0.23f, 0.95f), ProceduralAssetFactory.UiRoundedCardSprite);
                string scopeTag = lobby.isGlobal ? "<color=#5CE1FF>[GLOBAL]</color>" : "<color=#FFD15C>[LAN]</color>";
                Text lbl = CreateText("Lbl", row.transform, new Vector2(-78f * s, 0f), new Vector2(386f * s, 32f * s), $"{scopeTag} {lobby.hostName}  •  {lobby.modeName}  •  {lobby.playerCount}/8  [{lobby.joinCode}]", Mathf.RoundToInt(12 * s), FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
                lbl.supportRichText = true;
                string code = lobby.joinCode;
                CreateButton("JoinBtn", row.transform, new Vector2(204f * s, 0f), new Vector2(120f * s, 30f * s), "Beitreten", Mathf.RoundToInt(13 * s), new Color(0.22f, 0.64f, 0.42f), Color.white, async () =>
                {
                    string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                    PlayerPrefs.SetString("CR_PlayerName", pname);
                    PlayerPrefs.Save();
                    if (NetworkSessionManager.Instance != null)
                        await NetworkSessionManager.Instance.JoinClientRelayAsync(pname, code);
                    _lobbyBrowserPanel.SetActive(false);
                    SwitchSideTab(2);
                    RefreshOnlinePanel();
                });
            }
        }

        private void RefreshRankedPanel()
        {
            if (_rankedTierText == null) return;
            var tier = RankedSystem.CurrentTier;
            var data = RankedSystem.Data;
            Color col = RankedSystem.GetTierColor(tier);
            _rankedTierText.text = RankedSystem.GetTierDisplayName(tier).ToUpper();
            _rankedTierText.color = col;
            _rankedPointsText.text = $"{data.points} / 100 Punkte";
            if (_rankedProgressFill != null)
            {
                _rankedProgressFill.fillAmount = Mathf.Clamp01(data.points / 100f);
                _rankedProgressFill.color = col;
            }
            if (_rankedDetailsText != null)
            {
                RankedSystem.GetTierScoring(tier, out int kPts, out int sPts, out int wPts, out int dMin, out int dMax);
                string deathStr = dMax <= 0 ? "0" : $"-{dMin} bis -{dMax}";
                _rankedDetailsText.text =
                    $"Ranked-Matches: {data.rankedMatches}\n" +
                    $"Ranked-Siege: {data.rankedWins}\n" +
                    $"Ranked-Kills: {data.rankedKills}\n\n" +
                    $"Punkte-Regeln ({RankedSystem.GetTierDisplayName(tier)}):\n" +
                    $"• Kill: +{kPts}   • Überleben: +{sPts}\n" +
                    $"• Win: +{wPts}   • Tod: {deathStr}";
            }
            if (_cosmeticBtnText != null)
            {
                int sel = RankedSystem.Data.selectedCosmeticTier;
                _cosmeticBtnText.text = $"Ring-Skin: {RankedSystem.GetCosmeticName(sel)}";
                _cosmeticBtnText.color = sel >= 0 ? RankedSystem.GetCosmeticColor(sel) : Color.white;
            }
        }

        private void RefreshDifficultyButtons()
        {
            for (int i = 0; i < 6; i++)
            {
                if (_diffBtnImgs[i] == null) continue;
                bool active = (int)_selectedDifficulty == i;
                Color activeCol = i == (int)BotDifficulty.Pro
                    ? new Color(0.86f, 0.30f, 0.22f)
                    : (i == (int)BotDifficulty.Ranked ? new Color(0.88f, 0.54f, 0.18f) : new Color(0.28f, 0.56f, 0.86f));
                _diffBtnImgs[i].color = active ? activeCol : new Color(0.22f, 0.25f, 0.30f);
            }
            if (_diffDescText != null)
            {
                bool isTdm = _selectedTdmTeams > 0 || _selectedDominationMode;
                bool isFfa = !isTdm && _selectedFfaMode;
                float killRate = CosmeticShopSystem.GetEffectiveKillCoinsPerKill(_selectedDifficulty, isTdm, isFfa);
                bool isWhole = Mathf.Abs(killRate - Mathf.Round(killRate)) < 0.01f;
                string rateStr = isWhole ? Mathf.RoundToInt(killRate).ToString() : killRate.ToString("0.##");
                string coinWord = isWhole && Mathf.RoundToInt(killRate) == 1 ? "Coin" : "Coins";
                string modeTag = isFfa ? " (FFA +15%)" : (isTdm ? " (TDM +15%)" : " (2x BR)");
                string coinStr = $"{rateStr} {coinWord}/Kill{modeTag}";

                _diffDescText.text = _selectedDifficulty switch
                {
                    BotDifficulty.Entspannt => $"Leichte Bots • {coinStr}",
                    BotDifficulty.Normal => $"Mittlere Bots • {coinStr}",
                    BotDifficulty.Schwitzer => $"Schwere Bots • {coinStr}",
                    BotDifficulty.Pro => $"Pro-Bots • {coinStr}",
                    BotDifficulty.Mixed => $"Gemischte Bots • {coinStr}",
                    BotDifficulty.Ranked => $"Ranked ({RankedSystem.GetTierDisplayName(RankedSystem.CurrentTier)}) • {coinStr}",
                    _ => ""
                };
            }
        }

        // =====================================================================
        // IN-GAME HUD & MINIMAP
        // =====================================================================
        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _canvas.transform, Vector2.zero, Vector2.one, Color.clear);
            _hudPanel.GetComponent<Image>().raycastTarget = false;

            // Fullscreen Damage & Fire Vignette Overlays (underneath HUD panels)
            GameObject vigObj = CreatePanel("DamageVignette", _hudPanel.transform, Vector2.zero, Vector2.one, new Color(0.88f, 0.10f, 0.10f, 0f));
            _damageVignetteImg = vigObj.GetComponent<Image>();
            _damageVignetteImg.sprite = ProceduralAssetFactory.VignetteSprite;
            _damageVignetteImg.raycastTarget = false;

            GameObject fireVigObj = CreatePanel("FireVignette", _hudPanel.transform, Vector2.zero, Vector2.one, new Color(1.0f, 0.34f, 0.04f, 0f));
            _fireVignetteImg = fireVigObj.GetComponent<Image>();
            _fireVignetteImg.sprite = ProceduralAssetFactory.VignetteSprite;
            _fireVignetteImg.raycastTarget = false;

            // Dynamic Hitmarker X-Reticle
            GameObject hmObj = new GameObject("Hitmarker");
            hmObj.transform.SetParent(_hudPanel.transform, false);
            var hmRt = hmObj.AddComponent<RectTransform>();
            hmRt.sizeDelta = new Vector2(36, 36);
            _hitmarkerImg = hmObj.AddComponent<Image>();
            _hitmarkerImg.sprite = ProceduralAssetFactory.HitmarkerSprite;
            _hitmarkerImg.color = new Color(1f, 1f, 1f, 0f);
            _hitmarkerImg.raycastTarget = false;
            _hitmarkerImg.enabled = false;

            // Dynamic Tactical Crosshair
            GameObject chObj = new GameObject("DynamicCrosshair");
            chObj.transform.SetParent(_hudPanel.transform, false);
            _crosshairRoot = chObj.AddComponent<RectTransform>();
            _crosshairRoot.sizeDelta = new Vector2(40, 40);

            _chDotImg = CreateCrosshairPiece("Dot", _crosshairRoot, Vector2.zero, new Vector2(3.5f, 3.5f), ProceduralAssetFactory.UiRoundedPillSprite);
            GameObject ringGo = CreateBox("Ring", _crosshairRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f), new Color(1f, 1f, 1f, 0.9f));
            _chRingImg = ringGo.GetComponent<Image>();
            _chRingImg.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            _chRingImg.raycastTarget = false;
            _chRingImg.enabled = false;
            _chTop = CreateCrosshairPiece("Top", _crosshairRoot, new Vector2(0, 10), new Vector2(2.5f, 9f), ProceduralAssetFactory.UiRoundedPillSprite).rectTransform;
            _chBottom = CreateCrosshairPiece("Bottom", _crosshairRoot, new Vector2(0, -10), new Vector2(2.5f, 9f), ProceduralAssetFactory.UiRoundedPillSprite).rectTransform;
            _chLeft = CreateCrosshairPiece("Left", _crosshairRoot, new Vector2(-10, 0), new Vector2(9f, 2.5f), ProceduralAssetFactory.UiRoundedPillSprite).rectTransform;
            _chRight = CreateCrosshairPiece("Right", _crosshairRoot, new Vector2(10, 0), new Vector2(9f, 2.5f), ProceduralAssetFactory.UiRoundedPillSprite).rectTransform;
            _chTickImgs[0] = _chTop.GetComponent<Image>();
            _chTickImgs[1] = _chBottom.GetComponent<Image>();
            _chTickImgs[2] = _chLeft.GetComponent<Image>();
            _chTickImgs[3] = _chRight.GetComponent<Image>();

            // Directional Damage Indicator arrow orbiting crosshair
            GameObject dmgDirObj = new GameObject("DamageDirIndicator");
            dmgDirObj.transform.SetParent(_hudPanel.transform, false);
            _damageDirRt = dmgDirObj.AddComponent<RectTransform>();
            _damageDirRt.sizeDelta = new Vector2(30f, 30f);
            _damageDirImg = dmgDirObj.AddComponent<Image>();
            _damageDirImg.sprite = ProceduralAssetFactory.UiRoundedPillSprite;
            _damageDirImg.color = new Color(1f, 0.16f, 0.16f, 0f);
            _damageDirImg.raycastTarget = false;
            _damageDirImg.enabled = false;

            // Dash & Bush Stealth Badges (Bottom-Left above Vitals)
            GameObject dashChip = CreateRoundedBox("DashBadge", _hudPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(114f, 118f), new Vector2(188f, 24f), new Color(0.06f, 0.08f, 0.11f, 0.84f), ProceduralAssetFactory.UiRoundedPillSprite);
            _dashStatusText = CreateText("DashTxt", dashChip.transform, Vector2.zero, new Vector2(176f, 20f), "[SPACE] Dash Bereit", 11, FontStyle.Bold, new Color(0.50f, 0.90f, 1f), TextAnchor.MiddleCenter);

            _ctrlHudHintBarObj = CreateRoundedBox("CtrlHudHintBar", _hudPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(218f, 148f), new Vector2(396f, 24f), new Color(0.05f, 0.06f, 0.09f, 0.88f), ProceduralAssetFactory.UiRoundedPillSprite);
            _ctrlHudHintBarText = CreateText("CtrlHudHintTxt", _ctrlHudHintBarObj.transform, Vector2.zero, new Vector2(382f, 20f), "[B] Aufheben • [▼] Drop • [Y] Inv • [▲] Ping • [◀/Sel] Karte", 10, FontStyle.Bold, new Color(0.74f, 0.88f, 1f), TextAnchor.MiddleCenter);
            _ctrlHudHintBarObj.SetActive(false);

            _bushBadgeObj = CreateRoundedBox("BushBadge", _hudPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(176f, 24f), new Color(0.10f, 0.28f, 0.14f, 0.88f), ProceduralAssetFactory.UiRoundedPillSprite);
            CreateText("BushTxt", _bushBadgeObj.transform, Vector2.zero, new Vector2(164f, 20f), "IM BUSCH VERSTECKT", 11, FontStyle.Bold, new Color(0.62f, 1f, 0.65f), TextAnchor.MiddleCenter);
            _bushBadgeObj.SetActive(false);

            // Spectator Banner (Top-Center when dead / spectating)
            _spectatorBannerObj = CreateRoundedBox("SpectatorBanner", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(410f, 36f), new Color(0.08f, 0.10f, 0.15f, 0.92f), ProceduralAssetFactory.UiRoundedPillSprite);
            _spectatorBannerText = CreateText("SpecTxt", _spectatorBannerObj.transform, Vector2.zero, new Vector2(390f, 28f), "Zuschauen  •  A/D Wechseln", 13, FontStyle.Bold, new Color(0.96f, 0.84f, 0.36f), TextAnchor.MiddleCenter);
            _spectatorBannerObj.SetActive(false);

            // Kill / Elimination Pop-up Banner
            _killBannerObj = CreateRoundedBox("KillBanner", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(340f, 56f), new Color(0.09f, 0.10f, 0.14f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.22f, addShadow: true);
            _killBannerRt = _killBannerObj.GetComponent<RectTransform>();
            _killBannerBg = _killBannerObj.GetComponent<Image>();
            _killBannerCg = _killBannerObj.AddComponent<CanvasGroup>();
            _killBannerTitleText = CreateText("KillTitle", _killBannerObj.transform, new Vector2(0f, 10f), new Vector2(320f, 24f), "ELIMINIERT!", 16, FontStyle.Bold, new Color(1f, 0.82f, 0.24f), TextAnchor.MiddleCenter);
            _killBannerSubText = CreateText("KillSub", _killBannerObj.transform, new Vector2(0f, -12f), new Vector2(320f, 20f), "", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _killBannerObj.SetActive(false);

            // Shooting Range Control Bar (Top-Center in Shooting Range)
            _shootingRangeBar = CreateRoundedBox("ShootingRangeBar", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(560f, 44f), new Color(0.08f, 0.10f, 0.15f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite);
            CreateButton("RangePrevWpn", _shootingRangeBar.transform, new Vector2(-225f, 0f), new Vector2(44f, 30f), "<", 16, new Color(0.24f, 0.28f, 0.36f), Color.white, () => CycleRangeWeapon(-1));
            _rangeWeaponLabel = CreateText("RangeWpnLbl", _shootingRangeBar.transform, new Vector2(-95f, 0f), new Vector2(205f, 30f), "AR M4 • Schwarz-Weiß", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            CreateButton("RangeNextWpn", _shootingRangeBar.transform, new Vector2(35f, 0f), new Vector2(44f, 30f), ">", 16, new Color(0.24f, 0.28f, 0.36f), Color.white, () => CycleRangeWeapon(1));
            CreateButton("RangeRarityBtn", _shootingRangeBar.transform, new Vector2(128f, 0f), new Vector2(118f, 30f), "Rarity", 12, new Color(0.32f, 0.24f, 0.46f), Color.white, CycleRangeRarity);
            CreateButton("RangeExitBtn", _shootingRangeBar.transform, new Vector2(232f, 0f), new Vector2(76f, 30f), "Lobby", 12, new Color(0.62f, 0.22f, 0.24f), Color.white, () => GameManager.Instance.ReturnToLobby());
            _rangeCtrlHintObj = CreateRoundedBox("RangeCtrlHint", _shootingRangeBar.transform, new Vector2(0f, -37f), new Vector2(470f, 24f), new Color(0.05f, 0.06f, 0.09f, 0.90f), ProceduralAssetFactory.UiRoundedPillSprite);
            _rangeCtrlHintText = CreateText("RangeCtrlTxt", _rangeCtrlHintObj.transform, Vector2.zero, new Vector2(452f, 20f), "Controller: [A] Dash • [B] Aufheben • [X] Reload • [LB/RB] Slot • [Start] Pause", 10, FontStyle.Bold, new Color(0.72f, 0.88f, 1f), TextAnchor.MiddleCenter);
            _rangeCtrlHintObj.SetActive(false);
            _shootingRangeBar.SetActive(false);

            // TDM 5-Tier Killstreak Bar (Top-Center in TDM only; replaces Roguelike Augments)
            _tdmStreakBarObj = CreateRoundedBox("TdmKillstreakBar", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(612f, 44f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f, addShadow: true);
            GameObject streakCountPill = CreateRoundedBox("StreakCountPill", _tdmStreakBarObj.transform, new Vector2(-248f, 0f), new Vector2(92f, 30f), new Color(0.11f, 0.14f, 0.20f, 0.96f), ProceduralAssetFactory.UiRoundedPillSprite);
            _tdmStreakCountText = CreateText("StreakCountTxt", streakCountPill.transform, Vector2.zero, new Vector2(86f, 24f), "SERIE: 0", 12, FontStyle.Bold, new Color(1f, 0.86f, 0.34f), TextAnchor.MiddleCenter);
            var streaks = TdmKillstreakDatabase.All;
            for (int i = 0; i < 5; i++)
            {
                var stDef = streaks[i];
                float sx = -152f + i * 84f;
                GameObject sSlot = CreateRoundedBox($"KsSlot_{i}", _tdmStreakBarObj.transform, new Vector2(sx, 0f), new Vector2(78f, 32f), new Color(0.10f, 0.12f, 0.16f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite);
                _tdmStreakSlotBg[i] = sSlot.GetComponent<Image>();
                var sOut = sSlot.AddComponent<Outline>();
                sOut.effectColor = new Color(0.26f, 0.30f, 0.36f, 0.55f);
                sOut.effectDistance = new Vector2(1.4f, 1.4f);
                _tdmStreakSlotOutline[i] = sOut;
                var sBtn = sSlot.AddComponent<Button>();
                var capturedType = stDef.type;
                sBtn.onClick.AddListener(() =>
                {
                    if (_boundPlayer == null) return;
                    Vector2 aimTarget = _boundPlayerController != null
                        ? _boundPlayerController.GetAimWorldTargetForKillstreak()
                        : (Vector2)_boundPlayer.transform.position + _boundPlayer.AimDirection.normalized * 11f;
                    _boundPlayer.TryUseSpecificKillstreak(capturedType, aimTarget);
                });
                _tdmStreakSlotReqText[i] = CreateText($"KsReq_{i}", sSlot.transform, new Vector2(0f, 7f), new Vector2(72f, 14f), stDef.killsRequired.ToString(), 10, FontStyle.Bold, new Color(0.70f, 0.75f, 0.84f), TextAnchor.MiddleCenter);
                _tdmStreakSlotNameText[i] = CreateText($"KsName_{i}", sSlot.transform, new Vector2(0f, -7f), new Vector2(74f, 14f), stDef.shortLabel, 10, FontStyle.Bold, new Color(0.84f, 0.88f, 0.94f), TextAnchor.MiddleCenter);
            }
            GameObject streakHintPill = CreateRoundedBox("StreakHintPill", _tdmStreakBarObj.transform, new Vector2(248f, 0f), new Vector2(96f, 30f), new Color(0.10f, 0.12f, 0.17f, 0.94f), ProceduralAssetFactory.UiRoundedPillSprite);
            _tdmStreakHintText = CreateText("StreakHintTxt", streakHintPill.transform, Vector2.zero, new Vector2(90f, 24f), "[F] Bereit", 11, FontStyle.Bold, new Color(0.62f, 0.72f, 0.84f), TextAnchor.MiddleCenter);
            _tdmStreakBarObj.SetActive(false);

            // Roguelike 4-Kill Augment Picker Overlay (higher on screen, 5 options: [1]-[5] or Controller LB/DPad/Y/RB)
            _augmentPickerPanel = CreateRoundedBox("AugmentPicker", _hudPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 256f), new Vector2(1008f, 214f), new Color(0.07f, 0.08f, 0.12f, 0.95f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.22f, addShadow: true);
            _augmentPickerRt = _augmentPickerPanel.GetComponent<RectTransform>();
            _augHeaderText = CreateText("AugHeader", _augmentPickerPanel.transform, new Vector2(0f, 82f), new Vector2(960f, 28f), "KILL-MEILENSTEIN!  WÄHLE EIN AUGMENT  ([1] [2] [3] [4] [5] oder Klick)", 14, FontStyle.Bold, new Color(0.98f, 0.80f, 0.30f), TextAnchor.MiddleCenter);
            for (int i = 0; i < 5; i++)
            {
                int optIdx = i;
                float cx = (i - 2) * 194f;
                GameObject augCard = CreateRoundedBox($"AugCard_{i}", _augmentPickerPanel.transform, new Vector2(cx, -14f), new Vector2(184f, 140f), new Color(0.13f, 0.15f, 0.20f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f);
                _augCardRt[i] = augCard.GetComponent<RectTransform>();
                _augCardBg[i] = augCard.GetComponent<Image>();
                var aBtn = augCard.AddComponent<Button>();
                aBtn.onClick.AddListener(() => _boundPlayer?.ChooseAugmentOption(optIdx));

                GameObject kBadge = CreateRoundedBox($"AugKey_{i}", augCard.transform, new Vector2(-68f, 50f), new Vector2(24f, 20f), new Color(0.05f, 0.06f, 0.09f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
                _augKeyBadgeRt[i] = kBadge.GetComponent<RectTransform>();
                _augKeyLabel[i] = CreateText($"AugKeyLbl_{i}", kBadge.transform, Vector2.zero, new Vector2(44f, 18f), (i + 1).ToString(), 11, FontStyle.Bold, new Color(0.98f, 0.82f, 0.34f), TextAnchor.MiddleCenter);
                _augRankText[i] = CreateText($"AugRank_{i}", augCard.transform, new Vector2(26f, 50f), new Vector2(114f, 20f), "NEU", 10, FontStyle.Bold, new Color(0.45f, 0.95f, 0.65f), TextAnchor.MiddleRight);
                _augTitleText[i] = CreateText($"AugTitle_{i}", augCard.transform, new Vector2(0f, 14f), new Vector2(170f, 28f), "", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                _augTitleText[i].resizeTextForBestFit = true;
                _augTitleText[i].resizeTextMinSize = 10;
                _augTitleText[i].resizeTextMaxSize = 14;
                _augDescText[i] = CreateText($"AugDesc_{i}", augCard.transform, new Vector2(0f, -28f), new Vector2(170f, 52f), "", 11, FontStyle.Normal, new Color(0.84f, 0.88f, 0.94f), TextAnchor.MiddleCenter);
            }
            _augCtrlFooterObj = CreateRoundedBox("AugCtrlFooter", _augmentPickerPanel.transform, new Vector2(0f, -94f), new Vector2(964f, 28f), new Color(0.04f, 0.06f, 0.10f, 0.96f), ProceduralAssetFactory.UiRoundedPillSprite);
            _augCtrlFooterText = CreateText("AugCtrlFooterTxt", _augCtrlFooterObj.transform, Vector2.zero, new Vector2(944f, 24f), "Controller:   [LB] Karte 1   •   [D-Pad ◀] Karte 2   •   [Y / D-Pad ▼] Karte 3   •   [D-Pad ▶] Karte 4   •   [RB] Karte 5", 11, FontStyle.Bold, new Color(0.52f, 0.90f, 1f), TextAnchor.MiddleCenter);
            _augCtrlFooterObj.SetActive(false);
            _augmentPickerPanel.SetActive(false);

            _augmentQueuedBadgeObj = CreateRoundedBox("AugmentQueuedBadge", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(280f, 26f), new Color(0.14f, 0.10f, 0.04f, 0.92f), ProceduralAssetFactory.UiRoundedPillSprite, borderAlpha: 0.25f);
            _augmentQueuedBadgeText = CreateText("AugmentQueuedTxt", _augmentQueuedBadgeObj.transform, Vector2.zero, new Vector2(264f, 22f), "AUGMENT BEREIT (NACH KAMPF)", 11, FontStyle.Bold, new Color(1f, 0.84f, 0.28f), TextAnchor.MiddleCenter);
            _augmentQueuedBadgeObj.SetActive(false);

            // Top-Right: Minimap with compass + Telemetry Pills
            GameObject mapFrame = CreateRoundedBox("MinimapFrame", _hudPanel.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-122, -122), new Vector2(214, 214), new Color(0.05f, 0.06f, 0.09f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, addShadow: true);
            GameObject mapRawObj = new GameObject("MinimapRaw");
            mapRawObj.transform.SetParent(mapFrame.transform, false);
            var rawRt = mapRawObj.AddComponent<RectTransform>();
            rawRt.sizeDelta = new Vector2(192, 192);
            var rawImg = mapRawObj.AddComponent<RawImage>();
            rawImg.color = new Color(1f, 1f, 1f, 0.96f);
            _minimap = gameObject.AddComponent<MinimapRenderer>();
            _minimap.Initialize(rawImg, _font);
            GameObject northChip = CreateRoundedBox("NorthChip", mapFrame.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(24f, 16f), new Color(0.08f, 0.10f, 0.14f, 0.98f), ProceduralAssetFactory.UiRoundedPillSprite);
            CreateText("NorthTxt", northChip.transform, Vector2.zero, new Vector2(22f, 16f), "N", 10, FontStyle.Bold, new Color(0.96f, 0.78f, 0.28f), TextAnchor.MiddleCenter);

            GameObject fpsPill = CreateRoundedBox("FpsPill", _hudPanel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -24), new Vector2(92, 24), new Color(0.05f, 0.06f, 0.09f, 0.90f), ProceduralAssetFactory.UiRoundedPillSprite);
            _fpsText = CreateText("FpsText", fpsPill.transform, Vector2.zero, new Vector2(84, 22), "FPS: 60", 12, FontStyle.Bold, new Color(0.72f, 0.96f, 0.64f, 0.96f), TextAnchor.MiddleCenter);
            _showFps = PlayerPrefs.GetInt("CR_ShowFps", 1) == 1;
            fpsPill.SetActive(_showFps);

            // Top-Left: Team Roster Cards (Duo/Trio/Squad)
            for (int m = 0; m < 3; m++)
            {
                GameObject mCard = CreateRoundedBox($"MateCard_{m}", _hudPanel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(124f, -60f - m * 36f), new Vector2(208f, 30f), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedPillSprite, addShadow: true);
                _mateCards[m] = mCard;
                _mateNames[m] = CreateText($"MateName_{m}", mCard.transform, new Vector2(-46f, 6f), new Vector2(104f, 16f), "", 11, FontStyle.Bold, new Color(0.86f, 0.94f, 1.0f), TextAnchor.MiddleLeft);
                GameObject mHpBg = CreateRoundedBox($"MateHpBg_{m}", mCard.transform, new Vector2(0f, -6f), new Vector2(182f, 6f), new Color(0.03f, 0.04f, 0.06f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
                mHpBg.AddComponent<Mask>().showMaskGraphic = true;
                _mateHpFills[m] = CreateFillBar(mHpBg.transform, new Color(0.24f, 0.82f, 0.42f));
                GameObject mShBg = CreateRoundedBox($"MateShBg_{m}", mCard.transform, new Vector2(46f, 6f), new Vector2(84f, 5f), new Color(0.03f, 0.04f, 0.06f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
                mShBg.AddComponent<Mask>().showMaskGraphic = true;
                _mateShieldFills[m] = CreateFillBar(mShBg.transform, new Color(0.96f, 0.28f, 0.74f));
                mCard.SetActive(false);
            }

            GameObject infoStrip = CreateRoundedBox("ZoneInfoBox", _hudPanel.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-122, -264), new Vector2(214, 62), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, addShadow: true);
            _zoneInfoBox = infoStrip;
            _zoneTimerText = CreateText("ZoneTimer", infoStrip.transform, new Vector2(0, 14), new Vector2(198, 22), "Phase 1 • 0:25", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            GameObject aliveChip = CreateRoundedBox("AliveChip", infoStrip.transform, new Vector2(-50, -13), new Vector2(96, 22), new Color(0.96f, 0.78f, 0.22f, 0.18f), ProceduralAssetFactory.UiRoundedPillSprite);
            _aliveText = CreateText("AliveTxt", aliveChip.transform, Vector2.zero, new Vector2(88, 20), "50 Übrig", 12, FontStyle.Bold, new Color(0.98f, 0.86f, 0.34f), TextAnchor.MiddleCenter);
            GameObject killsChip = CreateRoundedBox("KillsChip", infoStrip.transform, new Vector2(50, -13), new Vector2(96, 22), new Color(0.92f, 0.30f, 0.32f, 0.20f), ProceduralAssetFactory.UiRoundedPillSprite);
            _killsText = CreateText("KillsTxt", killsChip.transform, Vector2.zero, new Vector2(88, 20), "0 Kills", 12, FontStyle.Bold, new Color(0.96f, 0.94f, 0.96f), TextAnchor.MiddleCenter);

            // Top-Right FFA Live Scoreboard (replaces ZoneInfoBox directly beneath Minimap in FFA mode)
            _ffaScoreboardBox = CreateRoundedBox("FfaScoreboardBox", _hudPanel.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-122, -322), new Vector2(214, 178), new Color(0.05f, 0.06f, 0.09f, 0.93f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.16f, addShadow: true);
            GameObject ffaHeaderPill = CreateRoundedBox("FfaHeaderPill", _ffaScoreboardBox.transform, new Vector2(0, 68), new Vector2(198, 26), new Color(0.94f, 0.56f, 0.14f, 0.22f), ProceduralAssetFactory.UiRoundedPillSprite);
            _ffaScoreHeaderText = CreateText("FfaHeaderTxt", ffaHeaderPill.transform, Vector2.zero, new Vector2(190, 22), "FFA  •  #1  •  0 Pkt", 12, FontStyle.Bold, new Color(0.98f, 0.82f, 0.34f), TextAnchor.MiddleCenter);
            _ffaScoreBodyText = CreateText("FfaBodyTxt", _ffaScoreboardBox.transform, new Vector2(0, -14), new Vector2(196, 128), "", 12, FontStyle.Bold, new Color(0.90f, 0.93f, 0.97f), TextAnchor.UpperLeft);
            _ffaScoreboardBox.SetActive(false);

            // Top-Left: Kill Feed with readable shadow
            _killFeedText = CreateText("KillFeed", _hudPanel.transform, new Vector2(0, 0), new Vector2(440, 120), "", 14, FontStyle.Bold, new Color(0.95f, 0.96f, 0.98f, 0.92f), TextAnchor.UpperLeft);
            var kfRt = _killFeedText.GetComponent<RectTransform>();
            kfRt.anchorMin = new Vector2(0, 1);
            kfRt.anchorMax = new Vector2(0, 1);
            kfRt.anchoredPosition = new Vector2(240, -196);
            var kfShadow = _killFeedText.gameObject.AddComponent<Shadow>();
            kfShadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            kfShadow.effectDistance = new Vector2(1f, -1f);

            // Center-Bottom: Rounded [E] Prompt & Pill Action Cast Bar
            _interactPromptBox = CreateRoundedBox("InteractPrompt", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 132), new Vector2(420, 40), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedPillSprite, addShadow: true);
            _interactPromptText = CreateText("PromptTxt", _interactPromptBox.transform, Vector2.zero, new Vector2(394, 34), "[E] Kiste öffnen", 15, FontStyle.Bold, new Color(1f, 0.88f, 0.35f), TextAnchor.MiddleCenter);
            _interactPromptBox.SetActive(false);

            _actionBarRoot = CreateRoundedBox("ActionBar", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 84), new Vector2(276, 26), new Color(0.05f, 0.06f, 0.09f, 0.94f), ProceduralAssetFactory.UiRoundedPillSprite, addShadow: true);
            _actionBarRoot.AddComponent<Mask>().showMaskGraphic = true;
            _actionBarFill = CreateFillBar(_actionBarRoot.transform, new Color(0.95f, 0.80f, 0.25f));
            _actionBarText = CreateText("ActionTxt", _actionBarRoot.transform, Vector2.zero, new Vector2(256, 22), "Nachladen...", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _actionBarRoot.SetActive(false);

            // Bottom-Left: Pro Dark Vitals Card with tagged pill bars
            GameObject vitals = CreateRoundedBox("Vitals", _hudPanel.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(222, 56), new Vector2(404, 72), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, addShadow: true);
            _vitalsBgImg = vitals.GetComponent<Image>();

            CreateText("OvTag", vitals.transform, new Vector2(-166, 23), new Vector2(46, 12), "OV", 10, FontStyle.Bold, new Color(0.86f, 0.56f, 1f), TextAnchor.MiddleLeft);
            GameObject overBg = CreateRoundedBox("OvershieldBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22, 23), new Vector2(326, 7), new Color(0.02f, 0.03f, 0.05f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            overBg.AddComponent<Mask>().showMaskGraphic = true;
            _overshieldFill = CreateFillBar(overBg.transform, new Color(0.86f, 0.42f, 1.00f, 1f));
            _overshieldFill.fillAmount = 0f;

            CreateText("ShdTag", vitals.transform, new Vector2(-166, 7), new Vector2(46, 16), "SHD", 11, FontStyle.Bold, new Color(0.98f, 0.44f, 0.82f), TextAnchor.MiddleLeft);
            GameObject shieldBg = CreateRoundedBox("ShieldBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22, 7), new Vector2(326, 16), new Color(0.02f, 0.03f, 0.05f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            shieldBg.AddComponent<Mask>().showMaskGraphic = true;
            _shieldFill = CreateFillBar(shieldBg.transform, new Color(0.96f, 0.28f, 0.74f));
            _shieldText = CreateText("ShieldVal", shieldBg.transform, Vector2.zero, new Vector2(314, 16), "0 / 100", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            CreateText("HpTag", vitals.transform, new Vector2(-166, -16), new Vector2(46, 18), "HP", 12, FontStyle.Bold, new Color(0.36f, 0.90f, 0.48f), TextAnchor.MiddleLeft);
            GameObject hpBg = CreateRoundedBox("HpBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22, -16), new Vector2(326, 20), new Color(0.02f, 0.03f, 0.05f, 0.95f), ProceduralAssetFactory.UiRoundedPillSprite);
            hpBg.AddComponent<Mask>().showMaskGraphic = true;
            _hpFill = CreateFillBar(hpBg.transform, new Color(0.24f, 0.78f, 0.34f));
            _hpText = CreateText("HpVal", hpBg.transform, Vector2.zero, new Vector2(314, 18), "100 / 100", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Bottom-Right: Active Weapon Pill + Rounded 5-Slot Hotbar
            _activeWeaponPill = CreateRoundedBox("ActiveWeaponPill", _hudPanel.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-148, 114), new Vector2(256, 30), new Color(0.05f, 0.06f, 0.09f, 0.92f), ProceduralAssetFactory.UiRoundedPillSprite, addShadow: true);
            GameObject rDot = CreateRoundedBox("ActiveDot", _activeWeaponPill.transform, new Vector2(-112, 0), new Vector2(10, 10), Color.white, ProceduralAssetFactory.UiRoundedPillSprite);
            _activeWeaponRarityDot = rDot.GetComponent<Image>();
            _activeWeaponNameText = CreateText("ActiveWName", _activeWeaponPill.transform, new Vector2(-24, 0), new Vector2(154, 24), "", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            _activeWeaponAmmoText = CreateText("ActiveWAmmo", _activeWeaponPill.transform, new Vector2(82, 0), new Vector2(76, 24), "", 13, FontStyle.Bold, new Color(0.98f, 0.86f, 0.36f), TextAnchor.MiddleRight);

            GameObject hotbar = CreateBox("Hotbar", _hudPanel.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-254, 54), new Vector2(468, 88), Color.clear);
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                int slotIdx = i;
                float x = (i - 2) * 92f;
                GameObject slotGo = CreateRoundedBox($"Slot_{i}", hotbar.transform, new Vector2(x, 0), new Vector2(84, 78), new Color(0.05f, 0.06f, 0.09f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, addShadow: true);
                _slotRts[i] = slotGo.GetComponent<RectTransform>();
                _slotBg[i] = slotGo.GetComponent<Image>();
                var slotOutline = slotGo.AddComponent<Outline>();
                slotOutline.effectColor = new Color(0.28f, 0.32f, 0.38f, 0.55f);
                slotOutline.effectDistance = new Vector2(1.8f, 1.8f);
                _slotOutline[i] = slotOutline;

                var clickHandler = slotGo.AddComponent<HotbarSlotClickHandler>();
                clickHandler.Init(() =>
                {
                    if (_boundPlayer != null) _boundPlayer.Inventory.SelectSlot(slotIdx);
                }, () =>
                {
                    if (_boundPlayer != null)
                        _boundPlayer.Inventory.SwapSlots(_boundPlayer.Inventory.activeSlotIndex, slotIdx);
                });

                GameObject auraGo = CreateBox("RarityAura", slotGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(72, 54), Color.clear);
                _slotRarityAura[i] = auraGo.GetComponent<Image>();
                _slotRarityAura[i].sprite = ProceduralAssetFactory.SoftGlowSprite;
                _slotRarityAura[i].raycastTarget = false;

                GameObject bar = CreateRoundedBox("Rarity", slotGo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(68, 5), Color.clear, ProceduralAssetFactory.UiRoundedPillSprite);
                _slotRarityBar[i] = bar.GetComponent<Image>();

                GameObject iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(slotGo.transform, false);
                var iconRt = iconGo.AddComponent<RectTransform>();
                iconRt.sizeDelta = new Vector2(62, 34);
                iconRt.anchoredPosition = new Vector2(0, 3);
                _slotIcon[i] = iconGo.AddComponent<Image>();
                _slotIcon[i].preserveAspect = true;
                _slotIcon[i].enabled = false;

                GameObject keyChip = CreateRoundedBox($"KeyChip_{i}", slotGo.transform, new Vector2(-28, 26), new Vector2(18, 17), new Color(0.04f, 0.05f, 0.08f, 0.85f), ProceduralAssetFactory.UiRoundedPillSprite);
                _slotKeyChipObjs[i] = keyChip;
                _slotKeyChipTexts[i] = CreateText($"Key_{i}", keyChip.transform, Vector2.zero, new Vector2(22, 16), (i + 1).ToString(), 10, FontStyle.Bold, new Color(0.82f, 0.86f, 0.92f), TextAnchor.MiddleCenter);
                _slotAmmoText[i] = CreateText($"Ammo_{i}", slotGo.transform, new Vector2(14, 25), new Vector2(48, 18), "", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleRight);
                _slotNameText[i] = CreateText($"Name_{i}", slotGo.transform, new Vector2(0, -21), new Vector2(78, 20), "", 10, FontStyle.Normal, new Color(0.88f, 0.90f, 0.92f), TextAnchor.MiddleCenter);
            }

            _hotbarCtrlBarObj = CreateRoundedBox("HotbarCtrlBar", _hudPanel.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-384f, 114f), new Vector2(204f, 26f), new Color(0.05f, 0.06f, 0.09f, 0.90f), ProceduralAssetFactory.UiRoundedPillSprite);
            _hotbarCtrlBarText = CreateText("HotbarCtrlTxt", _hotbarCtrlBarObj.transform, Vector2.zero, new Vector2(192f, 22f), "[LB/RB] Slot  •  [X] Nachl.", 10, FontStyle.Bold, new Color(0.74f, 0.88f, 1f), TextAnchor.MiddleCenter);
            _hotbarCtrlBarObj.SetActive(false);
        }

        // =====================================================================
        // 5-SLOT INVENTORY MANAGEMENT OVERLAY (TAB / I)
        // =====================================================================
        private void BuildInventoryPanel()
        {
            _inventoryPanel = CreateRoundedBox("InventoryPanel", _canvas.transform, Vector2.zero, new Vector2(716, 498), new Color(0.09f, 0.11f, 0.15f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f, addShadow: true);
            _invTitleText = CreateText("InvTitle", _inventoryPanel.transform, new Vector2(0, 212), new Vector2(660, 36), "INVENTAR & AUGMENTS (TAB zum Schließen)", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _invHintText = CreateText("InvHint", _inventoryPanel.transform, new Vector2(0, 182), new Vector2(660, 24), "Klicke auf zwei Slots um sie zu tauschen (Rechtsklick in Hotbar tauscht direkt)", 13, FontStyle.Normal, new Color(0.72f, 0.76f, 0.82f), TextAnchor.MiddleCenter);

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                int slotIdx = i;
                float x = (i - 2) * 128f;
                GameObject sBox = CreateRoundedBox($"InvSlot_{i}", _inventoryPanel.transform, new Vector2(x, 94), new Vector2(114, 114), new Color(0.16f, 0.19f, 0.25f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
                _invSlotBg[i] = sBox.GetComponent<Image>();

                var btn = sBox.AddComponent<Button>();
                btn.onClick.AddListener(() => OnInventorySlotClicked(slotIdx));

                GameObject ic = new GameObject("Icon");
                ic.transform.SetParent(sBox.transform, false);
                var rt = ic.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(76, 44);
                rt.anchoredPosition = new Vector2(0, 10);
                _invSlotIcon[i] = ic.AddComponent<Image>();
                _invSlotIcon[i].preserveAspect = true;
                _invSlotIcon[i].enabled = false;

                _invSlotLabel[i] = CreateText($"InvLbl_{i}", sBox.transform, new Vector2(0, -34), new Vector2(106, 36), "Leer", 12, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);

                CreateButton($"DropBtn_{i}", _inventoryPanel.transform, new Vector2(x, 22), new Vector2(104, 28), "Ablegen", 13, new Color(0.45f, 0.22f, 0.22f), Color.white, () =>
                {
                    if (_boundPlayer != null)
                    {
                        _boundPlayer.Inventory.DropSlot(slotIdx, _boundPlayer.transform.position);
                        _selectedSwapIndex = -1;
                        RefreshInventoryModal();
                    }
                });
            }

            _invAmmoSummaryText = CreateText("AmmoSummary", _inventoryPanel.transform, new Vector2(-170, -68), new Vector2(310, 104), "", 13, FontStyle.Normal, new Color(0.85f, 0.88f, 0.92f), TextAnchor.UpperLeft);
            _invWeaponStatsText = CreateText("StatsSummary", _inventoryPanel.transform, new Vector2(155, -68), new Vector2(350, 114), "", 12, FontStyle.Normal, new Color(0.88f, 0.92f, 0.96f), TextAnchor.UpperLeft);
            _invAugmentsText = CreateText("AugmentsSummary", _inventoryPanel.transform, new Vector2(0, -172), new Vector2(660, 104), "", 12, FontStyle.Normal, new Color(0.98f, 0.86f, 0.42f), TextAnchor.UpperLeft);
            _inventoryPanel.SetActive(false);
        }

        private void OnInventorySlotClicked(int idx)
        {
            if (_boundPlayer == null) return;
            SoundLibrary.PlayUi("crate_tick", 0.22f, 0.04f);
            if (_selectedSwapIndex < 0)
            {
                _selectedSwapIndex = idx;
            }
            else
            {
                _boundPlayer.Inventory.SwapSlots(_selectedSwapIndex, idx);
                _selectedSwapIndex = -1;
            }
            RefreshInventoryModal();
        }

        // =====================================================================
        // VICTORY / ELIMINATION END SCREEN
        // =====================================================================
        private void BuildGlobalMapAndPause()
        {
            // Global Map (M)
            _globalMapPanel = CreateRoundedBox("GlobalMapPanel", _canvas.transform, Vector2.zero, new Vector2(566f, 596f), new Color(0.08f, 0.10f, 0.14f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f, addShadow: true);
            _globalMapTitleText = CreateText("GlobalMapTitle", _globalMapPanel.transform, new Vector2(0f, 272f), new Vector2(520f, 32f), "KARTE (M)", 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            GameObject gMapRaw = new GameObject("GlobalMapRaw");
            gMapRaw.transform.SetParent(_globalMapPanel.transform, false);
            var gRt = gMapRaw.AddComponent<RectTransform>();
            gRt.anchoredPosition = new Vector2(0f, -12f);
            gRt.sizeDelta = new Vector2(520f, 520f);
            var gImg = gMapRaw.AddComponent<RawImage>();
            _minimap?.SetGlobalMapImage(gImg);
            _globalMapPanel.SetActive(false);

            // Orbital Strike Tactical Target Map Panel
            _orbitalMapPanel = CreateRoundedBox("OrbitalMapPanel", _canvas.transform, Vector2.zero, new Vector2(580f, 650f), new Color(0.06f, 0.08f, 0.12f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.22f, addShadow: true);
            var orbOut = _orbitalMapPanel.AddComponent<Outline>();
            orbOut.effectColor = new Color(1f, 0.26f, 0.38f, 0.65f);
            orbOut.effectDistance = new Vector2(2f, 2f);
            CreateText("OrbitalMapTitle", _orbitalMapPanel.transform, new Vector2(0f, 294f), new Vector2(540f, 30f), "ORBITAL-SCHLAG", 19, FontStyle.Bold, new Color(1f, 0.36f, 0.44f), TextAnchor.MiddleCenter);
            _orbitalSubtitleText = CreateText("OrbitalMapSub", _orbitalMapPanel.transform, new Vector2(0f, 265f), new Vector2(540f, 24f), "Bis zu 3 Ziele wählen (0/3)", 13, FontStyle.Bold, new Color(0.84f, 0.90f, 0.96f), TextAnchor.MiddleCenter);

            GameObject oMapRawGo = new GameObject("OrbitalMapRaw");
            oMapRawGo.transform.SetParent(_orbitalMapPanel.transform, false);
            _orbitalMapRect = oMapRawGo.AddComponent<RectTransform>();
            _orbitalMapRect.anchoredPosition = new Vector2(0f, -2f);
            _orbitalMapRect.sizeDelta = new Vector2(OrbitalMapSizePx, OrbitalMapSizePx);
            _orbitalMapRaw = oMapRawGo.AddComponent<RawImage>();
            _minimap?.SetOrbitalMapImage(_orbitalMapRaw);
            var oClick = oMapRawGo.AddComponent<OrbitalMapClickHandler>();
            oClick.Init(this, _orbitalMapRect);

            for (int i = 0; i < 3; i++)
            {
                GameObject mk = new GameObject($"OrbitalMarker_{i}");
                mk.transform.SetParent(oMapRawGo.transform, false);
                var mkRt = mk.AddComponent<RectTransform>();
                mkRt.sizeDelta = new Vector2(46f, 46f);
                var ringImg = mk.AddComponent<Image>();
                ringImg.sprite = ProceduralAssetFactory.CircleOutlineSprite;
                ringImg.color = new Color(1f, 0.26f, 0.42f, 0.96f);
                ringImg.raycastTarget = false;

                GameObject fillGo = new GameObject("Inner");
                fillGo.transform.SetParent(mk.transform, false);
                var fRt = fillGo.AddComponent<RectTransform>();
                fRt.sizeDelta = new Vector2(22f, 22f);
                var fImg = fillGo.AddComponent<Image>();
                fImg.sprite = ProceduralAssetFactory.CircleSprite;
                fImg.color = new Color(1f, 0.20f, 0.36f, 0.55f);
                fImg.raycastTarget = false;

                CreateText($"Num_{i}", mk.transform, Vector2.zero, new Vector2(26f, 26f), (i + 1).ToString(), 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                mk.SetActive(false);
                _orbitalMarkerObjs[i] = mk;
                _orbitalMarkerRts[i] = mkRt;
            }

            _orbitalCursorObj = new GameObject("OrbitalCtrlCursor");
            _orbitalCursorObj.transform.SetParent(oMapRawGo.transform, false);
            _orbitalCursorRt = _orbitalCursorObj.AddComponent<RectTransform>();
            _orbitalCursorRt.sizeDelta = new Vector2(30f, 30f);
            var cImg = _orbitalCursorObj.AddComponent<Image>();
            cImg.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            cImg.color = new Color(0.32f, 0.94f, 1f, 0.95f);
            cImg.raycastTarget = false;
            CreateText("OrbitalCursorPlus", _orbitalCursorObj.transform, Vector2.zero, new Vector2(24f, 24f), "+", 18, FontStyle.Bold, new Color(0.32f, 0.94f, 1f), TextAnchor.MiddleCenter);
            _orbitalCursorObj.SetActive(false);

            CreateButton("OrbitalClearBtn", _orbitalMapPanel.transform, new Vector2(-182f, -286f), new Vector2(146f, 38f), "Zurücksetzen", 14, new Color(0.24f, 0.28f, 0.36f), Color.white, ClearOrbitalTargets);
            var orbCancelBtn = CreateButton("OrbitalCancelBtn", _orbitalMapPanel.transform, new Vector2(-14f, -286f), new Vector2(146f, 38f), "Abbrechen [ESC]", 13, new Color(0.48f, 0.20f, 0.24f), Color.white, CloseOrbitalStrikeMap);
            _orbitalCancelBtnText = orbCancelBtn.GetComponentInChildren<Text>();
            _orbitalConfirmBtn = CreateButton("OrbitalFireBtn", _orbitalMapPanel.transform, new Vector2(166f, -286f), new Vector2(178f, 38f), "FEUER FREI (0/3)", 14, new Color(0.86f, 0.22f, 0.32f), Color.white, LaunchOrbitalStrikes);
            _orbitalConfirmBtnText = _orbitalConfirmBtn.GetComponentInChildren<Text>();
            _orbitalMapPanel.SetActive(false);

            // Pause & Settings Menu (ESC / Start)
            _pausePanel = CreateRoundedBox("PausePanel", _canvas.transform, Vector2.zero, new Vector2(368f, 378f), new Color(0.10f, 0.12f, 0.17f, 0.96f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f, addShadow: true);
            _pausePanelRt = _pausePanel.GetComponent<RectTransform>();

            GameObject pauseTopGroup = new GameObject("PauseTopGroup");
            pauseTopGroup.transform.SetParent(_pausePanel.transform, false);
            _pauseTopGroupRt = pauseTopGroup.AddComponent<RectTransform>();
            _pauseTopGroupRt.anchoredPosition = Vector2.zero;
            _pauseTopGroupRt.sizeDelta = Vector2.zero;

            CreateText("PauseTitle", _pauseTopGroupRt, new Vector2(0f, 122f), new Vector2(340f, 36f), "PAUSE & EINSTELLUNGEN", 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            float savedVol = PlayerPrefs.GetFloat("CR_Volume", 1f);
            AudioListener.volume = savedVol;
            _pauseVolLbl = CreateText("VolLbl", _pauseTopGroupRt, new Vector2(0f, 68f), new Vector2(300f, 24f), $"Lautstärke: {Mathf.RoundToInt(savedVol * 100f)}%", 14, FontStyle.Bold, new Color(0.86f, 0.90f, 0.94f), TextAnchor.MiddleCenter);
            CreateButton("VolDown", _pauseTopGroupRt, new Vector2(-95f, 34f), new Vector2(85f, 32f), "- 15%", 14, new Color(0.24f, 0.28f, 0.34f), Color.white, () =>
            {
                float v = Mathf.Clamp01(AudioListener.volume - 0.15f);
                AudioListener.volume = v;
                PlayerPrefs.SetFloat("CR_Volume", v);
                PlayerPrefs.Save();
                RefreshOptionsValueLabels();
            });
            CreateButton("VolUp", _pauseTopGroupRt, new Vector2(95f, 34f), new Vector2(85f, 32f), "+ 15%", 14, new Color(0.24f, 0.28f, 0.34f), Color.white, () =>
            {
                float v = Mathf.Clamp01(AudioListener.volume + 0.15f);
                AudioListener.volume = v;
                PlayerPrefs.SetFloat("CR_Volume", v);
                PlayerPrefs.Save();
                RefreshOptionsValueLabels();
            });

            // Controller Sensitivity & Quick Legend (visible while a controller is connected/active)
            _pauseCtrlSensGroup = CreateRoundedBox("PauseCtrlSensGroup", _pausePanel.transform, new Vector2(0f, 42f), new Vector2(348f, 92f), new Color(0.06f, 0.08f, 0.12f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            float savedSens = InputAdapter.ControllerSensitivity;
            _pauseCtrlSensLabel = CreateText("CtrlSensLbl", _pauseCtrlSensGroup.transform, new Vector2(0f, 28f), new Vector2(320f, 22f), $"Controller-Sens: {Mathf.RoundToInt(savedSens * 100f)}%", 13, FontStyle.Bold, new Color(0.46f, 0.90f, 1f), TextAnchor.MiddleCenter);

            CreateButton("SensDown", _pauseCtrlSensGroup.transform, new Vector2(-132f, 0f), new Vector2(44f, 24f), "-10%", 11, new Color(0.22f, 0.26f, 0.34f), Color.white, () => StepControllerSens(-0.10f));
            _pauseCtrlSensSlider = CreateUiSlider("CtrlSensSlider", _pauseCtrlSensGroup.transform, new Vector2(0f, 0f), new Vector2(204f, 20f), InputAdapter.MinControllerSensitivity, InputAdapter.MaxControllerSensitivity, savedSens, val =>
            {
                if (_syncingCtrlSlider) return;
                InputAdapter.SetControllerSensitivity(val);
                RefreshOptionsValueLabels();
                if (_pauseCtrlSensLabel != null)
                    _pauseCtrlSensLabel.text = $"Controller-Sens: {Mathf.RoundToInt(InputAdapter.ControllerSensitivity * 100f)}%";
            });
            CreateButton("SensUp", _pauseCtrlSensGroup.transform, new Vector2(132f, 0f), new Vector2(44f, 24f), "+10%", 11, new Color(0.22f, 0.26f, 0.34f), Color.white, () => StepControllerSens(0.10f));
            _pauseCtrlLegendText = CreateText("CtrlLegend", _pauseCtrlSensGroup.transform, new Vector2(0f, -28f), new Vector2(334f, 22f), "[A] Dash • [B] Aufheben • [X] Nachladen • [Y] Inventar", 10, FontStyle.Bold, new Color(0.76f, 0.84f, 0.92f), TextAnchor.MiddleCenter);
            _pauseCtrlSensGroup.SetActive(false);

            var kbBtn = CreateButton("KeybindsBtn", _pausePanel.transform, new Vector2(0f, 4f), new Vector2(260f, 36f), "Tastenbelegung", 14, new Color(0.22f, 0.44f, 0.72f), Color.white, () =>
            {
                OpenKeybindPanel(InputAdapter.IsUsingController);
            });
            _pauseKeybindsBtnRt = kbBtn.GetComponent<RectTransform>();

            var fpsBtn = CreateButton("FpsToggle", _pausePanel.transform, new Vector2(0f, -42f), new Vector2(260f, 36f), "FPS-Anzeige umschalten", 14, new Color(0.24f, 0.28f, 0.34f), Color.white, () =>
            {
                _showFps = !_showFps;
                PlayerPrefs.SetInt("CR_ShowFps", _showFps ? 1 : 0);
                PlayerPrefs.Save();
                if (_fpsText != null) _fpsText.transform.parent.gameObject.SetActive(_showFps);
                RefreshOptionsValueLabels();
            });
            _pauseFpsBtnRt = fpsBtn.GetComponent<RectTransform>();

            var resBtn = CreateButton("ResumeBtn", _pausePanel.transform, new Vector2(0f, -94f), new Vector2(260f, 40f), "Weiterspielen", 16, new Color(0.22f, 0.65f, 0.38f), Color.white, () => _pausePanel.SetActive(false));
            _pauseResumeBtnRt = resBtn.GetComponent<RectTransform>();
            _pauseResumeBtnText = resBtn.GetComponentInChildren<Text>();

            var leaveBtn = CreateButton("LeaveBtn", _pausePanel.transform, new Vector2(0f, -144f), new Vector2(260f, 36f), "Match verlassen", 15, new Color(0.62f, 0.22f, 0.22f), Color.white, () =>
            {
                CloseKeybindPanel();
                _pausePanel.SetActive(false);
                GameManager.Instance.ReturnToLobby(disconnectIfClient: true);
            });
            _pauseLeaveBtnRt = leaveBtn.GetComponent<RectTransform>();
            _pausePanel.SetActive(false);
            RefreshPauseSettingsLayout(force: true);
            RefreshKeybindPrompts();
        }

        private void BuildEndScreen()
        {
            _endPanel = CreatePanel("EndPanel", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.03f, 0.05f, 0.08f, 0.86f));

            GameObject glowObj = CreateBox("VictoryGlow", _endPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(680f, 680f), new Color(1f, 0.78f, 0.18f, 0.22f));
            _endVictoryGlow = glowObj.GetComponent<Image>();
            _endVictoryGlow.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _endVictoryGlow.raycastTarget = false;

            GameObject card = CreateRoundedBox("EndCard", _endPanel.transform, Vector2.zero, new Vector2(560, 552), new Color(0.10f, 0.12f, 0.17f, 0.97f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.15f, addShadow: true);
            _endCardRt = card.GetComponent<RectTransform>();
            _endCardCg = card.AddComponent<CanvasGroup>();

            GameObject banner = CreateRoundedBox("Banner", card.transform, new Vector2(0, 210), new Vector2(524, 92), new Color(0.94f, 0.66f, 0.16f), ProceduralAssetFactory.UiRoundedCardSprite);
            _endBannerImg = banner.GetComponent<Image>();
            banner.AddComponent<Mask>().showMaskGraphic = true;

            // Diagonal moving Shine beam clipped inside banner
            GameObject shineObj = CreateBox("BannerShine", banner.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, 0f), new Vector2(180f, 180f), Color.white);
            var shineImg = shineObj.GetComponent<Image>();
            shineImg.sprite = ProceduralAssetFactory.UiShineSweepSprite;
            shineImg.raycastTarget = false;
            _endShineRt = shineObj.GetComponent<RectTransform>();

            _endTitleText = CreateText("EndTitle", banner.transform, Vector2.zero, new Vector2(500, 80), "VICTORY ROYALE!", 38, FontStyle.Bold, new Color(0.08f, 0.08f, 0.10f), TextAnchor.MiddleCenter);
            var endTitleShadow = _endTitleText.gameObject.AddComponent<Shadow>();
            endTitleShadow.effectColor = new Color(1f, 1f, 1f, 0.22f);
            endTitleShadow.effectDistance = new Vector2(0f, -1.5f);

            // Crown emblem sitting proudly above card banner in Victory mode
            _endVictoryCrown = new GameObject("VictoryCrown");
            _endVictoryCrown.transform.SetParent(card.transform, false);
            var cRt = _endVictoryCrown.AddComponent<RectTransform>();
            cRt.anchoredPosition = new Vector2(0f, 280f);
            cRt.sizeDelta = new Vector2(74f, 74f);
            var cImg = _endVictoryCrown.AddComponent<Image>();
            cImg.sprite = ProceduralAssetFactory.UiCrownSprite;
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;

            _endSubtitleText = CreateText("EndSub", card.transform, new Vector2(0, 136), new Vector2(490, 34), "", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Ranked Progress / Decrease Bar (only shown in Ranked mode)
            _endRankedRoot = CreateRoundedBox("EndRankedBox", card.transform, new Vector2(0f, 94f), new Vector2(486f, 44f), new Color(0.06f, 0.08f, 0.12f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f);
            _endRankedLabel = CreateText("EndRankedLbl", _endRankedRoot.transform, new Vector2(0f, 10f), new Vector2(464f, 20f), "RANKED", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            GameObject rBarBg = CreateRoundedBox("EndRankedBarBg", _endRankedRoot.transform, new Vector2(0f, -10f), new Vector2(452f, 12f), new Color(0.03f, 0.04f, 0.07f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            rBarBg.AddComponent<Mask>().showMaskGraphic = true;
            _endRankedFill = CreateFillBar(rBarBg.transform, new Color(0.96f, 0.76f, 0.22f));
            _endRankedRoot.SetActive(false);

            // Player Level & XP Progress Box
            _endXpRoot = CreateRoundedBox("EndXpBox", card.transform, new Vector2(0f, 38f), new Vector2(486f, 52f), new Color(0.06f, 0.08f, 0.12f, 0.94f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.12f);
            _endXpLabel = CreateText("EndXpLbl", _endXpRoot.transform, new Vector2(-72f, 12f), new Vector2(316f, 18f), "LEVEL 1  •  +0 XP", 12, FontStyle.Bold, new Color(0.46f, 0.90f, 1f), TextAnchor.MiddleLeft);
            _endXpLabel.resizeTextForBestFit = true;
            _endXpLabel.resizeTextMinSize = 8;
            _endXpLabel.resizeTextMaxSize = 12;
            _endXpLevelUpText = CreateText("EndXpLvUp", _endXpRoot.transform, new Vector2(158f, 12f), new Vector2(148f, 18f), "0 / 100 XP", 11, FontStyle.Bold, new Color(0.96f, 0.84f, 0.30f), TextAnchor.MiddleRight);
            _endXpLevelUpText.resizeTextForBestFit = true;
            _endXpLevelUpText.resizeTextMinSize = 8;
            _endXpLevelUpText.resizeTextMaxSize = 11;
            GameObject xpBarBg = CreateRoundedBox("EndXpBarBg", _endXpRoot.transform, new Vector2(0f, -11f), new Vector2(452f, 12f), new Color(0.03f, 0.04f, 0.07f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            xpBarBg.AddComponent<Mask>().showMaskGraphic = true;
            _endXpFill = CreateFillBar(xpBarBg.transform, new Color(0.30f, 0.84f, 0.96f));

            // 5 sleek rounded stat cards (3 top + 2 bottom)
            _endKillsValText = CreateEndStatBox(card.transform, -162f, "KILLS / ASSISTS", new Color(0.96f, 0.42f, 0.36f), -36f, 88f);
            _endDmgValText = CreateEndStatBox(card.transform, 0f, "SCHADEN", new Color(0.42f, 0.84f, 1.0f), -36f, 88f);
            _endTimeValText = CreateEndStatBox(card.transform, 162f, "ÜBERLEBENSZEIT", new Color(0.96f, 0.78f, 0.28f), -36f, 88f);
            _endAccValText = CreateEndStatBox(card.transform, -84f, "TREFFERQUOTE", new Color(0.46f, 0.92f, 0.56f), -118f, 68f);
            _endChestsValText = CreateEndStatBox(card.transform, 84f, "KISTEN", new Color(0.86f, 0.54f, 1.0f), -118f, 68f);

            _endSpectateBtn = CreateButton("SpectateBtn", card.transform, new Vector2(-168f, -216f), new Vector2(152f, 46f), "ZUSCHAUEN", 15, new Color(0.24f, 0.48f, 0.78f), Color.white, () =>
            {
                _endPanel.SetActive(false);
                _hudPanel.SetActive(true);
            }).gameObject;
            _endRetryBtn = CreateButton("NextTryBtn", card.transform, new Vector2(0f, -216f), new Vector2(168f, 46f), "NÄCHSTER VERSUCH", 15, new Color(0.18f, 0.78f, 0.42f), new Color(0.06f, 0.12f, 0.08f), () =>
            {
                if (_endAnimCoroutine != null) { StopCoroutine(_endAnimCoroutine); _endAnimCoroutine = null; }
                if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
                GameManager.Instance.RestartMatchInstant();
            }).gameObject;
            _endBackLobbyBtn = CreateButton("BackLobbyBtn", card.transform, new Vector2(168f, -216f), new Vector2(156f, 46f), "ZUR LOBBY", 15, new Color(0.94f, 0.66f, 0.16f), new Color(0.09f, 0.10f, 0.12f), () =>
            {
                if (_endAnimCoroutine != null) { StopCoroutine(_endAnimCoroutine); _endAnimCoroutine = null; }
                if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
                GameManager.Instance.ReturnToLobby();
            }).gameObject;
        }

        private Text CreateEndStatBox(Transform parent, float x, string label, Color accent, float y = -26f, float height = 92f)
        {
            GameObject box = CreateRoundedBox($"Stat_{label}", parent, new Vector2(x, y), new Vector2(150f, height), new Color(0.07f, 0.09f, 0.13f, 0.92f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.10f);
            CreateText("Lbl", box.transform, new Vector2(0f, height * 0.24f), new Vector2(140f, 20f), label, 11, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            return CreateText("Val", box.transform, new Vector2(0f, -height * 0.14f), new Vector2(140f, 34f), "0", height < 80f ? 20 : 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        }

        // =====================================================================
        // STATE TRANSITIONS & LIVE UPDATES
        // =====================================================================
        public void ShowLobby()
        {
            Cursor.visible = true;
            HideCrateModal();
            _lobbyPanel.SetActive(true);
            _guidePanel.SetActive(false);
            if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.SetActive(false);
            if (_itemCustomPanel != null) _itemCustomPanel.SetActive(false);
            if (_questsPanel != null) _questsPanel.SetActive(false);
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            CloseCoinStorePanel();
            CloseKeybindPanel();
            if (_shootingRangeBar != null) _shootingRangeBar.SetActive(false);
            if (_spectatorBannerObj != null) _spectatorBannerObj.SetActive(false);
            if (_augmentPickerPanel != null) _augmentPickerPanel.SetActive(false);
            if (_ffaScoreboardBox != null) _ffaScoreboardBox.SetActive(false);
            if (_zoneInfoBox != null) _zoneInfoBox.SetActive(true);
            _hudPanel.SetActive(false);
            _inventoryPanel.SetActive(false);
            if (_globalMapPanel != null) _globalMapPanel.SetActive(false);
            if (_orbitalMapPanel != null) CloseOrbitalStrikeMap();
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
            _endPanel.SetActive(false);
            if (_dropBannerRoot != null) _dropBannerRoot.SetActive(false);
            if (_dropFadeCurtain != null) _dropFadeCurtain.gameObject.SetActive(false);
            if (_earthShaftRoot != null) _earthShaftRoot.SetActive(false);
            _killFeedLines.Clear();
            RefreshCareerStats();
            RefreshRankedPanel();
            RefreshLeftShopPanel();
            RefreshOnlinePanel();
            RefreshLobbyProgressionStrip();
            _lastActiveMenuRoot = null;
            _savedLobbyFocus = null;
            _currentMenuFocus = null;
            if (_lobbyCtrlHintObj != null)
                _lobbyCtrlHintObj.SetActive(InputAdapter.IsControllerAvailable);
            if (_lobbyFlyInCoroutine != null) StopCoroutine(_lobbyFlyInCoroutine);
            _lobbyFlyInCoroutine = StartCoroutine(LobbyFlyInRoutine());
        }

        private System.Collections.IEnumerator LobbyFlyInRoutine()
        {
            if (_lobbyCardRt == null || _sidePanelRt == null) yield break;
            // Hauptmenü liegt vorne vor linkem & rechtem Panel, Modals bleiben darüber
            _lobbyCardRt.SetAsLastSibling();
            if (_guidePanel != null) _guidePanel.transform.SetAsLastSibling();
            if (_lobbyBrowserPanel != null) _lobbyBrowserPanel.transform.SetAsLastSibling();
            if (_itemCustomPanel != null) _itemCustomPanel.transform.SetAsLastSibling();
            if (_questsPanel != null) _questsPanel.transform.SetAsLastSibling();
            if (_mainOptionsPanel != null) _mainOptionsPanel.transform.SetAsLastSibling();

            Vector2 cardEnd = new Vector2(0f, 0f);
            Vector2 cardStart = new Vector2(0f, -960f);
            Vector2 sideEnd = new Vector2(468f * MainMenuUiScale, 0f);
            Vector2 leftEnd = new Vector2(-468f * MainMenuUiScale, 0f);

            _lobbyCardRt.anchoredPosition = cardStart;
            _sidePanelRt.anchoredPosition = cardEnd;
            _sidePanelRt.gameObject.SetActive(false);
            if (_leftShopPanelRt != null)
            {
                _leftShopPanelRt.anchoredPosition = cardEnd;
                _leftShopPanelRt.gameObject.SetActive(false);
            }

            // 0. Schwarz-Fade-In zum Hintergrund-Match
            GameObject blackFadeObj = CreatePanel("LobbyIntroBlackFade", _lobbyPanel.transform, Vector2.zero, Vector2.one, Color.black);
            Image blackImg = blackFadeObj.GetComponent<Image>();
            blackImg.raycastTarget = false;
            blackFadeObj.transform.SetAsLastSibling();

            float elapsed = 0f;
            const float fadeDur = 0.55f;
            while (elapsed < fadeDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDur);
                blackImg.color = new Color(0f, 0f, 0f, 1f - t * t);
                yield return null;
            }
            Destroy(blackFadeObj);

            // 1. Hauptmenü fliegt von unten hoch
            elapsed = 0f;
            const float cardDur = 0.36f;
            while (elapsed < cardDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / cardDur);
                float ease = 1f - Mathf.Pow(1f - t, 3.2f);
                _lobbyCardRt.anchoredPosition = Vector2.Lerp(cardStart, cardEnd, ease);
                yield return null;
            }
            _lobbyCardRt.anchoredPosition = cardEnd;

            // 2. Linkes Panel fliegt unter dem Hauptmenü hervor
            if (_leftShopPanelRt != null)
            {
                _leftShopPanelRt.gameObject.SetActive(true);
                elapsed = 0f;
                const float sideDur = 0.26f;
                while (elapsed < sideDur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / sideDur);
                    float ease = 1f - Mathf.Pow(1f - t, 3.0f);
                    _leftShopPanelRt.anchoredPosition = Vector2.Lerp(cardEnd, leftEnd, ease);
                    yield return null;
                }
                _leftShopPanelRt.anchoredPosition = leftEnd;
            }

            // 3. Rechtes Panel fliegt unter dem Hauptmenü hervor
            _sidePanelRt.gameObject.SetActive(true);
            elapsed = 0f;
            const float rightDur = 0.26f;
            while (elapsed < rightDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / rightDur);
                float ease = 1f - Mathf.Pow(1f - t, 3.0f);
                _sidePanelRt.anchoredPosition = Vector2.Lerp(cardEnd, sideEnd, ease);
                yield return null;
            }
            _sidePanelRt.anchoredPosition = sideEnd;
            _lobbyFlyInCoroutine = null;
        }

        public void ShowDropTransition(string zoneName)
        {
            if (_dropFadeOutCoroutine != null)
            {
                StopCoroutine(_dropFadeOutCoroutine);
                _dropFadeOutCoroutine = null;
            }

            if (_dropFadeCurtain == null)
            {
                GameObject curtainObj = CreatePanel("DropFadeCurtain", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.06f, 1f));
                _dropFadeCurtain = curtainObj.GetComponent<Image>();
                _dropFadeCurtain.raycastTarget = false;
            }
            _dropFadeCurtain.gameObject.SetActive(true);
            _dropFadeCurtain.color = new Color(0.03f, 0.04f, 0.06f, 0.96f);

            if (_earthShaftRoot == null)
            {
                _earthShaftRoot = CreatePanel("EarthShaftOverlay", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.08f, 0.05f, 0.03f, 0.92f));
                _earthShaftRoot.GetComponent<Image>().raycastTarget = false;
                _earthShaftCg = _earthShaftRoot.AddComponent<CanvasGroup>();

                // Side rock walls framing the vertical drill shaft
                CreatePanel("ShaftWallLeft", _earthShaftRoot.transform, new Vector2(0f, 0f), new Vector2(0.18f, 1f), new Color(0.14f, 0.10f, 0.07f, 0.96f)).GetComponent<Image>().raycastTarget = false;
                CreatePanel("ShaftWallRight", _earthShaftRoot.transform, new Vector2(0.82f, 0f), new Vector2(1f, 1f), new Color(0.14f, 0.10f, 0.07f, 0.96f)).GetComponent<Image>().raycastTarget = false;

                Color[] strataCols =
                {
                    new Color(0.32f, 0.21f, 0.12f, 0.85f), // Humus / Topsoil
                    new Color(0.26f, 0.17f, 0.10f, 0.85f), // Lehm
                    new Color(0.22f, 0.20f, 0.19f, 0.88f), // Schiefer
                    new Color(0.17f, 0.17f, 0.20f, 0.90f), // Basalt
                    new Color(0.24f, 0.19f, 0.14f, 0.85f), // Sandstein
                    new Color(0.14f, 0.15f, 0.18f, 0.90f)  // Tiefen-Gestein
                };
                for (int i = 0; i < _earthStrataRts.Length; i++)
                {
                    GameObject band = CreateBox($"StrataBand_{i}", _earthShaftRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -450f + i * 190f), new Vector2(1400f, 74f), strataCols[i]);
                    band.GetComponent<Image>().raycastTarget = false;
                    _earthStrataRts[i] = band.GetComponent<RectTransform>();
                }
            }
            _earthShaftRoot.SetActive(true);
            if (_earthShaftCg != null) _earthShaftCg.alpha = 1f;

            if (_dropBannerRoot == null)
            {
                _dropBannerRoot = CreateRoundedBox("DropBanner", _canvas.transform, new Vector2(0f, 185f), new Vector2(468f, 78f), new Color(0.07f, 0.09f, 0.13f, 0.90f), ProceduralAssetFactory.UiRoundedCardSprite, borderAlpha: 0.14f, addShadow: true);
                _dropTitleText = CreateText("DropTitle", _dropBannerRoot.transform, new Vector2(0f, 13f), new Vector2(440f, 34f), "", 21, FontStyle.Bold, new Color(0.38f, 0.86f, 1f), TextAnchor.MiddleCenter);
                _dropAltitudeText = CreateText("DropAlt", _dropBannerRoot.transform, new Vector2(0f, -17f), new Vector2(440f, 24f), "", 14, FontStyle.Bold, new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleCenter);
            }

            _dropBannerRoot.SetActive(true);
            _dropTitleText.text = zoneName.ToUpper();
            _dropAltitudeText.text = "TIEFE: -0 m";
        }

        public void UpdateDropTransition(float progress, int depthMeters)
        {
            // Scroll Earth/Rock strata upward rapidly while plunging through the earth (0.0 -> 0.58)
            if (_earthShaftRoot != null && _earthShaftRoot.activeSelf)
            {
                float scrollOffset = progress * 2200f;
                for (int i = 0; i < _earthStrataRts.Length; i++)
                {
                    if (_earthStrataRts[i] == null) continue;
                    float baseY = -520f + i * 190f + scrollOffset;
                    float wrappedY = Mathf.Repeat(baseY + 570f, 1140f) - 570f;
                    _earthStrataRts[i].anchoredPosition = new Vector2(0f, wrappedY);
                }

                if (_earthShaftCg != null)
                {
                    float shaftAlpha = progress < 0.42f ? 1f : Mathf.Clamp01(1f - (progress - 0.42f) / 0.18f);
                    _earthShaftCg.alpha = shaftAlpha;
                    if (shaftAlpha <= 0.01f) _earthShaftRoot.SetActive(false);
                }
            }

            if (_dropFadeCurtain != null)
            {
                float alpha = progress < 0.55f ? Mathf.Lerp(0.85f, 0.25f, progress / 0.55f) : Mathf.Lerp(0.25f, 0f, (progress - 0.55f) / 0.22f);
                _dropFadeCurtain.color = new Color(0.02f, 0.02f, 0.04f, alpha);
                if (alpha <= 0.01f && _dropFadeCurtain.gameObject.activeSelf)
                    _dropFadeCurtain.gameObject.SetActive(false);
            }
            if (_dropAltitudeText != null)
            {
                _dropAltitudeText.text = $"TIEFE: -{depthMeters} m";
            }
        }

        public void FinishDropTransition()
        {
            if (_dropFadeCurtain != null) _dropFadeCurtain.gameObject.SetActive(false);
            if (_earthShaftRoot != null) _earthShaftRoot.SetActive(false);
            if (_dropAltitudeText != null) _dropAltitudeText.text = "GELANDET";
            if (_dropBannerRoot != null)
                _dropFadeOutCoroutine = StartCoroutine(HideDropBannerDelayed(1.25f));
        }

        private System.Collections.IEnumerator HideDropBannerDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_dropBannerRoot != null) _dropBannerRoot.SetActive(false);
            _dropFadeOutCoroutine = null;
        }

        public void ShowGameplay(CharacterEntity player)
        {
            _boundPlayer = player;
            _boundPlayerController = player != null ? player.GetComponent<PlayerController>() : null;
            _lastDispHp = -1;
            _lastDispShield = -1;
            _lastDispOv = -1;
            _lastDispOvSec = -1;
            _lastDispAlive = -1;
            _lastDispKills = -1;
            _lastDispAssists = -1;
            _lastDispZoneSec = -1;
            _lastDispZonePhase = -1;
            _lastInteractPrompt = null;
            HideCrateModal();
            CloseKeybindPanel();
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            _lobbyPanel.SetActive(false);
            _hudPanel.SetActive(true);
            _inventoryPanel.SetActive(false);
            if (_globalMapPanel != null) _globalMapPanel.SetActive(false);
            if (_orbitalMapPanel != null) CloseOrbitalStrikeMap();
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
            _endPanel.SetActive(false);
            _killFeedLines.Clear();
            _killFeedText.text = "";
            _vignetteAlpha = 0f;
            _vitalsFlashTimer = 0f;
            _hitmarkerTimer = 0f;
            if (_damageVignetteImg != null) _damageVignetteImg.color = new Color(0.88f, 0.10f, 0.10f, 0f);
            if (_hitmarkerImg != null) _hitmarkerImg.enabled = false;
            if (_overshieldFill != null) _overshieldFill.fillAmount = 0f;
            _lastActiveId = null;
            _lastActiveAmmo = -1;
            _lastActiveReserve = -1;
            bool isArenaBoard = GameManager.Instance != null && (GameManager.Instance.IsFfaMode || GameManager.Instance.IsTdmMode);
            if (_zoneInfoBox != null) _zoneInfoBox.SetActive(!isArenaBoard);
            if (_ffaScoreboardBox != null) _ffaScoreboardBox.SetActive(isArenaBoard);
            if (_tdmStreakBarObj != null) _tdmStreakBarObj.SetActive(GameManager.Instance != null && GameManager.Instance.IsTdmMode);
            HideAugmentPicker();
            _ffaScoreRefreshTimer = 0f;
            if (isArenaBoard) RefreshFfaScoreboard();

            if (_killFeedText != null && GameManager.Instance != null)
            {
                float kfY = (isArenaBoard || GameManager.Instance.SelectedTeamMode == TeamMode.Solo) ? -64f : -178f;
                _killFeedText.GetComponent<RectTransform>().anchoredPosition = new Vector2(240f, kfY);
            }
            if (_boundPlayer != null)
            {
                _boundPlayer.Inventory.OnInventoryChanged += RefreshHotbar;
                RefreshHotbar();
                RefreshSquadRosterHud();
            }
            RefreshControllerUiPrompts(force: true);
        }

        public void ShowShootingRangeHud()
        {
            HideCrateModal();
            CloseKeybindPanel();
            if (_mainOptionsPanel != null) _mainOptionsPanel.SetActive(false);
            _lobbyPanel.SetActive(false);
            _hudPanel.SetActive(true);
            _inventoryPanel.SetActive(false);
            if (_globalMapPanel != null) _globalMapPanel.SetActive(false);
            if (_orbitalMapPanel != null) CloseOrbitalStrikeMap();
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
            _endPanel.SetActive(false);
            if (_ffaScoreboardBox != null) _ffaScoreboardBox.SetActive(false);
            if (_tdmStreakBarObj != null) _tdmStreakBarObj.SetActive(false);
            HideAugmentPicker();
            if (_zoneInfoBox != null) _zoneInfoBox.SetActive(true);
            if (_shootingRangeBar != null) _shootingRangeBar.SetActive(true);
            if (_spectatorBannerObj != null) _spectatorBannerObj.SetActive(false);
            _boundPlayer = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
            _boundPlayerController = _boundPlayer != null ? _boundPlayer.GetComponent<PlayerController>() : null;
            ApplyRangeWeaponSelection();
            RefreshControllerUiPrompts(force: true);
        }

        private void CycleRangeWeapon(int dir)
        {
            var all = WeaponDatabase.Instance.weapons;
            if (all == null || all.Count == 0) return;
            for (int step = 0; step < all.Count; step++)
            {
                _rangeWeaponIdx = (_rangeWeaponIdx + dir + all.Count) % all.Count;
                var candidate = all[_rangeWeaponIdx];
                if (candidate != null && ItemCustomizationSystem.IsWeaponEnabled(candidate.id))
                    break;
            }
            ApplyRangeWeaponSelection();
        }

        private void CycleRangeRarity()
        {
            var all = WeaponDatabase.Instance.weapons;
            var curDef = (all != null && all.Count > 0) ? all[_rangeWeaponIdx % all.Count] : null;
            if (curDef != null && curDef.isRelic)
            {
                _rangeRarityIdx = (int)ItemRarity.Relic;
                ApplyRangeWeaponSelection();
                return;
            }

            for (int step = 0; step < 7; step++)
            {
                _rangeRarityIdx = (_rangeRarityIdx + 1) % 7;
                if (ItemCustomizationSystem.IsRarityEnabled((ItemRarity)_rangeRarityIdx))
                    break;
            }
            ApplyRangeWeaponSelection();
        }

        private void ApplyRangeWeaponSelection()
        {
            var all = WeaponDatabase.Instance.weapons;
            if (all == null || all.Count == 0 || _boundPlayer == null) return;

            int enabledCount = ItemCustomizationSystem.CountEnabledWeapons(all);
            if (enabledCount == 0)
            {
                _boundPlayer.Inventory.slots[0].Clear();
                _boundPlayer.Inventory.SelectSlot(0);
                _boundPlayer.Inventory.NotifyChanged();
                _boundPlayer.RefreshEquippedVisual();
                if (_rangeWeaponLabel != null)
                {
                    _rangeWeaponLabel.text = "Alle Waffen deaktiviert";
                    _rangeWeaponLabel.color = new Color(0.92f, 0.44f, 0.36f);
                }
                return;
            }

            var def = all[_rangeWeaponIdx % all.Count];
            if (def == null || !ItemCustomizationSystem.IsWeaponEnabled(def.id))
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && ItemCustomizationSystem.IsWeaponEnabled(all[i].id))
                    {
                        _rangeWeaponIdx = i;
                        def = all[i];
                        break;
                    }
                }
            }
            if (def.isRelic)
            {
                _rangeRarityIdx = (int)ItemRarity.Relic;
            }
            else if ((ItemRarity)_rangeRarityIdx == ItemRarity.Relic || !ItemCustomizationSystem.IsRarityEnabled((ItemRarity)_rangeRarityIdx))
            {
                _rangeRarityIdx = (int)ItemCustomizationSystem.GetHighestEnabledRarity(includeRelic: false);
            }

            var rar = (ItemRarity)_rangeRarityIdx;
            var slot0 = _boundPlayer.Inventory.slots[0];
            slot0.itemType = SlotItemType.Weapon;
            slot0.itemId = def.id;
            slot0.rarity = rar;
            slot0.ammoInMag = def.UsesPercentageDurability ? 100 : Mathf.Max(1, def.magazineSize);
            slot0.relicCharge = def.UsesPercentageDurability ? 100f : 0f;
            slot0.stackCount = 1;
            _boundPlayer.Inventory.SelectSlot(0);
            _boundPlayer.Inventory.NotifyChanged();
            _boundPlayer.RefreshEquippedVisual();
            if (_rangeWeaponLabel != null)
            {
                _rangeWeaponLabel.text = $"{def.displayName} • {RarityUtility.GetGermanName(rar)}";
                _rangeWeaponLabel.color = RarityUtility.GetColor(rar);
            }
        }

        public void ShowAugmentPicker(List<AugmentId> options, CharacterEntity player)
        {
            if (_augmentPickerPanel == null || options == null || options.Count < 1 || player == null) return;
            if (player.IsHumanPlayer && !player.CanShowAugmentPickerNow())
            {
                HideAugmentPicker();
                return;
            }
            for (int i = 0; i < 5; i++)
            {
                bool hasOpt = i < options.Count;
                if (_augCardBg[i] != null)
                    _augCardBg[i].gameObject.SetActive(hasOpt);
                if (!hasOpt) continue;

                var def = AugmentDatabase.Get(options[i]);
                int curRank = player.GetAugmentRank(options[i]);
                if (_augTitleText[i] != null)
                {
                    _augTitleText[i].text = def.title;
                    _augTitleText[i].color = def.accentColor;
                }
                if (_augDescText[i] != null)
                    _augDescText[i].text = def.description;
                if (_augRankText[i] != null)
                {
                    _augRankText[i].text = curRank <= 0 ? "NEU" : $"Stufe {curRank} → {curRank + 1}";
                    _augRankText[i].color = curRank <= 0 ? new Color(0.45f, 0.95f, 0.65f) : new Color(1f, 0.82f, 0.26f);
                }
                if (_augCardBg[i] != null)
                    _augCardBg[i].color = Color.Lerp(new Color(0.13f, 0.15f, 0.20f, 0.96f), def.accentColor, 0.12f);
            }
            _augmentPickerPanel.SetActive(true);
            RefreshControllerUiPrompts(force: true);
            SoundLibrary.PlayUi("rank_up", 0.40f, 0.04f);
        }

        public void HideAugmentPicker()
        {
            if (_augmentPickerPanel != null)
                _augmentPickerPanel.SetActive(false);
        }

        public void TriggerDamageDirectionIndicator(Vector2 attackerWorldPos)
        {
            _damageSourceWorldPos = attackerWorldPos;
            _damageDirTimer = 0.85f;
        }

        public void TriggerKillBanner(string victimName, int totalKills, int ffaCoinsEarned = 0)
        {
            if (_killBannerObj == null) return;
            _lastKillBannerTime = Time.unscaledTime;
            _killBannerBg.color = new Color(0.10f, 0.11f, 0.15f, 0.94f);
            _killBannerTitleText.text = "ELIMINIERT!";
            _killBannerTitleText.color = new Color(1f, 0.82f, 0.24f);
            bool isFfa = GameManager.Instance != null && GameManager.Instance.IsFfaMode;
            _killBannerSubText.text = (isFfa && ffaCoinsEarned > 0)
                ? $"{victimName}  •  {totalKills} Kills  •  +{ffaCoinsEarned} {(ffaCoinsEarned == 1 ? "Coin" : "Coins")}"
                : $"{victimName}  •  {totalKills} Kills";
            if (_killBannerCoroutine != null) StopCoroutine(_killBannerCoroutine);
            _killBannerCoroutine = StartCoroutine(KillBannerPopRoutine());
        }

        public void TriggerAssistBanner(string victimName, int totalAssists, int ffaCoinsEarned = 0)
        {
            if (_killBannerObj == null) return;
            if (Time.unscaledTime - _lastKillBannerTime < 0.85f) return;
            _killBannerBg.color = new Color(0.08f, 0.14f, 0.20f, 0.94f);
            _killBannerTitleText.text = "ASSIST!";
            _killBannerTitleText.color = new Color(0.38f, 0.88f, 1.0f);
            bool isFfa = GameManager.Instance != null && GameManager.Instance.IsFfaMode;
            string assistWord = totalAssists == 1 ? "Assist" : "Assists";
            _killBannerSubText.text = (isFfa && ffaCoinsEarned > 0)
                ? $"{victimName}  •  {totalAssists} {assistWord}  •  +{ffaCoinsEarned} {(ffaCoinsEarned == 1 ? "Coin" : "Coins")}"
                : $"{victimName}  •  {totalAssists} {assistWord}";
            if (_killBannerCoroutine != null) StopCoroutine(_killBannerCoroutine);
            _killBannerCoroutine = StartCoroutine(KillBannerPopRoutine());
        }

        public void ShowKillstreakUnlockedBanner(TdmKillstreakDef def)
        {
            if (_killBannerObj == null) return;
            _killBannerBg.color = Color.Lerp(new Color(0.10f, 0.12f, 0.18f, 0.96f), def.accentColor, 0.22f);
            _killBannerTitleText.text = $"{def.killsRequired}er KILLSTREAK: {def.title.ToUpper()}!";
            _killBannerTitleText.color = def.accentColor;
            string keyLabel = InputAdapter.GetPromptTag(BindableAction.Killstreak);
            _killBannerSubText.text = $"Drücke {keyLabel} oder klicke oben zum Aktivieren";
            if (_killBannerCoroutine != null) StopCoroutine(_killBannerCoroutine);
            _killBannerCoroutine = StartCoroutine(KillBannerPopRoutine());
        }

        public void TriggerDeathBanner(string killerName)
        {
            if (_killBannerObj == null) return;
            _killBannerBg.color = new Color(0.24f, 0.07f, 0.09f, 0.95f);
            _killBannerTitleText.text = "WEGGERATZT!";
            _killBannerTitleText.color = new Color(1f, 0.34f, 0.30f);
            _killBannerSubText.text = $"Eliminiert von {killerName}";
            if (_killBannerCoroutine != null) StopCoroutine(_killBannerCoroutine);
            _killBannerCoroutine = StartCoroutine(KillBannerPopRoutine());
        }

        private System.Collections.IEnumerator KillBannerPopRoutine()
        {
            _killBannerObj.SetActive(true);
            _killBannerCg.alpha = 1f;
            float t = 0f;
            const float popDur = 0.22f;
            while (t < popDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / popDur);
                float sc = p < 0.65f ? Mathf.Lerp(0.55f, 1.12f, p / 0.65f) : Mathf.Lerp(1.12f, 1.0f, (p - 0.65f) / 0.35f);
                _killBannerRt.localScale = new Vector3(sc, sc, 1f);
                yield return null;
            }
            _killBannerRt.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(1.45f);
            float fade = 0f;
            while (fade < 0.35f)
            {
                fade += Time.unscaledDeltaTime;
                _killBannerCg.alpha = Mathf.Clamp01(1f - fade / 0.35f);
                yield return null;
            }
            _killBannerObj.SetActive(false);
            _killBannerCoroutine = null;
        }

        public void ShowEndScreen(bool victory, int placement, string killerName, int kills, float dmgDealt, float survivalSeconds, int shotsFired = 0, int shotsHit = 0, int chestsOpened = 0, int assists = 0)
        {
            if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
            Cursor.visible = true;
            if (_orbitalMapPanel != null) CloseOrbitalStrikeMap();
            _hudPanel.SetActive(false);
            _inventoryPanel.SetActive(false);
            _endPanel.SetActive(true);

            bool isTdmEnd = GameManager.Instance != null && GameManager.Instance.IsTdmMode;
            bool isDomEnd = GameManager.Instance != null && GameManager.Instance.IsDominationMode;
            bool isGunGameEnd = GameManager.Instance != null && GameManager.Instance.IsGunGameMode;
            int ffaTarget = GameManager.Instance != null ? GameManager.Instance.FfaKillTarget : 0;
            bool isFfaTargetEnd = !isTdmEnd && !isGunGameEnd && ffaTarget > 0;
            int tdmTarget = GameManager.Instance != null ? GameManager.Instance.TdmVictoryTarget : GameManager.TdmKillTarget;
            string boostTag = CosmeticShopSystem.LastBoosterUsed > 1 ? $" ({CosmeticShopSystem.LastBoosterUsed}x Boost)" : "";
            string betTag = CosmeticShopSystem.LastBetStake > 0
                ? (CosmeticShopSystem.LastBetWon ? $" • Wette +{CosmeticShopSystem.LastBetPayout}!" : $" • Wette -{CosmeticShopSystem.LastBetStake}")
                : "";
            string winDetail = (victory && CosmeticShopSystem.LastWinBonusCoins > 0 && (isGunGameEnd || isFfaTargetEnd))
                ? $" (inkl. +{CosmeticShopSystem.LastWinBonusCoins} Win)"
                : "";
            string coinTag = CosmeticShopSystem.LastEarnedCoins > 0
                ? $"  •  +{CosmeticShopSystem.LastEarnedCoins} Coins{winDetail}{boostTag}{betTag}"
                : (!string.IsNullOrEmpty(betTag) ? $"  •  0 Coins{betTag}" : "");

            if (victory)
            {
                _endBannerImg.color = new Color(0.96f, 0.70f, 0.16f);
                _endTitleText.text = isDomEnd
                    ? "ZONEN-SIEG!"
                    : (isTdmEnd ? "TEAM-SIEG!" : (isGunGameEnd ? "GUNGAME-SIEG!" : (isFfaTargetEnd ? "FFA-SIEG!" : "VICTORY ROYALE!")));
                _endTitleText.color = new Color(0.08f, 0.08f, 0.10f);
                _endSubtitleText.text = isDomEnd
                    ? $"{(string.IsNullOrEmpty(killerName) ? "Dein Team" : killerName)} gewinnt ({tdmTarget} Pkt){coinTag}"
                    : (isTdmEnd
                        ? $"{(string.IsNullOrEmpty(killerName) ? "Dein Team" : killerName)} gewinnt ({tdmTarget} Kills){coinTag}"
                        : (isGunGameEnd
                            ? $"{(string.IsNullOrEmpty(killerName) ? "Du" : killerName)} meistert alle {GameManager.GunGameLadder.Length} Stufen{coinTag}"
                            : (isFfaTargetEnd
                                ? $"{(string.IsNullOrEmpty(killerName) ? "Du" : killerName)} erreicht {ffaTarget} Kills{coinTag}"
                                : $"Platz #1{coinTag}")));
                if (_endVictoryCrown != null) _endVictoryCrown.SetActive(true);
                if (_endVictoryGlow != null) _endVictoryGlow.gameObject.SetActive(true);
                SoundLibrary.PlayUi("victory", 0.82f, 0.0f);
            }
            else
            {
                _endBannerImg.color = new Color(0.72f, 0.22f, 0.24f);
                _endTitleText.text = $"PLATZ #{placement}";
                _endTitleText.color = Color.white;
                _endSubtitleText.text = isDomEnd
                    ? $"{(string.IsNullOrEmpty(killerName) ? "Gegnerteam" : killerName)} gewinnt ({tdmTarget} Pkt){coinTag}"
                    : (isTdmEnd
                        ? $"{(string.IsNullOrEmpty(killerName) ? "Gegnerteam" : killerName)} gewinnt ({tdmTarget} Kills){coinTag}"
                        : (isGunGameEnd
                            ? $"{(string.IsNullOrEmpty(killerName) ? "Gegner" : killerName)} gewinnt Gungame{coinTag}"
                            : (isFfaTargetEnd
                                ? $"{(string.IsNullOrEmpty(killerName) ? "Gegner" : killerName)} erreicht {ffaTarget} Kills{coinTag}"
                                : (string.IsNullOrEmpty(killerName) ? "Im Sturm eliminiert" : $"Eliminiert von {killerName}") + coinTag)));
                if (_endVictoryCrown != null) _endVictoryCrown.SetActive(false);
                if (_endVictoryGlow != null) _endVictoryGlow.gameObject.SetActive(false);
                SoundLibrary.PlayUi("defeat", 0.72f, 0.0f);
            }

            if (_endRetryBtn != null) _endRetryBtn.SetActive(true);
            if (_endBackLobbyBtn != null) _endBackLobbyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(168f, -216f);
            if (_endSpectateBtn != null)
                _endSpectateBtn.SetActive(!victory && GameManager.Instance != null && GameManager.Instance.SpectateTarget != null && GameManager.Instance.SpectateTarget.IsAlive);

            PopulateEndStatsAndBars(victory, kills, dmgDealt, survivalSeconds, shotsFired, shotsHit, chestsOpened, assists);
        }

        public void ShowEndlessRoundTransition(bool victory, int placement, string killerName, int kills, int roundNum, float delay, bool waitingForHostOrLobby = false)
        {
            if (_endlessTransitionCoroutine != null) { StopCoroutine(_endlessTransitionCoroutine); _endlessTransitionCoroutine = null; }
            Cursor.visible = true;
            if (_orbitalMapPanel != null) CloseOrbitalStrikeMap();
            _hudPanel.SetActive(false);
            _inventoryPanel.SetActive(false);
            _endPanel.SetActive(true);

            _endBannerImg.color = victory ? new Color(0.96f, 0.70f, 0.16f) : new Color(0.72f, 0.22f, 0.24f);
            _endTitleText.text = victory ? $"RUNDE {roundNum} GEWONNEN!" : $"RUNDE {roundNum} • #{placement}";
            _endTitleText.color = victory ? new Color(0.08f, 0.08f, 0.10f) : Color.white;
            if (_endVictoryCrown != null) _endVictoryCrown.SetActive(victory);
            if (_endVictoryGlow != null) _endVictoryGlow.gameObject.SetActive(victory);
            SoundLibrary.PlayUi(victory ? "victory" : "defeat", victory ? 0.76f : 0.66f, 0.0f);

            if (_endSpectateBtn != null) _endSpectateBtn.SetActive(false);
            if (_endRetryBtn != null) _endRetryBtn.SetActive(false);
            if (_endBackLobbyBtn != null) _endBackLobbyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -216f);

            var gm = GameManager.Instance;
            var lp = gm != null ? gm.LocalPlayer : null;
            float dmg = lp != null ? lp.DamageDealt : 0f;
            int assists = lp != null ? lp.Assists : 0;
            int sf = lp != null ? lp.ShotsFired : 0;
            int sh = lp != null ? lp.ShotsHit : 0;
            int co = lp != null ? lp.ChestsOpened : 0;
            PopulateEndStatsAndBars(victory, kills, dmg, gm != null ? Time.timeSinceLevelLoad : 0f, sf, sh, co, assists);

            if (_endlessTransitionCoroutine != null) StopCoroutine(_endlessTransitionCoroutine);
            _endlessTransitionCoroutine = StartCoroutine(EndlessTransitionCountdownRoutine(victory, roundNum, delay, waitingForHostOrLobby));
        }

        private System.Collections.IEnumerator EndlessTransitionCountdownRoutine(bool victory, int roundNum, float delay, bool waitingForHostOrLobby)
        {
            if (waitingForHostOrLobby || delay <= 0f)
            {
                if (_endSubtitleText != null)
                    _endSubtitleText.text = $"Endlos-Royale • Warte auf Rundenende für Runde {roundNum + 1}...";
                yield break;
            }

            float left = delay;
            while (left > 0f && _endPanel != null && _endPanel.activeSelf)
            {
                if (_endSubtitleText != null)
                    _endSubtitleText.text = $"Runde {roundNum + 1} startet in {left:0.0}s • Augments bleiben!";
                left -= Time.unscaledDeltaTime;
                yield return null;
            }
            _endlessTransitionCoroutine = null;
        }

        private void PopulateEndStatsAndBars(bool victory, int kills, float dmgDealt, float survivalSeconds, int shotsFired, int shotsHit, int chestsOpened, int assists)
        {
            int mins = Mathf.FloorToInt(survivalSeconds / 60f);
            int secs = Mathf.FloorToInt(survivalSeconds % 60f);
            if (_endKillsValText != null) _endKillsValText.text = $"{kills} / {assists}";
            if (_endDmgValText != null) _endDmgValText.text = Mathf.RoundToInt(dmgDealt).ToString();
            if (_endTimeValText != null) _endTimeValText.text = $"{mins:00}:{secs:00}";
            if (_endAccValText != null)
            {
                int acc = shotsFired > 0 ? Mathf.Clamp(Mathf.RoundToInt((shotsHit / (float)shotsFired) * 100f), 0, 100) : 0;
                _endAccValText.text = $"{acc}%";
            }
            if (_endChestsValText != null) _endChestsValText.text = chestsOpened.ToString();

            if (_endRankedRoot != null)
            {
                var rep = RankedSystem.LastMatchReport;
                _endRankedRoot.SetActive(rep.active);
                if (rep.active)
                {
                    string tierName = RankedSystem.GetTierDisplayName(rep.newTier).ToUpper();
                    string deltaStr = rep.delta >= 0 ? $"+{rep.delta}" : rep.delta.ToString();
                    string rankUpTag = rep.newTier > rep.oldTier ? "  •  RANG-AUFSTIEG!" : "";
                    _endRankedLabel.text = $"RANKED: {tierName}  ({rep.newPoints}/100 Pkt)   {deltaStr}{rankUpTag}";
                    _endRankedLabel.color = rep.delta < 0 ? new Color(1f, 0.42f, 0.38f) : RankedSystem.GetTierColor(rep.newTier);
                    if (_endRankedFill != null)
                    {
                        _endRankedFill.color = rep.delta < 0 ? new Color(0.92f, 0.28f, 0.28f) : RankedSystem.GetTierColor(rep.newTier);
                        _endRankedFill.fillAmount = Mathf.Clamp01(rep.oldPoints / 100f);
                        StartCoroutine(AnimateEndRankedBarRoutine(rep));
                    }
                }
            }

            if (_endXpRoot != null)
            {
                var xpRep = ProgressionQuestSystem.LastMatchReport;
                if (!xpRep.active)
                {
                    var d = ProgressionQuestSystem.Data;
                    int req = ProgressionQuestSystem.GetXpRequiredForLevel(d.level);
                    _endXpLabel.text = $"LEVEL {d.level}  •  +0 XP";
                    _endXpLevelUpText.text = $"{d.xpIntoLevel} / {req} XP";
                    _endXpLevelUpText.color = new Color(0.76f, 0.84f, 0.92f);
                    if (_endXpFill != null)
                    {
                        _endXpFill.color = new Color(0.30f, 0.84f, 0.96f);
                        _endXpFill.fillAmount = req > 0 ? Mathf.Clamp01(d.xpIntoLevel / (float)req) : 0f;
                    }
                }
                else
                {
                    string qTag = xpRep.questXpEarned > 0 ? $" (Match +{xpRep.gameplayXpEarned} / Quests +{xpRep.questXpEarned})" : "";
                    _endXpLabel.text = $"LEVEL {xpRep.newLevel}  •  +{xpRep.totalXpEarned} XP{qTag}";
                    bool leveledUp = xpRep.newLevel > xpRep.oldLevel;
                    if (leveledUp)
                    {
                        _endXpLevelUpText.text = $"LEVEL UP! {xpRep.oldLevel}→{xpRep.newLevel} (+{xpRep.coinsFromLevelUps} Coins)";
                        _endXpLevelUpText.color = new Color(1f, 0.86f, 0.28f);
                    }
                    else
                    {
                        _endXpLevelUpText.text = $"{xpRep.newXpIntoLevel} / {xpRep.newXpRequired} XP";
                        _endXpLevelUpText.color = new Color(0.84f, 0.92f, 0.98f);
                    }
                    if (_endXpFill != null)
                    {
                        _endXpFill.color = leveledUp ? new Color(1f, 0.82f, 0.24f) : new Color(0.30f, 0.84f, 0.96f);
                        _endXpFill.fillAmount = xpRep.oldXpRequired > 0 ? Mathf.Clamp01(xpRep.oldXpIntoLevel / (float)xpRep.oldXpRequired) : 0f;
                        StartCoroutine(AnimateEndXpBarRoutine(xpRep));
                    }
                }
            }

            if (_endAnimCoroutine != null) StopCoroutine(_endAnimCoroutine);
            _endAnimCoroutine = StartCoroutine(EndScreenPopAndShineRoutine(victory));
        }

        private System.Collections.IEnumerator AnimateEndXpBarRoutine(MatchXpReport rep)
        {
            if (_endXpFill == null) yield break;
            float startFill = rep.oldXpRequired > 0 ? Mathf.Clamp01(rep.oldXpIntoLevel / (float)rep.oldXpRequired) : 0f;
            float endFill = rep.newXpRequired > 0 ? Mathf.Clamp01(rep.newXpIntoLevel / (float)rep.newXpRequired) : 0f;
            yield return new WaitForSecondsRealtime(0.28f);

            if (rep.newLevel > rep.oldLevel)
            {
                float t1 = 0f;
                const float dur1 = 0.42f;
                while (t1 < dur1 && _endXpFill != null && _endPanel.activeSelf)
                {
                    t1 += Time.unscaledDeltaTime;
                    _endXpFill.fillAmount = Mathf.Lerp(startFill, 1f, Mathf.Clamp01(t1 / dur1));
                    yield return null;
                }
                startFill = 0f;
            }

            float t = 0f;
            const float dur = 0.65f;
            while (t < dur && _endXpFill != null && _endPanel.activeSelf)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                _endXpFill.fillAmount = Mathf.Lerp(startFill, endFill, p);
                yield return null;
            }
            if (_endXpFill != null) _endXpFill.fillAmount = endFill;
        }

        private System.Collections.IEnumerator AnimateEndRankedBarRoutine(RankedDeltaReport rep)
        {
            if (_endRankedFill == null) yield break;
            float startFill = Mathf.Clamp01(rep.oldPoints / 100f);
            float endFill = Mathf.Clamp01(rep.newPoints / 100f);
            yield return new WaitForSecondsRealtime(0.28f);
            float t = 0f;
            const float dur = 0.75f;
            while (t < dur && _endRankedFill != null && _endPanel.activeSelf)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                _endRankedFill.fillAmount = Mathf.Lerp(startFill, endFill, p);
                yield return null;
            }
            if (_endRankedFill != null) _endRankedFill.fillAmount = endFill;
        }

        private System.Collections.IEnumerator EndScreenPopAndShineRoutine(bool isVictory)
        {
            if (_endCardRt == null || _endCardCg == null) yield break;

            // Springy pop-in overshoot (0.50 -> 1.07 -> 1.0)
            const float popDur = 0.42f;
            float elapsed = 0f;
            _endCardCg.alpha = 0f;
            _endCardRt.localScale = new Vector3(0.50f, 0.50f, 1f);
            while (elapsed < popDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDur);
                // Elastic-style overshoot back curve
                float s = t - 1f;
                float overshoot = 1f + 2.4f * s * s * s + 1.4f * s * s;
                float sc = Mathf.LerpUnclamped(0.50f, 1.0f, overshoot);
                _endCardRt.localScale = new Vector3(sc, sc, 1f);
                _endCardCg.alpha = Mathf.Clamp01(t * 2.4f);
                yield return null;
            }
            _endCardRt.localScale = Vector3.one;
            _endCardCg.alpha = 1f;

            // Sweeping diagonal shine & golden halo pulse while EndScreen is visible
            if (_endShineRt != null)
            {
                if (!isVictory)
                {
                    _endShineRt.gameObject.SetActive(false);
                    yield break;
                }
                _endShineRt.gameObject.SetActive(true);
                float cycle = 0f;
                while (_endPanel != null && _endPanel.activeSelf)
                {
                    cycle += Time.unscaledDeltaTime;
                    float sweepT = (cycle % 2.1f) / 0.85f;
                    float sx = sweepT <= 1f ? Mathf.Lerp(-380f, 380f, sweepT) : 450f;
                    _endShineRt.anchoredPosition = new Vector2(sx, 0f);

                    if (_endVictoryGlow != null)
                    {
                        float pulse = 1.0f + Mathf.Sin(cycle * 3.2f) * 0.08f;
                        _endVictoryGlow.transform.localScale = new Vector3(pulse, pulse, 1f);
                        Color gc = _endVictoryGlow.color;
                        gc.a = 0.18f + (Mathf.Sin(cycle * 3.2f) * 0.5f + 0.5f) * 0.14f;
                        _endVictoryGlow.color = gc;
                    }
                    yield return null;
                }
            }
        }

        public void TriggerPlayerDamageFeedback(float damageAmount, bool isStorm, bool hitShield, bool isFire = false)
        {
            if (isFire)
            {
                _fireOverlayAlpha = Mathf.Max(_fireOverlayAlpha, Mathf.Clamp(0.56f + damageAmount * 0.016f, 0.60f, 0.90f));
                _vignetteAlpha = Mathf.Max(_vignetteAlpha, 0.44f);
                _vignetteColor = new Color(1.0f, 0.36f, 0.04f);
                _vitalsFlashTimer = Mathf.Max(_vitalsFlashTimer, 0.26f);
                return;
            }
            float strength = isStorm ? 0.36f : Mathf.Clamp(0.28f + damageAmount * 0.012f, 0.32f, 0.78f);
            _vignetteAlpha = Mathf.Max(_vignetteAlpha, strength);
            _vignetteColor = isStorm
                ? new Color(0.68f, 0.18f, 0.92f)
                : (hitShield ? new Color(0.96f, 0.28f, 0.74f) : new Color(0.90f, 0.10f, 0.12f));
            _vitalsFlashTimer = 0.22f;
        }

        private bool IsLocalPlayerStandingInFire()
        {
            if (_boundPlayer == null || !_boundPlayer.IsAlive || _boundPlayer.IsDropping) return false;
            Vector2 pos = _boundPlayer.transform.position;
            var zones = FireHazardZone.ActiveZones;
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i] != null && zones[i].ContainsPoint(pos))
                    return true;
            }
            return false;
        }

        public void TriggerHitmarker(bool hitShield, bool shieldBreak, bool isKill)
        {
            _hitmarkerDuration = isKill ? 0.26f : 0.17f;
            _hitmarkerTimer = _hitmarkerDuration;
            _hitmarkerBaseScale = isKill ? 1.65f : (shieldBreak ? 1.48f : 1.25f);
            _hitmarkerColor = isKill
                ? new Color(1f, 0.24f, 0.20f)
                : (shieldBreak ? new Color(1.0f, 0.42f, 0.86f) : (hitShield ? new Color(0.98f, 0.36f, 0.78f) : Color.white));
            _crosshairHitTintTimer = isKill ? 0.24f : 0.14f;
            _crosshairHitTintCol = _hitmarkerColor;
        }

        public void TriggerCrosshairRecoil(WeaponDefinition def)
        {
            if (def == null) return;
            float kick = def.category == WeaponCategory.Shotgun ? 11f
                : (def.category == WeaponCategory.SniperRifle || def.category == WeaponCategory.RocketLauncher ? 13f
                : Mathf.Clamp(3.5f + def.spreadDegrees * 0.7f, 3.5f, 9f));
            _crosshairRecoil = Mathf.Min(20f, _crosshairRecoil + kick);
        }

        public void PushKillFeed(string line)
        {
            _killFeedLines.Add(line);
            if (_killFeedLines.Count > 4) _killFeedLines.RemoveAt(0);
            if (_killFeedText != null) _killFeedText.text = string.Join("\n", _killFeedLines);
        }

        private void RefreshCareerStats()
        {
            int wins = PlayerPrefs.GetInt("CR_Wins", 0);
            int kills = PlayerPrefs.GetInt("CR_Kills", 0);
            int assists = PlayerPrefs.GetInt("CR_Assists", 0);
            int matches = PlayerPrefs.GetInt("CR_Matches", 0);
            _careerStatsText.text = $"Karriere:   {wins} Siege   •   {kills} Kills\n{assists} Assists   •   {matches} Matches";
        }

        private void Update()
        {
            InputAdapter.PollActiveDevice();
            HandleKeybindCaptureTick();
            var es = EventSystem.current;
            if (es != null)
            {
                bool wantNativeNav = !InputAdapter.IsUsingController;
                if (es.sendNavigationEvents != wantNativeNav)
                    es.sendNavigationEvents = wantNativeNav;
            }
            if (_lobbyCtrlHintObj != null && _lobbyPanel != null && _lobbyPanel.activeSelf)
            {
                bool showHint = InputAdapter.IsControllerAvailable;
                if (_lobbyCtrlHintObj.activeSelf != showHint)
                    _lobbyCtrlHintObj.SetActive(showHint);
            }
            UpdateMenuNavigationAndFocusRing();

            bool isSpectatingDefeat = GameManager.Instance != null && GameManager.Instance.State == GameState.Defeat && _endPanel != null && !_endPanel.activeSelf;
            if (GameManager.Instance == null || (GameManager.Instance.State != GameState.Playing && !isSpectatingDefeat) || _boundPlayer == null)
            {
                if (!Cursor.visible) Cursor.visible = true;
                return;
            }

            RefreshControllerUiPrompts();
            RefreshPauseSettingsLayout();

            if (InputAdapter.GetMapToggleDown() && _globalMapPanel != null && !IsOrbitalMapOpen && (_keybindPanel == null || !_keybindPanel.activeSelf))
            {
                _globalMapPanel.SetActive(!_globalMapPanel.activeSelf);
            }
            if (InputAdapter.GetCancelDown())
            {
                if (_keybindPanel != null && _keybindPanel.activeSelf)
                    CloseKeybindPanel();
                else if (IsOrbitalMapOpen)
                    CloseOrbitalStrikeMap();
                else if (_globalMapPanel != null && _globalMapPanel.activeSelf)
                    _globalMapPanel.SetActive(false);
                else if (_pausePanel != null)
                {
                    _pausePanel.SetActive(!_pausePanel.activeSelf);
                    if (_pausePanel.activeSelf)
                    {
                        RefreshPauseSettingsLayout(force: true);
                        RefreshControllerUiPrompts(force: true);
                    }
                }
            }
            else if (InputAdapter.IsUsingController && InputAdapter.GetControllerBackDown())
            {
                if (_keybindPanel != null && _keybindPanel.activeSelf)
                    CloseKeybindPanel();
                else if (IsOrbitalMapOpen)
                    CloseOrbitalStrikeMap();
                else if (_globalMapPanel != null && _globalMapPanel.activeSelf)
                    _globalMapPanel.SetActive(false);
                else if (_pausePanel != null && _pausePanel.activeSelf)
                    _pausePanel.SetActive(false);
            }

            if (IsOrbitalMapOpen)
                UpdateOrbitalMapOverlay();

            if (_showFps && _fpsText != null)
            {
                _fpsFrames++;
                _fpsTimer += Time.unscaledDeltaTime;
                if (_fpsTimer >= 0.4f)
                {
                    int fps = Mathf.RoundToInt(_fpsFrames / _fpsTimer);
                    _fpsText.text = $"FPS: {fps}";
                    _fpsFrames = 0;
                    _fpsTimer = 0f;
                }
            }

            // Roguelike Augment Popup Combat Gating: close on combat start, reopen when combat clears
            bool blockAugmentModal = !_boundPlayer.CanShowAugmentPickerNow() ||
                                     (_pausePanel != null && _pausePanel.activeSelf) ||
                                     (_keybindPanel != null && _keybindPanel.activeSelf) ||
                                     (_globalMapPanel != null && _globalMapPanel.activeSelf) ||
                                     (_inventoryPanel != null && _inventoryPanel.activeSelf) ||
                                     IsOrbitalMapOpen;
            if (IsAugmentPickerOpen && blockAugmentModal)
            {
                HideAugmentPicker();
                _augmentCombatReopenAt = Time.unscaledTime + 0.55f;
            }
            else if (!IsAugmentPickerOpen && _boundPlayer.PendingAugmentChoices > 0 && !blockAugmentModal &&
                     Time.unscaledTime >= _augmentCombatReopenAt &&
                     !(GameManager.Instance != null && (GameManager.Instance.IsTdmMode || GameManager.Instance.IsShootingRange || GameManager.Instance.IsLobbyDemo)))
            {
                _boundPlayer.EnsurePendingAugmentOffer();
                ShowAugmentPicker(_boundPlayer.CurrentAugmentOffer, _boundPlayer);
            }
            if (_augmentQueuedBadgeObj != null)
            {
                bool showQueuedBadge = !IsAugmentPickerOpen && _boundPlayer.PendingAugmentChoices > 0 && _boundPlayer.IsAlive &&
                    !(GameManager.Instance != null && (GameManager.Instance.IsTdmMode || GameManager.Instance.IsShootingRange || GameManager.Instance.IsLobbyDemo));
                if (_augmentQueuedBadgeObj.activeSelf != showQueuedBadge)
                    _augmentQueuedBadgeObj.SetActive(showQueuedBadge);
                if (showQueuedBadge && _augmentQueuedBadgeText != null)
                {
                    _augmentQueuedBadgeText.text = _boundPlayer.PendingAugmentChoices > 1
                        ? $"{_boundPlayer.PendingAugmentChoices} AUGMENTE BEREIT (NACH KAMPF)"
                        : "AUGMENT BEREIT (NACH KAMPF)";
                }
            }

            // Update Damage Vignette, Continuous Burn Vignette & Vitals Flash
            if (_damageVignetteImg != null)
            {
                if (_vignetteAlpha > 0.002f)
                {
                    _vignetteAlpha = Mathf.MoveTowards(_vignetteAlpha, 0f, Time.deltaTime * 1.45f);
                    Color vc = _vignetteColor;
                    vc.a = _vignetteAlpha;
                    _damageVignetteImg.color = vc;
                }
                else if (_damageVignetteImg.color.a > 0f)
                {
                    _damageVignetteImg.color = new Color(_vignetteColor.r, _vignetteColor.g, _vignetteColor.b, 0f);
                }
            }

            bool isBurningNow = _boundPlayer.IsAlive && (_boundPlayer.IsBurning || IsLocalPlayerStandingInFire());
            if (isBurningNow)
            {
                float tUnscaled = Time.unscaledTime;
                float flicker = 0.5f + 0.5f * Mathf.Sin(tUnscaled * 14f) + 0.22f * Mathf.Sin(tUnscaled * 29f);
                float targetFireAlpha = Mathf.Clamp(0.42f + flicker * 0.24f, 0.38f, 0.78f);
                _fireOverlayAlpha = _fireOverlayAlpha > targetFireAlpha
                    ? Mathf.MoveTowards(_fireOverlayAlpha, targetFireAlpha, Time.unscaledDeltaTime * 0.75f)
                    : Mathf.MoveTowards(_fireOverlayAlpha, targetFireAlpha, Time.unscaledDeltaTime * 3.8f);
            }
            else if (_fireOverlayAlpha > 0f)
            {
                _fireOverlayAlpha = Mathf.MoveTowards(_fireOverlayAlpha, 0f, Time.unscaledDeltaTime * 1.8f);
            }

            if (_fireVignetteImg != null)
            {
                if (_fireOverlayAlpha > 0.002f)
                {
                    float flameShift = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 17f);
                    Color fCol = Color.Lerp(new Color(1.0f, 0.26f, 0.02f), new Color(1.0f, 0.56f, 0.08f), flameShift);
                    fCol.a = _fireOverlayAlpha;
                    _fireVignetteImg.color = fCol;
                }
                else if (_fireVignetteImg.color.a > 0f)
                {
                    _fireVignetteImg.color = new Color(1.0f, 0.34f, 0.04f, 0f);
                }
            }

            if (_vitalsBgImg != null)
            {
                if (_vitalsFlashTimer > 0f)
                {
                    _vitalsFlashTimer -= Time.deltaTime;
                    _vitalsBgImg.color = Color.Lerp(new Color(0.05f, 0.06f, 0.09f, 0.92f), new Color(_vignetteColor.r * 0.7f, _vignetteColor.g * 0.4f, _vignetteColor.b * 0.4f, 0.95f), Mathf.Clamp01(_vitalsFlashTimer / 0.22f));
                }
                else if (isBurningNow)
                {
                    float pulse = 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 12f);
                    _vitalsBgImg.color = Color.Lerp(new Color(0.05f, 0.06f, 0.09f, 0.92f), new Color(0.55f, 0.18f, 0.03f, 0.95f), pulse);
                }
                else
                {
                    _vitalsBgImg.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);
                }
            }

            // Update Cursor Hitmarker & Dynamic Tactical Crosshair
            bool showOsCursor = (_pausePanel != null && _pausePanel.activeSelf) ||
                                (_keybindPanel != null && _keybindPanel.activeSelf) ||
                                (_inventoryPanel != null && _inventoryPanel.activeSelf) ||
                                (_globalMapPanel != null && _globalMapPanel.activeSelf) ||
                                IsOrbitalMapOpen ||
                                IsAugmentPickerOpen ||
                                !_boundPlayer.IsAlive;
            if (Cursor.visible != showOsCursor)
                Cursor.visible = showOsCursor;

            Vector2 aimScreenPos = InputAdapter.GetAimScreenPosition(_boundPlayer.transform.position, _boundPlayer.AimDirection, Camera.main);
            UpdateDynamicCrosshair(!showOsCursor, aimScreenPos);

            if (_hitmarkerImg != null)
            {
                if (_hitmarkerTimer > 0f)
                {
                    _hitmarkerTimer -= Time.deltaTime;
                    float t = Mathf.Clamp01(_hitmarkerTimer / _hitmarkerDuration);
                    _hitmarkerImg.enabled = true;
                    _hitmarkerImg.rectTransform.position = aimScreenPos;
                    float s = Mathf.Lerp(0.85f, _hitmarkerBaseScale, t);
                    _hitmarkerImg.rectTransform.localScale = new Vector3(s, s, 1f);
                    Color hc = _hitmarkerColor;
                    hc.a = t;
                    _hitmarkerImg.color = hc;
                }
                else if (_hitmarkerImg.enabled)
                {
                    _hitmarkerImg.enabled = false;
                }
            }

            // Directional Damage Indicator orbiting crosshair
            if (_damageDirImg != null && _damageDirRt != null)
            {
                if (_damageDirTimer > 0f && _boundPlayer != null && Camera.main != null)
                {
                    _damageDirTimer -= Time.deltaTime;
                    Vector2 dir = (_damageSourceWorldPos - (Vector2)_boundPlayer.transform.position).normalized;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    _damageDirRt.position = aimScreenPos + dir * 48f;
                    _damageDirRt.rotation = Quaternion.Euler(0f, 0f, angle);
                    _damageDirImg.enabled = true;
                    _damageDirImg.color = new Color(1f, 0.16f, 0.16f, Mathf.Clamp01(_damageDirTimer / 0.85f));
                }
                else if (_damageDirImg.enabled)
                {
                    _damageDirImg.enabled = false;
                }
            }

            // Dash cooldown & Bush stealth badges
            if (_dashStatusText != null)
            {
                float cd = _boundPlayer.DashCooldownNormalized;
                string dashBtn = InputAdapter.GetPromptTag(BindableAction.Dash);
                _dashStatusText.text = cd <= 0.01f ? $"{dashBtn} Dash Bereit" : $"Dash: {Mathf.CeilToInt(cd * 2.4f)}s";
                _dashStatusText.color = cd <= 0.01f ? new Color(0.50f, 0.90f, 1f) : new Color(0.65f, 0.70f, 0.78f);
            }
            if (_bushBadgeObj != null)
                _bushBadgeObj.SetActive(_boundPlayer.IsInBush);

            // Spectator banner when dead
            if (_spectatorBannerObj != null)
            {
                var spec = GameManager.Instance != null ? GameManager.Instance.SpectateTarget : null;
                bool showSpec = !_boundPlayer.IsAlive && spec != null && spec.IsAlive;
                _spectatorBannerObj.SetActive(showSpec);
                if (showSpec && _spectatorBannerText != null)
                {
                    string switchKeys = InputAdapter.IsUsingController ? "LB/RB" : "A/D";
                    _spectatorBannerText.text = $"Zuschauen: {spec.PlayerName}  •  {switchKeys} Wechseln";
                }
            }

            // Infinite ammo in Shooting Range
            if (GameManager.Instance != null && GameManager.Instance.IsShootingRange)
            {
                var rangeSlot = _boundPlayer.Inventory.ActiveSlot;
                var wDef = !rangeSlot.IsEmpty && rangeSlot.itemType == SlotItemType.Weapon ? WeaponDatabase.Instance.GetWeapon(rangeSlot.itemId) : null;
                if (wDef != null && wDef.UsesPercentageDurability)
                {
                    rangeSlot.ammoInMag = 100;
                    rangeSlot.relicCharge = 100f;
                }
                else if (wDef != null && wDef.ammoType != AmmoType.None && _boundPlayer.Inventory.GetAmmoReserve(wDef.ammoType) < 60)
                    _boundPlayer.Inventory.AddAmmo(wDef.ammoType, 120);
            }

            // Vitals (+ Temporary Overshield & Downed Health) — only allocate strings when displayed integers change
            if (_boundPlayer.IsDowned)
            {
                _hpFill.fillAmount = _boundPlayer.DownedHealth / 100f;
                _hpFill.color = new Color(0.96f, 0.34f, 0.16f);
                int dispDown = Mathf.CeilToInt(_boundPlayer.DownedHealth);
                if (dispDown != _lastDispHp || !_lastDispDowned)
                {
                    _lastDispHp = dispDown;
                    _lastDispDowned = true;
                    _hpText.text = $"KNOCKED • {dispDown}%";
                }
            }
            else
            {
                _hpFill.fillAmount = _boundPlayer.Health / CharacterEntity.MaxHealth;
                _hpFill.color = new Color(0.24f, 0.78f, 0.34f);
                int dispHp = Mathf.CeilToInt(_boundPlayer.Health);
                if (dispHp != _lastDispHp || _lastDispDowned)
                {
                    _lastDispHp = dispHp;
                    _lastDispDowned = false;
                    _hpText.text = $"{dispHp} / 100";
                }
            }
            _shieldFill.fillAmount = _boundPlayer.Shield / CharacterEntity.MaxShield;

            int dispShield = Mathf.CeilToInt(_boundPlayer.Shield);
            if (_boundPlayer.Overshield > 0.1f)
            {
                _overshieldFill.fillAmount = _boundPlayer.Overshield / CharacterEntity.MaxOvershield;
                int dispOv = Mathf.CeilToInt(_boundPlayer.Overshield);
                int dispOvSec = Mathf.CeilToInt(_boundPlayer.OvershieldTimeLeft);
                if (dispShield != _lastDispShield || dispOv != _lastDispOv || dispOvSec != _lastDispOvSec)
                {
                    _lastDispShield = dispShield;
                    _lastDispOv = dispOv;
                    _lastDispOvSec = dispOvSec;
                    _shieldText.text = $"{dispShield} / 100  (+{dispOv} OV • {dispOvSec}s)";
                }
            }
            else
            {
                _overshieldFill.fillAmount = 0f;
                if (dispShield != _lastDispShield || _lastDispOv != 0)
                {
                    _lastDispShield = dispShield;
                    _lastDispOv = 0;
                    _shieldText.text = $"{dispShield} / 100";
                }
            }

            bool isArenaBoard = GameManager.Instance.IsFfaMode || GameManager.Instance.IsTdmMode;
            if (isArenaBoard)
            {
                _ffaScoreRefreshTimer -= Time.deltaTime;
                if (_ffaScoreRefreshTimer <= 0f)
                {
                    _ffaScoreRefreshTimer = 0.25f;
                    RefreshFfaScoreboard();
                }
                if (GameManager.Instance.IsTdmMode)
                    RefreshTdmStreakBar();
            }
            else
            {
                // Alive & Kills
                int dispAlive = GameManager.Instance.AliveCount;
                if (dispAlive != _lastDispAlive)
                {
                    _lastDispAlive = dispAlive;
                    _aliveText.text = $"{dispAlive} Übrig";
                }
                int dispKills = _boundPlayer.Kills;
                int dispAssists = _boundPlayer.Assists;
                if (dispKills != _lastDispKills || dispAssists != _lastDispAssists)
                {
                    _lastDispKills = dispKills;
                    _lastDispAssists = dispAssists;
                    _killsText.text = dispAssists > 0 ? $"{dispKills} K • {dispAssists} A" : $"{dispKills} Kills";
                }

                // Zone Timer
                var zone = GameManager.Instance.StormZone;
                if (zone != null)
                {
                    int t = Mathf.CeilToInt(Mathf.Max(0f, zone.PhaseTimer));
                    bool rev = zone.IsZoneRevealed;
                    bool shr = zone.IsShrinking;
                    int ph = zone.CurrentPhaseIndex;
                    if (t != _lastDispZoneSec || rev != _lastDispZoneRevealed || shr != _lastDispZoneShrinking || ph != _lastDispZonePhase)
                    {
                        _lastDispZoneSec = t;
                        _lastDispZoneRevealed = rev;
                        _lastDispZoneShrinking = shr;
                        _lastDispZonePhase = ph;
                        int m = t / 60;
                        int s = t % 60;
                        if (!rev)
                        {
                            _zoneTimerText.text = $"Zone erscheint in {m}:{s:00}";
                            _zoneTimerText.color = new Color(0.75f, 0.92f, 1.0f);
                        }
                        else
                        {
                            string verb = shr ? "Sturm bewegt sich" : "Nächste Zone";
                            _zoneTimerText.text = $"Phase {ph + 1} • {verb} {m}:{s:00}";
                            _zoneTimerText.color = shr ? new Color(0.88f, 0.55f, 1.0f) : Color.white;
                        }
                    }
                }
            }

            // Active weapon ammo pill quick-refresh + Top-Left Squad Roster (~10 Hz)
            var activeSlot = _boundPlayer.Inventory.ActiveSlot;
            if (!activeSlot.IsEmpty && activeSlot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(activeSlot.itemId);
                if (def != null)
                {
                    int res = def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable ? _boundPlayer.Inventory.GetAmmoReserve(def.ammoType) : -1;
                    int cur = def.maxStackCount > 1 ? activeSlot.stackCount : activeSlot.ammoInMag;
                    if (cur != _lastActiveAmmo || res != _lastActiveReserve || activeSlot.itemId != _lastActiveId)
                    {
                        _lastActiveAmmo = cur;
                        _lastActiveReserve = res;
                        _lastActiveId = activeSlot.itemId;
                        if (_activeWeaponAmmoText != null)
                            _activeWeaponAmmoText.text = def.UsesPercentageDurability
                                ? $"{Mathf.Clamp(cur, 0, 100)}%"
                                : (def.maxStackCount > 1 ? $"x{cur}" : (res >= 0 ? $"{cur} / {res}" : "∞"));
                    }
                }
            }

            _mateHudRefreshTimer -= Time.deltaTime;
            if (_mateHudRefreshTimer <= 0f)
            {
                _mateHudRefreshTimer = 0.10f;
                RefreshSquadRosterHud();
            }

            // Interact Prompt / Downed / Respawn Countdown Banner
            if (_boundPlayerController == null && _boundPlayer != null) _boundPlayerController = _boundPlayer.GetComponent<PlayerController>();
            var pc = _boundPlayerController;
            string prompt = null;
            if (!_boundPlayer.IsAlive && GameManager.Instance.LocalRespawnSecondsLeft > 0f)
            {
                int secLeft = Mathf.CeilToInt(GameManager.Instance.LocalRespawnSecondsLeft);
                prompt = $"Respawn in {secLeft}s";
            }
            else if (_boundPlayer.IsAlive && _boundPlayer.IsDowned)
            {
                string revTag = InputAdapter.GetPromptTag(BindableAction.Interact);
                prompt = _boundPlayer.ReviveProgress > 0.01f
                    ? $"Wiederbeleben... {Mathf.RoundToInt(_boundPlayer.ReviveProgress * 100f)}%"
                    : $"AM BODEN • Wiederbeleben: {revTag}";
            }
            else if (pc != null)
            {
                prompt = pc.CurrentInteractPrompt;
            }

            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            if (_interactPromptBox.activeSelf != hasPrompt)
                _interactPromptBox.SetActive(hasPrompt);
            if (hasPrompt && prompt != _lastInteractPrompt)
            {
                _lastInteractPrompt = prompt;
                _interactPromptText.text = prompt;
            }

            if (pc != null)
            {
                if (_inventoryPanel.activeSelf != pc.IsInventoryOpen)
                {
                    _inventoryPanel.SetActive(pc.IsInventoryOpen);
                    _selectedSwapIndex = -1;
                    if (pc.IsInventoryOpen) RefreshInventoryModal();
                }
            }

            // Reload / Heal progress bar
            if (_boundPlayer.IsReloading)
            {
                _actionBarRoot.SetActive(true);
                _actionBarFill.color = new Color(0.95f, 0.78f, 0.22f);
                _actionBarFill.fillAmount = _boundPlayer.ReloadProgress;
                _actionBarText.text = "Nachladen...";
            }
            else if (_boundPlayer.IsHealing)
            {
                _actionBarRoot.SetActive(true);
                _actionBarFill.color = new Color(0.28f, 0.85f, 0.48f);
                _actionBarFill.fillAmount = _boundPlayer.HealProgress;
                _actionBarText.text = $"{_boundPlayer.ActiveHealName}...";
            }
            else
            {
                _actionBarRoot.SetActive(false);
            }
        }

        private void RefreshHotbar()
        {
            if (_boundPlayer == null) return;
            var inv = _boundPlayer.Inventory;

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                bool active = i == inv.activeSlotIndex;
                _slotBg[i].color = active ? new Color(0.09f, 0.12f, 0.17f, 0.96f) : new Color(0.05f, 0.06f, 0.09f, 0.90f);
                if (_slotRts[i] != null)
                    _slotRts[i].anchoredPosition = new Vector2((i - 2) * 92f, active ? 6f : 0f);

                var slot = inv.slots[i];
                if (slot.IsEmpty)
                {
                    _slotIcon[i].enabled = false;
                    _slotRarityBar[i].color = Color.clear;
                    _slotRarityAura[i].color = Color.clear;
                    _slotOutline[i].effectColor = active ? new Color(0.85f, 0.90f, 1f, 0.85f) : new Color(0.25f, 0.28f, 0.34f, 0.45f);
                    _slotOutline[i].effectDistance = active ? new Vector2(2.5f, 2.5f) : new Vector2(1.5f, 1.5f);
                    _slotAmmoText[i].text = "";
                    _slotNameText[i].text = "";
                    continue;
                }

                _slotIcon[i].enabled = true;
                Color rarityCol = RarityUtility.GetColor(slot.rarity);
                if (slot.rarity == ItemRarity.Relic)
                {
                    _slotBg[i].color = active ? new Color(0.24f, 0.08f, 0.16f, 0.98f) : new Color(0.16f, 0.06f, 0.12f, 0.96f);
                    _slotRarityBar[i].sprite = ProceduralAssetFactory.RelicBarSprite;
                    _slotRarityBar[i].type = Image.Type.Simple;
                    _slotRarityBar[i].color = Color.white;
                    _slotRarityAura[i].sprite = ProceduralAssetFactory.RelicAuraSprite;
                    _slotRarityAura[i].color = new Color(1f, 0.94f, 0.78f, active ? 0.76f : 0.52f);
                    _slotOutline[i].effectColor = active ? new Color(1f, 0.84f, 0.24f, 1f) : new Color(1f, 0.56f, 0.08f, 0.94f);
                    _slotOutline[i].effectDistance = active ? new Vector2(3.2f, 3.2f) : new Vector2(2.2f, 2.2f);
                }
                else if (slot.rarity == ItemRarity.Legendary)
                {
                    _slotBg[i].color = active ? new Color(0.05f, 0.05f, 0.06f, 0.98f) : new Color(0.01f, 0.01f, 0.02f, 0.96f);
                    _slotRarityBar[i].sprite = ProceduralAssetFactory.BlackWhiteBarSprite;
                    _slotRarityBar[i].type = Image.Type.Simple;
                    _slotRarityBar[i].color = Color.white;
                    _slotRarityAura[i].sprite = ProceduralAssetFactory.SoftGlowSprite;
                    _slotRarityAura[i].color = new Color(1f, 1f, 1f, active ? 0.56f : 0.36f);
                    _slotOutline[i].effectColor = Color.white;
                    _slotOutline[i].effectDistance = active ? new Vector2(3f, 3f) : new Vector2(2f, 2f);
                }
                else
                {
                    _slotRarityBar[i].sprite = ProceduralAssetFactory.UiRoundedPillSprite;
                    _slotRarityBar[i].type = Image.Type.Sliced;
                    _slotRarityBar[i].color = rarityCol;
                    _slotRarityAura[i].sprite = ProceduralAssetFactory.SoftGlowSprite;
                    float auraAlpha = slot.rarity == ItemRarity.Common ? 0.10f : Mathf.Clamp(0.16f + (int)slot.rarity * 0.06f, 0.16f, 0.48f);
                    _slotRarityAura[i].color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, auraAlpha);
                    _slotOutline[i].effectColor = new Color(rarityCol.r, rarityCol.g, rarityCol.b, active ? 0.98f : 0.72f);
                    _slotOutline[i].effectDistance = active ? new Vector2(3f, 3f) : new Vector2(2f, 2f);
                }

                if (slot.itemType == SlotItemType.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                    _slotIcon[i].sprite = def != null ? ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def) : null;
                    _slotIcon[i].color = Color.white;
                    _slotNameText[i].text = def != null ? def.displayName : slot.itemId;
                    if (def != null && def.UsesPercentageDurability)
                        _slotAmmoText[i].text = $"{Mathf.Clamp(slot.ammoInMag, 0, 100)}%";
                    else if (def != null && def.maxStackCount > 1)
                        _slotAmmoText[i].text = $"x{slot.stackCount}";
                    else if (def != null && def.ammoType != AmmoType.None)
                        _slotAmmoText[i].text = $"{slot.ammoInMag}/{inv.GetAmmoReserve(def.ammoType)}";
                    else
                        _slotAmmoText[i].text = "∞";
                }
                else if (slot.itemType == SlotItemType.Heal)
                {
                    var h = WeaponDatabase.Instance.GetHeal(slot.itemId);
                    _slotIcon[i].sprite = h != null ? ProceduralAssetFactory.GetHealSprite(h.healType) : ProceduralAssetFactory.HealCrossSprite;
                    _slotIcon[i].color = Color.white;
                    _slotNameText[i].text = h != null ? h.displayName : slot.itemId;
                    _slotAmmoText[i].text = $"x{slot.stackCount}";
                }
            }

            if (_activeWeaponPill != null)
            {
                var cur = inv.ActiveSlot;
                if (cur.IsEmpty)
                {
                    _activeWeaponPill.SetActive(false);
                }
                else
                {
                    _activeWeaponPill.SetActive(true);
                    Color rc = RarityUtility.GetColor(cur.rarity);
                    if (_activeWeaponRarityDot != null)
                    {
                        _activeWeaponRarityDot.sprite = cur.rarity == ItemRarity.Relic
                            ? ProceduralAssetFactory.RelicAuraSprite
                            : (cur.rarity == ItemRarity.Legendary ? ProceduralAssetFactory.BlackWhiteAuraSprite : ProceduralAssetFactory.UiRoundedPillSprite);
                        _activeWeaponRarityDot.type = (cur.rarity == ItemRarity.Relic || cur.rarity == ItemRarity.Legendary) ? Image.Type.Simple : Image.Type.Sliced;
                        _activeWeaponRarityDot.color = cur.rarity == ItemRarity.Relic ? Color.white : rc;
                    }
                    if (cur.itemType == SlotItemType.Weapon)
                    {
                        var def = WeaponDatabase.Instance.GetWeapon(cur.itemId);
                        if (_activeWeaponNameText != null) _activeWeaponNameText.text = def != null ? def.displayName : cur.itemId;
                        if (_activeWeaponAmmoText != null)
                        {
                            if (def != null && def.UsesPercentageDurability) _activeWeaponAmmoText.text = $"{Mathf.Clamp(cur.ammoInMag, 0, 100)}%";
                            else if (def != null && def.maxStackCount > 1) _activeWeaponAmmoText.text = $"x{cur.stackCount}";
                            else if (def != null && def.ammoType != AmmoType.None) _activeWeaponAmmoText.text = $"{cur.ammoInMag} / {inv.GetAmmoReserve(def.ammoType)}";
                            else _activeWeaponAmmoText.text = "∞";
                        }
                    }
                    else if (cur.itemType == SlotItemType.Heal)
                    {
                        var h = WeaponDatabase.Instance.GetHeal(cur.itemId);
                        if (_activeWeaponNameText != null) _activeWeaponNameText.text = h != null ? h.displayName : cur.itemId;
                        if (_activeWeaponAmmoText != null) _activeWeaponAmmoText.text = $"x{cur.stackCount}";
                    }
                }
            }

            if (_inventoryPanel.activeSelf) RefreshInventoryModal();
        }

        private void RefreshSquadRosterHud()
        {
            var gm = GameManager.Instance;
            if (gm == null || _boundPlayer == null || gm.SelectedTeamMode == TeamMode.Solo || gm.IsTdmMode || gm.IsFfaMode)
            {
                for (int i = 0; i < 3; i++)
                    if (_mateCards[i] != null && _mateCards[i].activeSelf) _mateCards[i].SetActive(false);
                return;
            }

            int slot = 0;
            var all = gm.AllCombatants;
            for (int i = 0; i < all.Count && slot < 3; i++)
            {
                var c = all[i];
                if (c == null || c == _boundPlayer || !c.IsSameTeam(_boundPlayer)) continue;
                var card = _mateCards[slot];
                if (card == null) { slot++; continue; }
                card.SetActive(true);

                if (!c.IsAlive)
                {
                    _mateNames[slot].text = $"{c.PlayerName} (TOT)";
                    _mateNames[slot].color = new Color(0.65f, 0.65f, 0.70f);
                    _mateHpFills[slot].fillAmount = 0f;
                    _mateShieldFills[slot].fillAmount = 0f;
                }
                else if (c.IsDowned)
                {
                    _mateNames[slot].text = $"{c.PlayerName} [KNOCKED]";
                    _mateNames[slot].color = new Color(1f, 0.48f, 0.25f);
                    _mateHpFills[slot].color = new Color(0.96f, 0.36f, 0.16f);
                    _mateHpFills[slot].fillAmount = c.DownedHealth / 100f;
                    _mateShieldFills[slot].fillAmount = 0f;
                }
                else
                {
                    _mateNames[slot].text = c.PlayerName;
                    _mateNames[slot].color = new Color(0.88f, 0.96f, 1f);
                    _mateHpFills[slot].color = new Color(0.24f, 0.84f, 0.44f);
                    _mateHpFills[slot].fillAmount = c.Health / CharacterEntity.MaxHealth;
                    _mateShieldFills[slot].fillAmount = c.Shield / CharacterEntity.MaxShield;
                }
                slot++;
            }
            for (int i = slot; i < 3; i++)
                if (_mateCards[i] != null && _mateCards[i].activeSelf) _mateCards[i].SetActive(false);
        }

        private void RefreshFfaScoreboard()
        {
            var gm = GameManager.Instance;
            if (gm == null || _ffaScoreBodyText == null || _ffaScoreHeaderText == null) return;

            if (gm.IsTdmMode)
            {
                int teamCnt = gm.TdmTeamCount;
                int myTeam = _boundPlayer != null ? _boundPlayer.TeamId : 0;
                int myTeamKills = (myTeam >= 0 && myTeam < teamCnt) ? gm.TdmTeamKills[myTeam] : 0;
                int targetPts = gm.TdmVictoryTarget;

                if (gm.IsDominationMode)
                {
                    _ffaScoreHeaderText.text = $"ZONEN  •  {myTeamKills} / {targetPts}";
                    _ffaSb.Clear();
                    bool blink = Mathf.Sin(Time.time * 10f) > 0f;
                    for (int z = 0; z < gm.DominationZones.Length; z++)
                    {
                        var dz = gm.DominationZones[z];
                        if (z > 0) _ffaSb.Append(' ');
                        string colHex = dz.ownerTeam == 0 ? "#4DA8FF" : (dz.ownerTeam == 1 ? "#FF594D" : "#94A3B8");
                        if (dz.contested) colHex = blink ? "#FFD23F" : colHex;
                        string mark = dz.contested ? $"{dz.label}!" : (dz.ownerTeam < 0 && dz.capturingTeam >= 0 && dz.progress > 0.05f ? $"{dz.label}:{Mathf.RoundToInt(dz.progress * 100f)}%" : dz.label);
                        _ffaSb.Append($"<color={colHex}>[{mark}]</color>");
                    }
                    _ffaSb.Append('\n');
                    var domOrder = new List<int>(teamCnt);
                    for (int t = 0; t < teamCnt; t++) domOrder.Add(t);
                    domOrder.Sort((a, b) =>
                    {
                        int cmp = gm.TdmTeamKills[b].CompareTo(gm.TdmTeamKills[a]);
                        return cmp != 0 ? cmp : a.CompareTo(b);
                    });
                    for (int i = 0; i < domOrder.Count; i++)
                    {
                        int t = domOrder[i];
                        string prefix = t == myTeam ? "▶ " : "";
                        _ffaSb.Append($"\n{prefix}{GameManager.GetTdmTeamName(t)}: {gm.TdmTeamKills[t]} / {targetPts}");
                    }
                    if (_boundPlayer != null)
                        _ffaSb.Append($"\n\nDeine Kills: {_boundPlayer.Kills} • Assists: {_boundPlayer.Assists}");
                    _ffaScoreBodyText.text = _ffaSb.ToString();
                    return;
                }

                _ffaScoreHeaderText.text = $"TDM  •  {myTeamKills} / {targetPts}";

                var order = new List<int>(teamCnt);
                for (int t = 0; t < teamCnt; t++) order.Add(t);
                order.Sort((a, b) =>
                {
                    int cmp = gm.TdmTeamKills[b].CompareTo(gm.TdmTeamKills[a]);
                    return cmp != 0 ? cmp : a.CompareTo(b);
                });

                _ffaSb.Clear();
                for (int i = 0; i < order.Count; i++)
                {
                    int t = order[i];
                    if (i > 0) _ffaSb.Append('\n');
                    string prefix = t == myTeam ? "▶ " : "";
                    _ffaSb.Append($"{prefix}#{i + 1} {GameManager.GetTdmTeamName(t)}: {gm.TdmTeamKills[t]} / {targetPts}");
                }
                if (_boundPlayer != null)
                    _ffaSb.Append($"\n\nDeine Kills: {_boundPlayer.Kills} • Assists: {_boundPlayer.Assists}");
                _ffaScoreBodyText.text = _ffaSb.ToString();
                return;
            }

            _ffaSortBuffer.Clear();
            var all = gm.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null)
                    _ffaSortBuffer.Add(all[i]);
            }

            _ffaSortBuffer.Sort((a, b) =>
            {
                int cmp = b.Kills.CompareTo(a.Kills);
                if (cmp != 0) return cmp;
                cmp = b.DamageDealt.CompareTo(a.DamageDealt);
                if (cmp != 0) return cmp;
                if (a == _boundPlayer && b != _boundPlayer) return -1;
                if (b == _boundPlayer && a != _boundPlayer) return 1;
                return a.CombatantIndex.CompareTo(b.CombatantIndex);
            });

            int myRank = -1;
            int myKills = _boundPlayer != null ? _boundPlayer.Kills : 0;
            for (int i = 0; i < _ffaSortBuffer.Count; i++)
            {
                if (_ffaSortBuffer[i] == _boundPlayer)
                {
                    myRank = i + 1;
                    break;
                }
            }

            if (gm.IsGunGameMode)
            {
                int totalTiers = GameManager.GunGameLadder.Length;
                int myTier = _boundPlayer != null ? Mathf.Clamp(_boundPlayer.GunGameTier, 0, totalTiers - 1) : 0;
                _ffaScoreHeaderText.text = $"GUNGAME  •  Stufe {myTier + 1}/{totalTiers}";

                _ffaSb.Clear();
                if (myTier + 1 < totalTiers)
                {
                    string nextId = GameManager.GetGunGameWeaponId(myTier + 1);
                    string nextName = WeaponDatabase.Instance.GetWeapon(nextId)?.displayName ?? nextId;
                    _ffaSb.Append($"Nächste: {nextName}\n");
                }
                else
                {
                    _ffaSb.Append("FINALE WAFFE — Letzter Kill siegt!\n");
                }

                int shown = Mathf.Min(5, _ffaSortBuffer.Count);
                for (int i = 0; i < shown; i++)
                {
                    var c = _ffaSortBuffer[i];
                    bool isMe = c == _boundPlayer;
                    string name = string.IsNullOrEmpty(c.PlayerName) ? "Spieler" : c.PlayerName;
                    if (name.Length > 12) name = name.Substring(0, 11) + ".";
                    int cTier = Mathf.Clamp(c.GunGameTier, 0, totalTiers - 1) + 1;
                    _ffaSb.Append(isMe ? $"\n▶ #{i + 1} {name}: St.{cTier}/{totalTiers}" : $"\n#{i + 1} {name}: St.{cTier}/{totalTiers}");
                }
                _ffaScoreBodyText.text = _ffaSb.ToString();
                return;
            }

            int ffaGoal = gm.FfaKillTarget;
            _ffaScoreHeaderText.text = myRank > 0
                ? (ffaGoal > 0 ? $"FFA #{myRank}  •  {myKills} / {ffaGoal}" : $"SCOREBOARD  •  #{myRank} ({myKills} Pkt)")
                : (ffaGoal > 0 ? $"FFA ZIEL: {ffaGoal}" : "FFA SCOREBOARD");

            _ffaSb.Clear();
            int shownFfa = Mathf.Min(6, _ffaSortBuffer.Count);
            for (int i = 0; i < shownFfa; i++)
            {
                var c = _ffaSortBuffer[i];
                bool isMe = c == _boundPlayer;
                string name = string.IsNullOrEmpty(c.PlayerName) ? "Spieler" : c.PlayerName;
                if (name.Length > 13) name = name.Substring(0, 12) + ".";
                if (i > 0) _ffaSb.Append('\n');
                string kStr = ffaGoal > 0 ? $"{c.Kills}/{ffaGoal}" : $"{c.Kills}K/{c.Assists}A";
                if (isMe)
                    _ffaSb.Append($"▶ #{i + 1} {name}: {kStr}");
                else
                    _ffaSb.Append($"#{i + 1} {name}: {kStr}");
            }
            _ffaScoreBodyText.text = _ffaSb.ToString();
        }

        private void RefreshTdmStreakBar()
        {
            if (_tdmStreakBarObj == null || _boundPlayer == null) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsTdmMode)
            {
                if (_tdmStreakBarObj.activeSelf) _tdmStreakBarObj.SetActive(false);
                return;
            }
            if (!_tdmStreakBarObj.activeSelf) _tdmStreakBarObj.SetActive(true);

            if (_tdmStreakCountText != null)
                _tdmStreakCountText.text = $"SERIE: {_boundPlayer.CurrentKillstreak}";

            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 7.5f);
            var streaks = TdmKillstreakDatabase.All;
            for (int i = 0; i < 5; i++)
            {
                var st = streaks[i];
                bool ready = _boundPlayer.IsKillstreakReady(st.type);
                bool used = _boundPlayer.HasEarnedStreakTierThisLife(i) && !ready;

                if (_tdmStreakSlotBg[i] != null)
                {
                    _tdmStreakSlotBg[i].color = ready
                        ? Color.Lerp(new Color(0.14f, 0.16f, 0.22f, 0.96f), st.accentColor, 0.32f * pulse)
                        : (used ? new Color(0.08f, 0.14f, 0.11f, 0.88f) : new Color(0.09f, 0.11f, 0.15f, 0.90f));
                }
                if (_tdmStreakSlotOutline[i] != null)
                {
                    _tdmStreakSlotOutline[i].effectColor = ready
                        ? new Color(st.accentColor.r, st.accentColor.g, st.accentColor.b, 0.72f + 0.28f * pulse)
                        : (used ? new Color(0.32f, 0.78f, 0.48f, 0.55f) : new Color(0.24f, 0.28f, 0.34f, 0.48f));
                }
                if (_tdmStreakSlotReqText[i] != null)
                {
                    _tdmStreakSlotReqText[i].text = used ? $"✓ {st.killsRequired}" : st.killsRequired.ToString();
                    _tdmStreakSlotReqText[i].color = ready
                        ? st.accentColor
                        : (used ? new Color(0.45f, 0.92f, 0.58f) : new Color(0.62f, 0.68f, 0.78f));
                }
                if (_tdmStreakSlotNameText[i] != null)
                {
                    _tdmStreakSlotNameText[i].color = ready
                        ? Color.white
                        : (used ? new Color(0.58f, 0.74f, 0.64f) : new Color(0.68f, 0.74f, 0.82f));
                }
            }

            if (_tdmStreakHintText != null)
            {
                if (_boundPlayer.HasReadyKillstreak)
                {
                    var next = TdmKillstreakDatabase.Get(_boundPlayer.ReadyKillstreaks[0]);
                    string kLbl = InputAdapter.GetPromptTag(BindableAction.Killstreak);
                    _tdmStreakHintText.text = $"{kLbl} {next.shortLabel}";
                    _tdmStreakHintText.color = next.accentColor;
                }
                else if (_boundPlayer.IsOverdriveActive)
                {
                    _tdmStreakHintText.text = $"OD: {Mathf.CeilToInt(_boundPlayer.OverdriveTimeLeft)}s";
                    _tdmStreakHintText.color = new Color(0.88f, 0.52f, 1.0f);
                }
                else if (gm.IsTdmTeamUavActive(_boundPlayer.TeamId))
                {
                    _tdmStreakHintText.text = $"UAV: {Mathf.CeilToInt(gm.GetTdmTeamUavRemaining(_boundPlayer.TeamId))}s";
                    _tdmStreakHintText.color = new Color(0.34f, 0.90f, 1.0f);
                }
                else
                {
                    string kLbl = InputAdapter.GetPromptTag(BindableAction.Killstreak);
                    _tdmStreakHintText.text = $"{kLbl} Streak";
                    _tdmStreakHintText.color = new Color(0.55f, 0.62f, 0.72f);
                }
            }
        }

        public void OpenOrbitalStrikeMap(CharacterEntity caller)
        {
            if (_orbitalMapPanel == null || caller == null) return;
            if (_globalMapPanel != null) _globalMapPanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_inventoryPanel != null) _inventoryPanel.SetActive(false);

            _orbitalCaller = caller;
            _orbitalSelectedTargets.Clear();
            _orbitalAutoLaunchTimer = -1f;
            _minimap?.SetOrbitalMapImage(_orbitalMapRaw);
            _orbitalCursorNorm = WorldPosToNorm(caller.transform.position);
            _orbitalMapPanel.SetActive(true);
            RefreshOrbitalMarkers();
            SoundLibrary.PlayUi("shield_hit", 0.45f, 0.14f);
        }

        public void CloseOrbitalStrikeMap()
        {
            _orbitalAutoLaunchTimer = -1f;
            _orbitalSelectedTargets.Clear();
            _orbitalCaller = null;
            if (_orbitalCursorObj != null) _orbitalCursorObj.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                if (_orbitalMarkerObjs[i] != null) _orbitalMarkerObjs[i].SetActive(false);
            }
            if (_orbitalMapPanel != null && _orbitalMapPanel.activeSelf)
                _orbitalMapPanel.SetActive(false);
        }

        private Vector2 NormToClampedWorldPos(Vector2 norm)
        {
            float mapSize = _minimap != null ? Mathf.Max(20f, _minimap.WorldMapSize) : 310f;
            Vector2 world = new Vector2(
                (Mathf.Clamp01(norm.x) - 0.5f) * mapSize,
                (Mathf.Clamp01(norm.y) - 0.5f) * mapSize
            );
            float limit = (GameManager.Instance != null && GameManager.Instance.MapGenerator != null)
                ? Mathf.Max(8f, GameManager.Instance.MapGenerator.HalfSize - 4f)
                : mapSize * 0.47f;
            world.x = Mathf.Clamp(world.x, -limit, limit);
            world.y = Mathf.Clamp(world.y, -limit, limit);
            return world;
        }

        private Vector2 WorldPosToNorm(Vector2 world)
        {
            float mapSize = _minimap != null ? Mathf.Max(20f, _minimap.WorldMapSize) : 310f;
            return new Vector2(
                Mathf.Clamp01(world.x / mapSize + 0.5f),
                Mathf.Clamp01(world.y / mapSize + 0.5f)
            );
        }

        public void TryAddOrbitalTargetFromNorm(Vector2 norm)
        {
            if (!IsOrbitalMapOpen || _orbitalSelectedTargets.Count >= 3) return;
            Vector2 world = NormToClampedWorldPos(norm);
            _orbitalSelectedTargets.Add(world);
            SoundLibrary.PlayUi("pickup", 0.52f, 0.08f + _orbitalSelectedTargets.Count * 0.06f);
            RefreshOrbitalMarkers();
            if (_orbitalSelectedTargets.Count >= 3)
                _orbitalAutoLaunchTimer = 0.18f;
        }

        public void RemoveLastOrbitalTarget()
        {
            if (!IsOrbitalMapOpen || _orbitalSelectedTargets.Count == 0) return;
            _orbitalAutoLaunchTimer = -1f;
            _orbitalSelectedTargets.RemoveAt(_orbitalSelectedTargets.Count - 1);
            SoundLibrary.PlayUi("shield_hit", 0.34f, 0.02f);
            RefreshOrbitalMarkers();
        }

        private void ClearOrbitalTargets()
        {
            _orbitalAutoLaunchTimer = -1f;
            _orbitalSelectedTargets.Clear();
            RefreshOrbitalMarkers();
        }

        private void LaunchOrbitalStrikes()
        {
            if (!IsOrbitalMapOpen || _orbitalSelectedTargets.Count == 0) return;
            _orbitalAutoLaunchTimer = -1f;
            var targets = new List<Vector2>(_orbitalSelectedTargets);
            var caller = _orbitalCaller != null ? _orbitalCaller : _boundPlayer;
            CloseOrbitalStrikeMap();
            caller?.ConfirmOrbitalStrikeTargets(targets);
        }

        private void RefreshOrbitalMarkers()
        {
            int count = _orbitalSelectedTargets.Count;
            for (int i = 0; i < 3; i++)
            {
                if (_orbitalMarkerObjs[i] == null) continue;
                bool active = i < count;
                _orbitalMarkerObjs[i].SetActive(active);
                if (active && _orbitalMarkerRts[i] != null)
                {
                    Vector2 norm = WorldPosToNorm(_orbitalSelectedTargets[i]);
                    _orbitalMarkerRts[i].anchoredPosition = new Vector2((norm.x - 0.5f) * OrbitalMapSizePx, (norm.y - 0.5f) * OrbitalMapSizePx);
                }
            }

            if (_orbitalSubtitleText != null)
            {
                string ctrlHint = InputAdapter.IsUsingController
                    ? "Stick bewegen • [A/RT] Ziel setzen • [X] Rückgängig • [Y] Feuer"
                    : "Linksklick: Ziel setzen • Rechtsklick: Entfernen • [Enter]: Feuer";
                _orbitalSubtitleText.text = $"Einschläge: {count}/3   •   {ctrlHint}";
            }
            if (_orbitalConfirmBtn != null)
                _orbitalConfirmBtn.interactable = count > 0;
            if (_orbitalConfirmBtnText != null)
                _orbitalConfirmBtnText.text = count > 0 ? $"FEUER FREI ({count}/3)" : "ZIEL WÄHLEN (0/3)";
        }

        private void UpdateOrbitalMapOverlay()
        {
            if (_orbitalCaller == null || !_orbitalCaller.IsAlive)
            {
                CloseOrbitalStrikeMap();
                return;
            }

            if (_orbitalAutoLaunchTimer > 0f)
            {
                _orbitalAutoLaunchTimer -= Time.unscaledDeltaTime;
                if (_orbitalAutoLaunchTimer <= 0f)
                {
                    LaunchOrbitalStrikes();
                    return;
                }
            }

            bool showCtrl = InputAdapter.IsUsingController;
            if (_orbitalCursorObj != null && _orbitalCursorObj.activeSelf != showCtrl)
                _orbitalCursorObj.SetActive(showCtrl);

            if (showCtrl)
            {
                Vector2 stick = InputAdapter.GetOrbitalMapStick();
                if (stick.sqrMagnitude > 0.01f)
                {
                    float orbSpeed = 0.62f * Mathf.Clamp(InputAdapter.ControllerSensitivity, 0.50f, 1.75f);
                    _orbitalCursorNorm.x = Mathf.Clamp01(_orbitalCursorNorm.x + stick.x * orbSpeed * Time.unscaledDeltaTime);
                    _orbitalCursorNorm.y = Mathf.Clamp01(_orbitalCursorNorm.y + stick.y * orbSpeed * Time.unscaledDeltaTime);
                }
                if (_orbitalCursorRt != null)
                {
                    _orbitalCursorRt.anchoredPosition = new Vector2(
                        (_orbitalCursorNorm.x - 0.5f) * OrbitalMapSizePx,
                        (_orbitalCursorNorm.y - 0.5f) * OrbitalMapSizePx
                    );
                }
                if (InputAdapter.GetOrbitalPlaceDown())
                    TryAddOrbitalTargetFromNorm(_orbitalCursorNorm);
            }

            if (InputAdapter.GetOrbitalUndoDown())
                RemoveLastOrbitalTarget();

            if (InputAdapter.GetOrbitalLaunchDown() && _orbitalSelectedTargets.Count > 0)
                LaunchOrbitalStrikes();
        }

        private void RefreshInventoryModal()
        {
            if (_boundPlayer == null) return;
            var inv = _boundPlayer.Inventory;

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                _invSlotBg[i].color = (_selectedSwapIndex == i) ? new Color(0.88f, 0.64f, 0.16f, 0.9f) : new Color(0.18f, 0.21f, 0.26f, 1f);
                var s = inv.slots[i];
                if (s.IsEmpty)
                {
                    _invSlotIcon[i].enabled = false;
                    _invSlotLabel[i].text = "Leer";
                    continue;
                }
                _invSlotIcon[i].enabled = true;
                if (s.itemType == SlotItemType.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    _invSlotIcon[i].sprite = def != null ? ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def) : null;
                    _invSlotIcon[i].color = Color.white;
                    _invSlotLabel[i].text = def != null ? $"{def.displayName}\n({RarityUtility.GetGermanName(s.rarity)})" : s.itemId;
                }
                else
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    _invSlotIcon[i].sprite = h != null ? ProceduralAssetFactory.GetHealSprite(h.healType) : ProceduralAssetFactory.HealCrossSprite;
                    _invSlotIcon[i].color = Color.white;
                    _invSlotLabel[i].text = h != null ? $"{h.displayName}\nx{s.stackCount}" : s.itemId;
                }
            }

            _invAmmoSummaryText.text =
                $"MUNITIONSRESERVE\n" +
                $"• Leicht: {inv.GetAmmoReserve(AmmoType.Light)}   • Mittel: {inv.GetAmmoReserve(AmmoType.Medium)}\n" +
                $"• Schwer: {inv.GetAmmoReserve(AmmoType.Heavy)}   • Schrot: {inv.GetAmmoReserve(AmmoType.Shells)}   • Explosiv: {inv.GetAmmoReserve(AmmoType.Explosive)}";

            if (_invTitleText != null)
            {
                bool isCtrl = InputAdapter.IsUsingController;
                string invLbl = InputAdapter.GetBindingLabel(BindableAction.Inventory, isCtrl);
                string closeHint = isCtrl ? $"[{invLbl} / B] zum Schließen" : $"{invLbl} zum Schließen";
                _invTitleText.text = (GameManager.Instance != null && GameManager.Instance.IsTdmMode)
                    ? $"INVENTAR & KILLSTREAKS ({closeHint})"
                    : $"INVENTAR & AUGMENTS ({closeHint})";
            }
            if (_invHintText != null)
            {
                if (InputAdapter.IsUsingController)
                {
                    string invL = InputAdapter.GetBindingLabel(BindableAction.Inventory, true);
                    string pL = InputAdapter.GetBindingLabel(BindableAction.SlotPrev, true);
                    string nL = InputAdapter.GetBindingLabel(BindableAction.SlotNext, true);
                    string dL = InputAdapter.GetBindingLabel(BindableAction.Drop, true);
                    _invHintText.text = $"[{invL} / B]: Schließen  •  [{pL} / {nL}]: Slot wechseln  •  [{dL}]: Aktive Waffe ablegen";
                }
                else
                {
                    _invHintText.text = "Klicke auf zwei Slots um sie zu tauschen (Rechtsklick in Hotbar tauscht direkt)";
                }
            }

            if (_invAugmentsText != null)
            {
                if (GameManager.Instance != null && GameManager.Instance.IsTdmMode)
                {
                    string keyLbl = InputAdapter.GetPromptTag(BindableAction.Killstreak);
                    _invAugmentsText.text =
                        $"TDM KILLSTREAKS (Aktuelle Serie: {_boundPlayer.CurrentKillstreak}  •  Aktivieren: {keyLbl}):\n" +
                        "3: UAV (20s)  •  5: Care-Package  •  7: Luftschlag (10s)  •  9: Overdrive  •  12: Orbital-Karte (3x)\n" +
                        "Ungenutzte Streaks bleiben erhalten • Bereits eingesetzte resetten bei Tod (oder nach allen 5)!";
                }
                else if (_boundPlayer.Augments.Count == 0)
                {
                    _invAugmentsText.text = "AKTIVE AUGMENTS: Keine (alle 4 Kills gibt es 5 Optionen zur Auswahl)";
                }
                else
                {
                    var sb = new System.Text.StringBuilder("AKTIVE AUGMENTS:  ");
                    int idx = 0;
                    foreach (var kvp in _boundPlayer.Augments)
                    {
                        var aDef = AugmentDatabase.Get(kvp.Key);
                        if (idx > 0) sb.Append("   |   ");
                        sb.Append($"{aDef.title} (Stufe {kvp.Value}: {aDef.description})");
                        idx++;
                    }
                    _invAugmentsText.text = sb.ToString();
                }
            }

            var inspectSlot = (_selectedSwapIndex >= 0 && _selectedSwapIndex < InventorySystem.SlotCount && !inv.slots[_selectedSwapIndex].IsEmpty)
                ? inv.slots[_selectedSwapIndex]
                : inv.ActiveSlot;
            if (inspectSlot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(inspectSlot.itemId);
                if (def != null)
                {
                    float mult = RarityUtility.GetDamageMultiplier(inspectSlot.rarity);
                    float dmg = def.baseDamage * mult;
                    int pellets = Mathf.Max(1, def.pelletsPerShot);
                    float dps = dmg * pellets * def.fireRate;
                    string dmgStr = pellets > 1 ? $"{dmg:0.#}x{pellets} ({dmg * pellets:0.#})" : $"{dmg:0.#}";
                    string specialStr = !string.IsNullOrEmpty(def.relicTraitSummary)
                        ? $"\n• Relikt-Kraft: {def.relicTraitSummary}"
                        : (def.specialEffect != WeaponSpecialEffect.None ? $"\n• Spezial: {def.specialEffect}" : "");
                    string ammoLine = def.category == WeaponCategory.HandShield
                        ? $"• Haltbarkeit: {Mathf.Clamp(inspectSlot.ammoInMag, 0, 100)}% ({def.shieldDurabilityPool * mult:0} Schild-HP)   • Block-Winkel: {def.shieldBlockArcDegrees:0}°   • Expl.-Schaden: {def.shieldExplosionDamageMultiplier:0.#}x\n"
                        : (def.isRelic
                            ? $"• Energie: {Mathf.Clamp(inspectSlot.ammoInMag, 0, 100)}% (-{def.relicDrainPercent:0.#}%/Einsatz)   • Reichweite: {def.range:0}m\n"
                            : $"• Magazin: {_boundPlayer.GetEffectiveMagSize(def)}   • Reload: {def.reloadTime:0.#}s   • Reichweite: {def.range:0}m\n");
                    _invWeaponStatsText.text =
                        $"WAFFEN-DETAILS: {def.displayName} ({RarityUtility.GetGermanName(inspectSlot.rarity)})\n" +
                        $"• Schaden: {dmgStr}   • DPS: {dps:0.#}   • Rate: {def.fireRate:0.#}/s\n" +
                        ammoLine +
                        $"• Streuung: {def.spreadDegrees:0.#}°   • Tempo: {Mathf.RoundToInt(def.moveSpeedMultiplier * 100f)}%{specialStr}";
                    return;
                }
            }
            else if (inspectSlot.itemType == SlotItemType.Heal)
            {
                var h = WeaponDatabase.Instance.GetHeal(inspectSlot.itemId);
                if (h != null)
                {
                    _invWeaponStatsText.text =
                        $"KRISTALL / HEAL: {h.displayName}\n" +
                        $"• HP: +{h.healthRestore:0} (bis {h.maxHealthCap:0})   • Schild: +{h.shieldRestore:0} (bis {h.maxShieldCap:0})\n" +
                        $"• Anwendung: {h.castTime:0.#}s   • Tempo dabei: {Mathf.RoundToInt(h.moveSpeedMultiplier * 100f)}%";
                    return;
                }
            }
            _invWeaponStatsText.text = "SLOT-DETAILS\nKlicke einen Slot an für detaillierte Werte.";
        }

        // =====================================================================
        // UI BUILDER HELPERS
        // =====================================================================
        private Image CreateCrosshairPiece(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite)
        {
            GameObject go = CreateBox(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, new Color(0.96f, 0.98f, 1.0f, 0.94f));
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1f, -1f);
            return img;
        }

        private void UpdateDynamicCrosshair(bool visible, Vector2 aimScreenPos)
        {
            if (_crosshairRoot == null) return;
            if (_crosshairRoot.gameObject.activeSelf != visible)
                _crosshairRoot.gameObject.SetActive(visible);
            if (!visible) return;

            _crosshairRoot.position = aimScreenPos;
            _crosshairRecoil = Mathf.MoveTowards(_crosshairRecoil, 0f, Time.deltaTime * 42f);
            if (_crosshairHitTintTimer > 0f)
                _crosshairHitTintTimer = Mathf.Max(0f, _crosshairHitTintTimer - Time.deltaTime);

            float targetGap = 8f;
            bool emptyMag = false;
            var slot = _boundPlayer.Inventory.ActiveSlot;
            if (!slot.IsEmpty && slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    float spreadMult = _boundPlayer.IsSprinting ? 1.48f : (!_boundPlayer.IsMoving ? 0.68f : 1.0f);
                    float baseGap = def.category == WeaponCategory.Melee || def.category == WeaponCategory.Placeable || def.category == WeaponCategory.HandShield
                        ? 8f
                        : Mathf.Clamp(5.5f + def.spreadDegrees * 2.2f, 5.5f, 34f);
                    targetGap = baseGap * spreadMult + _crosshairRecoil;
                    emptyMag = (def.UsesPercentageDurability || (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable)) && slot.ammoInMag <= 0;
                }
            }

            _crosshairCurrentGap = Mathf.Lerp(_crosshairCurrentGap, targetGap, Time.deltaTime * 18f);

            int chStyle = CosmeticShopSystem.GetSelectedCrosshairIndex();
            bool showDot = chStyle != 2;
            bool showTicks = chStyle != 1 && chStyle != 3;
            bool showRing = chStyle == 3 || chStyle == 6 || chStyle == 8;
            bool isXRot = chStyle == 4 || chStyle == 8;
            bool isBracketBox = chStyle == 5;

            _crosshairRoot.localRotation = isXRot ? Quaternion.Euler(0f, 0f, 45f) : Quaternion.identity;

            float tickGap = chStyle == 6 ? _crosshairCurrentGap * 1.45f : _crosshairCurrentGap;
            Vector2 vSize = isBracketBox ? new Vector2(11f, 2.5f) : (chStyle == 7 ? new Vector2(1.7f, 14f) : (chStyle == 6 ? new Vector2(2.5f, 6f) : new Vector2(2.5f, 9f)));
            Vector2 hSize = isBracketBox ? new Vector2(2.5f, 11f) : (chStyle == 7 ? new Vector2(14f, 1.7f) : (chStyle == 6 ? new Vector2(6f, 2.5f) : new Vector2(9f, 2.5f)));

            if (_chTop != null) { _chTop.anchoredPosition = new Vector2(0f, tickGap); _chTop.sizeDelta = vSize; }
            if (_chBottom != null) { _chBottom.anchoredPosition = new Vector2(0f, -tickGap); _chBottom.sizeDelta = vSize; }
            if (_chLeft != null) { _chLeft.anchoredPosition = new Vector2(-tickGap, 0f); _chLeft.sizeDelta = hSize; }
            if (_chRight != null) { _chRight.anchoredPosition = new Vector2(tickGap, 0f); _chRight.sizeDelta = hSize; }

            if (_chRingImg != null)
            {
                _chRingImg.enabled = showRing;
                float ringDiameter = Mathf.Clamp(_crosshairCurrentGap * 2.5f, 18f, 76f);
                _chRingImg.rectTransform.sizeDelta = new Vector2(ringDiameter, ringDiameter);
            }

            Color styleBaseCol = CosmeticShopSystem.CrosshairOptions[chStyle].primaryColor;
            Color chColor = _crosshairHitTintTimer > 0f
                ? _crosshairHitTintCol
                : (_boundPlayer.IsReloading ? new Color(0.96f, 0.78f, 0.24f, 0.92f)
                : (_boundPlayer.IsHealing ? new Color(0.32f, 0.92f, 0.52f, 0.92f)
                : (emptyMag ? new Color(0.96f, 0.32f, 0.28f, 0.92f)
                : new Color(styleBaseCol.r, styleBaseCol.g, styleBaseCol.b, 0.95f))));

            if (_chDotImg != null)
            {
                _chDotImg.enabled = showDot;
                float dotSz = chStyle == 1 ? 5.5f : (chStyle == 7 ? 2.5f : 3.5f);
                _chDotImg.rectTransform.sizeDelta = new Vector2(dotSz, dotSz);
                _chDotImg.color = chColor;
            }
            if (_chRingImg != null && showRing)
                _chRingImg.color = chColor;

            for (int i = 0; i < _chTickImgs.Length; i++)
            {
                if (_chTickImgs[i] != null)
                {
                    _chTickImgs[i].enabled = showTicks;
                    _chTickImgs[i].color = chColor;
                }
            }
        }

        private void DecorateMineshaftBox(Transform parent, Vector2 boxSize, bool includeLanterns)
        {
            float halfW = boxSize.x * 0.5f;
            float halfH = boxSize.y * 0.5f;
            Color timberCol = new Color(0.30f, 0.20f, 0.12f, 0.98f);
            Color ironCol = new Color(0.24f, 0.26f, 0.30f, 0.98f);
            Color rockCol = new Color(0.18f, 0.19f, 0.22f, 0.96f);

            // Timber mineshaft support beams (Left, Right, Top Crossbeam)
            CreateBox("BeamLeft", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-halfW + 6f, 0f), new Vector2(14f, boxSize.y + 8f), timberCol).GetComponent<Image>().raycastTarget = false;
            CreateBox("BeamRight", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(halfW - 6f, 0f), new Vector2(14f, boxSize.y + 8f), timberCol).GetComponent<Image>().raycastTarget = false;
            CreateBox("BeamTop", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, halfH - 5f), new Vector2(boxSize.x + 14f, 16f), timberCol).GetComponent<Image>().raycastTarget = false;
            CreateBox("BeamBottom", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -halfH + 4f), new Vector2(boxSize.x + 10f, 10f), rockCol).GetComponent<Image>().raycastTarget = false;

            // Iron corner brackets
            Vector2[] corners = { new Vector2(-halfW + 8f, halfH - 7f), new Vector2(halfW - 8f, halfH - 7f), new Vector2(-halfW + 8f, -halfH + 7f), new Vector2(halfW - 8f, -halfH + 7f) };
            for (int i = 0; i < corners.Length; i++)
                CreateBox($"IronBracket_{i}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), corners[i], new Vector2(22f, 22f), ironCol).GetComponent<Image>().raycastTarget = false;

            // Cavern rocks & glowing crystal shards at bottom corners
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -halfW + 18f : halfW - 18f;
                var rock = CreateBox($"CaveRock_{i}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx, -halfH + 14f), new Vector2(36f, 30f), rockCol).GetComponent<Image>();
                rock.sprite = ProceduralAssetFactory.RockSprite;
                rock.raycastTarget = false;

                var crys = CreateBox($"Crystal_{i}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx + (i == 0 ? 12f : -12f), -halfH + 16f), new Vector2(12f, 22f), i == 0 ? new Color(0.28f, 0.86f, 0.98f, 0.88f) : new Color(0.72f, 0.38f, 0.98f, 0.88f)).GetComponent<Image>();
                crys.rectTransform.rotation = Quaternion.Euler(0f, 0f, i == 0 ? -18f : 18f);
                crys.raycastTarget = false;
            }

            if (includeLanterns)
            {
                for (int i = 0; i < 2; i++)
                {
                    float lx = i == 0 ? -halfW + 46f : halfW - 46f;
                    CreateBox($"LanternChain_{i}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(lx, halfH - 22f), new Vector2(3f, 22f), ironCol).GetComponent<Image>().raycastTarget = false;
                    var halo = CreateBox($"LanternHalo_{i}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(lx, halfH - 36f), new Vector2(64f, 64f), new Color(1f, 0.68f, 0.20f, 0.36f)).GetComponent<Image>();
                    halo.sprite = ProceduralAssetFactory.SoftGlowSprite;
                    halo.raycastTarget = false;
                    var bulb = CreateBox($"LanternBulb_{i}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(lx, halfH - 36f), new Vector2(12f, 16f), new Color(1f, 0.84f, 0.36f, 0.98f)).GetComponent<Image>();
                    bulb.sprite = ProceduralAssetFactory.UiRoundedPillSprite;
                    bulb.raycastTarget = false;
                }
            }
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 minA, Vector2 maxA, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private GameObject CreateBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private GameObject CreateRoundedBox(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color color, Sprite sprite, float borderAlpha = 0f, bool addShadow = false)
            => CreateRoundedBox(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size, color, sprite, borderAlpha, addShadow);

        private GameObject CreateRoundedBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color, Sprite sprite, float borderAlpha = 0f, bool addShadow = false)
        {
            GameObject go = CreateBox(name, parent, anchorMin, anchorMax, anchoredPos, size, color);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;

            if (addShadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(0f, -5f);
            }
            return go;
        }

        private Image CreateFillBar(Transform parent, Color color)
        {
            GameObject go = new GameObject("Fill");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = ProceduralAssetFactory.SquareSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.color = color;
            return img;
        }

        private Text CreateText(string name, Transform parent, Vector2 pos, Vector2 size, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private Button CreateButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, int fontSize, Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick, bool playClickSfx = true)
        {
            GameObject go = CreateRoundedBox(name, parent, pos, size, bgColor, ProceduralAssetFactory.UiRoundedButtonSprite, borderAlpha: 0.08f);
            var btn = go.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            cb.selectedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (playClickSfx)
                btn.onClick.AddListener(() => SoundLibrary.PlayUi("crate_tick", 0.24f, 0.04f));
            btn.onClick.AddListener(onClick);
            CreateText("Label", go.transform, Vector2.zero, size, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            return btn;
        }

        private void StepControllerSens(float delta)
        {
            float next = Mathf.Round((InputAdapter.ControllerSensitivity + delta) * 20f) / 20f;
            InputAdapter.SetControllerSensitivity(next);
            float saved = InputAdapter.ControllerSensitivity;
            if (_pauseCtrlSensSlider != null)
            {
                _syncingCtrlSlider = true;
                _pauseCtrlSensSlider.SetValueWithoutNotify(saved);
                _syncingCtrlSlider = false;
            }
            if (_pauseCtrlSensLabel != null)
                _pauseCtrlSensLabel.text = $"Controller-Sens: {Mathf.RoundToInt(saved * 100f)}%";
            RefreshOptionsValueLabels();
            SoundLibrary.PlayUi("crate_tick", 0.22f, 0.04f);
        }

        private void RefreshPauseSettingsLayout(bool force = false)
        {
            if (_pausePanel == null) return;
            bool showCtrl = InputAdapter.IsControllerAvailable;
            if (!force && showCtrl == _lastPauseCtrlAvailable) return;
            _lastPauseCtrlAvailable = showCtrl;

            if (_pauseCtrlSensGroup != null) _pauseCtrlSensGroup.SetActive(showCtrl);
            if (_pausePanelRt != null) _pausePanelRt.sizeDelta = new Vector2(showCtrl ? 396f : 368f, showCtrl ? 494f : 378f);
            if (_pauseTopGroupRt != null) _pauseTopGroupRt.anchoredPosition = new Vector2(0f, showCtrl ? 82f : 24f);
            if (_pauseKeybindsBtnRt != null) _pauseKeybindsBtnRt.anchoredPosition = new Vector2(0f, showCtrl ? -28f : 4f);
            if (_pauseFpsBtnRt != null) _pauseFpsBtnRt.anchoredPosition = new Vector2(0f, showCtrl ? -74f : -42f);
            if (_pauseResumeBtnRt != null) _pauseResumeBtnRt.anchoredPosition = new Vector2(0f, showCtrl ? -126f : -94f);
            if (_pauseLeaveBtnRt != null) _pauseLeaveBtnRt.anchoredPosition = new Vector2(0f, showCtrl ? -176f : -144f);

            if (showCtrl)
            {
                float s = InputAdapter.ControllerSensitivity;
                if (_pauseCtrlSensSlider != null)
                {
                    _syncingCtrlSlider = true;
                    _pauseCtrlSensSlider.SetValueWithoutNotify(s);
                    _syncingCtrlSlider = false;
                }
                if (_pauseCtrlSensLabel != null)
                    _pauseCtrlSensLabel.text = $"Controller-Sens: {Mathf.RoundToInt(s * 100f)}%";
            }
            RefreshKeybindPrompts();
        }

        private void RefreshControllerUiPrompts(bool force = false)
        {
            bool isCtrl = InputAdapter.IsUsingController;
            if (!force && isCtrl == _lastUiIsController) return;
            _lastUiIsController = isCtrl;

            if (_ctrlHudHintBarObj != null)
                _ctrlHudHintBarObj.SetActive(isCtrl);
            if (_hotbarCtrlBarObj != null)
                _hotbarCtrlBarObj.SetActive(isCtrl);
            if (_rangeCtrlHintObj != null)
                _rangeCtrlHintObj.SetActive(isCtrl);

            for (int i = 0; i < _slotKeyChipObjs.Length; i++)
            {
                if (_slotKeyChipObjs[i] != null)
                    _slotKeyChipObjs[i].SetActive(!isCtrl);
            }

            if (_orbitalCancelBtnText != null)
                _orbitalCancelBtnText.text = isCtrl ? "Abbrechen [Start/B]" : "Abbrechen [ESC]";
            if (IsOrbitalMapOpen)
                RefreshOrbitalMarkers();
            if (_pauseResumeBtnText != null)
                _pauseResumeBtnText.text = isCtrl ? "Weiterspielen [Start / B]" : "Weiterspielen";
            RefreshKeybindPrompts();

            // Augment Picker: switch key badges + expand footer with full controller legend
            if (_augmentPickerRt != null)
                _augmentPickerRt.sizeDelta = new Vector2(1008f, isCtrl ? 240f : 214f);
            if (_augHeaderText != null)
            {
                _augHeaderText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, isCtrl ? 94f : 82f);
                _augHeaderText.text = isCtrl
                    ? "KILL-MEILENSTEIN!  WÄHLE EIN AUGMENT  (CONTROLLER)"
                    : "KILL-MEILENSTEIN!  WÄHLE EIN AUGMENT  ([1] [2] [3] [4] [5] oder Klick)";
            }
            string[] ctrlAugKeys = { "LB", "◀ DP", "Y / ▼", "DP ▶", "RB" };
            for (int i = 0; i < 5; i++)
            {
                if (_augCardRt[i] != null)
                    _augCardRt[i].anchoredPosition = new Vector2((i - 2) * 194f, isCtrl ? 0f : -14f);
                if (_augKeyBadgeRt[i] != null)
                {
                    _augKeyBadgeRt[i].anchoredPosition = new Vector2(isCtrl ? -57f : -68f, 50f);
                    _augKeyBadgeRt[i].sizeDelta = new Vector2(isCtrl ? 48f : 24f, 20f);
                }
                if (_augKeyLabel[i] != null)
                    _augKeyLabel[i].text = isCtrl ? ctrlAugKeys[i] : (i + 1).ToString();
            }
            if (_augCtrlFooterObj != null)
                _augCtrlFooterObj.SetActive(isCtrl);
        }

        private Slider CreateUiSlider(string name, Transform parent, Vector2 pos, Vector2 size, float minVal, float maxVal, float initialVal, UnityEngine.Events.UnityAction<float> onChanged)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = CreateRoundedBox("Track", go.transform, Vector2.zero, new Vector2(size.x, 8f), new Color(0.14f, 0.17f, 0.24f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            bg.GetComponent<Image>().raycastTarget = true;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.sizeDelta = new Vector2(-12f, 8f);
            faRt.anchoredPosition = Vector2.zero;

            GameObject fill = CreateRoundedBox("Fill", fillArea.transform, Vector2.zero, Vector2.zero, new Color(0.30f, 0.82f, 1f, 1f), ProceduralAssetFactory.UiRoundedPillSprite);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = new Vector2(0f, 0.5f);
            haRt.anchorMax = new Vector2(1f, 0.5f);
            haRt.sizeDelta = new Vector2(-12f, 18f);
            haRt.anchoredPosition = Vector2.zero;

            GameObject handle = CreateBox("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(18f, 0f), new Color(1f, 0.86f, 0.30f, 1f));
            var handleImg = handle.GetComponent<Image>();
            handleImg.sprite = ProceduralAssetFactory.CircleSprite;

            var slider = go.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.fillRect = fillRt;
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;
            var scb = slider.colors;
            scb.normalColor = Color.white;
            scb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            scb.selectedColor = new Color(1.24f, 1.24f, 1.24f, 1f);
            scb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            slider.colors = scb;
            slider.SetValueWithoutNotify(Mathf.Clamp(initialVal, minVal, maxVal));
            if (onChanged != null)
                slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        // =====================================================================
        // CONTROLLER MENU NAVIGATION & SELECTION FOCUS RING
        // =====================================================================
        private void BuildFocusRingOverlay()
        {
            if (_canvas == null || _uiFocusRingObj != null) return;
            _uiFocusRingObj = new GameObject("UiControllerFocusRing");
            _uiFocusRingObj.transform.SetParent(_canvas.transform, false);
            _uiFocusRingRt = _uiFocusRingObj.AddComponent<RectTransform>();
            _uiFocusRingRt.anchorMin = new Vector2(0.5f, 0.5f);
            _uiFocusRingRt.anchorMax = new Vector2(0.5f, 0.5f);
            _uiFocusRingRt.sizeDelta = new Vector2(120f, 44f);
            _uiFocusRingImg = _uiFocusRingObj.AddComponent<Image>();
            _uiFocusRingImg.sprite = ProceduralAssetFactory.UiFocusFrameSprite;
            _uiFocusRingImg.type = Image.Type.Sliced;
            _uiFocusRingImg.color = new Color(1f, 0.86f, 0.24f, 0.96f);
            _uiFocusRingImg.raycastTarget = false;

            _uiFocusBadgeObj = CreateRoundedBox("FocusBtnBadge", _uiFocusRingObj.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(24f, 18f), new Color(0.05f, 0.08f, 0.14f, 0.96f), ProceduralAssetFactory.UiRoundedPillSprite);
            var badgeImg = _uiFocusBadgeObj.GetComponent<Image>();
            badgeImg.raycastTarget = false;
            var badgeOutline = _uiFocusBadgeObj.AddComponent<Outline>();
            badgeOutline.effectColor = new Color(0.38f, 0.92f, 1f, 0.95f);
            badgeOutline.effectDistance = new Vector2(1.2f, 1.2f);
            _uiFocusBadgeText = CreateText("BadgeTxt", _uiFocusBadgeObj.transform, Vector2.zero, new Vector2(26f, 18f), "A", 10, FontStyle.Bold, new Color(0.44f, 0.96f, 0.68f), TextAnchor.MiddleCenter);
            _uiFocusRingObj.SetActive(false);
        }

        private GameObject GetActiveMenuRoot()
        {
            if (_crateModalOverlay != null && _crateModalOverlay.activeSelf) return _crateModalOverlay;
            if (_coinStorePanel != null && _coinStorePanel.activeSelf) return _coinStorePanel;
            if (_keybindPanel != null && _keybindPanel.activeSelf) return _keybindPanel;
            if (_mainOptionsPanel != null && _mainOptionsPanel.activeSelf) return _mainOptionsPanel;
            if (_questsPanel != null && _questsPanel.activeSelf) return _questsPanel;
            if (_guidePanel != null && _guidePanel.activeSelf) return _guidePanel;
            if (_lobbyBrowserPanel != null && _lobbyBrowserPanel.activeSelf) return _lobbyBrowserPanel;
            if (_itemCustomPanel != null && _itemCustomPanel.activeSelf) return _itemCustomPanel;
            if (_pausePanel != null && _pausePanel.activeSelf) return _pausePanel;
            if (_inventoryPanel != null && _inventoryPanel.activeSelf) return _inventoryPanel;
            if (_endPanel != null && _endPanel.activeSelf) return _endPanel;
            bool inLobby = GameManager.Instance == null || GameManager.Instance.State == GameState.Lobby || GameManager.Instance.IsLobbyDemo;
            if (inLobby && _lobbyPanel != null && _lobbyPanel.activeSelf) return _lobbyPanel;
            return null;
        }

        private static bool IsNavigableSelectable(Selectable s)
        {
            if (s == null || !s.IsActive() || !s.IsInteractable()) return false;
            return s is Button || s is Slider || s is InputField;
        }

        private Selectable FindSelectableByName(GameObject root, string goName)
        {
            if (root == null) return null;
            var all = root.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.name == goName && IsNavigableSelectable(all[i]))
                    return all[i];
            }
            return null;
        }

        private Selectable GetDefaultFocusForMenu(GameObject root)
        {
            if (root == null) return null;
            if (root == _lobbyPanel)
                return FindSelectableByName(root, "PlayBtn") ?? FindFirstNavigable(root);
            if (root == _coinStorePanel)
                return FindSelectableByName(root, "CoinPackBuyBtn_2") ?? FindSelectableByName(root, "CoinPackBuyBtn_0") ?? FindFirstNavigable(root);
            if (root == _crateModalOverlay)
            {
                if (_crateSkipBtnObj != null && _crateSkipBtnObj.activeSelf)
                    return _crateSkipBtnObj.GetComponent<Selectable>();
                if (_crateEquipCloseBtnObj != null && _crateEquipCloseBtnObj.activeSelf)
                    return _crateEquipCloseBtnObj.GetComponent<Selectable>();
                if (_crateOkayBtnObj != null && _crateOkayBtnObj.activeSelf)
                    return _crateOkayBtnObj.GetComponent<Selectable>();
                return FindFirstNavigable(root);
            }
            if (root == _keybindPanel)
                return FindSelectableByName(root, "KbSaveCloseBtn") ?? FindFirstNavigable(root);
            if (root == _mainOptionsPanel)
                return FindSelectableByName(root, "MainKeybindsBtn") ?? FindSelectableByName(root, "CloseMainOptionsBtn") ?? FindFirstNavigable(root);
            if (root == _questsPanel)
                return FindSelectableByName(root, "CloseQuestsBtn") ?? FindFirstNavigable(root);
            if (root == _guidePanel)
                return FindSelectableByName(root, "CloseGuide") ?? FindFirstNavigable(root);
            if (root == _lobbyBrowserPanel)
                return FindSelectableByName(root, "JoinBtn") ?? FindSelectableByName(root, "RefreshBrowserBtn") ?? FindFirstNavigable(root);
            if (root == _itemCustomPanel)
                return FindSelectableByName(root, $"ItemCat_{_itemCustomCatFilter}") ?? FindSelectableByName(root, "CloseItemCustomBtn") ?? FindFirstNavigable(root);
            if (root == _pausePanel)
                return FindSelectableByName(root, "ResumeBtn") ?? FindFirstNavigable(root);
            if (root == _inventoryPanel)
            {
                int slotIdx = _boundPlayer != null ? Mathf.Clamp(_boundPlayer.Inventory.activeSlotIndex, 0, InventorySystem.SlotCount - 1) : 0;
                return FindSelectableByName(root, $"InvSlot_{slotIdx}") ?? FindFirstNavigable(root);
            }
            if (root == _endPanel)
                return FindSelectableByName(root, "NextTryBtn") ?? FindSelectableByName(root, "BackLobbyBtn") ?? FindFirstNavigable(root);
            return FindFirstNavigable(root);
        }

        private Selectable FindFirstNavigable(GameObject root)
        {
            if (root == null) return null;
            var all = root.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < all.Length; i++)
            {
                if (IsNavigableSelectable(all[i])) return all[i];
            }
            return null;
        }

        private Vector2 GetRectCenterInCanvas(RectTransform rt)
        {
            if (rt == null || _canvasRt == null) return Vector2.zero;
            rt.GetWorldCorners(_focusWorldCorners);
            Vector3 worldMid = (_focusWorldCorners[0] + _focusWorldCorners[2]) * 0.5f;
            Vector3 local = _canvasRt.InverseTransformPoint(worldMid);
            return new Vector2(local.x, local.y);
        }

        private void CollectNavigableSelectables(GameObject root, List<Selectable> results)
        {
            results.Clear();
            if (root == null) return;
            var all = root.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < all.Length; i++)
            {
                if (IsNavigableSelectable(all[i]))
                    results.Add(all[i]);
            }
        }

        private Selectable FindBestDirectionalSelectable(GameObject root, Selectable current, Vector2 dir)
        {
            if (root == null || dir.sqrMagnitude < 0.01f) return current;
            CollectNavigableSelectables(root, _menuSelectableBuf);
            if (_menuSelectableBuf.Count == 0) return null;
            if (current == null || !IsNavigableSelectable(current)) return GetDefaultFocusForMenu(root);

            Vector2 curPos = GetRectCenterInCanvas(current.GetComponent<RectTransform>());
            Vector2 ndir = dir.normalized;
            Vector2 perpAxis = new Vector2(-ndir.y, ndir.x);

            Selectable bestAligned = null;
            float bestAlignedScore = float.MaxValue;
            Selectable bestFallback = null;
            float bestFallbackScore = float.MaxValue;

            for (int i = 0; i < _menuSelectableBuf.Count; i++)
            {
                var cand = _menuSelectableBuf[i];
                if (cand == current) continue;
                Vector2 cPos = GetRectCenterInCanvas(cand.GetComponent<RectTransform>());
                Vector2 delta = cPos - curPos;
                float along = Vector2.Dot(delta, ndir);
                if (along <= 5f) continue;

                float perp = Mathf.Abs(Vector2.Dot(delta, perpAxis));
                float score = along + perp * 2.15f;

                if (perp <= along * 1.45f + 42f)
                {
                    if (score < bestAlignedScore)
                    {
                        bestAlignedScore = score;
                        bestAligned = cand;
                    }
                }
                else if (score < bestFallbackScore)
                {
                    bestFallbackScore = score;
                    bestFallback = cand;
                }
            }

            return bestAligned != null ? bestAligned : (bestFallback != null ? bestFallback : current);
        }

        private void EnsureSelectableVisibleInScrollRect(Selectable sel, ScrollRect scroll)
        {
            if (sel == null || scroll == null || scroll.content == null || scroll.viewport == null) return;
            var sRt = sel.GetComponent<RectTransform>();
            if (sRt == null || !sRt.IsChildOf(scroll.content)) return;

            scroll.viewport.GetWorldCorners(_focusWorldCorners);
            float viewMinY = _focusWorldCorners[0].y;
            float viewMaxY = _focusWorldCorners[1].y;

            sRt.GetWorldCorners(_focusWorldCorners);
            float itemMinY = _focusWorldCorners[0].y;
            float itemMaxY = _focusWorldCorners[1].y;

            float contentH = scroll.content.rect.height * scroll.content.lossyScale.y;
            float viewH = scroll.viewport.rect.height * scroll.viewport.lossyScale.y;
            float scrollable = contentH - viewH;
            if (scrollable <= 1f) return;

            float pad = 12f * scroll.viewport.lossyScale.y;
            float deltaWorld = 0f;
            if (itemMaxY + pad > viewMaxY)
                deltaWorld = (itemMaxY + pad) - viewMaxY;
            else if (itemMinY - pad < viewMinY)
                deltaWorld = (itemMinY - pad) - viewMinY;

            if (Mathf.Abs(deltaWorld) > 0.5f)
            {
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + deltaWorld / scrollable);
            }
        }

        private void HandleLobbyColumnJump(int dir)
        {
            if (_currentMenuFocus == null)
            {
                _currentMenuFocus = GetDefaultFocusForMenu(_lobbyPanel);
                return;
            }
            float curX = GetRectCenterInCanvas(_currentMenuFocus.GetComponent<RectTransform>()).x;
            int col = curX < -220f ? 0 : (curX > 220f ? 2 : 1);
            int nextCol = (col + dir + 3) % 3;
            Selectable target = null;
            if (nextCol == 0)
            {
                target = FindSelectableByName(_lobbyPanel, "ShopItemAction")
                    ?? FindSelectableByName(_lobbyPanel, "CrateBtn_0")
                    ?? FindSelectableByName(_lobbyPanel, "BuyBoost2xBtn")
                    ?? FindSelectableByName(_lobbyPanel, "LeftTabShopBtn");
            }
            else if (nextCol == 1)
            {
                target = FindSelectableByName(_lobbyPanel, "PlayBtn");
            }
            else
            {
                target = FindSelectableByName(_lobbyPanel, "TabStatsBtn")
                    ?? FindSelectableByName(_lobbyPanel, "TabRankedBtn")
                    ?? FindSelectableByName(_lobbyPanel, "TabOnlineBtn");
            }
            if (target != null && target != _currentMenuFocus)
            {
                _currentMenuFocus = target;
                SoundLibrary.PlayUi("crate_tick", 0.16f, 0.06f);
            }
        }

        private void UpdateMenuNavigationAndFocusRing()
        {
            if (_capturingKeybindAction.HasValue)
            {
                if (_uiFocusRingObj != null && _uiFocusRingObj.activeSelf)
                    _uiFocusRingObj.SetActive(false);
                return;
            }

            GameObject activeRoot = GetActiveMenuRoot();
            if (activeRoot == null)
            {
                _lastActiveMenuRoot = null;
                _lastCrateRevealState = false;
                if (_uiFocusRingObj != null && _uiFocusRingObj.activeSelf)
                    _uiFocusRingObj.SetActive(false);
                return;
            }

            if (activeRoot != _lastActiveMenuRoot)
            {
                bool returningToLobby = activeRoot == _lobbyPanel &&
                    (_lastActiveMenuRoot == _guidePanel || _lastActiveMenuRoot == _lobbyBrowserPanel ||
                     _lastActiveMenuRoot == _itemCustomPanel || _lastActiveMenuRoot == _questsPanel ||
                     _lastActiveMenuRoot == _mainOptionsPanel || _lastActiveMenuRoot == _keybindPanel ||
                     _lastActiveMenuRoot == _crateModalOverlay || _lastActiveMenuRoot == _coinStorePanel);

                _lastActiveMenuRoot = activeRoot;
                _lastCrateRevealState = false;
                _uiNavHeldDir = Vector2.zero;
                _uiNavRepeatTimer = 0f;

                if (returningToLobby && _savedLobbyFocus != null && IsNavigableSelectable(_savedLobbyFocus))
                    _currentMenuFocus = _savedLobbyFocus;
                else
                    _currentMenuFocus = GetDefaultFocusForMenu(activeRoot);
            }

            if (activeRoot == _crateModalOverlay)
            {
                bool revealed = _crateSkipBtnObj == null || !_crateSkipBtnObj.activeSelf;
                if (revealed && !_lastCrateRevealState)
                {
                    _lastCrateRevealState = true;
                    _currentMenuFocus = GetDefaultFocusForMenu(_crateModalOverlay);
                }
            }

            if (!InputAdapter.IsUsingController)
            {
                if (_uiFocusRingObj != null && _uiFocusRingObj.activeSelf)
                    _uiFocusRingObj.SetActive(false);
                if (InputAdapter.GetCancelDown())
                {
                    if (activeRoot == _coinStorePanel) CloseCoinStorePanel();
                    else if (activeRoot == _keybindPanel) CloseKeybindPanel();
                    else if (activeRoot == _mainOptionsPanel) _mainOptionsPanel.SetActive(false);
                    else if (activeRoot == _questsPanel) _questsPanel.SetActive(false);
                    else if (activeRoot == _guidePanel) _guidePanel.SetActive(false);
                    else if (activeRoot == _lobbyBrowserPanel) _lobbyBrowserPanel.SetActive(false);
                    else if (activeRoot == _itemCustomPanel) _itemCustomPanel.SetActive(false);
                }
                return;
            }

            if (_currentMenuFocus == null || !IsNavigableSelectable(_currentMenuFocus) || !_currentMenuFocus.transform.IsChildOf(activeRoot.transform))
                _currentMenuFocus = GetDefaultFocusForMenu(activeRoot);

            // Smooth scroll in scrollable modals (Right Stick or Left Stick inside Guide)
            if (activeRoot == _guidePanel && _guideScrollRect != null)
            {
                float scrollInput = InputAdapter.GetUiScrollY();
                if (Mathf.Abs(scrollInput) < 0.05f)
                    scrollInput = InputAdapter.GetUiNavVector().y;
                if (Mathf.Abs(scrollInput) > 0.15f)
                    _guideScrollRect.verticalNormalizedPosition = Mathf.Clamp01(_guideScrollRect.verticalNormalizedPosition + scrollInput * Time.unscaledDeltaTime * 1.35f);
            }
            else if (activeRoot == _itemCustomPanel && _itemCustomScrollRect != null)
            {
                float scrollInput = InputAdapter.GetUiScrollY();
                if (Mathf.Abs(scrollInput) > 0.15f)
                    _itemCustomScrollRect.verticalNormalizedPosition = Mathf.Clamp01(_itemCustomScrollRect.verticalNormalizedPosition + scrollInput * Time.unscaledDeltaTime * 1.15f);
            }
            else if (activeRoot == _keybindPanel && _keybindScrollRect != null)
            {
                float scrollInput = InputAdapter.GetUiScrollY();
                if (Mathf.Abs(scrollInput) > 0.15f)
                    _keybindScrollRect.verticalNormalizedPosition = Mathf.Clamp01(_keybindScrollRect.verticalNormalizedPosition + scrollInput * Time.unscaledDeltaTime * 1.15f);
            }

            // [LB / RB] Quick area or category jump
            int tabDir = InputAdapter.GetUiTabCycleDir();
            if (tabDir != 0)
            {
                if (activeRoot == _lobbyPanel)
                    HandleLobbyColumnJump(tabDir);
                else if (activeRoot == _itemCustomPanel)
                {
                    _itemCustomCatFilter = (_itemCustomCatFilter + tabDir + 8) % 8;
                    RebuildItemCustomWeaponGrid();
                    RefreshItemCustomizationVisuals();
                    _currentMenuFocus = FindSelectableByName(_itemCustomPanel, $"ItemCat_{_itemCustomCatFilter}") ?? GetDefaultFocusForMenu(_itemCustomPanel);
                    SoundLibrary.PlayUi("crate_tick", 0.16f, 0.06f);
                }
                else if (activeRoot == _keybindPanel)
                {
                    _keybindTabIsController = !_keybindTabIsController;
                    RebuildKeybindRows();
                    _currentMenuFocus = GetDefaultFocusForMenu(_keybindPanel);
                    SoundLibrary.PlayUi("crate_tick", 0.16f, 0.06f);
                }
            }

            // Directional navigation (D-Pad & Left Stick with smooth repeat)
            Vector2 navRaw = InputAdapter.GetUiNavVector();
            Vector2 navDir = Vector2.zero;
            if (navRaw.sqrMagnitude > 0.04f)
            {
                navDir = Mathf.Abs(navRaw.x) >= Mathf.Abs(navRaw.y)
                    ? new Vector2(Mathf.Sign(navRaw.x), 0f)
                    : new Vector2(0f, Mathf.Sign(navRaw.y));
            }

            if (navDir == Vector2.zero)
            {
                _uiNavHeldDir = Vector2.zero;
                _uiNavRepeatTimer = 0f;
            }
            else
            {
                bool triggerStep = false;
                if (navDir != _uiNavHeldDir)
                {
                    _uiNavHeldDir = navDir;
                    _uiNavRepeatTimer = 0.34f;
                    triggerStep = true;
                }
                else
                {
                    _uiNavRepeatTimer -= Time.unscaledDeltaTime;
                    if (_uiNavRepeatTimer <= 0f)
                    {
                        _uiNavRepeatTimer = 0.12f;
                        triggerStep = true;
                    }
                }

                if (triggerStep)
                {
                    if (_currentMenuFocus is InputField curInput && curInput.isFocused)
                        curInput.DeactivateInputField();

                    if (_currentMenuFocus is Slider curSlider && Mathf.Abs(navDir.x) > 0.5f)
                    {
                        if (curSlider == _pauseCtrlSensSlider || curSlider == _mainOptCtrlSensSlider)
                            StepControllerSens(navDir.x > 0f ? 0.10f : -0.10f);
                        else
                            curSlider.value += navDir.x * (curSlider.maxValue - curSlider.minValue) * 0.08f;
                    }
                    else if (activeRoot != _guidePanel)
                    {
                        Selectable next = FindBestDirectionalSelectable(activeRoot, _currentMenuFocus, navDir);
                        if (next != null && next != _currentMenuFocus)
                        {
                            _currentMenuFocus = next;
                            SoundLibrary.PlayUi("crate_tick", 0.14f, 0.06f);
                            if (activeRoot == _itemCustomPanel)
                                EnsureSelectableVisibleInScrollRect(next, _itemCustomScrollRect);
                            else if (activeRoot == _keybindPanel)
                                EnsureSelectableVisibleInScrollRect(next, _keybindScrollRect);
                        }
                    }
                }
            }

            bool focusRingWasVisible = _uiFocusRingObj != null && _uiFocusRingObj.activeSelf;

            // [A] Confirm / Press focused button (skip firing on wake-up frame so the focus ring appears first)
            if (focusRingWasVisible && InputAdapter.GetUiConfirmDown() && _currentMenuFocus != null && IsNavigableSelectable(_currentMenuFocus))
            {
                if (activeRoot == _lobbyPanel)
                    _savedLobbyFocus = _currentMenuFocus;

                if (_currentMenuFocus is Button btn)
                {
                    btn.onClick?.Invoke();
                }
                else if (_currentMenuFocus is InputField inf)
                {
                    inf.Select();
                    inf.ActivateInputField();
                }
            }

            // [B] Back closes Lobby & Crate modals
            if (InputAdapter.GetUiBackDown())
            {
                if (activeRoot == _crateModalOverlay)
                {
                    if (_crateSkipBtnObj == null || !_crateSkipBtnObj.activeSelf)
                    {
                        HideCrateModal();
                        RefreshLeftShopPanel();
                        SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                    }
                }
                else if (activeRoot == _coinStorePanel)
                {
                    CloseCoinStorePanel();
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
                else if (activeRoot == _keybindPanel)
                {
                    CloseKeybindPanel();
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
                else if (activeRoot == _mainOptionsPanel)
                {
                    _mainOptionsPanel.SetActive(false);
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
                else if (activeRoot == _questsPanel)
                {
                    _questsPanel.SetActive(false);
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
                else if (activeRoot == _guidePanel)
                {
                    _guidePanel.SetActive(false);
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
                else if (activeRoot == _lobbyBrowserPanel)
                {
                    _lobbyBrowserPanel.SetActive(false);
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
                else if (activeRoot == _itemCustomPanel)
                {
                    _itemCustomPanel.SetActive(false);
                    SoundLibrary.PlayUi("crate_tick", 0.18f, 0.02f);
                }
            }

            UpdateFocusRingVisual();
        }

        private void LateUpdate()
        {
            ApplyFullGameLocalizationPass(forceWorldScan: false);
        }

        private void ApplyFullGameLocalizationPass(bool forceWorldScan)
        {
            bool wantEn = Loc.IsEnglish;
            bool modeChanged = wantEn != _lastLocEnglish;
            _lastLocEnglish = wantEn;

            if (_canvas != null && (wantEn || modeChanged))
            {
                _uiLocTextBuf.Clear();
                _canvas.GetComponentsInChildren(modeChanged, _uiLocTextBuf);
                for (int i = 0; i < _uiLocTextBuf.Count; i++)
                {
                    var txt = _uiLocTextBuf[i];
                    if (txt == null) continue;
                    if (txt == _guideBodyText) continue;

                    // Never alter user-editable InputField text (player name / join codes)
                    var parentInput = txt.GetComponentInParent<InputField>();
                    if (parentInput != null && parentInput.textComponent == txt)
                        continue;

                    string cur = txt.text;
                    if (string.IsNullOrEmpty(cur)) continue;

                    if (wantEn)
                    {
                        if (_uiLocCache.TryGetValue(txt, out var entry) && entry.translated == cur)
                            continue;
                        string tr = Loc.Tr(cur);
                        _uiLocCache[txt] = new LocCacheEntry { raw = cur, translated = tr };
                        if (tr != cur)
                            txt.text = tr;
                    }
                    else if (_uiLocCache.TryGetValue(txt, out var entry))
                    {
                        if (cur == entry.translated && !string.IsNullOrEmpty(entry.raw) && entry.raw != cur)
                            txt.text = entry.raw;
                    }
                }
                if (!wantEn && modeChanged)
                {
                    _uiLocCache.Clear();
                }
                else if (_uiLocCache.Count > 512)
                {
                    _deadUiLocKeys.Clear();
                    foreach (var kv in _uiLocCache)
                    {
                        if (kv.Key == null) _deadUiLocKeys.Add(kv.Key);
                    }
                    for (int i = 0; i < _deadUiLocKeys.Count; i++)
                        _uiLocCache.Remove(_deadUiLocKeys[i]);
                }
            }

            _worldLocScanTimer -= Time.unscaledDeltaTime;
            if (forceWorldScan || modeChanged || (wantEn && _worldLocScanTimer <= 0f))
            {
                _worldLocScanTimer = 0.25f;
                var worldTexts = FindObjectsByType<TextMesh>(FindObjectsSortMode.None);
                for (int i = 0; i < worldTexts.Length; i++)
                {
                    var tm = worldTexts[i];
                    if (tm == null) continue;
                    // Skip floating teammate/character name tags
                    if (tm.GetComponentInParent<CharacterEntity>() != null) continue;

                    string cur = tm.text;
                    if (string.IsNullOrEmpty(cur)) continue;

                    if (wantEn)
                    {
                        if (_worldLocCache.TryGetValue(tm, out var entry) && entry.translated == cur)
                            continue;
                        string tr = Loc.Tr(cur);
                        _worldLocCache[tm] = new LocCacheEntry { raw = cur, translated = tr };
                        if (tr != cur)
                            tm.text = tr;
                    }
                    else if (_worldLocCache.TryGetValue(tm, out var entry))
                    {
                        if (cur == entry.translated && !string.IsNullOrEmpty(entry.raw) && entry.raw != cur)
                            tm.text = entry.raw;
                    }
                }
                if (!wantEn && modeChanged)
                    _worldLocCache.Clear();
            }
        }

        private void UpdateFocusRingVisual()
        {
            if (_uiFocusRingObj == null || _uiFocusRingRt == null || _canvasRt == null) return;
            if (!InputAdapter.IsUsingController || _currentMenuFocus == null || !IsNavigableSelectable(_currentMenuFocus))
            {
                if (_uiFocusRingObj.activeSelf) _uiFocusRingObj.SetActive(false);
                return;
            }

            var targetRt = _currentMenuFocus.GetComponent<RectTransform>();
            if (targetRt == null)
            {
                _uiFocusRingObj.SetActive(false);
                return;
            }

            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != _currentMenuFocus.gameObject)
                es.SetSelectedGameObject(_currentMenuFocus.gameObject);

            targetRt.GetWorldCorners(_focusWorldCorners);
            Vector3 cMin = _canvasRt.InverseTransformPoint(_focusWorldCorners[0]);
            Vector3 cMax = _canvasRt.InverseTransformPoint(_focusWorldCorners[2]);

            float pulse01 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.0f);
            float pad = 7f + pulse01 * 2.5f;
            float w = Mathf.Abs(cMax.x - cMin.x) + pad * 2f;
            float h = Mathf.Abs(cMax.y - cMin.y) + pad * 2f;

            _uiFocusRingObj.SetActive(true);
            _uiFocusRingObj.transform.SetAsLastSibling();
            _uiFocusRingRt.anchoredPosition = new Vector2((cMin.x + cMax.x) * 0.5f, (cMin.y + cMax.y) * 0.5f);
            _uiFocusRingRt.sizeDelta = new Vector2(w, h);

            if (_uiFocusRingImg != null)
            {
                _uiFocusRingImg.color = Color.Lerp(
                    new Color(0.36f, 0.92f, 1.0f, 0.96f),
                    new Color(1.0f, 0.86f, 0.24f, 1.0f),
                    pulse01);
            }
            if (_uiFocusBadgeText != null)
            {
                bool isSlider = _currentMenuFocus is Slider;
                _uiFocusBadgeText.text = isSlider ? "◀ ▶" : "A";
                if (_uiFocusBadgeObj != null)
                {
                    var bRt = _uiFocusBadgeObj.GetComponent<RectTransform>();
                    if (bRt != null) bRt.sizeDelta = new Vector2(isSlider ? 38f : 22f, 18f);
                    _uiFocusBadgeText.GetComponent<RectTransform>().sizeDelta = new Vector2(isSlider ? 36f : 22f, 18f);
                }
            }
        }

        private InputField CreateInputField(string name, Transform parent, Vector2 pos, Vector2 size, string defaultText, string placeholder = "")
        {
            GameObject go = CreateRoundedBox(name, parent, pos, size, new Color(0.07f, 0.09f, 0.12f, 1f), ProceduralAssetFactory.UiRoundedButtonSprite, borderAlpha: 0.14f);
            var txt = CreateText("Text", go.transform, Vector2.zero, size - new Vector2(24, 8), defaultText, 17, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            txt.supportRichText = false;
            var input = go.AddComponent<InputField>();
            input.textComponent = txt;
            if (!string.IsNullOrEmpty(placeholder))
            {
                var phTxt = CreateText("Placeholder", go.transform, Vector2.zero, size - new Vector2(24, 8), placeholder, 15, FontStyle.Italic, new Color(0.48f, 0.54f, 0.62f), TextAnchor.MiddleLeft);
                input.placeholder = phTxt;
            }
            input.text = defaultText;
            input.characterLimit = 18;
            return input;
        }

        private static void ScalePanelCrisp(RectTransform root, float scale)
        {
            if (root == null || Mathf.Approximately(scale, 1f)) return;
            ScalePanelCrispNode(root, scale);
        }

        private static void ScalePanelCrispNode(RectTransform rt, float scale)
        {
            if (rt == null) return;

            if (rt.anchorMin == rt.anchorMax)
            {
                rt.anchoredPosition *= scale;
                rt.sizeDelta *= scale;
            }
            else
            {
                rt.offsetMin *= scale;
                rt.offsetMax *= scale;
            }

            var txt = rt.GetComponent<Text>();
            if (txt != null)
            {
                txt.fontSize = Mathf.Max(8, Mathf.RoundToInt(txt.fontSize * scale));
                if (txt.resizeTextForBestFit)
                {
                    txt.resizeTextMinSize = Mathf.Max(6, Mathf.RoundToInt(txt.resizeTextMinSize * scale));
                    txt.resizeTextMaxSize = Mathf.Max(txt.resizeTextMinSize, Mathf.RoundToInt(txt.resizeTextMaxSize * scale));
                }
            }

            var shadow = rt.GetComponent<Shadow>();
            if (shadow != null)
                shadow.effectDistance *= scale;

            var vlg = rt.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.padding = new RectOffset(
                    Mathf.RoundToInt(vlg.padding.left * scale),
                    Mathf.RoundToInt(vlg.padding.right * scale),
                    Mathf.RoundToInt(vlg.padding.top * scale),
                    Mathf.RoundToInt(vlg.padding.bottom * scale));
                vlg.spacing *= scale;
            }

            for (int i = 0; i < rt.childCount; i++)
            {
                if (rt.GetChild(i) is RectTransform childRt)
                    ScalePanelCrispNode(childRt, scale);
            }
        }
    }

    public class HotbarSlotClickHandler : MonoBehaviour, IPointerClickHandler
    {
        private System.Action _onLeftClick;
        private System.Action _onRightClick;

        public void Init(System.Action onLeftClick, System.Action onRightClick)
        {
            _onLeftClick = onLeftClick;
            _onRightClick = onRightClick;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                _onRightClick?.Invoke();
            else if (eventData.button == PointerEventData.InputButton.Left)
                _onLeftClick?.Invoke();
        }
    }

    public class OrbitalMapClickHandler : MonoBehaviour, IPointerClickHandler
    {
        private CircleRoyaleUI _ui;
        private RectTransform _mapRect;

        public void Init(CircleRoyaleUI ui, RectTransform mapRect)
        {
            _ui = ui;
            _mapRect = mapRect;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_ui == null || _mapRect == null) return;
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                _ui.RemoveLastOrbitalTarget();
                return;
            }
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
                {
                    Vector2 size = _mapRect.rect.size;
                    if (size.x > 1f && size.y > 1f)
                    {
                        float nx = local.x / size.x + 0.5f;
                        float ny = local.y / size.y + 0.5f;
                        _ui.TryAddOrbitalTargetFromNorm(new Vector2(nx, ny));
                    }
                }
            }
        }
    }
}

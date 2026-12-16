using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MagicalGirl2D
{
    /// <summary>
    /// v5.0 Commercial-Grade Native Unity uGUI Canvas UI System for "Stitch the Sky"!
    /// ZERO OnGUI boxes! Built entirely with Unity Canvas (1920x1080 CanvasScaler),
    /// bespoke hand-painted ornamental UI graphic assets, circular portrait masking,
    /// interactive hover-scaling ribbon buttons, smooth CanvasGroup fades,
    /// full-width illustrated anime Ultimate splash, and Gothic Baroque Boss Bar!
    /// </summary>
    public class MagicalGirl2DHud : MonoBehaviour
    {
        public static MagicalGirl2DHud Instance { get; private set; }

        [Header("HUD Visibility (Inspector Tunable)")]
        public bool showHud = true;
        public bool showHeroWorldHpBar = true;

        private MagicalGirl2DController _player;

        // ======================================================================
        // BESPOKE PAINTED ART ASSETS (Resources/UI)
        // ======================================================================
        private Sprite _logoSpr;
        private Sprite _emblemSpr;
        private Sprite _heroFrameSpr;
        private Sprite _bossFrameSpr;
        private Sprite _btnPlaqueSpr;
        private Sprite _modalFrameSpr;
        private Sprite _vnPanelSpr;
        private Sprite _vnNameplateSpr;
        private Sprite _vnNextBadgeSpr;
        private Texture2D _endingClearArtTex;
        private GameObject _endingClearCardObj;
        private GameObject _defeatGrimoireCardObj;
        private Text _clearHeaderTxt;
        private Text _clearRankTxt;
        private Text _clearDetailsTxt;
        private RectTransform _dialoguePortraitRt;
        private RectTransform _dialogueNextBadgeRt;
        private Texture2D _ultimateCutInTex;
        private Texture2D _transformCutInTex;
        private Text _ultSplashEyebrowTxt;

        // Smooth procedural gradient & circle mask sprites
        private Sprite _whiteSpr;
        private Sprite _circleSpr;
        private Sprite _gradRightFadeSpr;
        private Sprite _gradLeftFadeSpr;
        private Sprite _gradCenterFadeSpr;
        private Sprite _radialGlowSpr;
        private Sprite _heartFullSpr;
        private Sprite _heartEmptySpr;
        private Sprite _hazardChevronSpr;
        private Sprite _scanlineSpr;
        private Font _uiFont;

        // ======================================================================
        // NATIVE uGUI CANVAS HIERARCHY REFERENCES
        // ======================================================================
        private Canvas _canvas;
        private CanvasGroup _gameplayGroup;

        // 0. Backdrops (Ultimate Cosmos / Defeat Dim / White Impact Flash)
        private GameObject _ultBackdropObj;
        private Image _ultDimImg;
        private RectTransform _ultTopBar, _ultBotBar;
        private GameObject _defeatBackdropObj;
        private Image _defeatDimImg;
        private RectTransform _defeatTopBar, _defeatBotBar;
        private Image _whiteFlashImg;

        // 1. Title Screen
        private CanvasGroup _titleGroup;
        private RectTransform _titleLogoRt;
        private Image _titleLogoGlowImg;
        private Text _titlePromptTxt;
        private CanvasGroup _controlsCardGroup;
        private Text _controlsBtnTxt;

        // 2. Top-Left Painted Hero HUD Medallion & Bars
        private RawImage _heroPortraitImg;
        private Image _heroMedallionGlowImg;
        private Image _heroHpDrainImg;
        private Image _heroHpFillImg;
        private Text _heroHpTxt;
        private Image _heroSilkFillImg;
        private Text _heroSilkTxt;
        private Text _heroSubStatusTxt;
        private Image[] _heroHeartImgs;

        // 3. Top-Center Minimal Objective Whisper
        private CanvasGroup _objGroup;
        private Image _objTopLine;
        private Text _objTitleTxt;
        private Text _objSubTxt;

        // 4. Top-Right Floating Style Rank
        private CanvasGroup _rankGroup;
        private RectTransform _rankLetterRt;
        private Image _rankGlowImg;
        private Text _rankLetterTxt;
        private Text _rankHitsTxt;

        // 5. Edge Navigation Cue
        private CanvasGroup _navGroup;
        private RectTransform _navRt;
        private Image _navBgImg;
        private Text _navTxt;

        // 6. Bottom-Center Painted Gothic Boss Health Bar
        private CanvasGroup _bossGroup;
        private Image _bossDrainImg;
        private Image _bossFillImg;
        private Text _bossNameTxt;
        private Text _bossStateTxt;

        // 7. Floating Action Toast
        private CanvasGroup _toastGroup;
        private Text _toastTxt;

        // 7B. Pixel-Art 2.5D 3-Lane Depth Radar (Only visible inside Skybridge / Boss Phase 2!)
        private CanvasGroup _depthRadarGroup;
        private Text _depthRadarHeaderTxt;
        private Text _depthRadarSubTxt;
        private readonly Image[] _depthLaneBg = new Image[3];
        private readonly Text[] _depthLaneLabel = new Text[3];
        private readonly Text[] _depthLaneTag = new Text[3];

        // 8. Hip Cyberpunk Pixel Cut-In Splash (Ultimate [R] & Transform [T])
        private CanvasGroup _ultSplashGroup;
        private RectTransform _ultSplashBandRt;
        private RawImage _ultSplashArtImg;
        private RawImage _ultSplashGlitchCyan;
        private RawImage _ultSplashGlitchPink;
        private RawImage _ultSplashTopHazard;
        private RawImage _ultSplashBotHazard;
        private Image _ultSplashAuraImg;
        private Image _ultSplashBadgeBgImg;
        private RectTransform _ultSplashSweepRt;
        private Text _ultSplashTitleTxt;
        private Text _ultSplashTitleShadowTxt;
        private Text _ultSplashSubTxt;
        private bool _ultSplashIsTransform;

        // 9. Sleek Cyber-Hazard Cut-In Ribbon (Boss Warning / Phase 2)
        private CanvasGroup _cutInGroup;
        private RectTransform _cutInBandRt;
        private Image _cutInTopLine, _cutInBotLine;
        private RawImage _cutInTopHazard, _cutInBotHazard;
        private RawImage _cutInPortraitImg;
        private Text _cutInTitleTxt;
        private Text _cutInSubTxt;

        // 10. Dramatic Victory / Defeat Center Banner
        private CanvasGroup _bannerGroup;
        private Image _bannerTopLine, _bannerBotLine;
        private Text _bannerTitleTxt;
        private Text _bannerSubTxt;

        // 11. Painted Celestial Grimoire Result Modal
        private CanvasGroup _resultGroup;
        private RectTransform _resultCardRt;
        private Text _resultHeaderTxt;
        private Text _resultRankTxt;
        private Text _resultDetailsTxt;

        // 12. ESC Cyber-Magical Pause Menu + Top-Right Quick Pause Button
        private CanvasGroup _pauseGroup;
        private Text _pauseBgmBtnTxt;
        private GameObject _pauseCornerBtnObj;
        private bool _isPaused;
        private float _savedTimeScaleBeforePause = 1f;
        private Action _onPauseRetryClicked;
        private Action _onPauseTitleClicked;

        // 13. Cyber-Dot Side-Scroll Minimap (Bottom-Right)
        private CanvasGroup _minimapGroup;
        private RectTransform _minimapTrackRt;
        private Text _minimapHeaderTxt;
        private Text _minimapPctTxt;
        private RectTransform _minimapPlayerBlip;
        private RectTransform _minimapBossBlip;
        private RectTransform _minimapRiftBlip;
        private readonly RectTransform[] _minimapEnemyBlips = new RectTransform[16];
        private readonly RectTransform[] _minimapPotionBlips = new RectTransform[4];
        private string _minimapChapterLabel = "CH.1";
        private bool _minimapRiftVisible;
        private float _minimapRiftWorldX;

        // 14. MapleStory / LaTale-Style Interactive Visual Novel Cutscene Box (Bottom-Center)
        public struct VnLine
        {
            public string stepTag;
            public string speaker;
            public string text;
            public string mood;
            public VnLine(string stepTag, string speaker, string text, string mood = "Default")
            {
                this.stepTag = stepTag;
                this.speaker = speaker;
                this.text = text;
                this.mood = mood;
            }
        }

        private CanvasGroup _dialogueGroup;
        private RawImage _dialoguePortraitImg;
        private Text _dialogueStepTagTxt;
        private Text _dialogueSpeakerTxt;
        private Text _dialogueBodyTxt;
        private Text _dialogueNextHintTxt;
        private bool _dialogueVisible;
        private VnLine[] _vnQueue;
        private int _vnIndex;
        private float _vnCharProgress;
        private float _vnLineLockTimer;
        private Action _onVnComplete;

        // 15. Prologue Skip Corner Button & Full-Screen Stage Title Card (— STITCH THE SKY — Stage 01)
        private GameObject _prologueSkipBtnObj;
        private Action _onPrologueSkipClicked;
        private bool _inPrologueMode;
        private CanvasGroup _stageCardGroup;
        private Text _stageCardMainTxt;
        private Text _stageCardSubTxt;
        private Image _stageCardLogoImg;
        private bool _stageCardActive;
        private float _stageCardTimer;
        private float _stageCardHold = 2.4f;
        private Action _onStageCardComplete;

        // World-Space Hero Micro-HP Bar
        private GameObject _worldBarRoot;
        private SpriteRenderer _worldBarBg;
        private SpriteRenderer _worldBarDrain;
        private SpriteRenderer _worldBarFill;
        private float _worldBarHighlightTimer;
        private int _lastPlayerHp = -1;

        // ======================================================================
        // RUNTIME STATE
        // ======================================================================
        private bool _titleVisible;
        private bool _showControlsOnTitle;
        private Action _onStartGameClicked;

        private float _heroHpDrain = 1f;
        private float _heroSilkSmooth;
        private float _rankBounceTimer;
        private int _lastComboHits;

        private int _navArrowDir;
        private string _navArrowLabel = "";
        private Color _navArrowColor = new Color(1f, 0.86f, 0.30f, 1f);

        private bool _bossActive;
        private string _bossName = "NIGHTMARE MARIONETTE EMPRESS";
        private float _bossHp01 = 1f;
        private float _bossHpDrain01 = 1f;
        private bool _bossShielded;
        private bool _bossStaggered;

        private float _ultimateDimAlpha;
        private float _defeatDimAlpha;
        private float _whiteImpactFlashAlpha;

        private float _ultSplashTimer;
        private float _ultSplashDuration = 1.15f;

        private float _cutInTimer;
        private float _cutInDuration = 0.85f;

        private bool _victoryBannerVisible;
        private bool _defeatBannerVisible;

        private bool _resultVisible;
        private Action _onRetryClicked;

        public bool IsTitleScreenOpen => _titleVisible;
        public bool IsPaused => _isPaused;
        public bool IsVnActive => _dialogueVisible && _vnQueue != null;
        public bool IsStageTitleCardActive => _stageCardActive;

        public void SetPrologueMode(bool active, Action onSkip = null)
        {
            _inPrologueMode = active;
            _onPrologueSkipClicked = active ? onSkip : null;
            if (_prologueSkipBtnObj != null)
            {
                _prologueSkipBtnObj.SetActive(active && !_titleVisible && !_resultVisible && !_isPaused && !_stageCardActive);
            }
            if (_minimapGroup != null)
            {
                _minimapGroup.gameObject.SetActive(!active);
            }
        }

        public void PlayVnSequence(VnLine[] lines, Action onComplete)
        {
            if (lines == null || lines.Length == 0)
            {
                onComplete?.Invoke();
                return;
            }
            _vnQueue = lines;
            _vnIndex = 0;
            _onVnComplete = onComplete;
            _dialogueVisible = true;
            if (_player != null) _player.IsInputLocked = true;
            if (_dialogueGroup != null)
            {
                _dialogueGroup.gameObject.SetActive(true);
                _dialogueGroup.alpha = 0f;
                _dialogueGroup.blocksRaycasts = true;
                _dialogueGroup.interactable = true;
            }
            ApplyCurrentVnLine();
        }

        public void StopVnSequence()
        {
            if (MagicalGirl2DAudio.Instance) MagicalGirl2DAudio.Instance.EndSpeech();
            _vnQueue = null;
            _onVnComplete = null;
            _dialogueVisible = false;
            if (_dialogueGroup != null)
            {
                _dialogueGroup.alpha = 0f;
                _dialogueGroup.blocksRaycasts = false;
                _dialogueGroup.interactable = false;
                _dialogueGroup.gameObject.SetActive(false);
            }
        }

        private void ApplyCurrentVnLine()
        {
            if (_vnQueue == null || _vnIndex < 0 || _vnIndex >= _vnQueue.Length) return;
            var line = _vnQueue[_vnIndex];
            _vnCharProgress = 0f;
            _vnLineLockTimer = 0.14f;
            if (_dialogueStepTagTxt != null) _dialogueStepTagTxt.text = string.IsNullOrEmpty(line.stepTag) ? "PROLOGUE" : line.stepTag;
            if (_dialogueSpeakerTxt != null) _dialogueSpeakerTxt.text = line.speaker;
            if (_dialogueBodyTxt != null) _dialogueBodyTxt.text = "";
            if (_dialoguePortraitImg != null && _player != null)
            {
                Texture2D tex = _player.GetStoryPortrait(line.mood);
                if (tex != null) tex.filterMode = FilterMode.Point;
                _dialoguePortraitImg.texture = tex;
                _dialoguePortraitImg.gameObject.SetActive(tex != null);
            }
            if (MagicalGirl2DAudio.Instance) MagicalGirl2DAudio.Instance.EndSpeech();
        }

        public void AdvanceVnLine()
        {
            if (_vnQueue == null || !_dialogueVisible || _vnLineLockTimer > 0f) return;
            var line = _vnQueue[_vnIndex];
            int fullLen = line.text != null ? line.text.Length : 0;
            if (Mathf.FloorToInt(_vnCharProgress) < fullLen)
            {
                if (MagicalGirl2DAudio.Instance) MagicalGirl2DAudio.Instance.EndSpeech();
                _vnCharProgress = fullLen;
                if (_dialogueBodyTxt != null) _dialogueBodyTxt.text = line.text;
                return;
            }
            _vnIndex++;
            if (_vnIndex < _vnQueue.Length)
            {
                ApplyCurrentVnLine();
            }
            else
            {
                var cb = _onVnComplete;
                StopVnSequence();
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayAnchorLatch();
                if (_player != null) _player.IsInputLocked = false;
                cb?.Invoke();
            }
        }

        public void ShowStageTitleCard(string stageLabel, string subLabel, float holdSec, Action onComplete)
        {
            _stageCardActive = true;
            _stageCardTimer = 0f;
            _stageCardHold = Mathf.Max(1.4f, holdSec);
            _onStageCardComplete = onComplete;
            if (_stageCardMainTxt != null) _stageCardMainTxt.text = stageLabel;
            if (_stageCardSubTxt != null) _stageCardSubTxt.text = subLabel;
            if (_stageCardGroup != null)
            {
                _stageCardGroup.gameObject.SetActive(true);
                _stageCardGroup.alpha = 0f;
                _stageCardGroup.blocksRaycasts = true;
                _stageCardGroup.interactable = true;
            }
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayVictoryFanfare();
        }

        public void HideStageTitleCard()
        {
            _stageCardActive = false;
            _onStageCardComplete = null;
            if (_stageCardGroup != null)
            {
                _stageCardGroup.alpha = 0f;
                _stageCardGroup.blocksRaycasts = false;
                _stageCardGroup.interactable = false;
                _stageCardGroup.gameObject.SetActive(false);
            }
        }

        public void ConfigurePauseCallbacks(Action onRetry, Action onReturnToTitle)
        {
            _onPauseRetryClicked = onRetry;
            _onPauseTitleClicked = onReturnToTitle;
        }

        public void SetMinimapContext(string chapterLabel, bool showRift = false, float riftWorldX = -6.5f)
        {
            _minimapChapterLabel = string.IsNullOrEmpty(chapterLabel) ? "CH.1" : chapterLabel;
            _minimapRiftVisible = showRift;
            _minimapRiftWorldX = riftWorldX;
        }

        public void ShowDialogueBanner(string speaker, string body, Texture2D portrait = null)
        {
            _dialogueVisible = true;
            if (_dialogueSpeakerTxt != null) _dialogueSpeakerTxt.text = speaker;
            if (_dialogueBodyTxt != null) _dialogueBodyTxt.text = body;
            if (_dialoguePortraitImg != null)
            {
                Texture2D tex = portrait != null ? portrait : (_player != null ? _player.ActivePortraitTexture : null);
                _dialoguePortraitImg.texture = tex;
                _dialoguePortraitImg.gameObject.SetActive(tex != null);
            }
            if (_dialogueGroup != null) _dialogueGroup.gameObject.SetActive(true);
        }

        public void HideDialogueBanner()
        {
            _dialogueVisible = false;
            if (_dialogueGroup != null)
            {
                _dialogueGroup.alpha = 0f;
                _dialogueGroup.gameObject.SetActive(false);
            }
        }

        public void SetPaused(bool paused)
        {
            if (_titleVisible || _resultVisible) paused = false;
            if (_isPaused == paused) return;
            _isPaused = paused;
            if (_isPaused)
            {
                _savedTimeScaleBeforePause = Time.timeScale > 0.01f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                if (_pauseGroup != null)
                {
                    _pauseGroup.gameObject.SetActive(true);
                    _pauseGroup.alpha = 1f;
                    _pauseGroup.blocksRaycasts = true;
                    _pauseGroup.interactable = true;
                }
                RefreshPauseBgmLabel();
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayWireShoot();
            }
            else
            {
                Time.timeScale = _savedTimeScaleBeforePause > 0.01f ? _savedTimeScaleBeforePause : 1f;
                if (_pauseGroup != null)
                {
                    _pauseGroup.alpha = 0f;
                    _pauseGroup.blocksRaycasts = false;
                    _pauseGroup.interactable = false;
                    _pauseGroup.gameObject.SetActive(false);
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayAnchorLatch();
            }
        }

        private void RefreshPauseBgmLabel()
        {
            if (_pauseBgmBtnTxt == null) return;
            bool muted = MagicalGirl2DBgm.Instance != null && MagicalGirl2DBgm.Instance.IsMuted;
            _pauseBgmBtnTxt.text = muted ? "♪  BGM : OFF (켜기)" : "♪  BGM : ON (끄기)";
        }

        public static MagicalGirl2DHud EnsureInstance(MagicalGirl2DController player)
        {
            if (Instance != null)
            {
                if (Instance._player == null) Instance._player = player;
                return Instance;
            }
            var existing = FindAnyObjectByType<MagicalGirl2DHud>();
            if (existing != null)
            {
                Instance = existing;
                Instance._player = player;
                return Instance;
            }
            var go = new GameObject("MagicalGirl2D_PixelHud");
            Instance = go.AddComponent<MagicalGirl2DHud>();
            Instance._player = player;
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
            LoadAssetsAndBuildSprites();
            EnsureEventSystem();
            BuildNativeCanvasUi();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_worldBarRoot != null) Destroy(_worldBarRoot);
        }

        // ======================================================================
        // PUBLIC API (100% COMPATIBLE WITH STAGE1DIRECTOR / CONTROLLER / BOSS)
        // ======================================================================

        public void ShowTitleScreen(Action onStart)
        {
            _titleVisible = true;
            _showControlsOnTitle = false;
            _onStartGameClicked = onStart;
            if (_titleGroup != null)
            {
                _titleGroup.gameObject.SetActive(true);
                _titleGroup.alpha = 0f;
                _titleGroup.blocksRaycasts = true;
                _titleGroup.interactable = true;
            }
            if (_controlsCardGroup != null)
            {
                _controlsCardGroup.alpha = 0f;
                _controlsCardGroup.gameObject.SetActive(false);
            }
            if (_controlsBtnTxt != null) _controlsBtnTxt.text = "조작 가이드";
        }

        public void HideTitleScreen()
        {
            _titleVisible = false;
            _onStartGameClicked = null;
            if (_titleGroup != null)
            {
                _titleGroup.alpha = 0f;
                _titleGroup.blocksRaycasts = false;
                _titleGroup.interactable = false;
                _titleGroup.gameObject.SetActive(false);
            }
        }

        public void SetUltimateOverlay(float dimAlpha, float whiteFlashAlpha = 0f)
        {
            _ultimateDimAlpha = Mathf.Clamp01(dimAlpha);
            if (whiteFlashAlpha > 0f) _whiteImpactFlashAlpha = Mathf.Max(_whiteImpactFlashAlpha, whiteFlashAlpha);
        }

        public void TriggerUltimateSplash(string title, string sub, float duration = 1.15f, bool isTransformStyle = false)
        {
            _ultSplashIsTransform = isTransformStyle;
            Texture2D chosen = isTransformStyle ? (_transformCutInTex ?? _ultimateCutInTex) : _ultimateCutInTex;
            if (chosen != null) chosen.filterMode = FilterMode.Point;
            if (_ultSplashArtImg != null && chosen != null) _ultSplashArtImg.texture = chosen;
            if (_ultSplashGlitchCyan != null && chosen != null) _ultSplashGlitchCyan.texture = chosen;
            if (_ultSplashGlitchPink != null && chosen != null) _ultSplashGlitchPink.texture = chosen;

            Color primaryNeon = isTransformStyle ? new Color(1.0f, 0.24f, 0.72f) : new Color(0.06f, 0.96f, 1.0f);
            Color secondaryNeon = isTransformStyle ? new Color(0.06f, 0.96f, 1.0f) : new Color(1.0f, 0.24f, 0.72f);

            if (_ultSplashAuraImg != null) _ultSplashAuraImg.color = new Color(primaryNeon.r, primaryNeon.g, primaryNeon.b, 0.55f);
            if (_ultSplashBadgeBgImg != null) _ultSplashBadgeBgImg.color = new Color(primaryNeon.r, primaryNeon.g, primaryNeon.b, 0.94f);
            if (_ultSplashTopHazard != null) _ultSplashTopHazard.color = primaryNeon;
            if (_ultSplashBotHazard != null) _ultSplashBotHazard.color = secondaryNeon;

            if (_ultSplashEyebrowTxt != null)
            {
                _ultSplashEyebrowTxt.text = isTransformStyle
                    ? "◆ CYBER-MAGIC // MODE:ON"
                    : "◆ OVERDRIVE // ULTIMATE 001";
                _ultSplashEyebrowTxt.color = new Color(0.05f, 0.03f, 0.14f);
            }
            if (_ultSplashTitleTxt != null)
            {
                _ultSplashTitleTxt.text = title;
                _ultSplashTitleTxt.color = isTransformStyle ? new Color(1f, 0.96f, 1f) : new Color(1f, 0.95f, 0.45f);
            }
            if (_ultSplashTitleShadowTxt != null)
            {
                _ultSplashTitleShadowTxt.text = title;
                _ultSplashTitleShadowTxt.color = secondaryNeon;
            }
            if (_ultSplashSubTxt != null)
            {
                _ultSplashSubTxt.text = sub;
                _ultSplashSubTxt.color = isTransformStyle ? new Color(0.54f, 0.98f, 1f) : new Color(1f, 0.84f, 0.98f);
            }
            _ultSplashDuration = Mathf.Max(0.45f, duration);
            _ultSplashTimer = _ultSplashDuration;
            if (_ultSplashGroup != null) _ultSplashGroup.gameObject.SetActive(true);
        }

        public void SetVictoryBanner(bool visible, string title = "", string sub = "")
        {
            _victoryBannerVisible = visible;
            if (visible) ShowCenterBanner(title, sub, new Color(1.0f, 0.88f, 0.36f), new Color(0.55f, 0.96f, 1.0f));
            else if (!_defeatBannerVisible && _bannerGroup != null) _bannerGroup.gameObject.SetActive(false);
        }

        public void SetDefeatOverlay(float dimAlpha, bool showBanner, string title = "", string sub = "")
        {
            _defeatDimAlpha = Mathf.Clamp01(dimAlpha);
            _defeatBannerVisible = showBanner;
            if (showBanner)
            {
                ShowCenterBanner(
                    string.IsNullOrEmpty(title) ? "SILK SEVERED..." : title,
                    string.IsNullOrEmpty(sub) ? "마법의 실이 끊어져 쓰러졌습니다..." : sub,
                    new Color(1.0f, 0.32f, 0.50f),
                    new Color(0.92f, 0.82f, 0.96f));
            }
            else if (!_victoryBannerVisible && _bannerGroup != null)
            {
                _bannerGroup.gameObject.SetActive(false);
            }
        }

        public void SetObjective(string title, string sub = "", Color? accent = null)
        {
            Color acc = accent ?? new Color(0.45f, 0.94f, 1.0f, 1f);
            bool has = !string.IsNullOrEmpty(title);
            if (_objGroup != null) _objGroup.gameObject.SetActive(has);
            if (_objTitleTxt != null) { _objTitleTxt.text = title ?? ""; _objTitleTxt.color = acc; }
            if (_objSubTxt != null) _objSubTxt.text = sub ?? "";
            if (_objTopLine != null) _objTopLine.color = acc;
        }

        public void SetNavigationArrow(int dirSign, string label, Color? accent = null)
        {
            _navArrowDir = dirSign;
            _navArrowLabel = label ?? "";
            _navArrowColor = accent ?? new Color(1f, 0.86f, 0.30f, 1f);
            bool vis = dirSign != 0 && !string.IsNullOrEmpty(label);
            if (_navGroup != null) _navGroup.gameObject.SetActive(vis);
            if (_navTxt != null) { _navTxt.text = _navArrowLabel; _navTxt.color = _navArrowColor; }
        }

        public void SetBossBar(bool active, string bossName, float hp01, bool shielded, bool staggered)
        {
            _bossActive = active;
            if (!string.IsNullOrEmpty(bossName)) _bossName = bossName;
            _bossHp01 = Mathf.Clamp01(hp01);
            _bossShielded = shielded;
            _bossStaggered = staggered;
            if (!active) _bossHpDrain01 = 1f;
            if (_bossGroup != null) _bossGroup.gameObject.SetActive(active);
            if (_bossNameTxt != null) _bossNameTxt.text = _bossName;
        }

        float cutInHeight;
        public void TriggerCutIn(string title, string sub, Texture2D portrait, Color accent, float duration = 0.85f, float height = 112f)
        {
            cutInHeight = height;
            if (_cutInTitleTxt != null) { _cutInTitleTxt.text = title; _cutInTitleTxt.color = accent; }
            if (_cutInSubTxt != null) _cutInSubTxt.text = sub;
            if (_cutInTopLine != null) _cutInTopLine.color = accent;
            if (_cutInBotLine != null) _cutInBotLine.color = accent;
            if (_cutInPortraitImg != null)
            {
                _cutInPortraitImg.texture = portrait;
                _cutInPortraitImg.gameObject.SetActive(portrait != null);
            }
            _cutInDuration = Mathf.Max(0.35f, duration);
            _cutInTimer = _cutInDuration;
            if (_cutInGroup != null) _cutInGroup.gameObject.SetActive(true);
        }

        public void ShowResultScreen(bool cleared, string rank, string details, Action onRetry)
        {
            _resultVisible = true;
            _onRetryClicked = onRetry;
            if (_resultGroup != null)
            {
                _resultGroup.gameObject.SetActive(true);
                _resultGroup.alpha = 0f;
                _resultGroup.blocksRaycasts = true;
                _resultGroup.interactable = true;
            }

            if (_endingClearCardObj != null) _endingClearCardObj.SetActive(cleared);
            if (_defeatGrimoireCardObj != null) _defeatGrimoireCardObj.SetActive(!cleared);

            if (cleared && _endingClearCardObj != null)
            {
                _resultCardRt = _endingClearCardObj.GetComponent<RectTransform>();
                _resultCardRt.localScale = Vector3.one * 0.92f;
                if (_clearHeaderTxt != null) _clearHeaderTxt.text = "★  STAGE 01 CLEAR · SKY STITCHED  ★";
                if (_clearRankTxt != null) _clearRankTxt.text = $"RANK  {rank}";
                if (_clearDetailsTxt != null) _clearDetailsTxt.text = details;
                return;
            }

            if (_defeatGrimoireCardObj != null)
            {
                _resultCardRt = _defeatGrimoireCardObj.GetComponent<RectTransform>();
                _resultCardRt.localScale = Vector3.one * 0.90f;
            }

            Color accent = cleared ? new Color(1.0f, 0.88f, 0.36f) : new Color(1.0f, 0.30f, 0.48f);
            if (_resultHeaderTxt != null)
            {
                _resultHeaderTxt.text = cleared ? "★  STAGE 1 COMPLETE  ★" : "★  SILK SEVERED  ★";
                _resultHeaderTxt.color = cleared ? new Color(0.56f, 0.96f, 1.0f) : new Color(1.0f, 0.58f, 0.72f);
            }
            if (_resultRankTxt != null)
            {
                _resultRankTxt.text = cleared ? $"RANK  {rank}" : "STAGE FAILED";
                _resultRankTxt.color = accent;
                _resultRankTxt.fontSize = cleared ? 72 : 52;
            }
            if (_resultDetailsTxt != null) _resultDetailsTxt.text = details;
        }

        public void HideResultScreen()
        {
            _resultVisible = false;
            _onRetryClicked = null;
            if (_resultGroup != null)
            {
                _resultGroup.alpha = 0f;
                _resultGroup.blocksRaycasts = false;
                _resultGroup.interactable = false;
                _resultGroup.gameObject.SetActive(false);
            }
        }

        private void ShowCenterBanner(string title, string sub, Color accent, Color subCol)
        {
            if (_bannerGroup == null) return;
            _bannerGroup.gameObject.SetActive(true);
            _bannerGroup.alpha = 1f;
            if (_bannerTitleTxt != null) { _bannerTitleTxt.text = title; _bannerTitleTxt.color = accent; }
            if (_bannerSubTxt != null) { _bannerSubTxt.text = sub; _bannerSubTxt.color = subCol; }
            if (_bannerTopLine != null) _bannerTopLine.color = accent;
            if (_bannerBotLine != null) _bannerBotLine.color = accent;
        }

        // ======================================================================
        // UPDATE: SILKY REAL-TIME uGUI ANIMATIONS & DATA BINDING
        // ======================================================================

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Time.unscaledTime;

            // 0. ESC Pause Toggle (works cleanly during active gameplay!)
            if (!_titleVisible && !_resultVisible && !_stageCardActive && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetPaused(!_isPaused);
            }
            if (_pauseCornerBtnObj != null)
            {
                _pauseCornerBtnObj.SetActive(!_titleVisible && !_resultVisible && !_isPaused && !_stageCardActive);
            }
            if (_prologueSkipBtnObj != null)
            {
                _prologueSkipBtnObj.SetActive(_inPrologueMode && !_titleVisible && !_resultVisible && !_isPaused && !_stageCardActive);
            }
            if (_isPaused) return;

            // 0B. Full-Screen Cinematic Stage Title Card (— STITCH THE SKY — / Stage 01)
            if (_stageCardActive && _stageCardGroup != null)
            {
                _stageCardTimer += dt;
                float fadeIn = Mathf.Clamp01(_stageCardTimer / 0.45f);
                float fadeOut = 1f - Mathf.Clamp01((_stageCardTimer - (_stageCardHold - 0.45f)) / 0.45f);
                _stageCardGroup.alpha = Mathf.Min(fadeIn, fadeOut);
                bool skipCard = _stageCardTimer > 0.65f &&
                    ((Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) ||
                     (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame));
                if (_stageCardTimer >= _stageCardHold || skipCard)
                {
                    var cb = _onStageCardComplete;
                    HideStageTitleCard();
                    cb?.Invoke();
                }
                return;
            }

            // 1. Title Screen Animation & Keyboard Quick-Start
            if (_titleVisible)
            {
                if (_titleGroup != null) _titleGroup.alpha = Mathf.MoveTowards(_titleGroup.alpha, 1f, dt * 2.6f);
                if (_titleLogoRt != null)
                {
                    float bob = Mathf.Sin(t * 2.1f) * 7f;
                    _titleLogoRt.anchoredPosition = new Vector2(90f, 198f + bob);
                }
                if (_titleLogoGlowImg != null)
                {
                    float pulse = 0.24f + 0.12f * Mathf.Sin(t * 2.8f);
                    Color cyberGlow = Color.Lerp(new Color(1.0f, 0.18f, 0.66f, pulse), new Color(0.08f, 0.94f, 1.0f, pulse), 0.5f + 0.5f * Mathf.Sin(t * 1.6f));
                    _titleLogoGlowImg.color = cyberGlow;
                }
                if (_titlePromptTxt != null)
                {
                    float blink = 0.50f + 0.50f * Mathf.Sin(t * 3.8f);
                    Color pc = Color.Lerp(new Color(0.45f, 0.98f, 1.0f), new Color(1.0f, 0.45f, 0.86f), 0.5f + 0.5f * Mathf.Sin(t * 2.2f));
                    _titlePromptTxt.color = new Color(pc.r, pc.g, pc.b, blink * 0.95f);
                }
                if (_controlsCardGroup != null && _controlsCardGroup.gameObject.activeSelf)
                {
                    _controlsCardGroup.alpha = Mathf.MoveTowards(_controlsCardGroup.alpha, 1f, dt * 5.0f);
                }
                if (Keyboard.current != null &&
                    (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                {
                    TriggerStartGame();
                }
            }

            // Gameplay HUD visibility toggle
            if (_gameplayGroup != null)
            {
                bool showGp = showHud && !_titleVisible;
                _gameplayGroup.gameObject.SetActive(showGp);
            }

            // 2. Cinematic Overlays (Ultimate / Defeat / White Flash)
            UpdateBackdrop(_ultBackdropObj, _ultDimImg, _ultTopBar, _ultBotBar, _ultimateDimAlpha, new Color(0.03f, 0.02f, 0.10f, 0.68f), 64f);
            UpdateBackdrop(_defeatBackdropObj, _defeatDimImg, _defeatTopBar, _defeatBotBar, _defeatDimAlpha, new Color(0.08f, 0.02f, 0.09f, 0.68f), 60f);

            if (_whiteImpactFlashAlpha > 0f)
                _whiteImpactFlashAlpha = Mathf.MoveTowards(_whiteImpactFlashAlpha, 0f, dt * 3.5f);
            if (_whiteFlashImg != null)
            {
                _whiteFlashImg.gameObject.SetActive(_whiteImpactFlashAlpha > 0.005f);
                _whiteFlashImg.color = new Color(1f, 0.98f, 0.92f, _whiteImpactFlashAlpha);
            }

            // 3. Hip Cyberpunk Pixel Cut-In Splash Animation (Glitch-Slam + Chromatic RGB Split + Scrolling Hazard Rails!)
            if (_ultSplashTimer > 0f && _ultSplashGroup != null)
            {
                _ultSplashTimer -= dt;
                float p = 1f - Mathf.Clamp01(_ultSplashTimer / _ultSplashDuration);
                float easeIn = 1f - Mathf.Pow(1f - Mathf.Clamp01(p / 0.14f), 3f);
                float exit = Mathf.Clamp01((p - 0.80f) / 0.20f);
                float alpha = (1f - exit * exit) * Mathf.Clamp01(easeIn * 1.5f);

                _ultSplashGroup.alpha = alpha;

                // Impact cyberpunk glitch jitter during first 0.24s!
                float glitchEnv = Mathf.Clamp01(1f - p / 0.26f);
                float stepTick = Mathf.Floor(t * 28f);
                float jitterX = glitchEnv > 0.01f ? (Mathf.Sin(stepTick * 17.3f) * 18f * glitchEnv) : 0f;
                float jitterY = glitchEnv > 0.01f ? (Mathf.Cos(stepTick * 23.7f) * 7f * glitchEnv) : 0f;

                if (_ultSplashBandRt != null)
                {
                    float scaleY = (0.72f + 0.28f * easeIn) * (1f - exit * 0.45f);
                    float slideX = (1f - easeIn) * 340f - exit * 280f + jitterX;
                    _ultSplashBandRt.localScale = new Vector3(1f, scaleY, 1f);
                    _ultSplashBandRt.anchoredPosition = new Vector2(slideX, 18f + jitterY);
                }

                // Chromatic RGB Cyan/Pink Pixel Ghost Split (dramatic slam -> subtle hip cyber offset!)
                float splitPx = 4f + glitchEnv * 32f;
                const float artBaseX = -110f;
                if (_ultSplashGlitchCyan != null)
                {
                    _ultSplashGlitchCyan.rectTransform.anchoredPosition = new Vector2(artBaseX - splitPx, glitchEnv * 4f);
                    _ultSplashGlitchCyan.color = new Color(0.0f, 0.96f, 1.0f, 0.34f + glitchEnv * 0.48f);
                }
                if (_ultSplashGlitchPink != null)
                {
                    _ultSplashGlitchPink.rectTransform.anchoredPosition = new Vector2(artBaseX + splitPx, -glitchEnv * 4f);
                    _ultSplashGlitchPink.color = new Color(1.0f, 0.16f, 0.62f, 0.34f + glitchEnv * 0.48f);
                }

                // Scroll top & bottom cyberpunk pixel hazard chevron tapes in opposite directions!
                if (_ultSplashTopHazard != null)
                    _ultSplashTopHazard.uvRect = new Rect(t * 1.8f, 0f, 52f, 1f);
                if (_ultSplashBotHazard != null)
                    _ultSplashBotHazard.uvRect = new Rect(-t * 1.8f, 0f, 52f, 1f);

                if (_ultSplashSweepRt != null)
                {
                    float su = Mathf.Clamp01((p - 0.05f) / 0.42f);
                    _ultSplashSweepRt.anchoredPosition = new Vector2(Mathf.Lerp(-1300f, 1300f, su), 0f);
                }
                if (_ultSplashTimer <= 0f) _ultSplashGroup.gameObject.SetActive(false);
            }

            // 4. Sleek Cyber-Hazard Cut-In Ribbon Animation (Boss Warning / Phase 2)
            if (_cutInTimer > 0f && _cutInGroup != null)
            {
                _cutInTimer -= dt;
                float p = 1f - Mathf.Clamp01(_cutInTimer / _cutInDuration);
                float easeIn = 1f - Mathf.Pow(1f - Mathf.Clamp01(p / 0.16f), 3f);
                float exit = Mathf.Clamp01((p - 0.80f) / 0.20f);
                float glitchEnv = Mathf.Clamp01(1f - p / 0.24f);
                float jitterX = glitchEnv > 0.01f ? Mathf.Sin(Mathf.Floor(t * 26f) * 19.1f) * 14f * glitchEnv : 0f;
                _cutInGroup.alpha = (1f - exit) * Mathf.Clamp01(easeIn * 1.5f);
                if (_cutInBandRt != null)
                    _cutInBandRt.anchoredPosition = new Vector2((1f - easeIn) * 240f - exit * 180f + jitterX, cutInHeight);
                if (_cutInTopHazard != null) _cutInTopHazard.uvRect = new Rect(t * 2.2f, 0f, 48f, 1f);
                if (_cutInBotHazard != null) _cutInBotHazard.uvRect = new Rect(-t * 2.2f, 0f, 48f, 1f);
                if (_cutInTimer <= 0f) _cutInGroup.gameObject.SetActive(false);
            }

            // 5. Result Modal Smooth Entrance
            if (_resultVisible && _resultGroup != null)
            {
                _resultGroup.alpha = Mathf.MoveTowards(_resultGroup.alpha, 1f, dt * 3.8f);
                if (_resultCardRt != null)
                {
                    _resultCardRt.localScale = Vector3.Lerp(_resultCardRt.localScale, Vector3.one, dt * 10f);
                }
            }

            // 6. Hero Painted HUD Data Binding
            int curHp = _player.CurrentHp;
            int maxHp = _player.MaxHp;
            float hp01 = Mathf.Clamp01(curHp / (float)Mathf.Max(1, maxHp));
            if (_lastPlayerHp >= 0 && curHp < _lastPlayerHp) _worldBarHighlightTimer = 2.6f;
            _lastPlayerHp = curHp;
            if (_worldBarHighlightTimer > 0f) _worldBarHighlightTimer -= dt;

            if (_heroHpDrain > hp01) _heroHpDrain = Mathf.MoveTowards(_heroHpDrain, hp01, dt * 0.55f);
            else _heroHpDrain = hp01;
            _heroSilkSmooth = Mathf.MoveTowards(_heroSilkSmooth, _player.SilkGauge01, dt * 2.6f);

            if (_heroPortraitImg != null) _heroPortraitImg.texture = _player.ActivePortraitTexture;
            if (_heroMedallionGlowImg != null)
            {
                Color mc = _player.IsSilkGaugeFull
                    ? Color.Lerp(new Color(1f, 0.86f, 0.30f, 0.52f), new Color(1f, 0.44f, 0.88f, 0.52f), 0.5f + 0.5f * Mathf.Sin(t * 7f))
                    : new Color(0.45f, 0.92f, 1.0f, _player.IsTransformed ? 0.28f : 0.14f);
                _heroMedallionGlowImg.color = mc;
            }

            if (_heroHpDrainImg != null) _heroHpDrainImg.fillAmount = _heroHpDrain;
            if (_heroHpFillImg != null)
            {
                _heroHpFillImg.fillAmount = hp01;
                _heroHpFillImg.color = hp01 > 0.4f ? new Color(1.0f, 0.26f, 0.54f) : new Color(1.0f, 0.16f, 0.22f);
            }
            if (_heroHpTxt != null) _heroHpTxt.text = $"{curHp} / {maxHp}";

            if (_heroHeartImgs != null)
            {
                for (int i = 0; i < _heroHeartImgs.Length; i++)
                {
                    bool filled = i < curHp;
                    _heroHeartImgs[i].sprite = filled ? _heartFullSpr : _heartEmptySpr;
                    _heroHeartImgs[i].color = filled ? Color.white : new Color(0.60f, 0.52f, 0.72f, 0.55f);
                    float pulse = (filled && curHp <= 2) ? (1f + 0.12f * Mathf.Sin(t * 10f + i)) : 1f;
                    _heroHeartImgs[i].rectTransform.localScale = Vector3.one * pulse;
                }
            }

            bool silkFull = _player.CanCastUltimate;
            bool silkCooling = _player.IsSilkGaugeFull && _player.UltimateCooldownRemaining > 0.05f;
            if (_heroSilkFillImg != null)
            {
                _heroSilkFillImg.fillAmount = _heroSilkSmooth;
                _heroSilkFillImg.color = silkFull
                    ? Color.Lerp(new Color(1f, 0.88f, 0.30f), new Color(1f, 0.46f, 0.92f), 0.5f + 0.5f * Mathf.Sin(t * 8f))
                    : (silkCooling
                        ? new Color(0.62f, 0.48f, 0.96f)
                        : Color.Lerp(new Color(0.32f, 0.88f, 1.0f), new Color(0.95f, 0.48f, 0.96f), _heroSilkSmooth));
            }
            if (_heroSilkTxt != null)
            {
                _heroSilkTxt.text = silkFull
                    ? "★ [R] ULTIMATE READY"
                    : (silkCooling
                        ? $"CD {Mathf.CeilToInt(_player.UltimateCooldownRemaining)}s · [R] 대기"
                        : $"SILK  {Mathf.RoundToInt(_player.SilkGauge01 * 100f)}%");
                _heroSilkTxt.color = silkFull ? new Color(1f, 0.94f, 0.52f) : (silkCooling ? new Color(0.86f, 0.78f, 1f) : new Color(0.84f, 0.96f, 1f));
            }
            if (_heroSubStatusTxt != null)
            {
                string dashStr = _player.AirDashesRemaining > 0 ? "★ DASH READY" : "○ DASH";
                bool bgmMuted = MagicalGirl2DBgm.Instance != null && MagicalGirl2DBgm.Instance.IsMuted;
                string bgmStr = bgmMuted ? "[M] BGM OFF" : "♪ [M] BGM";
                string formStr = _player.IsTransformed ? "MAGICAL FORM" : "NORMAL";
                _heroSubStatusTxt.text = $"{dashStr}   ·   {formStr}   ·   {bgmStr}";
            }

            // 7. Style Rank Floating Cluster
            if (_player.TotalChainHits != _lastComboHits)
            {
                if (_player.TotalChainHits > _lastComboHits) _rankBounceTimer = 0.26f;
                _lastComboHits = _player.TotalChainHits;
            }
            if (_rankBounceTimer > 0f) _rankBounceTimer -= dt;
            UpdateStyleRankUi();

            // 8. Navigation Edge Cue Pulse
            if (_navArrowDir != 0 && _navRt != null)
            {
                float nudge = Mathf.Sin(t * 7.5f) * 12f * _navArrowDir;
                if (_navArrowDir > 0)
                {
                    _navRt.anchorMin = _navRt.anchorMax = new Vector2(1f, 0.5f);
                    _navRt.pivot = new Vector2(1f, 0.5f);
                    _navRt.anchoredPosition = new Vector2(-34f + nudge, 24f);
                }
                else
                {
                    _navRt.anchorMin = _navRt.anchorMax = new Vector2(0f, 0.5f);
                    _navRt.pivot = new Vector2(0f, 0.5f);
                    _navRt.anchoredPosition = new Vector2(34f + nudge, 24f);
                }
            }

            // 8B. Pixel 2.5D 3-Lane Depth Radar Live Binding!
            UpdateDepthLaneRadarUi(t, dt);

            // 8C. Cyber-Dot Side-Scroll Minimap & Visual Novel Cutscene Live Binding!
            if (!_inPrologueMode) UpdateCyberMinimapUi(t, dt);
            if (_dialogueGroup != null && _dialogueVisible)
            {
                _dialogueGroup.alpha = Mathf.MoveTowards(_dialogueGroup.alpha, 1f, dt * 6.5f);
                if (_vnQueue != null && _vnIndex < _vnQueue.Length)
                {
                    if (_vnLineLockTimer > 0f) _vnLineLockTimer -= dt;
                    var line = _vnQueue[_vnIndex];
                    string full = line.text ?? "";
                    int previous = Mathf.FloorToInt(_vnCharProgress);
                    _vnCharProgress = Mathf.Min(full.Length, _vnCharProgress + dt * 32f);
                    if (MagicalGirl2DAudio.Instance && !_isPaused)
                        MagicalGirl2DAudio.Instance.Speak(full, previous, Mathf.FloorToInt(_vnCharProgress),
                            line.mood, line.speaker == "마법소녀 유나");
                    int shown = Mathf.Clamp(Mathf.FloorToInt(_vnCharProgress), 0, full.Length);
                    if (_dialogueBodyTxt != null) _dialogueBodyTxt.text = full.Substring(0, shown);
                    if (_dialoguePortraitRt != null)
                    {
                        // Gentle Dave-the-Diver style character bounce while typing!
                        float talkBob = (shown < full.Length) ? Mathf.Abs(Mathf.Sin(t * 16f)) * 5.5f : Mathf.Sin(t * 2.4f) * 2.2f;
                        _dialoguePortraitRt.anchoredPosition = new Vector2(18f, 34f + talkBob);
                    }
                    if (_dialogueNextHintTxt != null)
                    {
                        bool done = shown >= full.Length;
                        float blink = done ? (0.62f + 0.38f * Mathf.Sin(t * 6.5f)) : 0.35f;
                        _dialogueNextHintTxt.color = new Color(0.92f, 0.98f, 1f, blink);
                        _dialogueNextHintTxt.text = done ? "▼" : "…";
                        if (_dialogueNextBadgeRt != null)
                        {
                            float nudge = done ? Mathf.Sin(t * 6.5f) * 2.5f : 0f;
                            _dialogueNextBadgeRt.anchoredPosition = new Vector2(-58f, 22f + nudge);
                        }
                    }
                    if (_vnLineLockTimer <= 0f && Keyboard.current != null &&
                        (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                    {
                        AdvanceVnLine();
                    }
                }
                else if (_dialoguePortraitImg != null && _player != null)
                {
                    _dialoguePortraitImg.texture = _player.ActivePortraitTexture;
                }
            }

            // 9. Gothic Boss Health Bar Update
            if (_bossActive)
            {
                if (_bossHpDrain01 > _bossHp01) _bossHpDrain01 = Mathf.MoveTowards(_bossHpDrain01, _bossHp01, dt * 0.36f);
                else _bossHpDrain01 = _bossHp01;

                if (_bossDrainImg != null) _bossDrainImg.fillAmount = _bossHpDrain01;
                if (_bossFillImg != null)
                {
                    _bossFillImg.fillAmount = _bossHp01;
                    _bossFillImg.color = _bossStaggered
                        ? new Color(1.0f, 0.84f, 0.26f)
                        : (_bossShielded ? new Color(0.38f, 0.86f, 1.0f) : new Color(0.92f, 0.16f, 0.38f));
                }
                if (_bossStateTxt != null)
                {
                    if (_bossStaggered) { _bossStateTxt.text = "★ 무방비 · 피해 2배"; _bossStateTxt.color = new Color(1f, 0.90f, 0.36f); }
                    else if (_bossShielded)
                    {
                        _bossStateTxt.text = _bossHp01 <= NightmareBoss.Phase2Threshold
                            ? "◆ 정면 방어막 · [W] 후방 공격"
                            : "◆ 방어막 · 우클릭으로 인형 투척";
                        _bossStateTxt.color = new Color(0.45f, 0.96f, 1f);
                    }
                    else if (_bossHp01 <= NightmareBoss.Phase3Threshold) { _bossStateTxt.text = "★ 3페이즈 · 폭주 ★"; _bossStateTxt.color = new Color(1f, 0.32f, 0.48f); }
                    else if (_bossHp01 <= NightmareBoss.Phase2Threshold) { _bossStateTxt.text = "★ 2페이즈 · 3레인 ★"; _bossStateTxt.color = new Color(1f, 0.42f, 0.78f); }
                    else { _bossStateTxt.text = ""; }
                }
            }

            // 10. Floating Action Toast
            if (_toastGroup != null && _toastTxt != null)
            {
                string msg = _player.StatusMessage;
                bool hasMsg = !string.IsNullOrEmpty(msg);
                _toastGroup.gameObject.SetActive(hasMsg);
                if (hasMsg) _toastTxt.text = msg;
            }

            // 11. Hero Overhead Micro-HP Bar
            UpdateHeroWorldHpBar(hp01);
        }

        private void UpdateBackdrop(GameObject root, Image dim, RectTransform topBar, RectTransform botBar, float alpha, Color tint, float maxBarH)
        {
            if (root == null) return;
            bool active = alpha > 0.01f;
            root.SetActive(active);
            if (!active) return;
            if (dim != null) dim.color = new Color(tint.r, tint.g, tint.b, tint.a * alpha);
            if (topBar != null) topBar.sizeDelta = new Vector2(0f, maxBarH * alpha);
            if (botBar != null) botBar.sizeDelta = new Vector2(0f, maxBarH * alpha);
        }

        private void UpdateStyleRankUi()
        {
            if (_rankGroup == null) return;
            int hits = _player.TotalChainHits;
            string rank = hits >= 20 ? "SSS" : (hits >= 14 ? "SS" : (hits >= 9 ? "S" : (hits >= 5 ? "A" : (hits >= 2 ? "B" : ""))));
            bool show = !string.IsNullOrEmpty(rank) || _player.TotalShatters > 0 || _player.CurrentNoFloorAirTime >= 1.2f;
            _rankGroup.gameObject.SetActive(show);
            if (!show) return;

            Color col = rank switch
            {
                "SSS" => new Color(1.0f, 0.88f, 0.30f),
                "SS"  => new Color(1.0f, 0.48f, 0.92f),
                "S"   => new Color(0.45f, 0.96f, 1.0f),
                "A"   => new Color(0.55f, 0.96f, 0.64f),
                "B"   => new Color(0.76f, 0.86f, 1.0f),
                _     => new Color(0.70f, 0.78f, 0.95f)
            };

            if (_rankLetterTxt != null)
            {
                _rankLetterTxt.text = string.IsNullOrEmpty(rank) ? "AIR" : rank;
                _rankLetterTxt.color = col;
            }
            if (_rankLetterRt != null)
            {
                float bounce = _rankBounceTimer > 0f ? (1f + Mathf.Sin((_rankBounceTimer / 0.26f) * Mathf.PI) * 0.30f) : 1f;
                _rankLetterRt.localScale = Vector3.one * bounce;
            }
            if (_rankGlowImg != null) _rankGlowImg.color = new Color(col.r, col.g, col.b, 0.32f);
            if (_rankHitsTxt != null)
            {
                _rankHitsTxt.text = hits > 0
                    ? $"{hits} HITS  ·  KO {_player.TotalShatters}"
                    : $"AIR {_player.CurrentNoFloorAirTime:F1}s  ·  KO {_player.TotalShatters}";
            }
        }

        private void TriggerStartGame()
        {
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayAnchorLatch();
            var cb = _onStartGameClicked;
            HideTitleScreen();
            cb?.Invoke();
        }

        // ======================================================================
        // BUILD FULL NATIVE uGUI CANVAS HIERARCHY (1920x1080 REFERENCE!)
        // ======================================================================

        private void BuildNativeCanvasUi()
        {
            var canvasGo = new GameObject("StitchTheSky_NativeCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // 0. Backdrops
            BuildBackdropLayer(root, "UltimateBackdrop", new Color(1f, 0.86f, 0.34f), out _ultBackdropObj, out _ultDimImg, out _ultTopBar, out _ultBotBar);
            BuildBackdropLayer(root, "DefeatBackdrop", new Color(1f, 0.24f, 0.44f), out _defeatBackdropObj, out _defeatDimImg, out _defeatTopBar, out _defeatBotBar);

            // 1. Gameplay HUD Root
            var gpGo = CreateUiObject("GameplayHudGroup", root);
            StretchFull(gpGo);
            _gameplayGroup = gpGo.AddComponent<CanvasGroup>();

            BuildHeroPaintedHud(gpGo.GetComponent<RectTransform>());
            BuildObjectiveRibbon(gpGo.GetComponent<RectTransform>());
            BuildStyleRankCluster(gpGo.GetComponent<RectTransform>());
            BuildNavCue(gpGo.GetComponent<RectTransform>());
            BuildGothicBossBar(gpGo.GetComponent<RectTransform>());
            BuildDepthLaneRadar(gpGo.GetComponent<RectTransform>());
            BuildCyberMinimap(gpGo.GetComponent<RectTransform>());
            BuildPrologueDialogueBar(gpGo.GetComponent<RectTransform>());
            BuildPauseCornerButton(gpGo.GetComponent<RectTransform>());
            BuildPrologueSkipCornerButton(gpGo.GetComponent<RectTransform>());
            BuildToast(gpGo.GetComponent<RectTransform>());

            // 2. Cut-In Ribbon & Full-Width Anime Ultimate Splash & Center Victory/Defeat Banner
            BuildCutInRibbon(root);
            BuildUltimateAnimeSplash(root);
            BuildCenterBanner(root);
            BuildStageTitleCardOverlay(root);

            // 3. White Impact Flash
            var flashGo = CreateUiObject("WhiteImpactFlash", root);
            StretchFull(flashGo);
            _whiteFlashImg = flashGo.AddComponent<Image>();
            _whiteFlashImg.sprite = _whiteSpr;
            _whiteFlashImg.raycastTarget = false;
            flashGo.SetActive(false);

            // 4. Painted Celestial Grimoire Result Modal & ESC Pause Modal
            BuildGrimoireResultModal(root);
            BuildCyberPauseModal(root);

            // 5. Full-Bleed Painted Title Screen
            BuildPaintedTitleScreen(root);
        }

        private void BuildBackdropLayer(RectTransform parent, string name, Color lineCol,
            out GameObject rootObj, out Image dimImg, out RectTransform topBar, out RectTransform botBar)
        {
            rootObj = CreateUiObject(name, parent);
            StretchFull(rootObj);
            dimImg = rootObj.AddComponent<Image>();
            dimImg.sprite = _whiteSpr;
            dimImg.raycastTarget = false;

            var topGo = CreateUiObject("TopLetterbox", rootObj.GetComponent<RectTransform>());
            topBar = topGo.GetComponent<RectTransform>();
            topBar.anchorMin = new Vector2(0f, 1f); topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = Vector2.zero;
            topBar.sizeDelta = new Vector2(0f, 60f);
            var topImg = topGo.AddComponent<Image>();
            topImg.color = new Color(0.02f, 0.01f, 0.06f, 0.96f);
            topImg.raycastTarget = false;

            var tl = CreateUiObject("Line", topBar);
            var tlRt = tl.GetComponent<RectTransform>();
            tlRt.anchorMin = new Vector2(0f, 0f); tlRt.anchorMax = new Vector2(1f, 0f);
            tlRt.pivot = new Vector2(0.5f, 0f); tlRt.sizeDelta = new Vector2(0f, 3f);
            var tlImg = tl.AddComponent<Image>(); tlImg.color = lineCol; tlImg.raycastTarget = false;

            var botGo = CreateUiObject("BotLetterbox", rootObj.GetComponent<RectTransform>());
            botBar = botGo.GetComponent<RectTransform>();
            botBar.anchorMin = new Vector2(0f, 0f); botBar.anchorMax = new Vector2(1f, 0f);
            botBar.pivot = new Vector2(0.5f, 0f);
            botBar.anchoredPosition = Vector2.zero;
            botBar.sizeDelta = new Vector2(0f, 60f);
            var botImg = botGo.AddComponent<Image>();
            botImg.color = new Color(0.02f, 0.01f, 0.06f, 0.96f);
            botImg.raycastTarget = false;

            var bl = CreateUiObject("Line", botBar);
            var blRt = bl.GetComponent<RectTransform>();
            blRt.anchorMin = new Vector2(0f, 1f); blRt.anchorMax = new Vector2(1f, 1f);
            blRt.pivot = new Vector2(0.5f, 1f); blRt.sizeDelta = new Vector2(0f, 3f);
            var blImg = bl.AddComponent<Image>(); blImg.color = lineCol; blImg.raycastTarget = false;

            rootObj.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // PAINTED TOP-LEFT HERO STATUS MEDALLION & BAR FRAME (ui_hud_hero_frame)
        // ----------------------------------------------------------------------
        private void BuildHeroPaintedHud(RectTransform parent)
        {
            // Aspect 1024x377 -> crisp 560 x 206 on 1920x1080 Canvas!
            var rootGo = CreateUiObject("HeroPaintedHud", parent);
            var rt = rootGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(28f, -18f);
            rt.sizeDelta = new Vector2(560f, 206f);

            // Soft radial celestial glow behind circular medallion
            var glowGo = CreateUiObject("MedallionGlow", rt);
            var gRt = glowGo.GetComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0.0f, 0.02f); gRt.anchorMax = new Vector2(0.38f, 0.98f);
            gRt.offsetMin = gRt.offsetMax = Vector2.zero;
            _heroMedallionGlowImg = glowGo.AddComponent<Image>();
            _heroMedallionGlowImg.sprite = _radialGlowSpr;
            _heroMedallionGlowImg.color = new Color(0.45f, 0.94f, 1f, 0.25f);
            _heroMedallionGlowImg.raycastTarget = false;

            // Circular Masked Live Character Portrait sitting BEHIND the gold medallion ring!
            var maskGo = CreateUiObject("PortraitCircleMask", rt);
            var mRt = maskGo.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.058f, 0.165f);
            mRt.anchorMax = new Vector2(0.315f, 0.825f);
            mRt.offsetMin = mRt.offsetMax = Vector2.zero;
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.sprite = _circleSpr;
            maskImg.color = new Color(0.08f, 0.07f, 0.18f, 0.98f);
            maskImg.raycastTarget = false;
            var maskComp = maskGo.AddComponent<Mask>();
            maskComp.showMaskGraphic = true;

            var portGo = CreateUiObject("PortraitFace", mRt);
            var pRt = portGo.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.04f, 0.04f); pRt.anchorMax = new Vector2(0.96f, 0.96f);
            pRt.offsetMin = pRt.offsetMax = Vector2.zero;
            _heroPortraitImg = portGo.AddComponent<RawImage>();
            _heroPortraitImg.raycastTarget = false;

            // Painted Ornate Gold Medallion & Filigree Frame OVERLAYING the circular portrait edges!
            var frameGo = CreateUiObject("HeroOrnateFrame", rt);
            StretchFull(frameGo);
            var frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = _heroFrameSpr;
            frameImg.preserveAspect = false;
            frameImg.raycastTarget = false;

            // HP Energy Fill & Delayed Gold Drain sitting INSIDE sculpted upper gold trough (above dark frame bed!)
            var hpTrack = CreateUiObject("HpBarTrack", rt);
            var hpRt = hpTrack.GetComponent<RectTransform>();
            hpRt.anchorMin = new Vector2(0.365f, 0.548f);
            hpRt.anchorMax = new Vector2(0.912f, 0.656f);
            hpRt.offsetMin = hpRt.offsetMax = Vector2.zero;

            _heroHpDrainImg = CreateFilledBar(hpRt, "HpDrain", new Color(1f, 0.92f, 0.58f));
            _heroHpFillImg = CreateFilledBar(hpRt, "HpFill", new Color(1f, 0.28f, 0.56f));
            AddBarGloss(hpRt);

            // Silk Energy Fill sitting INSIDE sculpted lower gold trough
            var silkTrack = CreateUiObject("SilkBarTrack", rt);
            var silkRt = silkTrack.GetComponent<RectTransform>();
            silkRt.anchorMin = new Vector2(0.360f, 0.324f);
            silkRt.anchorMax = new Vector2(0.844f, 0.388f);
            silkRt.offsetMin = silkRt.offsetMax = Vector2.zero;

            _heroSilkFillImg = CreateFilledBar(silkRt, "SilkFill", new Color(0.38f, 0.92f, 1.0f));
            AddBarGloss(silkRt);

            // 5 Crisp Ruby Heart Gems perched cleanly along top of HP bar
            var heartsGo = CreateUiObject("HeartsRow", rt);
            var hRt = heartsGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.365f, 0.72f);
            hRt.anchorMax = new Vector2(0.76f, 0.90f);
            hRt.offsetMin = hRt.offsetMax = Vector2.zero;
            _heroHeartImgs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var h = CreateUiObject($"Heart_{i}", hRt);
                var hr = h.GetComponent<RectTransform>();
                hr.anchorMin = hr.anchorMax = new Vector2(0f, 0.5f);
                hr.pivot = new Vector2(0f, 0.5f);
                hr.anchoredPosition = new Vector2(i * 34f, 0f);
                hr.sizeDelta = new Vector2(28f, 28f);
                var hi = h.AddComponent<Image>();
                hi.sprite = _heartFullSpr;
                hi.raycastTarget = false;
                _heroHeartImgs[i] = hi;
            }

            // Clean crisp HP value inside right edge of HP bar
            _heroHpTxt = CreateOutlinedText(rt, "HpValueTxt", "5 / 5", 18, TextAnchor.MiddleRight, new Color(1f, 0.96f, 0.98f));
            var hptRt = _heroHpTxt.rectTransform;
            hptRt.anchorMin = new Vector2(0.70f, 0.52f); hptRt.anchorMax = new Vector2(0.905f, 0.68f);
            hptRt.offsetMin = hptRt.offsetMax = Vector2.zero;

            // Clean crisp Silk % label centered cleanly in lower bar
            _heroSilkTxt = CreateOutlinedText(rt, "SilkValueTxt", "SILK 35%", 14, TextAnchor.MiddleRight, new Color(0.84f, 0.96f, 1f));
            var sktRt = _heroSilkTxt.rectTransform;
            sktRt.anchorMin = new Vector2(0.38f, 0.295f); sktRt.anchorMax = new Vector2(0.835f, 0.415f);
            sktRt.offsetMin = sktRt.offsetMax = Vector2.zero;

            // Compact subtle status whisper tucked under filigree scrollwork
            _heroSubStatusTxt = CreateOutlinedText(rt, "HeroSubWhisper", "★ DASH READY · MAGICAL · ♪ [M] BGM", 15, TextAnchor.MiddleLeft, new Color(0.82f, 0.90f, 1.0f, 0.92f));
            var subRt = _heroSubStatusTxt.rectTransform;
            subRt.anchorMin = new Vector2(0.365f, 0.04f); subRt.anchorMax = new Vector2(1.08f, 0.19f);
            subRt.offsetMin = subRt.offsetMax = Vector2.zero;
        }

        // ----------------------------------------------------------------------
        // TOP-CENTER MINIMAL OBJECTIVE WHISPER
        // ----------------------------------------------------------------------
        private void BuildObjectiveRibbon(RectTransform parent)
        {
            var go = CreateUiObject("ObjectiveRibbon", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -16f);
            rt.sizeDelta = new Vector2(680f, 74f);
            _objGroup = go.AddComponent<CanvasGroup>();

            // Solid high-contrast outer shadow frame so bright city windows NEVER wash out text!
            var outer = go.AddComponent<Image>();
            outer.sprite = _whiteSpr;
            outer.color = new Color(0.02f, 0.02f, 0.07f, 0.96f);
            outer.raycastTarget = false;

            // Crisp 2px glowing neon border tinted dynamically by SetObjective accent color!
            var rim = CreateUiObject("ObjectiveNeonRim", rt);
            var rRt = rim.GetComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
            rRt.offsetMin = new Vector2(2f, 2f); rRt.offsetMax = new Vector2(-2f, -2f);
            _objTopLine = rim.AddComponent<Image>();
            _objTopLine.sprite = _whiteSpr;
            _objTopLine.color = new Color(0.24f, 0.94f, 1f, 0.92f);
            _objTopLine.raycastTarget = false;

            // Deep opaque midnight-indigo backing plate for razor-sharp text contrast
            var inner = CreateUiObject("ObjectiveInnerBg", rt);
            var inRt = inner.GetComponent<RectTransform>();
            inRt.anchorMin = Vector2.zero; inRt.anchorMax = Vector2.one;
            inRt.offsetMin = new Vector2(4.5f, 4.5f); inRt.offsetMax = new Vector2(-4.5f, -4.5f);
            var inImg = inner.AddComponent<Image>();
            inImg.sprite = _whiteSpr;
            inImg.color = new Color(0.04f, 0.06f, 0.16f, 0.95f);
            inImg.raycastTarget = false;

            _objTitleTxt = CreateOutlinedText(rt, "ObjTitle", "", 20, TextAnchor.MiddleCenter, new Color(0.45f, 0.96f, 1f));
            _objTitleTxt.fontStyle = FontStyle.Bold;
            _objTitleTxt.rectTransform.anchorMin = new Vector2(0.03f, 0.46f);
            _objTitleTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.93f);
            _objTitleTxt.rectTransform.offsetMin = _objTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _objSubTxt = CreateOutlinedText(rt, "ObjSub", "", 16, TextAnchor.MiddleCenter, Color.white);
            _objSubTxt.resizeTextForBestFit = true;
            _objSubTxt.resizeTextMinSize = 13;
            _objSubTxt.resizeTextMaxSize = 16;
            _objSubTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            _objSubTxt.fontStyle = FontStyle.Bold;
            _objSubTxt.rectTransform.anchorMin = new Vector2(0.03f, 0.08f);
            _objSubTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.48f);
            _objSubTxt.rectTransform.offsetMin = _objSubTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // TOP-RIGHT FLOATING STYLE RANK STAMP
        // ----------------------------------------------------------------------
        private void BuildStyleRankCluster(RectTransform parent)
        {
            var go = CreateUiObject("StyleRankCluster", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-34f, -66f);
            rt.sizeDelta = new Vector2(260f, 126f);
            _rankGroup = go.AddComponent<CanvasGroup>();

            var glow = CreateUiObject("RankGlow", rt);
            var gRt = glow.GetComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0.35f, 0.25f); gRt.anchorMax = new Vector2(1.05f, 1.08f);
            gRt.offsetMin = gRt.offsetMax = Vector2.zero;
            _rankGlowImg = glow.AddComponent<Image>();
            _rankGlowImg.sprite = _radialGlowSpr;
            _rankGlowImg.raycastTarget = false;

            _rankLetterTxt = CreateOutlinedText(rt, "RankLetter", "SSS", 72, TextAnchor.MiddleRight, new Color(1f, 0.88f, 0.30f));
            _rankLetterTxt.fontStyle = FontStyle.BoldAndItalic;
            _rankLetterRt = _rankLetterTxt.rectTransform;
            _rankLetterRt.anchorMin = new Vector2(0f, 0.30f); _rankLetterRt.anchorMax = new Vector2(1f, 1f);
            _rankLetterRt.offsetMin = _rankLetterRt.offsetMax = Vector2.zero;

            _rankHitsTxt = CreateOutlinedText(rt, "RankHits", "0 HITS", 20, TextAnchor.MiddleRight, new Color(0.94f, 0.97f, 1f));
            _rankHitsTxt.fontStyle = FontStyle.Bold;
            _rankHitsTxt.rectTransform.anchorMin = new Vector2(0f, 0.02f); _rankHitsTxt.rectTransform.anchorMax = new Vector2(1f, 0.30f);
            _rankHitsTxt.rectTransform.offsetMin = _rankHitsTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // EDGE NAVIGATION CUE (SCULPTED RIBBON PLAQUE!)
        // ----------------------------------------------------------------------
        private void BuildNavCue(RectTransform parent)
        {
            var go = CreateUiObject("NavCuePlaque", parent);
            _navRt = go.GetComponent<RectTransform>();
            _navRt.anchorMin = _navRt.anchorMax = new Vector2(1f, 0.5f);
            _navRt.pivot = new Vector2(1f, 0.5f);
            _navRt.anchoredPosition = new Vector2(-34f, 24f);
            _navRt.sizeDelta = new Vector2(310f, 70f);
            _navGroup = go.AddComponent<CanvasGroup>();

            _navBgImg = go.AddComponent<Image>();
            _navBgImg.sprite = _btnPlaqueSpr;
            _navBgImg.color = new Color(1f, 0.96f, 0.88f, 0.94f);
            _navBgImg.raycastTarget = false;

            _navTxt = CreateOutlinedText(_navRt, "NavTxt", "GO RIGHT ▶▶", 20, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.34f));
            _navTxt.fontStyle = FontStyle.Bold;
            StretchFull(_navTxt.gameObject);
            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // PAINTED GOTHIC BAROQUE BOSS HEALTH BAR (ui_hud_boss_frame)
        // ----------------------------------------------------------------------
        private void BuildGothicBossBar(RectTransform parent)
        {
            // Aspect 322x93 -> grand 860 x 248 Cyber-Magical Boss Visor centered at bottom!
            var go = CreateUiObject("GothicBossBar", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 14f);
            rt.sizeDelta = new Vector2(860f, 248f);
            _bossGroup = go.AddComponent<CanvasGroup>();

            // Cyber-Magical Winged Boss Visor Frame
            var frameGo = CreateUiObject("BossOrnateFrame", rt);
            StretchFull(frameGo);
            var frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = _bossFrameSpr;
            frameImg.raycastTarget = false;

            // Boss HP Fill & Delayed Neon Drain sitting pixel-perfect INSIDE recessed cyber trough!
            var trackGo = CreateUiObject("BossHpTrack", rt);
            var tRt = trackGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.186f, 0.436f);
            tRt.anchorMax = new Vector2(0.814f, 0.558f);
            tRt.offsetMin = tRt.offsetMax = Vector2.zero;

            _bossDrainImg = CreateFilledBar(tRt, "BossDrain", new Color(1f, 0.92f, 0.48f));
            _bossFillImg = CreateFilledBar(tRt, "BossFill", new Color(1.0f, 0.15f, 0.48f));
            AddBarGloss(tRt);

            // 50% Phase Enrage Electric Cyan-Gold Divider Notch
            var notch = CreateUiObject("Phase50Notch", tRt);
            var nRt = notch.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.5f, 0f); nRt.anchorMax = new Vector2(0.5f, 1f);
            nRt.sizeDelta = new Vector2(3f, 0f);
            var nImg = notch.AddComponent<Image>(); nImg.color = new Color(0.25f, 0.96f, 1.0f, 0.96f); nImg.raycastTarget = false;

            // Boss Name (left) & State Tag (right) cleanly positioned beneath cyber visor with generous gap!
            _bossNameTxt = CreateOutlinedText(rt, "BossName", "NIGHTMARE MARIONETTE EMPRESS", 15, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.96f));
            _bossNameTxt.fontStyle = FontStyle.Bold;
            _bossNameTxt.rectTransform.anchorMin = new Vector2(0.13f, 0.08f);
            _bossNameTxt.rectTransform.anchorMax = new Vector2(0.49f, 0.22f);
            _bossNameTxt.rectTransform.offsetMin = _bossNameTxt.rectTransform.offsetMax = Vector2.zero;

            _bossStateTxt = CreateOutlinedText(rt, "BossState", "", 15, TextAnchor.MiddleRight, new Color(0.25f, 0.96f, 1f));
            _bossStateTxt.fontStyle = FontStyle.Bold;
            _bossStateTxt.rectTransform.anchorMin = new Vector2(0.52f, 0.08f);
            _bossStateTxt.rectTransform.anchorMax = new Vector2(0.87f, 0.22f);
            _bossStateTxt.rectTransform.offsetMin = _bossStateTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // PIXEL-ART 2.5D 3-LANE DEPTH RADAR (Bottom-Left, Auto-Appears in 2.5D Arenas!)
        // ----------------------------------------------------------------------
        private void BuildDepthLaneRadar(RectTransform parent)
        {
            var go = CreateUiObject("PixelDepthLaneRadar", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(28f, 28f);
            rt.sizeDelta = new Vector2(326f, 196f);
            _depthRadarGroup = go.AddComponent<CanvasGroup>();
            _depthRadarGroup.alpha = 0f;

            // 16-bit Pixel Dark-Ink Outer Border + Deep Indigo Body
            var outerImg = go.AddComponent<Image>();
            outerImg.sprite = _whiteSpr;
            outerImg.color = new Color(0.06f, 0.03f, 0.12f, 0.94f);
            outerImg.raycastTarget = false;

            var borderObj = CreateUiObject("GoldPixelBorder", rt);
            var bRt = borderObj.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(4f, 4f); bRt.offsetMax = new Vector2(-4f, -4f);
            var bImg = borderObj.AddComponent<Image>();
            bImg.sprite = _whiteSpr;
            bImg.color = new Color(0.45f, 0.94f, 1.0f, 0.72f);
            bImg.raycastTarget = false;

            var innerObj = CreateUiObject("InnerBg", rt);
            var iRt = innerObj.GetComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero; iRt.anchorMax = Vector2.one;
            iRt.offsetMin = new Vector2(8f, 8f); iRt.offsetMax = new Vector2(-8f, -8f);
            var iImg = innerObj.AddComponent<Image>();
            iImg.sprite = _whiteSpr;
            iImg.color = new Color(0.07f, 0.05f, 0.16f, 0.95f);
            iImg.raycastTarget = false;

            _depthRadarHeaderTxt = CreateOutlinedText(rt, "Header", "◆ 2.5D DEPTH LANES", 16, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.36f));
            _depthRadarHeaderTxt.fontStyle = FontStyle.Bold;
            _depthRadarHeaderTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.79f);
            _depthRadarHeaderTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.95f);
            _depthRadarHeaderTxt.rectTransform.offsetMin = _depthRadarHeaderTxt.rectTransform.offsetMax = Vector2.zero;

            // Stack 3 rows from TOP (Lane 2 = BACK) to BOTTOM (Lane 0 = FRONT)
            string[] laneNames = { "FRONT [S]", "MID", "BACK  [W]" };
            for (int lane = 0; lane < 3; lane++)
            {
                float yMin = 0.20f + lane * 0.19f;
                float yMax = yMin + 0.165f;

                var rowGo = CreateUiObject($"LaneRow_{lane}", rt);
                var rRt = rowGo.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.06f, yMin);
                rRt.anchorMax = new Vector2(0.94f, yMax);
                rRt.offsetMin = rRt.offsetMax = Vector2.zero;
                var rowImg = rowGo.AddComponent<Image>();
                rowImg.sprite = _whiteSpr;
                rowImg.color = new Color(0.14f, 0.11f, 0.28f, 0.90f);
                rowImg.raycastTarget = false;
                _depthLaneBg[lane] = rowImg;

                var lbl = CreateOutlinedText(rRt, "Label", laneNames[lane], 15, TextAnchor.MiddleLeft, new Color(0.86f, 0.94f, 1f));
                lbl.fontStyle = FontStyle.Bold;
                lbl.rectTransform.anchorMin = new Vector2(0.04f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(0.56f, 1f);
                lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;
                _depthLaneLabel[lane] = lbl;

                var tag = CreateOutlinedText(rRt, "Tag", "", 14, TextAnchor.MiddleRight, Color.white);
                tag.fontStyle = FontStyle.Bold;
                tag.rectTransform.anchorMin = new Vector2(0.50f, 0f);
                tag.rectTransform.anchorMax = new Vector2(0.96f, 1f);
                tag.rectTransform.offsetMin = tag.rectTransform.offsetMax = Vector2.zero;
                _depthLaneTag[lane] = tag;
            }

            _depthRadarSubTxt = CreateOutlinedText(rt, "SubHint", "[W/S] 레인 이동 · [W/S+C] 레인 대시", 13, TextAnchor.MiddleCenter, new Color(0.72f, 0.88f, 1f));
            _depthRadarSubTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            _depthRadarSubTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.18f);
            _depthRadarSubTxt.rectTransform.offsetMin = _depthRadarSubTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        private void UpdateDepthLaneRadarUi(float t, float dt)
        {
            if (_depthRadarGroup == null || _player == null) return;

            var gimmick = DepthLaneGimmickController.Instance;
            var boss = Stage1Director.Instance != null ? Stage1Director.Instance.BossRef : null;
            bool inBossDepth = boss != null && boss.IsDepthArenaActive;
            bool inBridgeDepth = _player.IsInThreeLaneArena && gimmick != null && gimmick.IsPlayerOnBridge();
            bool shouldShow = !_titleVisible && !_resultVisible && (_player.IsInThreeLaneArena || inBossDepth);

            if (shouldShow && !_depthRadarGroup.gameObject.activeSelf)
                _depthRadarGroup.gameObject.SetActive(true);

            _depthRadarGroup.alpha = Mathf.MoveTowards(_depthRadarGroup.alpha, shouldShow ? 1f : 0f, dt * 6f);
            if (_depthRadarGroup.alpha <= 0.01f && !shouldShow)
            {
                if (_depthRadarGroup.gameObject.activeSelf) _depthRadarGroup.gameObject.SetActive(false);
                return;
            }

            int pLane = _player.CurrentDepthLane;
            bool anyDanger = false;
            bool[] danger = new bool[3];
            for (int i = 0; i < 3; i++)
            {
                danger[i] = (inBossDepth && boss.IsBossLaneDanger(i)) || (inBridgeDepth && gimmick.IsLaneDanger(i));
                if (danger[i]) anyDanger = true;
            }

            if (_depthRadarHeaderTxt != null)
            {
                if (inBossDepth)
                {
                    _depthRadarHeaderTxt.text = boss.IsFrontShieldFlankable
                        ? "★ [W] BACK 등 뒤 우회 찬스!!"
                        : "◆ BOSS 2.5D DIMENSION";
                    _depthRadarHeaderTxt.color = boss.IsFrontShieldFlankable
                        ? Color.Lerp(new Color(1f, 0.88f, 0.34f), new Color(1f, 0.42f, 0.90f), 0.5f + 0.5f * Mathf.Sin(t * 10f))
                        : new Color(1f, 0.48f, 0.88f);
                }
                else if (inBridgeDepth && !gimmick.IsUnlocked)
                {
                    _depthRadarHeaderTxt.text = $"◆ SKYBRIDGE · 봉인 코어 {gimmick.RemainingCores}개";
                    _depthRadarHeaderTxt.color = new Color(0.45f, 0.96f, 1f);
                }
                else
                {
                    _depthRadarHeaderTxt.text = "◆ 2.5D DEPTH LANES";
                    _depthRadarHeaderTxt.color = new Color(1f, 0.88f, 0.36f);
                }
            }

            string[] baseLabels = { "FRONT [S]", "MID", "BACK  [W]" };
            for (int lane = 0; lane < 3; lane++)
            {
                bool isHere = (lane == pLane);
                bool isDanger = danger[lane];
                bool isSafeHighlight = anyDanger && !isDanger;

                Color bgCol;
                if (isDanger)
                {
                    float flash = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 14f));
                    bgCol = new Color(0.86f * flash, 0.12f, 0.28f, 0.92f);
                }
                else if (isHere)
                {
                    bgCol = lane == 0 ? new Color(0.14f, 0.56f, 0.68f, 0.92f)
                          : (lane == 1 ? new Color(0.62f, 0.48f, 0.14f, 0.92f)
                                       : new Color(0.64f, 0.18f, 0.54f, 0.92f));
                }
                else if (isSafeHighlight)
                {
                    bgCol = new Color(0.10f, 0.42f, 0.36f, 0.86f);
                }
                else
                {
                    bgCol = new Color(0.13f, 0.10f, 0.26f, 0.85f);
                }

                if (_depthLaneBg[lane] != null) _depthLaneBg[lane].color = bgCol;
                if (_depthLaneLabel[lane] != null)
                {
                    _depthLaneLabel[lane].text = (isHere ? "▶ " : "  ") + baseLabels[lane];
                    _depthLaneLabel[lane].color = isHere ? new Color(1f, 0.98f, 0.72f) : new Color(0.82f, 0.90f, 1f);
                }
                if (_depthLaneTag[lane] != null)
                {
                    string tagStr = "";
                    Color tagCol = Color.white;
                    if (isDanger)
                    {
                        tagStr = isHere ? "!! 회피 !!" : "!! DANGER";
                        tagCol = new Color(1f, 0.92f, 0.50f);
                    }
                    else if (isSafeHighlight)
                    {
                        tagStr = isHere ? "★ SAFE (YOU)" : "★ SAFE";
                        tagCol = new Color(0.54f, 1f, 0.80f);
                    }
                    else if (inBossDepth && boss.IsFrontShieldFlankable && lane == 2)
                    {
                        tagStr = isHere ? "★ 공격!!" : "★ FLANK!";
                        tagCol = new Color(1f, 0.88f, 0.36f);
                    }
                    else if (inBossDepth && boss.BossCurrentLane == lane)
                    {
                        tagStr = isHere ? "YOU · BOSS" : "BOSS";
                        tagCol = new Color(0.42f, 0.62f, 1f);
                    }
                    else if (inBridgeDepth && !gimmick.IsUnlocked && lane == 2)
                    {
                        tagStr = isHere ? $"YOU · CORE×{gimmick.RemainingCores}" : $"CORE×{gimmick.RemainingCores}";
                        tagCol = new Color(1f, 0.54f, 0.92f);
                    }
                    else if (isHere)
                    {
                        tagStr = "◆ YOU";
                        tagCol = new Color(0.56f, 0.96f, 1f);
                    }
                    _depthLaneTag[lane].text = tagStr;
                    _depthLaneTag[lane].color = tagCol;
                }
            }
        }

        // ----------------------------------------------------------------------
        // CYBER-DOT SIDE-SCROLL MINIMAP (Bottom-Right, Full Stage 1 Overview!)
        // ----------------------------------------------------------------------
        private void BuildCyberMinimap(RectTransform parent)
        {
            var go = CreateUiObject("CyberDotMinimap", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-26f, 24f);
            rt.sizeDelta = new Vector2(382f, 84f);
            _minimapGroup = go.AddComponent<CanvasGroup>();

            var outer = go.AddComponent<Image>();
            outer.sprite = _whiteSpr;
            outer.color = new Color(0.05f, 0.03f, 0.12f, 0.94f);
            outer.raycastTarget = false;

            var border = CreateUiObject("CyberBorder", rt);
            var bRt = border.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(3f, 3f); bRt.offsetMax = new Vector2(-3f, -3f);
            var bImg = border.AddComponent<Image>();
            bImg.sprite = _whiteSpr;
            bImg.color = new Color(0.08f, 0.94f, 1.0f, 0.78f);
            bImg.raycastTarget = false;

            var inner = CreateUiObject("InnerBg", rt);
            var iRt = inner.GetComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero; iRt.anchorMax = Vector2.one;
            iRt.offsetMin = new Vector2(6f, 6f); iRt.offsetMax = new Vector2(-6f, -6f);
            var iImg = inner.AddComponent<Image>();
            iImg.sprite = _whiteSpr;
            iImg.color = new Color(0.06f, 0.04f, 0.15f, 0.96f);
            iImg.raycastTarget = false;

            _minimapHeaderTxt = CreateOutlinedText(rt, "MapHeader", "◆ MAP · CH.1", 14, TextAnchor.MiddleLeft, new Color(0.45f, 0.98f, 1f));
            _minimapHeaderTxt.fontStyle = FontStyle.Bold;
            _minimapHeaderTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.62f);
            _minimapHeaderTxt.rectTransform.anchorMax = new Vector2(0.68f, 0.92f);
            _minimapHeaderTxt.rectTransform.offsetMin = _minimapHeaderTxt.rectTransform.offsetMax = Vector2.zero;

            _minimapPctTxt = CreateOutlinedText(rt, "MapPct", "0%", 14, TextAnchor.MiddleRight, new Color(1f, 0.88f, 0.36f));
            _minimapPctTxt.fontStyle = FontStyle.Bold;
            _minimapPctTxt.rectTransform.anchorMin = new Vector2(0.68f, 0.62f);
            _minimapPctTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.92f);
            _minimapPctTxt.rectTransform.offsetMin = _minimapPctTxt.rectTransform.offsetMax = Vector2.zero;

            // Track spanning world X = -24 .. +144 (width 168m)
            var track = CreateUiObject("MapTrack", rt);
            _minimapTrackRt = track.GetComponent<RectTransform>();
            _minimapTrackRt.anchorMin = new Vector2(0.04f, 0.16f);
            _minimapTrackRt.anchorMax = new Vector2(0.96f, 0.56f);
            _minimapTrackRt.offsetMin = _minimapTrackRt.offsetMax = Vector2.zero;

            // Color-coded Zone Segments along the track:
            //   Zone 1 City (-24..31.5 -> 0.00..0.33), Chasm 2A (31.5..58 -> 0.33..0.49),
            //   2.5D Skybridge (58..72 -> 0.49..0.57), Chasm 2C (72..104 -> 0.57..0.76), Boss Helipad (104..144 -> 0.76..1.00)
            CreateMapZoneBar(_minimapTrackRt, "ZoneCity",   0.00f, 0.33f, new Color(0.14f, 0.36f, 0.56f, 0.90f));
            CreateMapZoneBar(_minimapTrackRt, "ZoneChasm1", 0.33f, 0.49f, new Color(0.24f, 0.10f, 0.32f, 0.85f));
            CreateMapZoneBar(_minimapTrackRt, "ZoneBridge", 0.49f, 0.57f, new Color(0.68f, 0.18f, 0.56f, 0.92f));
            CreateMapZoneBar(_minimapTrackRt, "ZoneChasm2", 0.57f, 0.76f, new Color(0.24f, 0.10f, 0.32f, 0.85f));
            CreateMapZoneBar(_minimapTrackRt, "ZoneBoss",   0.76f, 1.00f, new Color(0.56f, 0.14f, 0.28f, 0.92f));

            for (int i = 0; i < _minimapEnemyBlips.Length; i++)
                _minimapEnemyBlips[i] = CreateMapBlip(_minimapTrackRt, $"EnemyBlip_{i}", new Vector2(6f, 6f), new Color(1f, 0.28f, 0.54f));
            for (int i = 0; i < _minimapPotionBlips.Length; i++)
                _minimapPotionBlips[i] = CreateMapBlip(_minimapTrackRt, $"PotionBlip_{i}", new Vector2(7f, 7f), new Color(0.32f, 1f, 0.72f));

            _minimapRiftBlip = CreateMapBlip(_minimapTrackRt, "RiftBlip", new Vector2(10f, 10f), new Color(1f, 0.90f, 0.28f));
            _minimapBossBlip = CreateMapBlip(_minimapTrackRt, "BossBlip", new Vector2(11f, 11f), new Color(1f, 0.20f, 0.40f));
            _minimapPlayerBlip = CreateMapBlip(_minimapTrackRt, "PlayerBlip", new Vector2(10f, 14f), new Color(0.45f, 0.98f, 1f));
        }

        private void CreateMapZoneBar(RectTransform parent, string name, float xMin, float xMax, Color col)
        {
            var go = CreateUiObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, 0.18f);
            rt.anchorMax = new Vector2(xMax, 0.82f);
            rt.offsetMin = new Vector2(1f, 0f);
            rt.offsetMax = new Vector2(-1f, 0f);
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSpr;
            img.color = col;
            img.raycastTarget = false;
        }

        private RectTransform CreateMapBlip(RectTransform parent, string name, Vector2 size, Color col)
        {
            var go = CreateUiObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSpr;
            img.color = col;
            img.raycastTarget = false;
            go.SetActive(false);
            return rt;
        }

        private static float WorldXToMap01(float worldX)
        {
            return Mathf.Clamp01((worldX - (-24f)) / 168f);
        }

        private void UpdateCyberMinimapUi(float t, float dt)
        {
            if (_minimapGroup == null || _minimapTrackRt == null || _player == null) return;
            bool show = !_titleVisible && !_resultVisible;
            if (_minimapGroup.gameObject.activeSelf != show) _minimapGroup.gameObject.SetActive(show);
            if (!show) return;

            float trackW = _minimapTrackRt.rect.width;
            if (trackW < 10f) trackW = 350f;

            float p01 = WorldXToMap01(_player.transform.position.x);
            if (_minimapHeaderTxt != null) _minimapHeaderTxt.text = $"◆ MAP · {_minimapChapterLabel}";
            if (_minimapPctTxt != null) _minimapPctTxt.text = $"{Mathf.RoundToInt(p01 * 100f)}%";

            if (_minimapPlayerBlip != null)
            {
                _minimapPlayerBlip.gameObject.SetActive(true);
                float pulse = 1.0f + 0.16f * Mathf.Sin(t * 9f);
                _minimapPlayerBlip.anchoredPosition = new Vector2(p01 * trackW, 0f);
                _minimapPlayerBlip.localScale = Vector3.one * pulse;
            }

            if (_minimapRiftBlip != null)
            {
                _minimapRiftBlip.gameObject.SetActive(_minimapRiftVisible);
                if (_minimapRiftVisible)
                {
                    _minimapRiftBlip.anchoredPosition = new Vector2(WorldXToMap01(_minimapRiftWorldX) * trackW, 0f);
                    _minimapRiftBlip.localScale = Vector3.one * (1.0f + 0.25f * Mathf.Sin(t * 11f));
                }
            }

            var boss = Stage1Director.Instance != null ? Stage1Director.Instance.BossRef : null;
            if (_minimapBossBlip != null)
            {
                bool bossLive = boss != null && boss.IsActive;
                _minimapBossBlip.gameObject.SetActive(bossLive);
                if (bossLive)
                {
                    _minimapBossBlip.anchoredPosition = new Vector2(WorldXToMap01(boss.transform.position.x) * trackW, 2f);
                    _minimapBossBlip.localScale = Vector3.one * (1.0f + 0.18f * Mathf.Sin(t * 8f));
                }
            }

            // Update active Enemy blips
            var dummies = FindObjectsByType<WireDummyTarget>(FindObjectsSortMode.None);
            int eIdx = 0;
            for (int i = 0; i < dummies.Length && eIdx < _minimapEnemyBlips.Length; i++)
            {
                var d = dummies[i];
                if (d == null || !d.IsAlive || !d.gameObject.activeInHierarchy || d.GetComponent<NightmareBoss>() != null) continue;
                var blip = _minimapEnemyBlips[eIdx++];
                blip.gameObject.SetActive(true);
                blip.anchoredPosition = new Vector2(WorldXToMap01(d.transform.position.x) * trackW, d.transform.position.z > 2.0f ? 6f : -2f);
            }
            for (int i = eIdx; i < _minimapEnemyBlips.Length; i++)
                if (_minimapEnemyBlips[i] != null) _minimapEnemyBlips[i].gameObject.SetActive(false);

            // Update uncollected Healing Potion blips
            var potions = FindObjectsByType<HealingPotionPickup>(FindObjectsSortMode.None);
            int pIdx = 0;
            for (int i = 0; i < potions.Length && pIdx < _minimapPotionBlips.Length; i++)
            {
                var pt = potions[i];
                var sr = pt != null ? pt.GetComponent<SpriteRenderer>() : null;
                if (pt == null || sr == null || !sr.enabled) continue;
                var blip = _minimapPotionBlips[pIdx++];
                blip.gameObject.SetActive(true);
                blip.anchoredPosition = new Vector2(WorldXToMap01(pt.transform.position.x) * trackW, 5f);
            }
            for (int i = pIdx; i < _minimapPotionBlips.Length; i++)
                if (_minimapPotionBlips[i] != null) _minimapPotionBlips[i].gameObject.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // DAVE THE DIVER × NEON CYBER SLANTED DIALOGUE BOX (Pop-Out Pixel Bust + Gold Nameplate!)
        // ----------------------------------------------------------------------
        private void BuildPrologueDialogueBar(RectTransform parent)
        {
            var go = CreateUiObject("PrologueDialogueBar", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(1340f, 214f);
            _dialogueGroup = go.AddComponent<CanvasGroup>();
            _dialogueGroup.blocksRaycasts = true;
            _dialogueGroup.interactable = true;
            _dialogueGroup.alpha = 0f;

            // Invisible full-hit area so clicking anywhere on the dialogue bar advances cleanly!
            var hitArea = go.AddComponent<Image>();
            hitArea.sprite = _whiteSpr;
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            var clickBtn = go.AddComponent<Button>();
            clickBtn.transition = Selectable.Transition.None;
            clickBtn.onClick.AddListener(AdvanceVnLine);

            // 1. Slanted Translucent Cyber-Teal Glass Dialogue Bar (shifted right behind the pop-out bust!)
            var panelGo = CreateUiObject("SlantedGlassPanel", rt);
            var panRt = panelGo.GetComponent<RectTransform>();
            panRt.anchorMin = panRt.anchorMax = new Vector2(0f, 0f);
            panRt.pivot = new Vector2(0f, 0f);
            panRt.anchoredPosition = new Vector2(168f, 12f);
            panRt.sizeDelta = new Vector2(1160f, 204f);
            var panImg = panelGo.AddComponent<Image>();
            panImg.sprite = _vnPanelSpr ?? _whiteSpr;
            panImg.color = _vnPanelSpr != null ? Color.white : new Color(0.04f, 0.12f, 0.24f, 0.90f);
            panImg.raycastTarget = false;

            // 2. Large Transparent Pixel Bust-Up Portrait POPPING OUT ABOVE THE LEFT EDGE!
            var portGo = CreateUiObject("DialoguePortrait", rt);
            _dialoguePortraitRt = portGo.GetComponent<RectTransform>();
            _dialoguePortraitRt.anchorMin = _dialoguePortraitRt.anchorMax = new Vector2(0f, 0f);
            _dialoguePortraitRt.pivot = new Vector2(0f, 0f);
            _dialoguePortraitRt.anchoredPosition = new Vector2(18f, 34f);
            _dialoguePortraitRt.sizeDelta = new Vector2(308f, 308f);
            _dialoguePortraitImg = portGo.AddComponent<RawImage>();
            // Flip horizontally so she faces RIGHT directly toward the dialogue text (just like Dave!)
            _dialoguePortraitImg.uvRect = new Rect(1f, 0f, -1f, 1f);
            _dialoguePortraitImg.raycastTarget = false;

            // 3. Dave the Diver-Style Warm Cream-Gold Chamfered Nameplate sitting right under her bust!
            var nameGo = CreateUiObject("GoldNameplate", rt);
            var nRt = nameGo.GetComponent<RectTransform>();
            nRt.anchorMin = nRt.anchorMax = new Vector2(0f, 0f);
            nRt.pivot = new Vector2(0f, 0f);
            nRt.anchoredPosition = new Vector2(16f, 0f);
            nRt.sizeDelta = new Vector2(310f, 56f);
            var nImg = nameGo.AddComponent<Image>();
            nImg.sprite = _vnNameplateSpr ?? _whiteSpr;
            nImg.color = _vnNameplateSpr != null ? Color.white : new Color(0.95f, 0.84f, 0.52f, 1f);
            nImg.raycastTarget = false;

            // Crisp dark-brown/espresso bold speaker name on the bright cream-gold nameplate
            var spGo = CreateUiObject("Speaker", nRt);
            StretchFull(spGo);
            _dialogueSpeakerTxt = spGo.AddComponent<Text>();
            _dialogueSpeakerTxt.font = _uiFont;
            _dialogueSpeakerTxt.text = "유나";
            _dialogueSpeakerTxt.fontSize = 23;
            _dialogueSpeakerTxt.fontStyle = FontStyle.Bold;
            _dialogueSpeakerTxt.alignment = TextAnchor.MiddleCenter;
            _dialogueSpeakerTxt.color = new Color(0.18f, 0.13f, 0.08f, 1f);
            _dialogueSpeakerTxt.raycastTarget = false;

            // 4. Subtle Step Tag tucked cleanly at top-right inside the slanted bar
            _dialogueStepTagTxt = CreateOutlinedText(panRt, "StepTagTxt", "01 · 순찰 시작", 15, TextAnchor.MiddleRight, new Color(0.42f, 0.94f, 1f, 0.86f));
            _dialogueStepTagTxt.fontStyle = FontStyle.Bold;
            _dialogueStepTagTxt.rectTransform.anchorMin = new Vector2(0.55f, 1f);
            _dialogueStepTagTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            _dialogueStepTagTxt.rectTransform.pivot = new Vector2(1f, 1f);
            _dialogueStepTagTxt.rectTransform.anchoredPosition = new Vector2(-68f, -18f);
            _dialogueStepTagTxt.rectTransform.sizeDelta = new Vector2(0f, 26f);

            // 5. Clean Airy White Pixel Dialogue Text (generous padding right of bust!)
            _dialogueBodyTxt = CreateOutlinedText(panRt, "Body", "", 27, TextAnchor.UpperLeft, new Color(0.97f, 0.99f, 1f));
            _dialogueBodyTxt.lineSpacing = 1.42f;
            _dialogueBodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            _dialogueBodyTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            _dialogueBodyTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            _dialogueBodyTxt.rectTransform.offsetMin = new Vector2(198f, 34f);
            _dialogueBodyTxt.rectTransform.offsetMax = new Vector2(-108f, -44f);

            // 6. Minimalist Circular Key Prompt Badge (bottom-right corner, exact Dave the Diver feel!)
            var badgeGo = CreateUiObject("NextCircleBadge", panRt);
            _dialogueNextBadgeRt = badgeGo.GetComponent<RectTransform>();
            _dialogueNextBadgeRt.anchorMin = _dialogueNextBadgeRt.anchorMax = new Vector2(1f, 0f);
            _dialogueNextBadgeRt.pivot = new Vector2(0.5f, 0.5f);
            _dialogueNextBadgeRt.anchoredPosition = new Vector2(-58f, 22f);
            _dialogueNextBadgeRt.sizeDelta = new Vector2(46f, 46f);
            var bImg = badgeGo.AddComponent<Image>();
            bImg.sprite = _vnNextBadgeSpr ?? _circleSpr;
            bImg.color = Color.white;
            bImg.raycastTarget = false;

            _dialogueNextHintTxt = CreateOutlinedText(_dialogueNextBadgeRt, "NextHint", "▼", 18, TextAnchor.MiddleCenter, new Color(0.92f, 0.98f, 1f));
            _dialogueNextHintTxt.fontStyle = FontStyle.Bold;
            StretchFull(_dialogueNextHintTxt.gameObject);

            var spHint = CreateOutlinedText(panRt, "SpaceSubHint", "SPACE", 12, TextAnchor.MiddleRight, new Color(0.65f, 0.86f, 0.96f, 0.72f));
            spHint.rectTransform.anchorMin = spHint.rectTransform.anchorMax = new Vector2(1f, 0f);
            spHint.rectTransform.pivot = new Vector2(1f, 0.5f);
            spHint.rectTransform.anchoredPosition = new Vector2(-90f, 22f);
            spHint.rectTransform.sizeDelta = new Vector2(72f, 22f);

            go.SetActive(false);
        }

        private void BuildPrologueSkipCornerButton(RectTransform parent)
        {
            var go = CreateUiObject("PrologueSkipBtn", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-164f, -16f);
            rt.sizeDelta = new Vector2(174f, 38f);

            var bg = go.AddComponent<Image>();
            bg.sprite = _whiteSpr;
            bg.color = new Color(0.10f, 0.05f, 0.22f, 0.90f);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.34f, 0.78f, 0.90f);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() =>
            {
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayAnchorLatch();
                _onPrologueSkipClicked?.Invoke();
            });

            var lbl = CreateOutlinedText(rt, "Label", "SKIP PROLOGUE ▶▶", 14, TextAnchor.MiddleCenter, new Color(1.0f, 0.86f, 0.42f));
            lbl.fontStyle = FontStyle.Bold;
            StretchFull(lbl.gameObject);

            _prologueSkipBtnObj = go;
            go.SetActive(false);
        }

        private void BuildStageTitleCardOverlay(RectTransform parent)
        {
            var go = CreateUiObject("StageTitleCardOverlay", parent);
            StretchFull(go);
            _stageCardGroup = go.AddComponent<CanvasGroup>();
            _stageCardGroup.alpha = 0f;
            _stageCardGroup.blocksRaycasts = false;
            _stageCardGroup.interactable = false;

            var bg = go.AddComponent<Image>();
            bg.sprite = _whiteSpr;
            bg.color = new Color(0.025f, 0.015f, 0.075f, 0.97f);

            // Top & Bottom Cyber Neon Accent Bars
            var topBar = CreateUiObject("TopAccent", go.GetComponent<RectTransform>());
            var tRt = topBar.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.18f, 0.5f); tRt.anchorMax = new Vector2(0.82f, 0.5f);
            tRt.anchoredPosition = new Vector2(0f, 168f); tRt.sizeDelta = new Vector2(0f, 3f);
            var tImg = topBar.AddComponent<Image>();
            tImg.sprite = _whiteSpr;
            tImg.color = new Color(0.14f, 0.96f, 1f, 0.92f);

            var botBar = CreateUiObject("BotAccent", go.GetComponent<RectTransform>());
            var bRt = botBar.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.18f, 0.5f); bRt.anchorMax = new Vector2(0.82f, 0.5f);
            bRt.anchoredPosition = new Vector2(0f, -158f); bRt.sizeDelta = new Vector2(0f, 3f);
            var bImg = botBar.AddComponent<Image>();
            bImg.sprite = _whiteSpr;
            bImg.color = new Color(1.0f, 0.24f, 0.72f, 0.92f);

            // Pixel STITCH THE SKY Logo centered above Stage 01
            var logoGo = CreateUiObject("CardLogo", go.GetComponent<RectTransform>());
            var lRt = logoGo.GetComponent<RectTransform>();
            lRt.anchorMin = lRt.anchorMax = new Vector2(0.5f, 0.5f);
            lRt.anchoredPosition = new Vector2(0f, 68f);
            lRt.sizeDelta = new Vector2(640f, 200f);
            _stageCardLogoImg = logoGo.AddComponent<Image>();
            _stageCardLogoImg.sprite = _logoSpr;
            _stageCardLogoImg.preserveAspect = true;
            _stageCardLogoImg.raycastTarget = false;

            // Main Stage Label ("STAGE 01")
            _stageCardMainTxt = CreateOutlinedText(go.GetComponent<RectTransform>(), "StageMain", "STAGE 01", 56, TextAnchor.MiddleCenter, new Color(1.0f, 0.92f, 0.44f));
            _stageCardMainTxt.fontStyle = FontStyle.Bold;
            _stageCardMainTxt.rectTransform.anchorMin = _stageCardMainTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _stageCardMainTxt.rectTransform.anchoredPosition = new Vector2(0f, -54f);
            _stageCardMainTxt.rectTransform.sizeDelta = new Vector2(880f, 76f);

            // Subtitle ("NEON NIGHT PATROL · 밤도시 순찰 시작")
            _stageCardSubTxt = CreateOutlinedText(go.GetComponent<RectTransform>(), "StageSub", "NEON NIGHT PATROL · 밤도시 순찰 시작", 22, TextAnchor.MiddleCenter, new Color(0.52f, 0.96f, 1f));
            _stageCardSubTxt.rectTransform.anchorMin = _stageCardSubTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _stageCardSubTxt.rectTransform.anchoredPosition = new Vector2(0f, -112f);
            _stageCardSubTxt.rectTransform.sizeDelta = new Vector2(900f, 44f);

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // ESC PAUSE MENU MODAL & TOP-RIGHT QUICK PAUSE BUTTON
        // ----------------------------------------------------------------------
        private void BuildPauseCornerButton(RectTransform parent)
        {
            var go = CreateUiObject("QuickPauseBtn", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -16f);
            rt.sizeDelta = new Vector2(128f, 38f);
            _pauseCornerBtnObj = go;

            var bg = go.AddComponent<Image>();
            bg.sprite = _whiteSpr;
            bg.color = new Color(0.08f, 0.06f, 0.22f, 0.90f);

            var rim = CreateUiObject("PauseRim", rt);
            var rRt = rim.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0f); rRt.anchorMax = new Vector2(1f, 0f);
            rRt.sizeDelta = new Vector2(0f, 3f);
            var rImg = rim.AddComponent<Image>();
            rImg.sprite = _whiteSpr;
            rImg.color = new Color(0.12f, 0.96f, 1f, 0.90f);
            rImg.raycastTarget = false;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => SetPaused(true));

            var txt = CreateOutlinedText(rt, "PauseLbl", "‖  [ESC]", 16, TextAnchor.MiddleCenter, new Color(0.86f, 0.96f, 1f));
            txt.fontStyle = FontStyle.Bold;
            StretchFull(txt.gameObject);
            go.SetActive(false);
        }

        private void BuildCyberPauseModal(RectTransform parent)
        {
            var go = CreateUiObject("CyberPauseModal", parent);
            StretchFull(go);
            _pauseGroup = go.AddComponent<CanvasGroup>();
            _pauseGroup.alpha = 0f;
            _pauseGroup.blocksRaycasts = false;
            _pauseGroup.interactable = false;

            var dim = go.AddComponent<Image>();
            dim.sprite = _whiteSpr;
            dim.color = new Color(0.03f, 0.02f, 0.09f, 0.78f);

            var card = CreateUiObject("PauseCard", go.GetComponent<RectTransform>());
            var cRt = card.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(540f, 760f);

            var cardImg = card.AddComponent<Image>();
            cardImg.sprite = _modalFrameSpr;
            cardImg.raycastTarget = false;

            var title = CreateOutlinedText(cRt, "PauseTitle", "‖  PAUSED  ·  일시정지", 26, TextAnchor.MiddleCenter, new Color(0.45f, 0.98f, 1f));
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.anchorMin = new Vector2(0.12f, 0.76f);
            title.rectTransform.anchorMax = new Vector2(0.88f, 0.85f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            CreateOrnateRibbonButton(cRt, "ResumeBtn", "▶  계속하기  [ESC]", new Vector2(0.5f, 0.65f), new Vector2(360f, 76f), 22,
                new Color(1f, 0.96f, 0.76f), () => SetPaused(false));

            var bgmBtn = CreateOrnateRibbonButton(cRt, "BgmBtn", "♪  BGM : ON (끄기)", new Vector2(0.5f, 0.53f), new Vector2(360f, 72f), 20,
                new Color(0.55f, 0.98f, 1f), () =>
                {
                    if (MagicalGirl2DBgm.Instance != null) MagicalGirl2DBgm.Instance.ToggleMute();
                    RefreshPauseBgmLabel();
                });
            _pauseBgmBtnTxt = bgmBtn.GetComponentInChildren<Text>();

            CreateOrnateRibbonButton(cRt, "PauseRetryBtn", "↺  처음부터 다시 도전", new Vector2(0.5f, 0.41f), new Vector2(360f, 72f), 20,
                new Color(1f, 0.72f, 0.94f), () =>
                {
                    SetPaused(false);
                    _onPauseRetryClicked?.Invoke();
                });

            CreateOrnateRibbonButton(cRt, "PauseTitleBtn", "◀  타이틀 화면으로", new Vector2(0.5f, 0.29f), new Vector2(360f, 72f), 20,
                new Color(0.86f, 0.92f, 1f), () =>
                {
                    SetPaused(false);
                    _onPauseTitleClicked?.Invoke();
                });

            string miniKeys =
                "<color=#7CEBFF>A/D</color> 이동 · <color=#FFE94D>SPACE×2</color> 더블점프 · <color=#FF8AD6>W/S</color> 3레인\n" +
                "<color=#FFD966>Q</color> 와이어 · <color=#FF8AD6>J</color> 베기/패링 · <color=#FF8AD6>U</color> 포획/투척 · <color=#FFE94D>R</color> 필살기";
            var kTxt = CreateOutlinedText(cRt, "MiniControls", miniKeys, 15, TextAnchor.MiddleCenter, new Color(0.86f, 0.92f, 1f));
            kTxt.supportRichText = true;
            kTxt.lineSpacing = 1.35f;
            kTxt.rectTransform.anchorMin = new Vector2(0.10f, 0.12f);
            kTxt.rectTransform.anchorMax = new Vector2(0.90f, 0.23f);
            kTxt.rectTransform.offsetMin = kTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        private void BuildToast(RectTransform parent)
        {
            var go = CreateUiObject("FloatingToast", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(40f, -228f);
            rt.sizeDelta = new Vector2(540f, 38f);
            _toastGroup = go.AddComponent<CanvasGroup>();

            var bg = go.AddComponent<Image>();
            bg.sprite = _gradRightFadeSpr;
            bg.color = new Color(0.05f, 0.04f, 0.14f, 0.72f);
            bg.raycastTarget = false;

            _toastTxt = CreateOutlinedText(rt, "ToastTxt", "", 17, TextAnchor.MiddleLeft, new Color(1f, 0.94f, 0.72f));
            _toastTxt.fontStyle = FontStyle.Bold;
            _toastTxt.rectTransform.anchorMin = new Vector2(0.03f, 0f);
            _toastTxt.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            _toastTxt.rectTransform.offsetMin = _toastTxt.rectTransform.offsetMax = Vector2.zero;
            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // HIP NEON CYBERPUNK PIXEL CUT-IN SPLASH (Tilted Blade + RGB Glitch + Hazard Rails!)
        // ----------------------------------------------------------------------
        private void BuildUltimateAnimeSplash(RectTransform parent)
        {
            var go = CreateUiObject("UltimateAnimeSplash", parent);
            StretchFull(go);
            _ultSplashGroup = go.AddComponent<CanvasGroup>();
            _ultSplashGroup.blocksRaycasts = false;

            // Dynamic -3.0 deg tilted diagonal cyber-blade band (oversized width so tilted edges bleed off-screen cleanly!)
            var band = CreateUiObject("SplashBand", go.GetComponent<RectTransform>());
            _ultSplashBandRt = band.GetComponent<RectTransform>();
            _ultSplashBandRt.anchorMin = new Vector2(0f, 0.5f);
            _ultSplashBandRt.anchorMax = new Vector2(1f, 0.5f);
            _ultSplashBandRt.pivot = new Vector2(0.5f, 0.5f);
            _ultSplashBandRt.anchoredPosition = new Vector2(0f, 18f);
            _ultSplashBandRt.sizeDelta = new Vector2(280f, 520f);
            _ultSplashBandRt.localRotation = Quaternion.Euler(0f, 0f, -3.0f);

            // Electric Neon Outer Glow Rim
            var aura = CreateUiObject("Aura", _ultSplashBandRt);
            var aRt = aura.GetComponent<RectTransform>();
            aRt.anchorMin = Vector2.zero; aRt.anchorMax = Vector2.one;
            aRt.offsetMin = new Vector2(0f, -14f); aRt.offsetMax = new Vector2(0f, 14f);
            _ultSplashAuraImg = aura.AddComponent<Image>();
            _ultSplashAuraImg.color = new Color(0.06f, 0.96f, 1.0f, 0.52f);
            _ultSplashAuraImg.raycastTarget = false;

            // Main Pixel Artwork Mask
            var mask = CreateUiObject("ArtMask", _ultSplashBandRt);
            StretchFull(mask);
            var mImg = mask.AddComponent<Image>();
            mImg.color = new Color(0.03f, 0.02f, 0.09f, 0.99f);
            mImg.raycastTarget = false;
            mask.AddComponent<RectMask2D>();
            RectTransform maskRt = mask.GetComponent<RectTransform>();

            // Chromatic RGB Glitch Ghost Layers (Cyan & Hot-Pink pixel offset behind crisp artwork!)
            _ultSplashGlitchCyan = CreateCutInArtLayer(maskRt, "GlitchGhostCyan", new Color(0.0f, 0.96f, 1.0f, 0.45f));
            _ultSplashGlitchPink = CreateCutInArtLayer(maskRt, "GlitchGhostPink", new Color(1.0f, 0.16f, 0.62f, 0.45f));

            // Primary True-Pixel 420x180 Chibi Cyber-Magic Cut-In Artwork (ZERO stretching, Point-filtered!)
            _ultSplashArtImg = CreateCutInArtLayer(maskRt, "CutInArtwork", Color.white);

            // Subtle Left-Side Cyber Runway Scrim so street-arcade pixel typography pops with 100% contrast!
            var fadeGo = CreateUiObject("LeftTextScrim", maskRt);
            var fRt = fadeGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f); fRt.anchorMax = new Vector2(0.50f, 1f);
            fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            var fImg = fadeGo.AddComponent<Image>();
            fImg.sprite = _gradRightFadeSpr;
            fImg.color = new Color(0.03f, 0.02f, 0.10f, 0.72f);
            fImg.raycastTarget = false;

            // Crisp Pixel CRT Scanline Overlay across the entire cut-in!
            var scanGo = CreateUiObject("PixelScanlines", maskRt);
            StretchFull(scanGo);
            var scanImg = scanGo.AddComponent<RawImage>();
            scanImg.texture = _scanlineSpr != null ? _scanlineSpr.texture : null;
            scanImg.uvRect = new Rect(0f, 0f, 1f, 130f);
            scanImg.color = new Color(0f, 0f, 0.06f, 0.24f);
            scanImg.raycastTarget = false;

            // High-Speed Neon Cyan-White Kinetic Slash Sweep
            var sweepGo = CreateUiObject("LightSweep", maskRt);
            _ultSplashSweepRt = sweepGo.GetComponent<RectTransform>();
            _ultSplashSweepRt.anchorMin = _ultSplashSweepRt.anchorMax = new Vector2(0.5f, 0.5f);
            _ultSplashSweepRt.sizeDelta = new Vector2(220f, 680f);
            _ultSplashSweepRt.localRotation = Quaternion.Euler(0f, 0f, -18f);
            var swImg = sweepGo.AddComponent<Image>();
            swImg.sprite = _gradCenterFadeSpr;
            swImg.color = new Color(0.55f, 0.98f, 1.0f, 0.52f);
            swImg.raycastTarget = false;

            // Scrolling Cyberpunk Pixel Hazard Chevron Rails (Top & Bottom!)
            _ultSplashTopHazard = CreateHazardRail(_ultSplashBandRt, "TopHazardRail", isTop: true, height: 16f, new Color(0.06f, 0.96f, 1.0f));
            _ultSplashBotHazard = CreateHazardRail(_ultSplashBandRt, "BotHazardRail", isTop: false, height: 16f, new Color(1.0f, 0.22f, 0.68f));
            AddBandLine(_ultSplashBandRt, 1f, 4f, Color.white);
            AddBandLine(_ultSplashBandRt, 0f, 4f, Color.white);

            // LEFT-ALIGNED HIP CYBER-STREET TYPOGRAPHY (Clean left runway — NEVER covers chibi hero on right!)
            var badgeGo = CreateUiObject("CyberBadgeBox", _ultSplashBandRt);
            var bRt = badgeGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.09f, 0.70f); bRt.anchorMax = new Vector2(0.36f, 0.80f);
            bRt.offsetMin = bRt.offsetMax = Vector2.zero;
            _ultSplashBadgeBgImg = badgeGo.AddComponent<Image>();
            _ultSplashBadgeBgImg.sprite = _whiteSpr;
            _ultSplashBadgeBgImg.color = new Color(0.06f, 0.96f, 1.0f, 0.95f);
            _ultSplashBadgeBgImg.raycastTarget = false;

            _ultSplashEyebrowTxt = CreateOutlinedText(bRt, "Eyebrow", "◆ OVERDRIVE // ULTIMATE 001", 20, TextAnchor.MiddleCenter, new Color(0.05f, 0.03f, 0.14f));
            _ultSplashEyebrowTxt.fontStyle = FontStyle.Bold;
            StretchFull(_ultSplashEyebrowTxt.gameObject);
            var ebOutline = _ultSplashEyebrowTxt.GetComponent<Outline>();
            if (ebOutline != null) ebOutline.effectColor = new Color(1f, 1f, 1f, 0.25f);

            // Chromatic Offset Shadow Clone behind Main Title!
            _ultSplashTitleShadowTxt = CreateOutlinedText(_ultSplashBandRt, "UltTitleChroma", "STITCH THE SKY!!", 74, TextAnchor.MiddleLeft, new Color(1.0f, 0.22f, 0.68f));
            _ultSplashTitleShadowTxt.fontStyle = FontStyle.BoldAndItalic;
            _ultSplashTitleShadowTxt.rectTransform.anchorMin = new Vector2(0.09f, 0.34f); _ultSplashTitleShadowTxt.rectTransform.anchorMax = new Vector2(0.56f, 0.68f);
            _ultSplashTitleShadowTxt.rectTransform.offsetMin = new Vector2(6f, -5f); _ultSplashTitleShadowTxt.rectTransform.offsetMax = new Vector2(6f, -5f);

            _ultSplashTitleTxt = CreateOutlinedText(_ultSplashBandRt, "UltTitle", "STITCH THE SKY!!", 74, TextAnchor.MiddleLeft, new Color(1f, 0.95f, 0.45f));
            _ultSplashTitleTxt.fontStyle = FontStyle.BoldAndItalic;
            _ultSplashTitleTxt.rectTransform.anchorMin = new Vector2(0.09f, 0.34f); _ultSplashTitleTxt.rectTransform.anchorMax = new Vector2(0.56f, 0.68f);
            _ultSplashTitleTxt.rectTransform.offsetMin = _ultSplashTitleTxt.rectTransform.offsetMax = Vector2.zero;

            // Acid-Yellow / Cyan Cyber Accent Bar under Title
            var slashBar = CreateUiObject("TitleAccentSlash", _ultSplashBandRt);
            var sbRt = slashBar.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.09f, 0.32f); sbRt.anchorMax = new Vector2(0.42f, 0.335f);
            sbRt.offsetMin = sbRt.offsetMax = Vector2.zero;
            var sbImg = slashBar.AddComponent<Image>();
            sbImg.sprite = _whiteSpr;
            sbImg.color = new Color(1f, 0.92f, 0.30f, 0.96f);
            sbImg.raycastTarget = false;

            _ultSplashSubTxt = CreateOutlinedText(_ultSplashBandRt, "UltSub", "인형술사 오의 · 천공의 진 실결계", 27, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.98f));
            _ultSplashSubTxt.fontStyle = FontStyle.Bold;
            _ultSplashSubTxt.rectTransform.anchorMin = new Vector2(0.09f, 0.16f); _ultSplashSubTxt.rectTransform.anchorMax = new Vector2(0.54f, 0.31f);
            _ultSplashSubTxt.rectTransform.offsetMin = _ultSplashSubTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        private RawImage CreateCutInArtLayer(RectTransform parent, string name, Color tint)
        {
            // Right-pinned 3x integer-scaled (420x180 -> 1260x540) true pixel framing so 100% of her
            // bow, pixel wings, finger-gun & glowing laser sewing needle display with ZERO cropping!
            var artGo = CreateUiObject(name, parent);
            var rt = artGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-110f, 0f);
            rt.sizeDelta = new Vector2(1260f, 540f);
            var ri = artGo.AddComponent<RawImage>();
            ri.texture = _ultimateCutInTex;
            ri.color = tint;
            ri.raycastTarget = false;
            return ri;
        }

        private RawImage CreateHazardRail(RectTransform parent, string name, bool isTop, float height, Color tint)
        {
            var go = CreateUiObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            var ri = go.AddComponent<RawImage>();
            ri.texture = _hazardChevronSpr != null ? _hazardChevronSpr.texture : null;
            ri.uvRect = new Rect(0f, 0f, 52f, 1f);
            ri.color = tint;
            ri.raycastTarget = false;
            return ri;
        }

        // ----------------------------------------------------------------------
        // SLEEK CYBER-HAZARD CUT-IN RIBBON (BOSS WARNING / PHASE 2)
        // ----------------------------------------------------------------------
        private void BuildCutInRibbon(RectTransform parent)
        {
            var go = CreateUiObject("CutInRibbon", parent);
            StretchFull(go);
            _cutInGroup = go.AddComponent<CanvasGroup>();
            _cutInGroup.blocksRaycasts = false;

            var band = CreateUiObject("Band", go.GetComponent<RectTransform>());
            _cutInBandRt = band.GetComponent<RectTransform>();
            _cutInBandRt.anchorMin = new Vector2(0f, 0.5f); _cutInBandRt.anchorMax = new Vector2(1f, 0.5f);
            _cutInBandRt.anchoredPosition = new Vector2(0f, 112f);
            _cutInBandRt.sizeDelta = new Vector2(220f, 184f);
            _cutInBandRt.localRotation = Quaternion.Euler(0f, 0f, -2.4f);

            var bg = band.AddComponent<Image>();
            bg.sprite = _whiteSpr;
            bg.color = new Color(0.05f, 0.02f, 0.12f, 0.93f);
            bg.raycastTarget = false;

            _cutInTopHazard = CreateHazardRail(_cutInBandRt, "TopBossHazard", true, 14f, new Color(1.0f, 0.18f, 0.44f));
            _cutInBotHazard = CreateHazardRail(_cutInBandRt, "BotBossHazard", false, 14f, new Color(1.0f, 0.86f, 0.24f));
            _cutInTopLine = AddBandLine(_cutInBandRt, 1f, 3f, new Color(1f, 0.26f, 0.54f));
            _cutInBotLine = AddBandLine(_cutInBandRt, 0f, 3f, new Color(1f, 0.26f, 0.54f));

            var portGo = CreateUiObject("CutInPort", _cutInBandRt);
            var pRt = portGo.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.anchoredPosition = new Vector2(-340f, 0f);
            pRt.sizeDelta = new Vector2(124f, 124f);
            _cutInPortraitImg = portGo.AddComponent<RawImage>();
            _cutInPortraitImg.raycastTarget = false;

            _cutInTitleTxt = CreateOutlinedText(_cutInBandRt, "Title", "", 46, TextAnchor.MiddleLeft, Color.white);
            _cutInTitleTxt.fontStyle = FontStyle.BoldAndItalic;
            _cutInTitleTxt.rectTransform.anchorMin = _cutInTitleTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _cutInTitleTxt.rectTransform.anchoredPosition = new Vector2(115f, 22f);
            _cutInTitleTxt.rectTransform.sizeDelta = new Vector2(760f, 68f);

            _cutInSubTxt = CreateOutlinedText(_cutInBandRt, "Sub", "", 22, TextAnchor.MiddleLeft, new Color(0.94f, 0.96f, 1f));
            _cutInSubTxt.fontStyle = FontStyle.Bold;
            _cutInSubTxt.rectTransform.anchorMin = _cutInSubTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _cutInSubTxt.rectTransform.anchoredPosition = new Vector2(115f, -30f);
            _cutInSubTxt.rectTransform.sizeDelta = new Vector2(760f, 44f);

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // VICTORY / DEFEAT DRAMATIC CENTER BANNER
        // ----------------------------------------------------------------------
        private void BuildCenterBanner(RectTransform parent)
        {
            var go = CreateUiObject("DramaticCenterBanner", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.72f);
            rt.sizeDelta = new Vector2(980f, 152f);
            _bannerGroup = go.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;

            var bg = go.AddComponent<Image>();
            bg.sprite = _gradCenterFadeSpr;
            bg.color = new Color(0.04f, 0.03f, 0.12f, 0.88f);
            bg.raycastTarget = false;

            _bannerTopLine = AddBandLine(rt, 1f, 3.5f, new Color(1f, 0.86f, 0.30f));
            _bannerBotLine = AddBandLine(rt, 0f, 3.5f, new Color(1f, 0.86f, 0.30f));

            _bannerTitleTxt = CreateOutlinedText(rt, "Title", "", 52, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.36f));
            _bannerTitleTxt.fontStyle = FontStyle.Bold;
            _bannerTitleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.42f);
            _bannerTitleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _bannerTitleTxt.rectTransform.offsetMin = _bannerTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _bannerSubTxt = CreateOutlinedText(rt, "Sub", "", 22, TextAnchor.MiddleCenter, new Color(0.88f, 0.95f, 1f));
            _bannerSubTxt.fontStyle = FontStyle.Bold;
            _bannerSubTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.10f);
            _bannerSubTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.44f);
            _bannerSubTxt.rectTransform.offsetMin = _bannerSubTxt.rectTransform.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // PAINTED CELESTIAL GRIMOIRE RESULT MODAL (ui_modal_frame + ui_btn_ornate)
        // ----------------------------------------------------------------------
        private void BuildGrimoireResultModal(RectTransform parent)
        {
            var go = CreateUiObject("GrimoireResultModal", parent);
            StretchFull(go);
            _resultGroup = go.AddComponent<CanvasGroup>();

            var scrim = go.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.02f, 0.08f, 0.72f);

            // ------------------------------------------------------------------
            // A. WIDESCREEN ILLUSTRATED ENDING CLEAR SHOWCASE (ui_ending_clear_art.png)
            // ------------------------------------------------------------------
            var clearCard = CreateUiObject("EndingClearCard", go.GetComponent<RectTransform>());
            _endingClearCardObj = clearCard;
            var ccRt = clearCard.GetComponent<RectTransform>();
            ccRt.anchorMin = ccRt.anchorMax = new Vector2(0.5f, 0.5f);
            ccRt.sizeDelta = new Vector2(1380f, 680f);

            var ccOuter = clearCard.AddComponent<Image>();
            ccOuter.sprite = _whiteSpr;
            ccOuter.color = new Color(0.03f, 0.02f, 0.09f, 0.95f);

            var ccRim = CreateUiObject("ClearRim", ccRt);
            var ccrRt = ccRim.GetComponent<RectTransform>();
            ccrRt.anchorMin = Vector2.zero; ccrRt.anchorMax = Vector2.one;
            ccrRt.offsetMin = new Vector2(4f, 4f); ccrRt.offsetMax = new Vector2(-4f, -4f);
            var ccrImg = ccRim.AddComponent<Image>();
            ccrImg.sprite = _whiteSpr;
            ccrImg.color = new Color(0.14f, 0.94f, 1f, 0.92f);
            ccrImg.raycastTarget = false;

            var ccInner = CreateUiObject("ClearInner", ccRt);
            var cciRt = ccInner.GetComponent<RectTransform>();
            cciRt.anchorMin = Vector2.zero; cciRt.anchorMax = Vector2.one;
            cciRt.offsetMin = new Vector2(8f, 8f); cciRt.offsetMax = new Vector2(-8f, -8f);
            var cciImg = ccInner.AddComponent<Image>();
            cciImg.sprite = _whiteSpr;
            cciImg.color = new Color(0.05f, 0.04f, 0.14f, 0.97f);
            cciImg.raycastTarget = false;

            // Left: Crisp 16:9 3D-Chibi Dawn Victory Pixel Art Illustration (720 x 405!)
            var artFrame = CreateUiObject("EndingArtFrame", ccRt);
            var afRt = artFrame.GetComponent<RectTransform>();
            afRt.anchorMin = afRt.anchorMax = new Vector2(0f, 0.5f);
            afRt.pivot = new Vector2(0f, 0.5f);
            afRt.anchoredPosition = new Vector2(44f, 14f);
            afRt.sizeDelta = new Vector2(720f, 405f);
            var artRaw = artFrame.AddComponent<RawImage>();
            artRaw.texture = _endingClearArtTex;
            artRaw.color = Color.white;
            artRaw.raycastTarget = false;

            var artCap = CreateOutlinedText(ccRt, "ArtCaption", "「오늘 순찰도 대성공! 이제 집으로 돌아가자~」", 20, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.62f));
            artCap.rectTransform.anchorMin = artCap.rectTransform.anchorMax = new Vector2(0f, 0f);
            artCap.rectTransform.pivot = new Vector2(0f, 0f);
            artCap.rectTransform.anchoredPosition = new Vector2(44f, 52f);
            artCap.rectTransform.sizeDelta = new Vector2(720f, 38f);

            // Top Banner across full widescreen card
            _clearHeaderTxt = CreateOutlinedText(ccRt, "ClearHeader", "★  STAGE 01 CLEAR · SKY STITCHED  ★", 28, TextAnchor.MiddleCenter, new Color(0.38f, 0.96f, 1f));
            _clearHeaderTxt.fontStyle = FontStyle.Bold;
            _clearHeaderTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.87f);
            _clearHeaderTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            _clearHeaderTxt.rectTransform.offsetMin = _clearHeaderTxt.rectTransform.offsetMax = Vector2.zero;

            // Right Column: Rank Stamp + Stats + 2 Cyber Buttons (Retry & Title)
            _clearRankTxt = CreateOutlinedText(ccRt, "ClearRank", "RANK  SSS", 74, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.34f));
            _clearRankTxt.fontStyle = FontStyle.Bold;
            _clearRankTxt.rectTransform.anchorMin = new Vector2(0.58f, 0.66f);
            _clearRankTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.84f);
            _clearRankTxt.rectTransform.offsetMin = _clearRankTxt.rectTransform.offsetMax = Vector2.zero;

            var cDiv = CreateUiObject("ClearDiv", ccRt);
            var cdRt = cDiv.GetComponent<RectTransform>();
            cdRt.anchorMin = new Vector2(0.60f, 0.635f); cdRt.anchorMax = new Vector2(0.94f, 0.642f);
            cdRt.offsetMin = cdRt.offsetMax = Vector2.zero;
            var cdImg = cDiv.AddComponent<Image>();
            cdImg.sprite = _gradCenterFadeSpr;
            cdImg.color = new Color(1f, 0.34f, 0.80f, 0.90f);
            cdImg.raycastTarget = false;

            _clearDetailsTxt = CreateOutlinedText(ccRt, "ClearDetails", "", 22, TextAnchor.MiddleCenter, new Color(0.94f, 0.97f, 1f));
            _clearDetailsTxt.lineSpacing = 1.55f;
            _clearDetailsTxt.rectTransform.anchorMin = new Vector2(0.58f, 0.36f);
            _clearDetailsTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.61f);
            _clearDetailsTxt.rectTransform.offsetMin = _clearDetailsTxt.rectTransform.offsetMax = Vector2.zero;

            CreateOrnateRibbonButton(ccRt, "ClearRetryBtn", "▶  다시 도전", new Vector2(0.77f, 0.25f), new Vector2(340f, 74f), 23,
                new Color(1f, 0.96f, 0.82f), () =>
                {
                    if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayAnchorLatch();
                    var cb = _onRetryClicked;
                    HideResultScreen();
                    cb?.Invoke();
                });

            CreateOrnateRibbonButton(ccRt, "ClearTitleBtn", "◀  타이틀 화면으로", new Vector2(0.77f, 0.12f), new Vector2(340f, 74f), 21,
                new Color(0.72f, 0.96f, 1f), () =>
                {
                    if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayWireShoot();
                    HideResultScreen();
                    _onPauseTitleClicked?.Invoke();
                });

            clearCard.SetActive(false);

            // ------------------------------------------------------------------
            // B. DEFEAT GRIMOIRE CARD (625x905 aspect -> 580 x 840!)
            // ------------------------------------------------------------------
            var card = CreateUiObject("GrimoireCard", go.GetComponent<RectTransform>());
            _defeatGrimoireCardObj = card;
            _resultCardRt = card.GetComponent<RectTransform>();
            _resultCardRt.anchorMin = _resultCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            _resultCardRt.sizeDelta = new Vector2(580f, 840f);

            var cardImg = card.AddComponent<Image>();
            cardImg.sprite = _modalFrameSpr;
            cardImg.raycastTarget = false;

            // Subtle crescent-needle emblem watermark inside center
            if (_emblemSpr != null)
            {
                var wm = CreateUiObject("EmblemWatermark", _resultCardRt);
                var wRt = wm.GetComponent<RectTransform>();
                wRt.anchorMin = wRt.anchorMax = new Vector2(0.5f, 0.56f);
                wRt.sizeDelta = new Vector2(260f, 260f);
                var wImg = wm.AddComponent<Image>();
                wImg.sprite = _emblemSpr;
                wImg.color = new Color(1f, 0.90f, 0.72f, 0.14f);
                wImg.raycastTarget = false;
            }

            _resultHeaderTxt = CreateOutlinedText(_resultCardRt, "Header", "★ STAGE 1 COMPLETE ★", 22, TextAnchor.MiddleCenter, new Color(0.56f, 0.96f, 1f));
            _resultHeaderTxt.fontStyle = FontStyle.Bold;
            _resultHeaderTxt.rectTransform.anchorMin = new Vector2(0.14f, 0.74f);
            _resultHeaderTxt.rectTransform.anchorMax = new Vector2(0.86f, 0.81f);
            _resultHeaderTxt.rectTransform.offsetMin = _resultHeaderTxt.rectTransform.offsetMax = Vector2.zero;

            _resultRankTxt = CreateOutlinedText(_resultCardRt, "RankStamp", "RANK  SSS", 70, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.36f));
            _resultRankTxt.fontStyle = FontStyle.Bold;
            _resultRankTxt.rectTransform.anchorMin = new Vector2(0.12f, 0.58f);
            _resultRankTxt.rectTransform.anchorMax = new Vector2(0.88f, 0.73f);
            _resultRankTxt.rectTransform.offsetMin = _resultRankTxt.rectTransform.offsetMax = Vector2.zero;

            var div = CreateUiObject("Divider", _resultCardRt);
            var dRt = div.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.20f, 0.55f); dRt.anchorMax = new Vector2(0.80f, 0.555f);
            dRt.offsetMin = dRt.offsetMax = Vector2.zero;
            var dImg = div.AddComponent<Image>();
            dImg.sprite = _gradCenterFadeSpr;
            dImg.color = new Color(1f, 0.86f, 0.44f, 0.75f);
            dImg.raycastTarget = false;

            _resultDetailsTxt = CreateOutlinedText(_resultCardRt, "Details", "", 22, TextAnchor.MiddleCenter, new Color(0.92f, 0.95f, 1f));
            _resultDetailsTxt.lineSpacing = 1.45f;
            _resultDetailsTxt.rectTransform.anchorMin = new Vector2(0.15f, 0.28f);
            _resultDetailsTxt.rectTransform.anchorMax = new Vector2(0.85f, 0.53f);
            _resultDetailsTxt.rectTransform.offsetMin = _resultDetailsTxt.rectTransform.offsetMax = Vector2.zero;

            // Painted Ornate Ribbon RETRY Button!
            CreateOrnateRibbonButton(_resultCardRt, "RetryBtn", "▶  다시 도전", new Vector2(0.5f, 0.175f), new Vector2(360f, 82f), 25,
                new Color(1f, 0.96f, 0.82f), () =>
                {
                    if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayAnchorLatch();
                    var cb = _onRetryClicked;
                    HideResultScreen();
                    cb?.Invoke();
                });

            go.SetActive(false);
        }

        // ----------------------------------------------------------------------
        // FULL-BLEED PAINTED TITLE SCREEN (ui_logo_stitch_the_sky + ui_btn_ornate + ui_modal_frame)
        // ----------------------------------------------------------------------
        private void BuildPaintedTitleScreen(RectTransform parent)
        {
            var go = CreateUiObject("PaintedTitleScreen", parent);
            StretchFull(go);
            _titleGroup = go.AddComponent<CanvasGroup>();

            // Left-weighted dark-indigo atmospheric scrim so live Tokyo alley & Hero glow on the right!
            var scrimL = CreateUiObject("LeftScrim", go.GetComponent<RectTransform>());
            var slRt = scrimL.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0f, 0f); slRt.anchorMax = new Vector2(0.64f, 1f);
            slRt.offsetMin = slRt.offsetMax = Vector2.zero;
            var slImg = scrimL.AddComponent<Image>();
            slImg.sprite = _gradRightFadeSpr;
            slImg.color = new Color(0.03f, 0.02f, 0.09f, 0.88f);
            slImg.raycastTarget = false;

            // Ambient cyber-neon pink/cyan glow behind the Magical Cyberpunk Title Logo
            var glowGo = CreateUiObject("LogoHalo", go.GetComponent<RectTransform>());
            var gRt = glowGo.GetComponent<RectTransform>();
            gRt.anchorMin = gRt.anchorMax = new Vector2(0f, 0.5f);
            gRt.pivot = new Vector2(0f, 0.5f);
            gRt.anchoredPosition = new Vector2(24f, 198f);
            gRt.sizeDelta = new Vector2(920f, 520f);
            _titleLogoGlowImg = glowGo.AddComponent<Image>();
            _titleLogoGlowImg.sprite = _radialGlowSpr;
            _titleLogoGlowImg.color = new Color(1.0f, 0.20f, 0.68f, 0.34f);
            _titleLogoGlowImg.raycastTarget = false;

            // Bespoke Magical Girl x Neon Cyberpunk "STITCH THE SKY" Pixel Title Logo (342x175 -> 740x380!)
            var logoGo = CreateUiObject("TitleLogoArt", go.GetComponent<RectTransform>());
            _titleLogoRt = logoGo.GetComponent<RectTransform>();
            _titleLogoRt.anchorMin = _titleLogoRt.anchorMax = new Vector2(0f, 0.5f);
            _titleLogoRt.pivot = new Vector2(0f, 0.5f);
            _titleLogoRt.anchoredPosition = new Vector2(90f, 198f);
            _titleLogoRt.sizeDelta = new Vector2(740f, 380f);
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = _logoSpr;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;

            // Neon Cyan-Pink Cyber Divider Line beneath Logo
            var cyberDiv = CreateUiObject("TitleCyberLine", go.GetComponent<RectTransform>());
            var cdRt = cyberDiv.GetComponent<RectTransform>();
            cdRt.anchorMin = cdRt.anchorMax = new Vector2(0f, 0.5f);
            cdRt.pivot = new Vector2(0f, 0.5f);
            cdRt.anchoredPosition = new Vector2(160f, 14f);
            cdRt.sizeDelta = new Vector2(600f, 4f);
            var cdImg = cyberDiv.AddComponent<Image>();
            cdImg.sprite = _gradCenterFadeSpr;
            cdImg.color = new Color(0.18f, 0.96f, 1.0f, 0.92f);
            cdImg.raycastTarget = false;

            // Cyber-Magical Korean Tagline cleanly centered beneath Logo
            var tagTxt = CreateOutlinedText(go.GetComponent<RectTransform>(), "Subtitle", "◆  네온 밤하늘을 꿰매는 마법소녀 · CYBER-MAGIC STAGE 1  ◆", 21, TextAnchor.MiddleCenter, new Color(0.46f, 0.98f, 1.0f));
            tagTxt.fontStyle = FontStyle.Bold;
            tagTxt.rectTransform.anchorMin = tagTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            tagTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
            tagTxt.rectTransform.anchoredPosition = new Vector2(90f, -14f);
            tagTxt.rectTransform.sizeDelta = new Vector2(740f, 38f);

            // Cyber-Magical Neon Hex Buttons (ui_btn_ornate.png!)
            CreateOrnateRibbonButton(go.GetComponent<RectTransform>(), "StartGameBtn", "▶   게임 시작", new Vector2(0f, 0.5f), new Vector2(460f, 98f), 28,
                new Color(1f, 0.96f, 0.86f), TriggerStartGame, anchoredOffset: new Vector2(230f, -104f), pivot: new Vector2(0f, 0.5f));

            var ctrlBtn = CreateOrnateRibbonButton(go.GetComponent<RectTransform>(), "ControlsBtn", "◆  조작 가이드", new Vector2(0f, 0.5f), new Vector2(390f, 84f), 22,
                new Color(0.46f, 0.98f, 1f), ToggleTitleControls, anchoredOffset: new Vector2(265f, -210f), pivot: new Vector2(0f, 0.5f));
            _controlsBtnTxt = ctrlBtn.GetComponentInChildren<Text>();

            // Bottom electric cyber prompt
            _titlePromptTxt = CreateOutlinedText(go.GetComponent<RectTransform>(), "PressPrompt", "★  PRESS  [ENTER]  OR  [SPACE]  TO START  ★", 19, TextAnchor.MiddleCenter, new Color(1.0f, 0.62f, 0.90f, 0.95f));
            _titlePromptTxt.rectTransform.anchorMin = _titlePromptTxt.rectTransform.anchorMax = new Vector2(0f, 0f);
            _titlePromptTxt.rectTransform.pivot = new Vector2(0f, 0f);
            _titlePromptTxt.rectTransform.anchoredPosition = new Vector2(90f, 40f);
            _titlePromptTxt.rectTransform.sizeDelta = new Vector2(740f, 36f);

            // Right-side Painted Grimoire Controls Card (hidden until clicked!)
            BuildTitleControlsGrimoire(go.GetComponent<RectTransform>());
            go.SetActive(false);
        }

        private void BuildTitleControlsGrimoire(RectTransform parent)
        {
            var card = CreateUiObject("ControlsGrimoireCard", parent);
            var rt = card.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-72f, 0f);
            rt.sizeDelta = new Vector2(560f, 810f);
            _controlsCardGroup = card.AddComponent<CanvasGroup>();

            var img = card.AddComponent<Image>();
            img.sprite = _modalFrameSpr;
            img.raycastTarget = false;

            var title = CreateOutlinedText(rt, "Title", "★  CYBER-MAGIC 가이드  ★", 25, TextAnchor.MiddleCenter, new Color(0.45f, 0.98f, 1.0f));
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.anchorMin = new Vector2(0.12f, 0.77f);
            title.rectTransform.anchorMax = new Vector2(0.88f, 0.85f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            string body =
                "<b><color=#7CEBFF>A / D · SPACE (×2)</color></b>\n이동 · 점프 · <color=#FFE94D>더블점프</color> · 스윙 도약\n\n" +
                "<b><color=#FF8AD6>W / S  (+ C 대시)</color></b>\n2.5D 3레인 앞·뒤 회피 & 등 뒤 우회!\n\n" +
                "<b><color=#FFD966>마우스 조준 + Q</color></b>\n마법 실 발사 (홀드=스윙 / 탭=짚)\n\n" +
                "<b><color=#FF8AD6>J / 좌클릭</color></b>  ·  3타 공중 베기 · 패링\n" +
                "<b><color=#FF8AD6>U / 우클릭</color></b>  ·  경량 포획→투척 · 중량 리코셰\n" +
                "<b><color=#7CEBFF>C</color></b>  ·  에어/레인 대시 & 저스트 회피\n" +
                "<b><color=#FFD966>R</color></b> 필살기 · <b><color=#FFD966>T</color></b> 변신 · <b><color=#FFD966>ESC</color></b> 일시정지";

            var guide = CreateOutlinedText(rt, "GuideBody", body, 20, TextAnchor.UpperCenter, new Color(0.93f, 0.96f, 1f));
            guide.supportRichText = true;
            guide.lineSpacing = 1.25f;
            guide.rectTransform.anchorMin = new Vector2(0.14f, 0.14f);
            guide.rectTransform.anchorMax = new Vector2(0.86f, 0.71f);
            guide.rectTransform.offsetMin = guide.rectTransform.offsetMax = Vector2.zero;

            card.SetActive(false);
        }

        private void ToggleTitleControls()
        {
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayWireShoot();
            _showControlsOnTitle = !_showControlsOnTitle;
            if (_controlsCardGroup != null)
            {
                _controlsCardGroup.gameObject.SetActive(_showControlsOnTitle);
                _controlsCardGroup.alpha = 0f;
            }
            if (_controlsBtnTxt != null) _controlsBtnTxt.text = _showControlsOnTitle ? "×  가이드 닫기" : "◆  조작 가이드";
        }

        // ======================================================================
        // REUSABLE uGUI ELEMENT FACTORIES (ZERO BOILERPLATE!)
        // ======================================================================

        private Button CreateOrnateRibbonButton(RectTransform parent, string name, string label,
            Vector2 anchor, Vector2 size, int fontSize, Color textCol, Action onClick,
            Vector2? anchoredOffset = null, Vector2? pivot = null)
        {
            var go = CreateUiObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredOffset ?? Vector2.zero;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = _btnPlaqueSpr;
            img.color = Color.white;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = new Color(0.94f, 0.94f, 1f, 1f);
            colors.highlightedColor = new Color(1.12f, 1.06f, 0.96f, 1f);
            colors.pressedColor = new Color(0.80f, 0.76f, 0.90f, 1f);
            colors.fadeDuration = 0.10f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick?.Invoke());

            go.AddComponent<OrnateButtonHoverFx>();

            var txt = CreateOutlinedText(rt, "Label", label, fontSize, TextAnchor.MiddleCenter, textCol);
            txt.fontStyle = FontStyle.Bold;
            txt.raycastTarget = false;
            StretchFull(txt.gameObject);

            return btn;
        }

        private Image CreateFilledBar(RectTransform parent, string name, Color col)
        {
            var go = CreateUiObject(name, parent);
            StretchFull(go);
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSpr;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private void AddBarGloss(RectTransform parent)
        {
            var go = CreateUiObject("TopSpecular", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.58f); rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSpr;
            img.color = new Color(1f, 1f, 1f, 0.28f);
            img.raycastTarget = false;
        }

        private Image AddBandLine(RectTransform parent, float anchorY, float height, Color col)
        {
            var go = CreateUiObject("BandLine", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, anchorY); rt.anchorMax = new Vector2(1f, anchorY);
            rt.pivot = new Vector2(0.5f, anchorY);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSpr;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private Text CreateOutlinedText(RectTransform parent, string name, string content, int size, TextAnchor align, Color color)
        {
            var go = CreateUiObject(name, parent);
            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.02f, 0.10f, 0.92f);
            outline.effectDistance = new Vector2(1.8f, -1.8f);

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            shadow.effectDistance = new Vector2(2.5f, -2.5f);
            return txt;
        }

        private static GameObject CreateUiObject(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("UI_EventSystem");
                es = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        // ======================================================================
        // WORLD-SPACE HERO MICRO-HP BAR
        // ======================================================================

        private void UpdateHeroWorldHpBar(float hp01)
        {
            if (!showHeroWorldHpBar || _player == null || _titleVisible || _player.CurrentHp <= 0 || _defeatDimAlpha > 0.01f)
            {
                if (_worldBarRoot != null) _worldBarRoot.SetActive(false);
                return;
            }
            if (_worldBarRoot == null) CreateHeroWorldHpBar();
            _worldBarRoot.SetActive(true);

            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            _worldBarRoot.transform.position = _player.transform.position + new Vector3(0f, 1.24f, -0.12f);
            _worldBarRoot.transform.rotation = Quaternion.Euler(0f, camYaw, 0f);

            float alpha = (hp01 <= 0.45f || _worldBarHighlightTimer > 0f) ? 0.95f : 0.68f;
            const float barW = 0.78f;
            const float barH = 0.072f;

            _worldBarBg.transform.localScale = new Vector3(barW + 0.06f, barH + 0.05f, 1f);
            _worldBarBg.color = new Color(0.05f, 0.04f, 0.12f, alpha * 0.90f);

            float drainW = Mathf.Max(0.001f, barW * _heroHpDrain);
            _worldBarDrain.transform.localPosition = new Vector3(-barW * 0.5f + drainW * 0.5f, 0f, -0.005f);
            _worldBarDrain.transform.localScale = new Vector3(drainW, barH, 1f);
            _worldBarDrain.color = new Color(1.0f, 0.92f, 0.60f, alpha);

            float fillW = Mathf.Max(0.001f, barW * hp01);
            _worldBarFill.enabled = hp01 > 0.001f;
            _worldBarFill.transform.localPosition = new Vector3(-barW * 0.5f + fillW * 0.5f, 0f, -0.010f);
            _worldBarFill.transform.localScale = new Vector3(fillW, barH, 1f);
            _worldBarFill.color = hp01 > 0.5f
                ? new Color(1.0f, 0.32f, 0.62f, alpha)
                : (hp01 > 0.25f ? new Color(1.0f, 0.68f, 0.22f, alpha) : new Color(1.0f, 0.16f, 0.24f, alpha));
        }

        private void CreateHeroWorldHpBar()
        {
            _worldBarRoot = new GameObject("HeroWorldMicroHpBar");
            _worldBarBg = CreateWorldBarPiece("BG", _whiteSpr, 30);
            _worldBarDrain = CreateWorldBarPiece("Drain", _whiteSpr, 31);
            _worldBarFill = CreateWorldBarPiece("Fill", _whiteSpr, 32);
        }

        private SpriteRenderer CreateWorldBarPiece(string label, Sprite sp, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(_worldBarRoot.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }

        // ======================================================================
        // ASSET LOADER & PROCEDURAL HELPER SPRITES
        // ======================================================================

        private void LoadAssetsAndBuildSprites()
        {
            // Load bundled Galmuri11-Bold Korean Pixel Font (100% crisp Point-filtered pixel typography!)
            _uiFont = Resources.Load<Font>("UI/GameFontKR");
            if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (_uiFont != null && _uiFont.material != null && _uiFont.material.mainTexture != null)
            {
                _uiFont.material.mainTexture.filterMode = FilterMode.Point;
            }

            _logoSpr = LoadSpriteFromResource("UI/ui_logo_stitch_the_sky", pointFilter: true);
            _emblemSpr = LoadSpriteFromResource("UI/ui_title_emblem", pointFilter: true);
            _heroFrameSpr = LoadSpriteFromResource("UI/ui_hud_hero_frame", pointFilter: true);
            _bossFrameSpr = LoadSpriteFromResource("UI/ui_hud_boss_frame", pointFilter: true);
            _btnPlaqueSpr = LoadSpriteFromResource("UI/ui_btn_ornate", pointFilter: true);
            _modalFrameSpr = LoadSpriteFromResource("UI/ui_modal_frame", pointFilter: true);
            _vnPanelSpr = LoadSpriteFromResource("UI/ui_vn_slanted_panel", pointFilter: false);
            _vnNameplateSpr = LoadSpriteFromResource("UI/ui_vn_nameplate_gold", pointFilter: false);
            _vnNextBadgeSpr = LoadSpriteFromResource("UI/ui_vn_next_badge", pointFilter: false);
            _endingClearArtTex = Resources.Load<Texture2D>("UI/ui_ending_clear_art");
            if (_endingClearArtTex != null) _endingClearArtTex.filterMode = FilterMode.Point;
            _ultimateCutInTex = Resources.Load<Texture2D>("UI/ui_ultimate_cutin");
            if (_ultimateCutInTex != null) _ultimateCutInTex.filterMode = FilterMode.Point;
            _transformCutInTex = Resources.Load<Texture2D>("UI/ui_transform_cutin");
            if (_transformCutInTex != null) _transformCutInTex.filterMode = FilterMode.Point;

            var wTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            wTex.SetPixel(0, 0, Color.white);
            wTex.Apply();
            _whiteSpr = Sprite.Create(wTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            // 100% Crisp Pixel-Art Procedural Sprites (Pixel Circle + 4x4 Bayer Dither Fades + Cyber Hazard Rails + Scanlines!)
            _circleSpr = BuildCircleSprite(48);
            _gradRightFadeSpr = BuildBayerDitherGradientSprite(64, 16, u => Mathf.Pow(1f - u, 1.35f));
            _gradLeftFadeSpr = BuildBayerDitherGradientSprite(64, 16, u => Mathf.Pow(u, 1.35f));
            _gradCenterFadeSpr = BuildBayerDitherGradientSprite(64, 16, u => Mathf.Sin(u * Mathf.PI));
            _radialGlowSpr = BuildBayerRadialGlowSprite(48);
            _hazardChevronSpr = BuildCyberHazardStripeSprite(16);
            _scanlineSpr = BuildPixelScanlineSprite();

            _heartFullSpr = BuildHeartSprite(true);
            _heartEmptySpr = BuildHeartSprite(false);
        }

        private static Sprite BuildCyberHazardStripeSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            Color dark = new Color(0.05f, 0.03f, 0.14f, 0.96f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool stripe = ((x + y) % size) < (size / 2);
                    tex.SetPixel(x, y, stripe ? Color.white : dark);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite BuildPixelScanlineSprite()
        {
            var tex = new Texture2D(2, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            for (int y = 0; y < 4; y++)
            {
                Color c = (y % 2 == 0) ? Color.white : Color.clear;
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite LoadSpriteFromResource(string path, bool pointFilter = true)
        {
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            if (pointFilter) tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float a = (dx * dx + dy * dy <= 0.96f) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static readonly float[,] Bayer4x4 =
        {
            {  0f/16f,  8f/16f,  2f/16f, 10f/16f },
            { 12f/16f,  4f/16f, 14f/16f,  6f/16f },
            {  3f/16f, 11f/16f,  1f/16f,  9f/16f },
            { 15f/16f,  7f/16f, 13f/16f,  5f/16f }
        };

        private static Sprite BuildBayerDitherGradientSprite(int w, int h, Func<float, float> alphaFn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float level = Mathf.Clamp01(alphaFn(x / (float)(w - 1)));
                    // Crisp 4x4 Bayer ordered pixel dither mixed with subtle stepped opacity!
                    float stepped = Mathf.Floor(level * 4f) / 4f;
                    float bayer = (level > Bayer4x4[y & 3, x & 3]) ? 1f : 0f;
                    float a = Mathf.Lerp(stepped, bayer, 0.48f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildBayerRadialGlowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float v = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 1.9f);
                    float a = (v > Bayer4x4[y & 3, x & 3]) ? Mathf.Clamp01(v * 1.15f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildHeartSprite(bool filled)
        {
            string[] rows = filled
                ? new[]
                {
                    "................",
                    "..OOOO....OOOO..",
                    ".OGGGGO..OGGGGO.",
                    "OGWWPPGOOGPPPGO.",
                    "OGWPPPPPGGPPPPGO",
                    "OGPPPPPPPPPPPPGO",
                    "OGPPPPPPPPPPPPGO",
                    ".OGPPPPPPPPPPGO.",
                    "..OGPPPPPPPPGO..",
                    "...OGPPPPPPGO...",
                    "....OGPPPPGO....",
                    ".....OGPPGO.....",
                    "......OGGO......",
                    ".......OO.......",
                    "................",
                    "................"
                }
                : new[]
                {
                    "................",
                    "..OOOO....OOOO..",
                    ".ODDDDO..ODDDDO.",
                    "OD....DOOD....DO",
                    "OD.....DD.....DO",
                    "OD............DO",
                    "OD............DO",
                    ".OD..........DO.",
                    "..OD........DO..",
                    "...OD......DO...",
                    "....OD....DO....",
                    ".....OD..DO.....",
                    "......ODDO......",
                    ".......OO.......",
                    "................",
                    "................"
                };
            const int s = 16;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                string row = rows[s - 1 - y];
                for (int x = 0; x < s; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    Color col = c switch
                    {
                        'O' => new Color(0.10f, 0.04f, 0.16f, 1f),
                        'G' => new Color(1.00f, 0.86f, 0.42f, 1f),
                        'P' => new Color(1.00f, 0.28f, 0.58f, 1f),
                        'W' => new Color(1.00f, 0.94f, 0.98f, 1f),
                        'D' => new Color(0.54f, 0.44f, 0.70f, 0.90f),
                        _ => Color.clear
                    };
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    /// <summary>
    /// Smooth hover scale & click bounce feedback for Painted Ornate Ribbon Buttons!
    /// </summary>
    public class OrnateButtonHoverFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 _targetScale = Vector3.one;

        public void OnPointerEnter(PointerEventData eventData) => _targetScale = Vector3.one * 1.06f;
        public void OnPointerExit(PointerEventData eventData) => _targetScale = Vector3.one;
        public void OnPointerDown(PointerEventData eventData) => _targetScale = Vector3.one * 0.96f;
        public void OnPointerUp(PointerEventData eventData) => _targetScale = Vector3.one * 1.06f;

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Mathf.Min(Time.unscaledDeltaTime * 14f, 1f));
        }
    }
}

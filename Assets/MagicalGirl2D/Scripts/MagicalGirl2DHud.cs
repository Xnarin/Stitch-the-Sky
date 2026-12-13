using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicalGirl2D
{
    /// <summary>
    /// v4.0 Studio-Grade Game UX/UI & Illustrated Cut-In System for "Stitch the Sky"!
    /// - Uniform 1280x720 responsive virtual scaling (bold, crisp proportions at 720p, 1080p, 1440p, WebGL!).
    /// - Smooth translucent obsidian-glass gradients, glowing hairline accents & radial ambient halos (ZERO flat boxy IMGUI!).
    /// - Full-Bleed Atmospheric Title Screen showcasing bespoke Emblem Crest (ui_title_emblem) + glowing Tokyo alley behind!
    /// - Full-Width Illustrated Anime Ultimate Cut-In Splash (ui_ultimate_cutin) with kinetic light-sweep & speedlines!
    /// - Modern SANABI x Persona-inspired Top-Left Hero Cluster, Floating Style Rank Stamp, Sleek Top Objective Ribbon,
    ///   Grand Boss Empress Bar, Victory/Defeat Cinemas, and Glass Result Modal!
    /// </summary>
    public class MagicalGirl2DHud : MonoBehaviour
    {
        public static MagicalGirl2DHud Instance { get; private set; }

        [Header("HUD Visibility (Inspector Tunable)")]
        public bool showHud = true;
        public bool showHeroWorldHpBar = true;

        private MagicalGirl2DController _player;

        // Bespoke studio artworks loaded from Resources
        private Texture2D _titleEmblemTex;
        private Texture2D _ultimateCutInTex;
        private Texture2D _mandalaGlowTex;

        // Smooth procedural gradient & glow UI textures + crisp pixel icons
        private Texture2D _whiteTex;
        private Texture2D _gradRightFadeTex;   // Opaque left -> transparent right
        private Texture2D _gradCenterFadeTex;  // Transparent edges -> dark center -> transparent edges
        private Texture2D _gradLeftFadeTex;    // Transparent left -> opaque right
        private Texture2D _gradVertGlassTex;   // Top highlight -> deep obsidian glass
        private Texture2D _radialGlowTex;      // Soft radial bloom halo
        private Texture2D _barShimmerTex;      // Diagonal glossy bar highlight
        private Texture2D _heartFullTex;
        private Texture2D _heartEmptyTex;
        private Texture2D _starIconTex;
        private Texture2D _wingIconTex;
        private Texture2D _crownIconTex;

        // Smooth delayed-drain & bounce state
        private float _heroHpDrain = 1f;
        private float _heroSilkSmooth;
        private float _rankBounceTimer;
        private int _lastComboHits;

        // World-space Hero Micro-HP Bar
        private GameObject _worldBarRoot;
        private SpriteRenderer _worldBarBg;
        private SpriteRenderer _worldBarDrain;
        private SpriteRenderer _worldBarFill;
        private float _worldBarHighlightTimer;
        private int _lastPlayerHp = -1;

        // Title Screen State
        private bool _titleVisible;
        private bool _showControlsOnTitle;
        private float _titleFade;
        private System.Action _onStartGameClicked;

        // Stage Objective / Nav Arrow / Boss / Cut-In / Ultimate Splash / Victory / Defeat / Result State
        private string _objectiveTitle = "";
        private string _objectiveSub = "";
        private Color _objectiveAccent = new Color(0.42f, 0.94f, 1.0f, 1f);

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
        private float _whiteImpactFlashAlpha;

        // Illustrated Anime Ultimate Splash state
        private float _ultSplashTimer;
        private float _ultSplashDuration = 1.15f;
        private string _ultSplashTitle = "";
        private string _ultSplashSub = "";

        private bool _victoryBannerVisible;
        private string _victoryTitle = "";
        private string _victorySub = "";

        private float _defeatDimAlpha;
        private bool _defeatBannerVisible;
        private string _defeatTitle = "";
        private string _defeatSub = "";

        private float _cutInTimer;
        private float _cutInDuration = 0.85f;
        private string _cutInTitle = "";
        private string _cutInSub = "";
        private Color _cutInAccent = new Color(1f, 0.52f, 0.90f, 1f);
        private Texture2D _cutInPortrait;

        private bool _resultVisible;
        private bool _resultCleared;
        private string _resultRank = "S";
        private string _resultDetails = "";
        private System.Action _onRetryClicked;

        private GUIStyle _labelStyle;
        private GUIStyle _boldStyle;
        private GUIStyle _centerStyle;
        private GUIStyle _rightStyle;
        private GUIStyle _logoStyle;
        private GUIStyle _rankStyle;

        public bool IsTitleScreenOpen => _titleVisible;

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
            LoadBespokeArt();
            BuildUiTextures();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_worldBarRoot != null) Destroy(_worldBarRoot);
        }

        private void LoadBespokeArt()
        {
            _titleEmblemTex = Resources.Load<Texture2D>("UI/ui_title_emblem");
            _ultimateCutInTex = Resources.Load<Texture2D>("UI/ui_ultimate_cutin");
            _mandalaGlowTex = Resources.Load<Texture2D>("VFX/vfx_ultimate_mandala_hd");
        }

        // ======================================================================
        // PUBLIC API
        // ======================================================================

        public void ShowTitleScreen(System.Action onStart)
        {
            _titleVisible = true;
            _showControlsOnTitle = false;
            _titleFade = 0f;
            _onStartGameClicked = onStart;
        }

        public void HideTitleScreen()
        {
            _titleVisible = false;
            _onStartGameClicked = null;
        }

        public void SetUltimateOverlay(float dimAlpha, float whiteFlashAlpha = 0f)
        {
            _ultimateDimAlpha = Mathf.Clamp01(dimAlpha);
            if (whiteFlashAlpha > 0f) _whiteImpactFlashAlpha = Mathf.Max(_whiteImpactFlashAlpha, whiteFlashAlpha);
        }

        public void TriggerUltimateSplash(string title, string sub, float duration = 1.15f)
        {
            if (_ultimateCutInTex == null) _ultimateCutInTex = Resources.Load<Texture2D>("UI/ui_ultimate_cutin");
            _ultSplashTitle = title;
            _ultSplashSub = sub;
            _ultSplashDuration = Mathf.Max(0.45f, duration);
            _ultSplashTimer = _ultSplashDuration;
        }

        public void SetVictoryBanner(bool visible, string title = "", string sub = "")
        {
            _victoryBannerVisible = visible;
            _victoryTitle = title;
            _victorySub = sub;
        }

        public void SetDefeatOverlay(float dimAlpha, bool showBanner, string title = "", string sub = "")
        {
            _defeatDimAlpha = Mathf.Clamp01(dimAlpha);
            _defeatBannerVisible = showBanner;
            if (!string.IsNullOrEmpty(title)) _defeatTitle = title;
            if (!string.IsNullOrEmpty(sub)) _defeatSub = sub;
        }

        public void SetObjective(string title, string sub = "", Color? accent = null)
        {
            _objectiveTitle = title ?? "";
            _objectiveSub = sub ?? "";
            _objectiveAccent = accent ?? new Color(0.42f, 0.94f, 1.0f, 1f);
        }

        public void SetNavigationArrow(int dirSign, string label, Color? accent = null)
        {
            _navArrowDir = dirSign;
            _navArrowLabel = label ?? "";
            _navArrowColor = accent ?? new Color(1f, 0.86f, 0.28f, 1f);
        }

        public void SetBossBar(bool active, string bossName, float hp01, bool shielded, bool staggered)
        {
            _bossActive = active;
            if (!string.IsNullOrEmpty(bossName)) _bossName = bossName;
            _bossHp01 = Mathf.Clamp01(hp01);
            _bossShielded = shielded;
            _bossStaggered = staggered;
            if (!active) _bossHpDrain01 = 1f;
        }

        public void TriggerCutIn(string title, string sub, Texture2D portrait, Color accent, float duration = 0.85f)
        {
            _cutInTitle = title;
            _cutInSub = sub;
            _cutInPortrait = portrait;
            _cutInAccent = accent;
            _cutInDuration = Mathf.Max(0.35f, duration);
            _cutInTimer = _cutInDuration;
        }

        public void ShowResultScreen(bool cleared, string rank, string details, System.Action onRetry)
        {
            _resultVisible = true;
            _resultCleared = cleared;
            _resultRank = rank;
            _resultDetails = details;
            _onRetryClicked = onRetry;
        }

        public void HideResultScreen()
        {
            _resultVisible = false;
            _onRetryClicked = null;
        }

        // ======================================================================
        // UPDATE: SMOOTH ANIMATIONS & HERO WORLD MICRO-HP BAR
        // ======================================================================

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_titleVisible)
            {
                _titleFade = Mathf.MoveTowards(_titleFade, 1f, dt * 2.4f);
                if (Keyboard.current != null &&
                    (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                {
                    var cb = _onStartGameClicked;
                    HideTitleScreen();
                    cb?.Invoke();
                }
            }

            if (_whiteImpactFlashAlpha > 0f)
                _whiteImpactFlashAlpha = Mathf.MoveTowards(_whiteImpactFlashAlpha, 0f, dt * 3.6f);

            if (_ultSplashTimer > 0f) _ultSplashTimer -= dt;
            if (_cutInTimer > 0f) _cutInTimer -= dt;

            float hp01 = Mathf.Clamp01(_player.CurrentHp / (float)Mathf.Max(1, _player.MaxHp));
            if (_lastPlayerHp >= 0 && _player.CurrentHp < _lastPlayerHp)
                _worldBarHighlightTimer = 2.6f;
            _lastPlayerHp = _player.CurrentHp;
            if (_worldBarHighlightTimer > 0f) _worldBarHighlightTimer -= dt;

            if (_heroHpDrain > hp01) _heroHpDrain = Mathf.MoveTowards(_heroHpDrain, hp01, dt * 0.55f);
            else _heroHpDrain = hp01;

            _heroSilkSmooth = Mathf.MoveTowards(_heroSilkSmooth, _player.SilkGauge01, dt * 2.4f);

            if (_bossActive)
            {
                if (_bossHpDrain01 > _bossHp01) _bossHpDrain01 = Mathf.MoveTowards(_bossHpDrain01, _bossHp01, dt * 0.36f);
                else _bossHpDrain01 = _bossHp01;
            }

            if (_player.TotalChainHits != _lastComboHits)
            {
                if (_player.TotalChainHits > _lastComboHits) _rankBounceTimer = 0.26f;
                _lastComboHits = _player.TotalChainHits;
            }
            if (_rankBounceTimer > 0f) _rankBounceTimer -= dt;

            UpdateHeroWorldHpBar(hp01);
        }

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

            float alpha = (hp01 <= 0.45f || _worldBarHighlightTimer > 0f) ? 0.96f : 0.72f;
            const float barW = 0.80f;
            const float barH = 0.075f;

            _worldBarBg.transform.localScale = new Vector3(barW + 0.06f, barH + 0.05f, 1f);
            _worldBarBg.color = new Color(0.05f, 0.04f, 0.12f, alpha * 0.92f);

            float drainW = Mathf.Max(0.001f, barW * _heroHpDrain);
            _worldBarDrain.transform.localPosition = new Vector3(-barW * 0.5f + drainW * 0.5f, 0f, -0.005f);
            _worldBarDrain.transform.localScale = new Vector3(drainW, barH, 1f);
            _worldBarDrain.color = new Color(1.0f, 0.92f, 0.60f, alpha);

            float fillW = Mathf.Max(0.001f, barW * hp01);
            _worldBarFill.enabled = hp01 > 0.001f;
            _worldBarFill.transform.localPosition = new Vector3(-barW * 0.5f + fillW * 0.5f, 0f, -0.010f);
            _worldBarFill.transform.localScale = new Vector3(fillW, barH, 1f);
            _worldBarFill.color = hp01 > 0.5f
                ? new Color(1.0f, 0.34f, 0.66f, alpha)
                : (hp01 > 0.25f ? new Color(1.0f, 0.68f, 0.22f, alpha) : new Color(1.0f, 0.16f, 0.26f, alpha));
        }

        private void CreateHeroWorldHpBar()
        {
            _worldBarRoot = new GameObject("HeroWorldMicroHpBar");
            var sp = Sprite.Create(_whiteTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            _worldBarBg = CreateWorldBarPiece("BG", sp, 30);
            _worldBarDrain = CreateWorldBarPiece("Drain", sp, 31);
            _worldBarFill = CreateWorldBarPiece("Fill", sp, 32);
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
        // RESPONSIVE 1280x720 STUDIO UX/UI RENDERING
        // ======================================================================

        private void OnGUI()
        {
            if (_player == null) return;
            EnsureStyles();

            // Uniform virtual resolution scaling so HUD looks bold & console-grade on EVERY screen resolution!
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.55f, 2.5f);
            float vw = Screen.width / scale;
            float vh = Screen.height / scale;

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            // 0. Full-Screen Cinematic Backdrops (Ultimate Cosmos / Defeat Dim / White Impact Flash)
            if (_ultimateDimAlpha > 0.01f) DrawUltimateBackdrop(vw, vh);
            if (_defeatDimAlpha > 0.01f) DrawDefeatBackdrop(vw, vh);
            if (_whiteImpactFlashAlpha > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 0.97f, 0.90f, _whiteImpactFlashAlpha);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), _whiteTex);
                GUI.color = prev;
            }

            // 1. Full-Bleed Atmospheric Title Screen
            if (_titleVisible)
            {
                DrawFullBleedTitleScreen(vw, vh);
                GUI.matrix = prevMatrix;
                return;
            }

            // 2. Full-Width Illustrated Anime Ultimate Splash (R Skill!)
            if (_ultSplashTimer > 0f) DrawUltimateAnimeSplash(vw, vh);

            // 3. Standard Sleek Cut-In Ribbon (Transform / Boss Warning)
            if (_cutInTimer > 0f && _ultSplashTimer <= 0f) DrawSleekCutInRibbon(vw, vh);

            // 4. Victory & Defeat Dramatic Banners
            if (_victoryBannerVisible) DrawDramaticBanner(vw, vh, _victoryTitle, _victorySub, new Color(1.0f, 0.86f, 0.30f), new Color(0.45f, 0.96f, 1.0f), _starIconTex);
            if (_defeatBannerVisible) DrawDramaticBanner(vw, vh, _defeatTitle, _defeatSub, new Color(1.0f, 0.24f, 0.44f), new Color(0.86f, 0.66f, 1.0f), _heartEmptyTex);

            if (showHud)
            {
                // 5. Modern Minimalist Gameplay HUD (zero boxy clutter!)
                DrawHeroHudCluster(vw, vh);
                DrawStyleRankCluster(vw, vh);
                if (!string.IsNullOrEmpty(_objectiveTitle)) DrawObjectiveRibbon(vw, vh);
                if (_navArrowDir != 0 && !string.IsNullOrEmpty(_navArrowLabel)) DrawNavEdgeCue(vw, vh);
                if (_bossActive) DrawGrandBossBar(vw, vh);
                if (!string.IsNullOrEmpty(_player.StatusMessage)) DrawFloatingToast(vw, vh, _player.StatusMessage);
                if (_resultVisible) DrawGlassResultModal(vw, vh);
            }

            GUI.matrix = prevMatrix;
        }

        // ======================================================================
        // 1. FULL-BLEED ATMOSPHERIC TITLE SCREEN (LIVE TOKYO SKYLINE SHOWCASE!)
        // ======================================================================

        private void DrawFullBleedTitleScreen(float vw, float vh)
        {
            float t = Time.unscaledTime;
            float fade = Mathf.SmoothStep(0f, 1f, _titleFade);
            Color prev = GUI.color;

            // Left-weighted smooth gradient scrim so the Magical Girl & glowing Tokyo street shine clearly on the right!
            GUI.color = new Color(0.03f, 0.03f, 0.10f, 0.86f * fade);
            GUI.DrawTexture(new Rect(0, 0, vw * 0.62f, vh), _gradRightFadeTex);
            GUI.color = new Color(0.03f, 0.02f, 0.09f, 0.34f * fade);
            GUI.DrawTexture(new Rect(0, 0, vw, vh), _whiteTex);

            // Soft radial celestial glow behind the Title Emblem on the left
            float leftX = 76f;
            float centerY = vh * 0.47f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.6f);

            GUI.color = new Color(1.0f, 0.58f, 0.90f, (0.20f + 0.08f * pulse) * fade);
            GUI.DrawTexture(new Rect(leftX + 35f, centerY - 270f, 290f, 290f), _radialGlowTex);

            // Floating Bespoke Emblem Crest (Crescent Moon + Silver Needle + Cyan/Pink Ribbons!)
            if (_titleEmblemTex != null)
            {
                float bob = Mathf.Sin(t * 2.2f) * 5f;
                GUI.color = new Color(1f, 1f, 1f, fade);
                GUI.DrawTexture(new Rect(leftX + 106f, centerY - 224f + bob, 152f, 152f), _titleEmblemTex, ScaleMode.ScaleToFit, true);
            }

            // Stage Tag Pill
            Rect pillR = new Rect(leftX + 2f, centerY - 64f, 240f, 26f);
            DrawAccentPill(pillR, "STAGE 1  ·  NIGHT SKYLINE", new Color(0.42f, 0.94f, 1.0f, fade));

            // Bold Stylized Display Title with Layered Starlight Glow
            _logoStyle.fontSize = 54;
            _logoStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(leftX, centerY - 34f, 560f, 66f), "STITCH THE SKY", _logoStyle,
                new Color(1.0f, 0.94f, 0.68f, fade), new Color(0.55f, 0.14f, 0.46f, 0.85f * fade), 3f);

            // Thin glowing luminous silk divider line
            GUI.color = new Color(0.45f, 0.94f, 1.0f, 0.85f * fade);
            GUI.DrawTexture(new Rect(leftX + 2f, centerY + 34f, 360f, 2f), _gradRightFadeTex);
            GUI.color = new Color(1.0f, 0.52f, 0.88f, 0.70f * fade);
            GUI.DrawTexture(new Rect(leftX + 2f, centerY + 38f, 240f, 1.5f), _gradRightFadeTex);

            // Korean poetic subtitle
            _boldStyle.fontSize = 17;
            _boldStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(leftX + 2f, centerY + 48f, 500f, 28f),
                "밤하늘을 꿰매는 마법소녀 인형술사 와이어 액션", _boldStyle,
                new Color(0.86f, 0.93f, 1.0f, 0.95f * fade), new Color(0f, 0f, 0f, 0.7f * fade), 2f);

            // Sleek Wide Primary Button: GAME START
            float btnY = centerY + 102f;
            Rect startRect = new Rect(leftX, btnY, 310f, 54f);
            bool hoverStart = startRect.Contains(Event.current.mousePosition);
            DrawModernActionButton(startRect, "▶   게임 시작   START GAME", hoverStart,
                new Color(0.98f, 0.42f, 0.78f, fade), new Color(1.0f, 0.86f, 0.36f, fade), isPrimary: true);
            if (GUI.Button(startRect, GUIContent.none, GUIStyle.none))
            {
                var cb = _onStartGameClicked;
                HideTitleScreen();
                cb?.Invoke();
                GUI.color = prev;
                return;
            }

            // Sleek Secondary Glass Button: CONTROLS
            Rect ctrlRect = new Rect(leftX, btnY + 68f, 250f, 42f);
            bool hoverCtrl = ctrlRect.Contains(Event.current.mousePosition);
            DrawModernActionButton(ctrlRect, _showControlsOnTitle ? "✕   조작법 닫기" : "◈   조작법 · CONTROLS", hoverCtrl,
                new Color(0.32f, 0.88f, 1.0f, fade), new Color(0.68f, 0.96f, 1.0f, fade), isPrimary: false);
            if (GUI.Button(ctrlRect, GUIContent.none, GUIStyle.none))
            {
                _showControlsOnTitle = !_showControlsOnTitle;
            }

            // Subtle blinking prompt at bottom-left
            float blink = 0.45f + 0.55f * Mathf.Sin(t * 3.5f);
            _labelStyle.fontSize = 13;
            _labelStyle.alignment = TextAnchor.MiddleLeft;
            _labelStyle.normal.textColor = new Color(0.75f, 0.86f, 1.0f, 0.72f * blink * fade);
            GUI.Label(new Rect(leftX + 4f, vh - 46f, 440f, 24f), "PRESS  [ENTER]  OR  [SPACE]  TO START  ·  [M] BGM", _labelStyle);

            // Right-side clean glass Controls Overlay (when toggled)
            if (_showControlsOnTitle)
            {
                Rect card = new Rect(vw - 470f, centerY - 125f, 410f, 290f);
                DrawSleekGlassPanel(card, new Color(0.06f, 0.07f, 0.17f, 0.92f), new Color(0.42f, 0.94f, 1.0f, 0.85f));

                _boldStyle.fontSize = 17;
                _boldStyle.alignment = TextAnchor.MiddleLeft;
                DrawShadowedText(new Rect(card.x + 22f, card.y + 18f, card.width - 44f, 28f),
                    "◈  조작 가이드  ·  CONTROLS", _boldStyle, new Color(1f, 0.90f, 0.48f), Color.black, 1.5f);

                GUI.color = new Color(0.42f, 0.94f, 1.0f, 0.45f);
                GUI.DrawTexture(new Rect(card.x + 22f, card.y + 50f, card.width - 44f, 1.5f), _whiteTex);

                string[] keys = { "A / D  ·  SPACE", "W / S", "MOUSE + Q", "J  /  좌클릭", "U  /  우클릭", "C  /  SHIFT", "R  ·  T  ·  M" };
                string[] desc =
                {
                    "이동 · 점프 · 스윙 관성 도약",
                    "2.5D 브릿지 앞·뒤 깊이 이동",
                    "마법 실 앵커 발사 (홀드=스윙 / 탭=짚)",
                    "3타 공중 베기 · 적 탄환 패링",
                    "경량 적 포획→투척 · 중량 리코셰",
                    "에어 대시 & 저스트 회피",
                    "필살기 [100%] · 변신 · BGM 토글"
                };

                float ry = card.y + 64f;
                for (int i = 0; i < keys.Length; i++)
                {
                    DrawAccentPill(new Rect(card.x + 20f, ry, 134f, 24f), keys[i],
                        (i == 4 || i == 6) ? new Color(1f, 0.56f, 0.88f) : new Color(0.46f, 0.92f, 1f));
                    _labelStyle.fontSize = 13;
                    _labelStyle.alignment = TextAnchor.MiddleLeft;
                    _labelStyle.normal.textColor = new Color(0.92f, 0.95f, 1f);
                    GUI.Label(new Rect(card.x + 166f, ry, card.width - 184f, 24f), desc[i], _labelStyle);
                    ry += 30f;
                }
            }

            GUI.color = prev;
        }

        // ======================================================================
        // 2. FULL-WIDTH ILLUSTRATED ANIME ULTIMATE CUT-IN SPLASH ("STITCH THE SKY!!")
        // ======================================================================

        private void DrawUltimateAnimeSplash(float vw, float vh)
        {
            float p = 1f - Mathf.Clamp01(_ultSplashTimer / _ultSplashDuration);
            // Kinetic Anime Entrance (0..0.16) -> Dramatic Hold (0.16..0.78) -> Rapid Exit (0.78..1.0)
            float enter = Mathf.Clamp01(p / 0.16f);
            float easeIn = 1f - Mathf.Pow(1f - enter, 3f);
            float exit = Mathf.Clamp01((p - 0.78f) / 0.22f);
            float alpha = (1f - exit * exit) * Mathf.Clamp01(enter * 1.4f);

            float bandH = 268f * (0.85f + 0.15f * easeIn) * (1f - exit * 0.35f);
            float bandY = vh * 0.5f - bandH * 0.5f - 10f;
            float slideX = (1f - easeIn) * 260f - exit * 220f;

            Color prev = GUI.color;

            // Radiant outer magenta-gold aura bleed behind the cut-in strip
            GUI.color = new Color(1.0f, 0.46f, 0.86f, 0.42f * alpha);
            GUI.DrawTexture(new Rect(0, bandY - 14f, vw, bandH + 28f), _whiteTex);

            // Deep cosmic backing strip
            GUI.color = new Color(0.04f, 0.03f, 0.14f, 0.96f * alpha);
            GUI.DrawTexture(new Rect(0, bandY, vw, bandH), _whiteTex);

            // Full-Width Illustrated Magical Girl Puppeteer Cut-In Artwork!
            if (_ultimateCutInTex != null)
            {
                float imgW = vw + 140f;
                float imgH = bandH;
                GUI.color = new Color(1f, 1f, 1f, 0.98f * alpha);
                GUI.DrawTexture(new Rect(slideX - 70f, bandY, imgW, imgH), _ultimateCutInTex, ScaleMode.ScaleAndCrop, true);

                // Right-side dark starry fade so our bold Skill Title pops crisply over the flowing silk side!
                GUI.color = new Color(0.04f, 0.03f, 0.14f, 0.78f * alpha);
                GUI.DrawTexture(new Rect(vw * 0.46f, bandY, vw * 0.54f, bandH), _gradLeftFadeTex);
            }

            // Kinetic blazing white-gold diagonal light-sweep racing across the cut-in!
            float sweepU = Mathf.Clamp01((p - 0.08f) / 0.48f);
            if (sweepU > 0f && sweepU < 1f)
            {
                float sx = Mathf.Lerp(-260f, vw + 120f, sweepU);
                GUI.color = new Color(1f, 0.98f, 0.85f, Mathf.Sin(sweepU * Mathf.PI) * 0.52f * alpha);
                GUI.DrawTexture(new Rect(sx, bandY, 160f, bandH), _gradCenterFadeTex);
            }

            // Crisp twin luminous gold & cyan top/bottom anime speed borders!
            GUI.color = new Color(1.0f, 0.88f, 0.34f, alpha);
            GUI.DrawTexture(new Rect(0, bandY - 3f, vw, 4f), _whiteTex);
            GUI.DrawTexture(new Rect(0, bandY + bandH - 1f, vw, 4f), _whiteTex);
            GUI.color = new Color(0.45f, 0.96f, 1.0f, 0.90f * alpha);
            GUI.DrawTexture(new Rect(0, bandY - 8f, vw, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(0, bandY + bandH + 6f, vw, 2f), _whiteTex);

            // Right-aligned Epic Anime Ultimate Title Typography
            float textX = vw * 0.44f + (1f - easeIn) * 90f;
            float textW = vw * 0.52f;
            _boldStyle.fontSize = 15;
            _boldStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(textX, bandY + 52f, textW, 24f),
                "✦  PUPPETEER ORIGIN ART  ·  오의 해방  ✦", _boldStyle,
                new Color(0.48f, 0.96f, 1.0f, alpha), Color.black, 2f);

            _logoStyle.fontSize = 54;
            _logoStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(textX, bandY + 80f, textW, 70f),
                _ultSplashTitle, _logoStyle,
                new Color(1.0f, 0.94f, 0.54f, alpha), new Color(0.42f, 0.06f, 0.32f, 0.95f * alpha), 4f);

            _boldStyle.fontSize = 22;
            _boldStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(textX, bandY + 156f, textW, 34f),
                _ultSplashSub, _boldStyle,
                new Color(1.0f, 0.86f, 0.98f, alpha), Color.black, 2.5f);

            GUI.color = prev;
        }

        // ======================================================================
        // 3. TOP-LEFT MODERN HERO STATUS CLUSTER (ZERO CRAMPED BOX!)
        // ======================================================================

        private void DrawHeroHudCluster(float vw, float vh)
        {
            Color prev = GUI.color;
            float t = Time.unscaledTime;
            float x = 22f;
            float y = 18f;

            // Soft fading midnight-glass backdrop sweeping cleanly rightward into transparency!
            GUI.color = new Color(0.04f, 0.05f, 0.14f, 0.84f);
            GUI.DrawTexture(new Rect(x + 42f, y + 6f, 360f, 94f), _gradRightFadeTex);

            Color themeAccent = _player.IsSilkGaugeFull
                ? Color.Lerp(new Color(1f, 0.86f, 0.30f), new Color(1f, 0.44f, 0.88f), 0.5f + 0.5f * Mathf.Sin(t * 7f))
                : (_player.IsTransformed ? new Color(0.42f, 0.94f, 1.0f) : new Color(0.76f, 0.80f, 0.96f));

            // Glowing top & bottom hairlines along the status strip
            GUI.color = new Color(themeAccent.r, themeAccent.g, themeAccent.b, 0.85f);
            GUI.DrawTexture(new Rect(x + 76f, y + 6f, 310f, 2f), _gradRightFadeTex);
            GUI.color = new Color(themeAccent.r, themeAccent.g, themeAccent.b, 0.28f);
            GUI.DrawTexture(new Rect(x + 76f, y + 98f, 260f, 1.5f), _gradRightFadeTex);

            // Soft radial glow behind the Portrait Medallion
            GUI.color = new Color(themeAccent.r, themeAccent.g, themeAccent.b, _player.IsSilkGaugeFull ? 0.45f : 0.22f);
            GUI.DrawTexture(new Rect(x - 16f, y - 12f, 134f, 134f), _radialGlowTex);

            // Ornate Portrait Medallion Frame
            Rect portOuter = new Rect(x, y + 2f, 98f, 98f);
            DrawSleekGlassPanel(portOuter, new Color(0.07f, 0.06f, 0.18f, 0.96f), themeAccent);
            Texture2D portrait = _player.ActivePortraitTexture;
            if (portrait != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(portOuter.x + 5f, portOuter.y + 5f, 88f, 88f), portrait, ScaleMode.ScaleToFit, true);
            }

            // Content column to the right of the portrait
            float cx = x + 112f;
            float barW = 248f;

            // Row 1: 5 Chunky Glowing Ruby Hearts + Form Tag
            int maxHp = _player.MaxHp;
            int curHp = _player.CurrentHp;
            for (int i = 0; i < maxHp; i++)
            {
                bool filled = i < curHp;
                float heartPulse = (filled && curHp <= 2) ? (1f + 0.10f * Mathf.Sin(t * 10f + i)) : 1f;
                float hs = 24f * heartPulse;
                float hx = cx + i * 27f - (hs - 24f) * 0.5f;
                float hy = y + 12f - (hs - 24f) * 0.5f;
                GUI.color = filled ? Color.white : new Color(0.55f, 0.48f, 0.65f, 0.55f);
                GUI.DrawTexture(new Rect(hx, hy, hs, hs), filled ? _heartFullTex : _heartEmptyTex);
            }

            _boldStyle.fontSize = 11;
            _boldStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(cx + 140f, y + 12f, barW - 140f, 22f),
                _player.IsTransformed ? "★ MAGICAL" : "NORMAL", _boldStyle,
                _player.IsTransformed ? new Color(1.0f, 0.66f, 0.96f) : new Color(0.75f, 0.84f, 1f), Color.black, 1.5f);

            // Row 2: Sleek Crimson-Pink HP Strip with Delayed White-Gold Trail
            float hp01 = Mathf.Clamp01(curHp / (float)maxHp);
            DrawGlossyGauge(new Rect(cx, y + 40f, barW, 8f), hp01, _heroHpDrain,
                hp01 > 0.4f ? new Color(1.0f, 0.28f, 0.58f) : new Color(1.0f, 0.16f, 0.24f),
                new Color(1.0f, 0.92f, 0.58f));

            // Row 3: SILK ENERGY Label ABOVE Bar (ZERO clipping/overlap!) + Luminous Silk Bar
            int silkPct = Mathf.RoundToInt(_player.SilkGauge01 * 100f);
            bool silkFull = _player.IsSilkGaugeFull;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx, y + 53f, 15f, 15f), _starIconTex);
            _boldStyle.fontSize = 11;
            _boldStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(cx + 19f, y + 52f, 165f, 17f),
                silkFull ? "★ [R] ULTIMATE READY!!" : "SILK ENERGY", _boldStyle,
                silkFull ? new Color(1f, 0.92f, 0.42f) : new Color(0.68f, 0.94f, 1f), Color.black, 1.5f);

            _boldStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(cx + 180f, y + 52f, barW - 180f, 17f),
                $"{silkPct}%", _boldStyle,
                silkFull ? new Color(1f, 0.94f, 0.52f) : new Color(0.86f, 0.96f, 1f), Color.black, 1.5f);

            Color silkCol = silkFull
                ? Color.Lerp(new Color(1f, 0.86f, 0.26f), new Color(1f, 0.46f, 0.90f), 0.5f + 0.5f * Mathf.Sin(t * 9f))
                : Color.Lerp(new Color(0.32f, 0.88f, 1.0f), new Color(0.96f, 0.48f, 0.96f), _heroSilkSmooth);
            DrawGlossyGauge(new Rect(cx, y + 71f, barW, 10f), _heroSilkSmooth, 0f, silkCol, Color.white);

            // Row 4: Compact Air Dash Wing & BGM Indicator
            bool hasDash = _player.AirDashesRemaining > 0;
            GUI.color = hasDash ? Color.white : new Color(0.5f, 0.55f, 0.65f, 0.45f);
            GUI.DrawTexture(new Rect(cx, y + 84f, 15f, 15f), _wingIconTex);
            _labelStyle.fontSize = 11;
            _labelStyle.alignment = TextAnchor.MiddleLeft;
            _labelStyle.normal.textColor = hasDash ? new Color(0.60f, 0.96f, 1f) : new Color(0.55f, 0.62f, 0.76f);
            GUI.Label(new Rect(cx + 19f, y + 83f, 120f, 16f), hasDash ? "AIR DASH READY" : "RECHARGING", _labelStyle);

            bool bgmMuted = MagicalGirl2DBgm.Instance != null && MagicalGirl2DBgm.Instance.IsMuted;
            _labelStyle.alignment = TextAnchor.MiddleRight;
            _labelStyle.normal.textColor = bgmMuted ? new Color(0.65f, 0.65f, 0.75f) : new Color(0.95f, 0.78f, 1f);
            GUI.Label(new Rect(cx + 130f, y + 83f, barW - 130f, 16f), bgmMuted ? "[M] BGM OFF" : "♪ [M] BGM ON", _labelStyle);

            GUI.color = prev;
        }

        // ======================================================================
        // 4. TOP-RIGHT FLOATING STYLE RANK STAMP (DMC / SANABI STYLE — ZERO BOX!)
        // ======================================================================

        private void DrawStyleRankCluster(float vw, float vh)
        {
            int hits = _player.TotalChainHits;
            string rank = hits >= 20 ? "SSS" : (hits >= 14 ? "SS" : (hits >= 9 ? "S" : (hits >= 5 ? "A" : (hits >= 2 ? "B" : ""))));
            if (string.IsNullOrEmpty(rank) && _player.TotalShatters == 0 && _player.CurrentNoFloorAirTime < 1.0f) return;

            Color prev = GUI.color;
            Color rankCol = rank switch
            {
                "SSS" => new Color(1.0f, 0.88f, 0.30f),
                "SS"  => new Color(1.0f, 0.48f, 0.92f),
                "S"   => new Color(0.45f, 0.96f, 1.0f),
                "A"   => new Color(0.55f, 0.96f, 0.64f),
                "B"   => new Color(0.74f, 0.84f, 1.0f),
                _     => new Color(0.65f, 0.74f, 0.90f)
            };

            float rx = vw - 220f;
            float ry = 18f;

            // Soft right-anchored glow scrim
            GUI.color = new Color(0.04f, 0.04f, 0.14f, 0.62f);
            GUI.DrawTexture(new Rect(rx, ry + 4f, 204f, 80f), _gradLeftFadeTex);

            if (!string.IsNullOrEmpty(rank))
            {
                float bounce = _rankBounceTimer > 0f ? (1f + Mathf.Sin((_rankBounceTimer / 0.26f) * Mathf.PI) * 0.28f) : 1f;
                GUI.color = new Color(rankCol.r, rankCol.g, rankCol.b, 0.30f);
                GUI.DrawTexture(new Rect(vw - 135f, ry - 14f, 128f, 108f), _radialGlowTex);

                _rankStyle.fontSize = Mathf.RoundToInt(46f * bounce);
                _rankStyle.alignment = TextAnchor.MiddleRight;
                DrawShadowedText(new Rect(rx, ry, 194f, 52f), rank, _rankStyle, rankCol, new Color(0.15f, 0.02f, 0.18f, 0.92f), 3f);
            }

            _boldStyle.fontSize = 14;
            _boldStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(rx, ry + 50f, 194f, 20f),
                hits > 0 ? $"{hits} HITS  ·  KO {_player.TotalShatters}" : $"AIR {_player.CurrentNoFloorAirTime:F1}s  ·  KO {_player.TotalShatters}",
                _boldStyle, new Color(0.92f, 0.96f, 1f), Color.black, 1.5f);

            GUI.color = new Color(rankCol.r, rankCol.g, rankCol.b, 0.85f);
            GUI.DrawTexture(new Rect(rx + 28f, ry + 74f, 166f, 2f), _gradLeftFadeTex);
            GUI.color = prev;
        }

        // ======================================================================
        // 5. TOP-CENTER SLEEK FLOATING OBJECTIVE RIBBON
        // ======================================================================

        private void DrawObjectiveRibbon(float vw, float vh)
        {
            Color prev = GUI.color;
            float w = 440f;
            float x = (vw - w) * 0.5f;
            float y = 16f;

            // Smooth center-weighted fading ribbon (no clunky rectangle!)
            GUI.color = new Color(0.04f, 0.05f, 0.14f, 0.80f);
            GUI.DrawTexture(new Rect(x, y, w, 50f), _gradCenterFadeTex);

            GUI.color = new Color(_objectiveAccent.r, _objectiveAccent.g, _objectiveAccent.b, 0.85f);
            GUI.DrawTexture(new Rect(x + 36f, y, w - 72f, 2f), _gradCenterFadeTex);
            GUI.color = new Color(_objectiveAccent.r, _objectiveAccent.g, _objectiveAccent.b, 0.45f);
            GUI.DrawTexture(new Rect(x + 64f, y + 48f, w - 128f, 1.5f), _gradCenterFadeTex);

            _centerStyle.fontSize = 14;
            _centerStyle.fontStyle = FontStyle.Bold;
            DrawShadowedText(new Rect(x, y + 5f, w, 21f), _objectiveTitle, _centerStyle, _objectiveAccent, Color.black, 1.5f);

            if (!string.IsNullOrEmpty(_objectiveSub))
            {
                _centerStyle.fontSize = 11;
                _centerStyle.fontStyle = FontStyle.Normal;
                DrawShadowedText(new Rect(x + 12f, y + 26f, w - 24f, 18f), _objectiveSub, _centerStyle, new Color(0.90f, 0.94f, 1f), Color.black, 1.2f);
            }
            GUI.color = prev;
        }

        // ======================================================================
        // 6. EDGE NAVIGATION CUE ("GO RIGHT ▶▶" / OFFSCREEN ENEMY)
        // ======================================================================

        private void DrawNavEdgeCue(float vw, float vh)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
            float nudge = Mathf.Sin(Time.unscaledTime * 7.5f) * 8f * _navArrowDir;
            float w = 236f;
            float h = 44f;
            float x = _navArrowDir > 0 ? (vw - w - 22f + nudge) : (22f + nudge);
            float y = vh * 0.45f;

            DrawSleekGlassPanel(new Rect(x, y, w, h), new Color(0.06f, 0.05f, 0.16f, 0.86f),
                Color.Lerp(_navArrowColor, Color.white, pulse * 0.35f));

            _centerStyle.fontSize = 14;
            _centerStyle.fontStyle = FontStyle.Bold;
            DrawShadowedText(new Rect(x, y, w, h), _navArrowLabel, _centerStyle,
                Color.Lerp(_navArrowColor, Color.white, pulse * 0.28f), Color.black, 1.5f);
        }

        // ======================================================================
        // 7. GRAND EMPRESS BOSS HEALTH BAR (BOTTOM-CENTER)
        // ======================================================================

        private void DrawGrandBossBar(float vw, float vh)
        {
            Color prev = GUI.color;
            float w = 640f;
            float x = (vw - w) * 0.5f;
            float y = vh - 86f;

            Color frameCol = _bossStaggered
                ? new Color(1.0f, 0.88f, 0.30f)
                : (_bossShielded ? new Color(0.45f, 0.94f, 1.0f) : new Color(1.0f, 0.24f, 0.46f));

            // Dramatic fading royal backdrop
            GUI.color = new Color(0.05f, 0.03f, 0.12f, 0.88f);
            GUI.DrawTexture(new Rect(x - 36f, y - 6f, w + 72f, 68f), _gradCenterFadeTex);

            // Crown Icon + Boss Title + State Tag
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x + 4f, y, 22f, 22f), _crownIconTex);

            _boldStyle.fontSize = 14;
            _boldStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(x + 32f, y, 360f, 22f), _bossName, _boldStyle, new Color(1f, 0.93f, 0.82f), Color.black, 2f);

            string tag = _bossStaggered
                ? "★ STAGGERED · 2× DAMAGE!!"
                : (_bossShielded ? "◆ BARRIER ACTIVE · 위습 우클릭 투척!" : (_bossHp01 <= 0.5f ? "✦ PHASE 2 · ENRAGED ✦" : "PHASE 1"));
            _boldStyle.fontSize = 12;
            _boldStyle.alignment = TextAnchor.MiddleRight;
            DrawShadowedText(new Rect(x + 360f, y, w - 364f, 22f), tag, _boldStyle, frameCol, Color.black, 1.5f);

            // Grand Boss HP Bar with Glowing Border & 50% Phase Divider Notch
            Rect barR = new Rect(x + 4f, y + 28f, w - 8f, 18f);
            GUI.color = new Color(frameCol.r, frameCol.g, frameCol.b, 0.72f);
            GUI.DrawTexture(new Rect(barR.x - 2f, barR.y - 2f, barR.width + 4f, barR.height + 4f), _whiteTex);

            Color fillCol = _bossStaggered
                ? new Color(1.0f, 0.84f, 0.26f)
                : (_bossShielded ? new Color(0.38f, 0.82f, 1.0f) : new Color(0.96f, 0.18f, 0.42f));
            DrawGlossyGauge(barR, _bossHp01, _bossHpDrain01, fillCol, new Color(1.0f, 0.94f, 0.62f));

            // 50% Phase Enrage Marker Notch
            GUI.color = new Color(1f, 0.94f, 0.64f, 0.90f);
            GUI.DrawTexture(new Rect(barR.x + barR.width * 0.5f - 1f, barR.y - 2f, 2f, barR.height + 4f), _whiteTex);

            GUI.color = prev;
        }

        // ======================================================================
        // 8. SLEEK CUT-IN RIBBON (TRANSFORMATION / BOSS WARNING)
        // ======================================================================

        private void DrawSleekCutInRibbon(float vw, float vh)
        {
            float p = 1f - Mathf.Clamp01(_cutInTimer / _cutInDuration);
            float easeIn = 1f - Mathf.Pow(1f - Mathf.Clamp01(p / 0.18f), 3f);
            float exit = Mathf.Clamp01((p - 0.78f) / 0.22f);
            float alpha = (1f - exit) * Mathf.Clamp01(easeIn * 1.4f);

            float h = 114f;
            float y = vh * 0.34f;
            float slideX = (1f - easeIn) * 140f - exit * 120f;

            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.04f, 0.14f, 0.86f * alpha);
            GUI.DrawTexture(new Rect(0, y, vw, h), _gradCenterFadeTex);

            GUI.color = new Color(_cutInAccent.r, _cutInAccent.g, _cutInAccent.b, alpha);
            GUI.DrawTexture(new Rect(0, y, vw, 3f), _gradCenterFadeTex);
            GUI.DrawTexture(new Rect(0, y + h - 3f, vw, 3f), _gradCenterFadeTex);

            float cx = vw * 0.5f - 280f + slideX;
            if (_cutInPortrait != null)
            {
                DrawSleekGlassPanel(new Rect(cx, y + 11f, 92f, 92f), new Color(0.08f, 0.06f, 0.20f, 0.96f * alpha), new Color(_cutInAccent.r, _cutInAccent.g, _cutInAccent.b, alpha));
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(cx + 4f, y + 15f, 84f, 84f), _cutInPortrait, ScaleMode.ScaleToFit, true);
            }

            _logoStyle.fontSize = 34;
            _logoStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(cx + 112f, y + 16f, 520f, 46f), _cutInTitle, _logoStyle,
                new Color(_cutInAccent.r, _cutInAccent.g, _cutInAccent.b, alpha), Color.black, 3f);

            _boldStyle.fontSize = 16;
            _boldStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(cx + 114f, y + 66f, 520f, 26f), _cutInSub, _boldStyle,
                new Color(0.95f, 0.96f, 1f, alpha), Color.black, 2f);

            GUI.color = prev;
        }

        // ======================================================================
        // 9. CINEMATIC BACKDROPS, VICTORY/DEFEAT BANNERS & RESULT MODAL
        // ======================================================================

        private void DrawUltimateBackdrop(float vw, float vh)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.02f, 0.11f, _ultimateDimAlpha * 0.68f);
            GUI.DrawTexture(new Rect(0, 0, vw, vh), _whiteTex);

            float barH = 44f * _ultimateDimAlpha;
            GUI.color = new Color(0.02f, 0.01f, 0.07f, 0.95f * _ultimateDimAlpha);
            GUI.DrawTexture(new Rect(0, 0, vw, barH), _whiteTex);
            GUI.DrawTexture(new Rect(0, vh - barH, vw, barH), _whiteTex);

            GUI.color = new Color(1.0f, 0.86f, 0.34f, 0.92f * _ultimateDimAlpha);
            GUI.DrawTexture(new Rect(0, barH, vw, 2.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0, vh - barH - 2.5f, vw, 2.5f), _whiteTex);

            // Radiant horizontal light streaks
            float t = Time.unscaledTime * 22f;
            for (int i = 0; i < 8; i++)
            {
                float sy = ((i * 97f + t * 12f) % (vh - barH * 2f)) + barH;
                float sw = 200f + (i % 3) * 140f;
                float sx = ((t * (260f + i * 38f) + i * 240f) % (vw + sw)) - sw;
                GUI.color = (i % 2 == 0)
                    ? new Color(1f, 0.88f, 0.38f, 0.34f * _ultimateDimAlpha)
                    : new Color(0.46f, 0.96f, 1f, 0.28f * _ultimateDimAlpha);
                GUI.DrawTexture(new Rect(sx, sy, sw, 2f), _gradCenterFadeTex);
            }
            GUI.color = prev;
        }

        private void DrawDefeatBackdrop(float vw, float vh)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.10f, _defeatDimAlpha * 0.66f);
            GUI.DrawTexture(new Rect(0, 0, vw, vh), _whiteTex);

            float barH = 42f * _defeatDimAlpha;
            GUI.color = new Color(0.04f, 0.01f, 0.06f, 0.94f * _defeatDimAlpha);
            GUI.DrawTexture(new Rect(0, 0, vw, barH), _whiteTex);
            GUI.DrawTexture(new Rect(0, vh - barH, vw, barH), _whiteTex);

            GUI.color = new Color(1.0f, 0.24f, 0.44f, 0.85f * _defeatDimAlpha);
            GUI.DrawTexture(new Rect(0, barH, vw, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(0, vh - barH - 2f, vw, 2f), _whiteTex);
            GUI.color = prev;
        }

        private void DrawDramaticBanner(float vw, float vh, string title, string sub, Color accent, Color subCol, Texture2D icon)
        {
            Color prev = GUI.color;
            float w = 620f;
            float h = 98f;
            float x = (vw - w) * 0.5f;
            float y = vh * 0.20f;

            GUI.color = new Color(0.04f, 0.03f, 0.12f, 0.88f);
            GUI.DrawTexture(new Rect(x - 40f, y, w + 80f, h), _gradCenterFadeTex);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(x, y, w, 2.5f), _gradCenterFadeTex);
            GUI.DrawTexture(new Rect(x, y + h - 2.5f, w, 2.5f), _gradCenterFadeTex);

            if (icon != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(x + 44f, y + 36f, 24f, 24f), icon);
                GUI.DrawTexture(new Rect(x + w - 68f, y + 36f, 24f, 24f), icon);
            }

            _logoStyle.fontSize = 34;
            _logoStyle.alignment = TextAnchor.MiddleCenter;
            DrawShadowedText(new Rect(x, y + 12f, w, 46f), title, _logoStyle, accent, Color.black, 3f);

            _centerStyle.fontSize = 15;
            _centerStyle.fontStyle = FontStyle.Bold;
            DrawShadowedText(new Rect(x + 20f, y + 60f, w - 40f, 24f), sub, _centerStyle, subCol, Color.black, 1.5f);
            GUI.color = prev;
        }

        private void DrawFloatingToast(float vw, float vh, string msg)
        {
            Color prev = GUI.color;
            float w = 420f;
            float x = 22f;
            float y = 122f;
            GUI.color = new Color(0.05f, 0.05f, 0.14f, 0.72f);
            GUI.DrawTexture(new Rect(x, y, w, 26f), _gradRightFadeTex);
            GUI.color = new Color(1.0f, 0.86f, 0.34f, 0.88f);
            GUI.DrawTexture(new Rect(x, y, 3f, 26f), _whiteTex);

            _boldStyle.fontSize = 12;
            _boldStyle.alignment = TextAnchor.MiddleLeft;
            DrawShadowedText(new Rect(x + 12f, y, w - 16f, 26f), msg, _boldStyle, new Color(1f, 0.95f, 0.76f), Color.black, 1.2f);
            GUI.color = prev;
        }

        private void DrawGlassResultModal(float vw, float vh)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.02f, 0.09f, 0.76f);
            GUI.DrawTexture(new Rect(0, 0, vw, vh), _whiteTex);

            float w = 520f;
            float h = 390f;
            float x = (vw - w) * 0.5f;
            float y = (vh - h) * 0.5f;

            Color accent = _resultCleared ? new Color(1.0f, 0.86f, 0.32f) : new Color(1.0f, 0.28f, 0.46f);
            DrawSleekGlassPanel(new Rect(x, y, w, h), new Color(0.06f, 0.06f, 0.16f, 0.96f), accent);

            // Soft emblem watermark behind rank
            if (_titleEmblemTex != null)
            {
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.18f);
                GUI.DrawTexture(new Rect(x + (w - 170f) * 0.5f, y + 48f, 170f, 170f), _titleEmblemTex, ScaleMode.ScaleToFit, true);
            }

            _centerStyle.fontSize = 14;
            _centerStyle.fontStyle = FontStyle.Bold;
            DrawShadowedText(new Rect(x, y + 22f, w, 24f),
                _resultCleared ? "✦  STAGE 1 COMPLETE  ✦" : "✦  SILK SEVERED  ✦", _centerStyle,
                _resultCleared ? new Color(0.55f, 0.96f, 1f) : new Color(1f, 0.56f, 0.72f), Color.black, 1.5f);

            _logoStyle.fontSize = _resultCleared ? 64 : 46;
            _logoStyle.alignment = TextAnchor.MiddleCenter;
            DrawShadowedText(new Rect(x, y + 54f, w, 78f),
                _resultCleared ? $"RANK  {_resultRank}" : "STAGE FAILED", _logoStyle, accent, Color.black, 4f);

            GUI.color = new Color(accent.r, accent.g, accent.b, 0.55f);
            GUI.DrawTexture(new Rect(x + 48f, y + 142f, w - 96f, 2f), _gradCenterFadeTex);

            _centerStyle.fontSize = 15;
            _centerStyle.fontStyle = FontStyle.Normal;
            DrawShadowedText(new Rect(x + 36f, y + 162f, w - 72f, 120f), _resultDetails, _centerStyle, new Color(0.92f, 0.95f, 1f), Color.black, 1.5f);

            Rect retryBtn = new Rect(x + (w - 280f) * 0.5f, y + h - 78f, 280f, 50f);
            bool hover = retryBtn.Contains(Event.current.mousePosition);
            DrawModernActionButton(retryBtn, "↻   다시 도전  (RETRY)", hover, accent, new Color(1f, 0.94f, 0.68f), isPrimary: true);
            if (GUI.Button(retryBtn, GUIContent.none, GUIStyle.none))
            {
                var cb = _onRetryClicked;
                HideResultScreen();
                cb?.Invoke();
            }

            GUI.color = prev;
        }

        // ======================================================================
        // MODERN UI DRAWING PRIMITIVES
        // ======================================================================

        private void DrawSleekGlassPanel(Rect r, Color bg, Color accent)
        {
            Color prev = GUI.color;
            // Subtle soft shadow behind panel
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(r.x + 4f, r.y + 5f, r.width, r.height), _whiteTex);

            // Deep vertical gradient glass body
            GUI.color = bg;
            GUI.DrawTexture(r, _gradVertGlassTex);

            // Crisp thin translucent frame + bright top highlight hairline
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.42f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1.5f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), _whiteTex);

            // Corner glowing L-ticks (sleek cyber-magical aesthetic, NOT bulky squares!)
            GUI.color = accent;
            float tick = 10f;
            GUI.DrawTexture(new Rect(r.x, r.y, tick, 2.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 2.5f, tick), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - tick, r.y, tick, 2.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 2.5f, r.y, 2.5f, tick), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 2.5f, tick, 2.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - tick, 2.5f, tick), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - tick, r.yMax - 2.5f, tick, 2.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 2.5f, r.yMax - tick, 2.5f, tick), _whiteTex);
            GUI.color = prev;
        }

        private void DrawModernActionButton(Rect r, string label, bool hover, Color colA, Color colB, bool isPrimary)
        {
            Color prev = GUI.color;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.6f);

            if (isPrimary)
            {
                // Ambient bloom under primary button
                GUI.color = new Color(colA.r, colA.g, colA.b, hover ? 0.42f : (0.18f + 0.08f * pulse));
                GUI.DrawTexture(new Rect(r.x - 16f, r.y - 12f, r.width + 32f, r.height + 24f), _radialGlowTex);

                Color fill = hover
                    ? Color.Lerp(colA, colB, 0.55f)
                    : Color.Lerp(new Color(0.24f, 0.11f, 0.36f, 0.96f), new Color(0.38f, 0.14f, 0.48f, 0.96f), pulse);
                DrawSleekGlassPanel(r, fill, hover ? Color.white : colB);

                // Sliding glossy sheen across primary button
                float sx = ((Time.unscaledTime * 110f) % (r.width + 120f)) - 60f;
                GUI.color = new Color(1f, 0.98f, 0.86f, hover ? 0.28f : 0.14f);
                GUI.DrawTexture(new Rect(Mathf.Clamp(r.x + sx, r.x, r.xMax - 30f), r.y + 2f, 44f, r.height - 4f), _gradCenterFadeTex);
            }
            else
            {
                Color fill = hover ? new Color(0.12f, 0.18f, 0.34f, 0.95f) : new Color(0.06f, 0.08f, 0.18f, 0.86f);
                DrawSleekGlassPanel(r, fill, hover ? colB : colA);
            }

            _centerStyle.fontSize = isPrimary ? 17 : 14;
            _centerStyle.fontStyle = FontStyle.Bold;
            DrawShadowedText(r, label, _centerStyle,
                isPrimary ? new Color(1f, 0.97f, 0.84f) : new Color(0.84f, 0.96f, 1f), Color.black, 1.8f);
            GUI.color = prev;
        }

        private void DrawAccentPill(Rect r, string text, Color accent)
        {
            Color prev = GUI.color;
            GUI.color = new Color(accent.r * 0.22f, accent.g * 0.22f, accent.b * 0.28f, 0.78f * accent.a);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.85f * accent.a);
            GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _gradRightFadeTex);

            _boldStyle.fontSize = 11;
            _boldStyle.alignment = TextAnchor.MiddleCenter;
            DrawShadowedText(r, text, _boldStyle, new Color(0.95f, 0.97f, 1f, accent.a), Color.black, 1.2f);
            GUI.color = prev;
        }

        private void DrawGlossyGauge(Rect r, float fill01, float drain01, Color fillCol, Color drainCol)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.05f, 0.05f, 0.13f, 0.92f);
            GUI.DrawTexture(r, _whiteTex);

            if (drain01 > fill01)
            {
                GUI.color = drainCol;
                GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(drain01), r.height), _whiteTex);
            }
            if (fill01 > 0.001f)
            {
                float fw = r.width * Mathf.Clamp01(fill01);
                GUI.color = fillCol;
                GUI.DrawTexture(new Rect(r.x, r.y, fw, r.height), _whiteTex);
                // Top specular glass highlight
                GUI.color = new Color(1f, 1f, 1f, 0.36f);
                GUI.DrawTexture(new Rect(r.x, r.y, fw, Mathf.Max(2f, r.height * 0.34f)), _whiteTex);
                // Bright leading energy tip
                if (fw > 4f)
                {
                    GUI.color = new Color(1f, 0.98f, 0.90f, 0.85f);
                    GUI.DrawTexture(new Rect(r.x + fw - 3f, r.y, 3f, r.height), _whiteTex);
                }
            }
            GUI.color = prev;
        }

        private void DrawShadowedText(Rect r, string text, GUIStyle style, Color mainCol, Color shadowCol, float offset)
        {
            Color prev = GUI.color;
            GUI.color = Color.white;
            style.normal.textColor = shadowCol;
            GUI.Label(new Rect(r.x + offset, r.y + offset, r.width, r.height), text, style);
            style.normal.textColor = mainCol;
            GUI.Label(r, text, style);
            GUI.color = prev;
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null) return;
            _labelStyle = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow };
            _boldStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            _centerStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _rightStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            _logoStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _rankStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleRight, wordWrap = false, clipping = TextClipping.Overflow };
        }

        // ======================================================================
        // SMOOTH PROCEDURAL GRADIENT & ICON TEXTURE GENERATORS
        // ======================================================================

        private void BuildUiTextures()
        {
            _whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();

            _gradRightFadeTex = BuildHorizontalGradient(128, u => Mathf.Pow(1f - u, 1.35f));
            _gradLeftFadeTex = BuildHorizontalGradient(128, u => Mathf.Pow(u, 1.35f));
            _gradCenterFadeTex = BuildHorizontalGradient(128, u => Mathf.Sin(u * Mathf.PI));
            _gradVertGlassTex = BuildVerticalGradient(64);
            _radialGlowTex = BuildRadialGlow(96);
            _barShimmerTex = _gradCenterFadeTex;

            _heartFullTex = BuildPixelIcon(new[]
            {
                "................",
                "..####....####..",
                ".######..######.",
                "###WW###########",
                "##WW############",
                "##W#############",
                "################",
                ".##############.",
                "..############..",
                "...##########...",
                "....########....",
                ".....######.....",
                "......####......",
                ".......##.......",
                "................",
                "................"
            }, new Color(1.0f, 0.24f, 0.56f), new Color(1.0f, 0.90f, 0.96f), new Color(0.28f, 0.04f, 0.14f));

            _heartEmptyTex = BuildPixelIcon(new[]
            {
                "................",
                "..####....####..",
                ".#....#..#....#.",
                "#......##......#",
                "#..............#",
                "#..............#",
                "#..............#",
                ".#............#.",
                "..#..........#..",
                "...#........#...",
                "....#......#....",
                ".....#....#.....",
                "......#..#......",
                ".......##.......",
                "................",
                "................"
            }, new Color(0.56f, 0.44f, 0.68f, 0.85f), Color.white, new Color(0.10f, 0.06f, 0.18f));

            _starIconTex = BuildPixelIcon(new[]
            {
                ".......#........",
                ".......#........",
                "......###.......",
                "......#W#.......",
                ".....##W##......",
                "..####WWW####...",
                "####WWWWWWW####.",
                "..####WWW####...",
                ".....##W##......",
                "......#W#.......",
                "......###.......",
                ".......#........",
                ".......#........",
                "................",
                "................",
                "................"
            }, new Color(1.0f, 0.84f, 0.28f), new Color(1.0f, 0.98f, 0.85f), new Color(0.28f, 0.14f, 0.04f));

            _wingIconTex = BuildPixelIcon(new[]
            {
                "................",
                "..........####..",
                "........######..",
                "......####WW##..",
                "....####WWWW#...",
                "..#####WWW##....",
                ".#####WW###.....",
                ".####W####......",
                "..######........",
                "...####.........",
                "....##..........",
                "................",
                "................",
                "................",
                "................",
                "................"
            }, new Color(0.42f, 0.94f, 1.0f), new Color(0.92f, 1.0f, 1.0f), new Color(0.08f, 0.22f, 0.36f));

            _crownIconTex = BuildPixelIcon(new[]
            {
                "................",
                ".......##.......",
                ".#....#WW#....#.",
                ".##...####...##.",
                ".###.##WW##.###.",
                ".##############.",
                "..###W####W###..",
                "..############..",
                "..############..",
                "..WWWWWWWWWWWW..",
                "..############..",
                "................",
                "................",
                "................",
                "................",
                "................"
            }, new Color(1.0f, 0.82f, 0.24f), new Color(1.0f, 0.98f, 0.78f), new Color(0.32f, 0.14f, 0.06f));
        }

        private static Texture2D BuildHorizontalGradient(int width, System.Func<float, float> alphaFn)
        {
            var tex = new Texture2D(width, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < width; x++)
            {
                float a = Mathf.Clamp01(alphaFn(x / (float)(width - 1)));
                var c = new Color(1f, 1f, 1f, a);
                tex.SetPixel(x, 0, c);
                tex.SetPixel(x, 1, c);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildVerticalGradient(int height)
        {
            var tex = new Texture2D(2, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
            {
                float u = y / (float)(height - 1);
                float lum = Mathf.Lerp(0.82f, 1.18f, u);
                var c = new Color(lum, lum, lum, 1f);
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRadialGlow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildPixelIcon(string[] rows, Color main, Color hi, Color outline)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    Color col = Color.clear;
                    if (ch == '#') col = main;
                    else if (ch == 'W') col = hi;
                    else if (ch == '.')
                    {
                        bool adj = IsSolid(rows, w, h, x + 1, y) || IsSolid(rows, w, h, x - 1, y)
                                || IsSolid(rows, w, h, x, y + 1) || IsSolid(rows, w, h, x, y - 1);
                        if (adj) col = outline;
                    }
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static bool IsSolid(string[] rows, int w, int h, int x, int y)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return false;
            char ch = rows[h - 1 - y][x];
            return ch == '#' || ch == 'W';
        }
    }
}

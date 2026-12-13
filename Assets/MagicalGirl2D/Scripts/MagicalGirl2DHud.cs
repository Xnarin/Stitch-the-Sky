using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicalGirl2D
{
    /// <summary>
    /// Official Ornate Pixel-Art Game UI & Title Screen for "Stitch the Sky"!
    /// - Crisp double-bevelled pixel frames with corner rivets, glossy top-bar sheen & custom 16x16 pixel icons
    ///   (Hearts, Silk Star, Dash Wing, Boss Crown).
    /// - Interactive Pixel-Art Title Screen ("STITCH THE SKY" + START GAME + CONTROLS modal) over live night skyline!
    /// - Ultimate [R] Full-Screen Cosmic Dimming + Speedline Overlay & 128px Anime Cut-In Banner!
    /// - Hero Overhead World Micro-HP Bar, Animated Style Rank Badge, Boss HP Bar, Victory Banner & Rank Result Modal!
    /// </summary>
    public class MagicalGirl2DHud : MonoBehaviour
    {
        public static MagicalGirl2DHud Instance { get; private set; }

        [Header("HUD Visibility (Inspector Tunable)")]
        public bool showHud = true;
        public bool showHeroWorldHpBar = true;

        private MagicalGirl2DController _player;

        // Crisp procedural Point-filtered pixel UI textures & icons
        private Texture2D _whiteTex;
        private Texture2D _heartFullTex;
        private Texture2D _heartEmptyTex;
        private Texture2D _starIconTex;
        private Texture2D _wingIconTex;
        private Texture2D _crownIconTex;

        // Smooth delayed-drain state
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
        private System.Action _onStartGameClicked;

        // Stage Objective / Nav Arrow / Boss / Cut-In / Ultimate Overlay / Victory Banner / Result State
        private string _objectiveTitle = "";
        private string _objectiveSub = "";
        private Color _objectiveAccent = new Color(0.45f, 0.94f, 1.0f, 1f);

        private int _navArrowDir;
        private string _navArrowLabel = "";
        private Color _navArrowColor = new Color(1f, 0.86f, 0.28f, 1f);

        private bool _bossActive;
        private string _bossName = "NIGHTMARE MARIONETTE EMPRESS";
        private float _bossHp01 = 1f;
        private float _bossHpDrain01 = 1f;
        private bool _bossShielded;
        private bool _bossStaggered;

        private float _ultimateDimAlpha;
        private float _whiteImpactFlashAlpha;

        private bool _victoryBannerVisible;
        private string _victoryTitle = "";
        private string _victorySub = "";

        private float _cutInTimer;
        private float _cutInDuration = 0.85f;
        private string _cutInTitle = "";
        private string _cutInSub = "";
        private Color _cutInAccent = new Color(1f, 0.56f, 0.92f, 1f);
        private Texture2D _cutInPortrait;

        private bool _resultVisible;
        private bool _resultCleared;
        private string _resultRank = "S";
        private string _resultDetails = "";
        private System.Action _onRetryClicked;

        private GUIStyle _boldStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _rankStyle;
        private GUIStyle _centerStyle;
        private GUIStyle _cutInTitleStyle;
        private GUIStyle _titleLogoStyle;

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
            BuildPixelTextures();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_worldBarRoot != null) Destroy(_worldBarRoot);
        }

        // ======================================================================
        // PUBLIC API
        // ======================================================================

        public void ShowTitleScreen(System.Action onStart)
        {
            _titleVisible = true;
            _showControlsOnTitle = false;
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

        public void SetVictoryBanner(bool visible, string title = "", string sub = "")
        {
            _victoryBannerVisible = visible;
            _victoryTitle = title;
            _victorySub = sub;
        }

        public void SetObjective(string title, string sub = "", Color? accent = null)
        {
            _objectiveTitle = title ?? "";
            _objectiveSub = sub ?? "";
            _objectiveAccent = accent ?? new Color(0.45f, 0.94f, 1.0f, 1f);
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
        // UPDATE: SMOOTH DRAIN ANIMATIONS & HERO WORLD MICRO-HP BAR
        // ======================================================================

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Allow Enter or Space on Title Screen to start immediately!
            if (_titleVisible && Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
            {
                var cb = _onStartGameClicked;
                HideTitleScreen();
                cb?.Invoke();
            }

            if (_whiteImpactFlashAlpha > 0f)
                _whiteImpactFlashAlpha = Mathf.MoveTowards(_whiteImpactFlashAlpha, 0f, dt * 3.8f);

            float hp01 = Mathf.Clamp01(_player.CurrentHp / (float)Mathf.Max(1, _player.MaxHp));
            if (_lastPlayerHp >= 0 && _player.CurrentHp < _lastPlayerHp)
                _worldBarHighlightTimer = 2.6f;
            _lastPlayerHp = _player.CurrentHp;
            if (_worldBarHighlightTimer > 0f) _worldBarHighlightTimer -= dt;

            if (_heroHpDrain > hp01) _heroHpDrain = Mathf.MoveTowards(_heroHpDrain, hp01, dt * 0.55f);
            else _heroHpDrain = hp01;

            _heroSilkSmooth = Mathf.MoveTowards(_heroSilkSmooth, _player.SilkGauge01, dt * 2.2f);

            if (_bossActive)
            {
                if (_bossHpDrain01 > _bossHp01) _bossHpDrain01 = Mathf.MoveTowards(_bossHpDrain01, _bossHp01, dt * 0.35f);
                else _bossHpDrain01 = _bossHp01;
            }

            if (_player.TotalChainHits != _lastComboHits)
            {
                if (_player.TotalChainHits > _lastComboHits) _rankBounceTimer = 0.24f;
                _lastComboHits = _player.TotalChainHits;
            }
            if (_rankBounceTimer > 0f) _rankBounceTimer -= dt;
            if (_cutInTimer > 0f) _cutInTimer -= dt;

            UpdateHeroWorldHpBar(hp01);
        }

        private void UpdateHeroWorldHpBar(float hp01)
        {
            if (!showHeroWorldHpBar || _player == null || _titleVisible)
            {
                if (_worldBarRoot != null) _worldBarRoot.SetActive(false);
                return;
            }

            if (_worldBarRoot == null) CreateHeroWorldHpBar();
            _worldBarRoot.SetActive(true);

            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            _worldBarRoot.transform.position = _player.transform.position + new Vector3(0f, 1.24f, -0.12f);
            _worldBarRoot.transform.rotation = Quaternion.Euler(0f, camYaw, 0f);

            float alpha = (hp01 <= 0.45f || _worldBarHighlightTimer > 0f) ? 0.98f : 0.85f;
            const float barW = 0.84f;
            const float barH = 0.088f;

            _worldBarBg.transform.localScale = new Vector3(barW + 0.07f, barH + 0.06f, 1f);
            _worldBarBg.color = new Color(0.06f, 0.04f, 0.14f, alpha);

            float drainW = Mathf.Max(0.001f, barW * _heroHpDrain);
            _worldBarDrain.transform.localPosition = new Vector3(-barW * 0.5f + drainW * 0.5f, 0f, -0.005f);
            _worldBarDrain.transform.localScale = new Vector3(drainW, barH, 1f);
            _worldBarDrain.color = new Color(1.0f, 0.94f, 0.65f, alpha);

            float fillW = Mathf.Max(0.001f, barW * hp01);
            _worldBarFill.enabled = hp01 > 0.001f;
            _worldBarFill.transform.localPosition = new Vector3(-barW * 0.5f + fillW * 0.5f, 0f, -0.010f);
            _worldBarFill.transform.localScale = new Vector3(fillW, barH, 1f);
            _worldBarFill.color = hp01 > 0.5f
                ? new Color(1.0f, 0.36f, 0.68f, alpha)
                : (hp01 > 0.25f ? new Color(1.0f, 0.68f, 0.22f, alpha) : new Color(1.0f, 0.18f, 0.24f, alpha));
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
        // ORNATE PIXEL-ART GUI RENDERING
        // ======================================================================

        private void OnGUI()
        {
            if (_player == null) return;
            EnsureStyles();

            // 0. Ultimate Full-Screen Cosmic Dimming & Anime Speedlines + White Impact Flash!
            if (_ultimateDimAlpha > 0.01f) DrawUltimateBackdrop();
            if (_whiteImpactFlashAlpha > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 0.98f, 0.92f, _whiteImpactFlashAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
                GUI.color = prev;
            }

            // 1. Title Screen Overlay (hides gameplay HUD cleanly until Start Game!)
            if (_titleVisible)
            {
                DrawTitleScreenOverlay();
                return;
            }

            // 2. Anime Cut-In Portrait Banner
            if (_cutInTimer > 0f) DrawCutInBanner();

            // 3. Boss Victory Celebration Banner
            if (_victoryBannerVisible) DrawVictoryBanner();

            if (!showHud) return;

            // 4. Gameplay Ornate Pixel-Art HUD
            DrawHeroStatusPanel();
            DrawStyleRankBadge();
            if (!string.IsNullOrEmpty(_objectiveTitle)) DrawObjectiveBanner();
            if (_navArrowDir != 0 && !string.IsNullOrEmpty(_navArrowLabel)) DrawNavEdgeArrow();
            if (_bossActive) DrawBossHpBar();
            if (!string.IsNullOrEmpty(_player.StatusMessage)) DrawStatusToast(_player.StatusMessage);
            if (_resultVisible) DrawResultOverlay();
        }

        private void DrawTitleScreenOverlay()
        {
            // Subtle nocturnal vignette behind title card so live Tokyo moon & Magical Girl shine through!
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.03f, 0.11f, 0.62f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
            GUI.color = prev;

            float w = Mathf.Min(560f, Screen.width - 48f);
            float h = _showControlsOnTitle ? 430f : 318f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            float glow = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
            Color accent = Color.Lerp(new Color(0.45f, 0.94f, 1f), new Color(1f, 0.56f, 0.94f), glow);
            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.07f, 0.06f, 0.17f, 0.94f), accent, new Color(1f, 0.86f, 0.34f));

            // Top decorative stitch line & stars
            GUI.DrawTexture(new Rect(x + 28f, y + 22f, 20f, 20f), _starIconTex);
            GUI.DrawTexture(new Rect(x + w - 48f, y + 22f, 20f, 20f), _starIconTex);

            // Title Logo with crisp pixel drop-shadow
            _titleLogoStyle.normal.textColor = new Color(0.05f, 0.02f, 0.12f, 0.95f);
            GUI.Label(new Rect(x + 3f, y + 22f, w, 54f), "STITCH THE SKY", _titleLogoStyle);
            _titleLogoStyle.normal.textColor = new Color(1.0f, 0.92f, 0.58f);
            GUI.Label(new Rect(x, y + 19f, w, 54f), "STITCH THE SKY", _titleLogoStyle);

            _centerStyle.fontSize = 14;
            _centerStyle.fontStyle = FontStyle.Bold;
            _centerStyle.normal.textColor = new Color(0.68f, 0.94f, 1f);
            GUI.Label(new Rect(x + 20f, y + 72f, w - 40f, 24f), "— 밤하늘을 꿰매는 마법소녀 인형술사 · STAGE 1 —", _centerStyle);

            // Live 128px Magical Girl Portrait Emblem + Stage Preview blurb
            float midY = y + 106f;
            Texture2D portrait = _player.ActivePortraitTexture;
            if (portrait != null)
            {
                DrawOrnatePixelPanel(new Rect(x + 34f, midY, 84f, 84f), new Color(0.11f, 0.09f, 0.24f, 1f), new Color(1f, 0.58f, 0.94f), new Color(1f, 0.88f, 0.42f));
                GUI.DrawTexture(new Rect(x + 38f, midY + 4f, 76f, 76f), portrait, ScaleMode.ScaleToFit, true);
            }

            _boldStyle.fontSize = 13;
            _boldStyle.alignment = TextAnchor.UpperLeft;
            _boldStyle.normal.textColor = new Color(0.95f, 0.96f, 1f);
            GUI.Label(new Rect(x + 132f, midY + 6f, w - 156f, 76f),
                "WAVE 1~2 도심 옥상 전투\n→ 고층 와이어 활강 & 2.5D 네온 브릿지 (회복 물약!)\n→ 거대 보스 [NIGHTMARE MARIONETTE EMPRESS]", _boldStyle);

            // START GAME & CONTROLS Pixel Buttons
            float btnY = y + 206f;
            Rect startRect = new Rect(x + (w - 280f) * 0.5f, btnY, 280f, 44f);
            Color startCol = Color.Lerp(new Color(0.24f, 0.14f, 0.42f, 1f), new Color(0.36f, 0.16f, 0.50f, 1f), glow);
            DrawOrnatePixelPanel(startRect, startCol, new Color(1f, 0.86f, 0.34f), Color.white);
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = new Color(1f, 0.96f, 0.72f);
            if (GUI.Button(startRect, "▶  게임 시작 (START GAME)", _centerStyle))
            {
                var cb = _onStartGameClicked;
                HideTitleScreen();
                cb?.Invoke();
                return;
            }

            Rect ctrlRect = new Rect(x + (w - 220f) * 0.5f, btnY + 54f, 220f, 32f);
            DrawOrnatePixelPanel(ctrlRect, new Color(0.10f, 0.13f, 0.26f, 0.96f), new Color(0.45f, 0.94f, 1f), new Color(0.75f, 0.96f, 1f));
            _centerStyle.fontSize = 12;
            _centerStyle.normal.textColor = new Color(0.82f, 0.96f, 1f);
            if (GUI.Button(ctrlRect, _showControlsOnTitle ? "▲ 조작법 닫기" : "★ 조작법 보기 (CONTROLS)", _centerStyle))
            {
                _showControlsOnTitle = !_showControlsOnTitle;
            }

            if (_showControlsOnTitle)
            {
                Rect guideRect = new Rect(x + 28f, btnY + 96f, w - 56f, 114f);
                DrawOrnatePixelPanel(guideRect, new Color(0.05f, 0.05f, 0.13f, 0.96f), new Color(0.40f, 0.46f, 0.72f), new Color(0.45f, 0.94f, 1f));
                _smallStyle.fontSize = 12;
                _smallStyle.alignment = TextAnchor.UpperLeft;
                _smallStyle.normal.textColor = new Color(0.92f, 0.95f, 1f);
                GUI.Label(new Rect(guideRect.x + 14f, guideRect.y + 10f, guideRect.width - 28f, guideRect.height - 16f),
                    "• 이동 / 점프: A·D / Space   (2.5D 네온 브릿지: W·S 앞뒤 이동)\n" +
                    "• 와이어 스윙 / 짚: 마우스 조준 + Q (홀드=스윙 / 탭=짚)\n" +
                    "• 공격 / 탄환 패링: J / 좌클릭   |   대시 & 저스트 회피: C / Shift\n" +
                    "• 실 포획→투척 & 리코셰: U / 우클릭   |   필살기: R (100%)   |   변신: T · BGM: M", _smallStyle);
            }
        }

        private void DrawUltimateBackdrop()
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.02f, 0.12f, _ultimateDimAlpha * 0.72f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);

            // Animated golden & magenta cosmic speed-bars across top & bottom letterbox!
            float barH = 44f * _ultimateDimAlpha;
            GUI.color = new Color(0.03f, 0.01f, 0.08f, 0.95f * _ultimateDimAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, barH), _whiteTex);
            GUI.DrawTexture(new Rect(0, Screen.height - barH, Screen.width, barH), _whiteTex);

            GUI.color = new Color(1.0f, 0.84f, 0.30f, 0.92f * _ultimateDimAlpha);
            GUI.DrawTexture(new Rect(0, barH, Screen.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(0, Screen.height - barH - 3f, Screen.width, 3f), _whiteTex);

            // Radiant horizontal silk light streaks shooting across the dark sky!
            float t = Time.unscaledTime * 18f;
            for (int i = 0; i < 8; i++)
            {
                float sy = ((i * 137f + t * 14f) % (Screen.height - barH * 2f)) + barH;
                float sw = 180f + (i % 3) * 140f;
                float sx = ((t * (240f + i * 35f) + i * 290f) % (Screen.width + sw)) - sw;
                GUI.color = (i % 2 == 0)
                    ? new Color(1f, 0.84f, 0.34f, 0.36f * _ultimateDimAlpha)
                    : new Color(1f, 0.48f, 0.92f, 0.32f * _ultimateDimAlpha);
                GUI.DrawTexture(new Rect(sx, sy, sw, 2f), _whiteTex);
            }
            GUI.color = prev;
        }

        private void DrawVictoryBanner()
        {
            float w = Mathf.Min(560f, Screen.width - 60f);
            float h = 86f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.22f;

            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.08f, 0.06f, 0.18f, 0.92f), new Color(1f, 0.86f, 0.30f), Color.white);
            GUI.DrawTexture(new Rect(x + 18f, y + 32f, 22f, 22f), _starIconTex);
            GUI.DrawTexture(new Rect(x + w - 40f, y + 32f, 22f, 22f), _starIconTex);

            _titleLogoStyle.fontSize = 28;
            _titleLogoStyle.normal.textColor = new Color(1f, 0.90f, 0.38f);
            GUI.Label(new Rect(x, y + 10f, w, 40f), _victoryTitle, _titleLogoStyle);
            _titleLogoStyle.fontSize = 36;

            _centerStyle.fontSize = 13;
            _centerStyle.normal.textColor = new Color(0.84f, 0.96f, 1f);
            GUI.Label(new Rect(x + 20f, y + 52f, w - 40f, 24f), _victorySub, _centerStyle);
        }

        private void DrawHeroStatusPanel()
        {
            float x = 16f;
            float y = 14f;

            Color frameAccent = _player.IsSilkGaugeFull
                ? Color.Lerp(new Color(1f, 0.84f, 0.28f), new Color(1f, 0.52f, 0.94f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                : (_player.IsTransformed ? new Color(0.45f, 0.94f, 1.0f) : new Color(0.74f, 0.78f, 0.94f));

            // Ornate Pixel Portrait Frame with Golden Corner Rivets
            DrawOrnatePixelPanel(new Rect(x, y, 92f, 92f), new Color(0.06f, 0.06f, 0.16f, 0.94f), frameAccent, new Color(1f, 0.88f, 0.42f));
            Texture2D portrait = _player.ActivePortraitTexture;
            if (portrait != null)
            {
                GUI.DrawTexture(new Rect(x + 5f, y + 5f, 82f, 82f), portrait, ScaleMode.ScaleToFit, true);
            }

            // Ornate Status Bar Container
            float px = x + 100f;
            float panelW = 322f;
            DrawOrnatePixelPanel(new Rect(px, y, panelW, 92f), new Color(0.06f, 0.06f, 0.16f, 0.90f), new Color(0.36f, 0.44f, 0.70f, 0.96f), frameAccent);

            // Row 1: Pixel Hearts + Numeric HP + Form Tag
            int curHp = _player.CurrentHp;
            int maxHp = Mathf.Max(1, _player.MaxHp);
            float hx = px + 11f;
            float hy = y + 9f;
            for (int i = 0; i < maxHp; i++)
            {
                GUI.DrawTexture(new Rect(hx + i * 20f, hy, 16f, 16f), i < curHp ? _heartFullTex : _heartEmptyTex, ScaleMode.ScaleToFit, true);
            }

            _boldStyle.fontSize = 12;
            _boldStyle.alignment = TextAnchor.MiddleRight;
            _boldStyle.normal.textColor = curHp <= 1 ? new Color(1f, 0.35f, 0.42f) : Color.white;
            GUI.Label(new Rect(px + 10f, hy - 1f, panelW - 22f, 18f),
                $"HP {curHp}/{maxHp}  ·  {(_player.IsTransformed ? "MAGICAL" : "NORMAL")}", _boldStyle);

            // Row 2: Smooth Hero HP Bar with delayed drain
            float hp01 = Mathf.Clamp01(curHp / (float)maxHp);
            DrawPixelMeter(new Rect(px + 11f, y + 30f, panelW - 22f, 13f), hp01, _heroHpDrain,
                hp01 > 0.45f ? new Color(1.0f, 0.30f, 0.62f, 1f) : new Color(1.0f, 0.20f, 0.24f, 1f),
                new Color(1.0f, 0.94f, 0.65f, 0.95f));

            // Row 3: Silk Star Icon + Ultimate Gauge (0% -> 100% READY [R])
            bool ready = _player.IsSilkGaugeFull;
            float pulse = ready ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11f)) : 0f;
            GUI.DrawTexture(new Rect(px + 10f, y + 47f, 16f, 16f), _starIconTex, ScaleMode.ScaleToFit, true);
            Rect silkRect = new Rect(px + 30f, y + 48f, panelW - 41f, 14f);
            Color silkCol = ready
                ? Color.Lerp(new Color(1.0f, 0.84f, 0.28f, 1f), new Color(1.0f, 0.50f, 0.96f, 1f), pulse)
                : new Color(0.32f, 0.90f, 1.0f, 1f);
            DrawPixelMeter(silkRect, _heroSilkSmooth, _heroSilkSmooth, silkCol, Color.white);

            _smallStyle.fontSize = 10;
            _smallStyle.alignment = TextAnchor.MiddleCenter;
            _smallStyle.normal.textColor = (ready || _heroSilkSmooth > 0.35f) ? new Color(0.05f, 0.04f, 0.12f) : new Color(0.92f, 0.97f, 1f);
            GUI.Label(silkRect, ready ? "★ SILK FINALE READY — [R] 필살기! ★" : $"SILK GAUGE  {Mathf.RoundToInt(_heroSilkSmooth * 100f)}%", _smallStyle);

            // Row 4: Dash Wing Icon + State + BGM
            GUI.DrawTexture(new Rect(px + 10f, y + 68f, 16f, 16f), _wingIconTex, ScaleMode.ScaleToFit, true);
            string stateTag = _player.IsPerfectDodging ? "WITCH-TIME!"
                : (_player.IsPullingLight ? "PUPPET HOLD [우클릭=투척]"
                : (_player.IsRicochetWindow ? "RICOCHET AIM!"
                : (_player.IsSwinging ? $"SWING {Mathf.RoundToInt(_player.SwingTension * 100f)}%"
                : $"DASH {_player.AirDashesRemaining}/{_player.MaxAirDashes}")));
            bool bgmMuted = MagicalGirl2DBgm.Instance != null && MagicalGirl2DBgm.Instance.IsMuted;

            _smallStyle.fontSize = 11;
            _smallStyle.alignment = TextAnchor.MiddleLeft;
            _smallStyle.normal.textColor = new Color(0.76f, 0.94f, 1.0f);
            GUI.Label(new Rect(px + 30f, y + 67f, panelW - 118f, 18f), $"{stateTag} · {_player.CurrentSpeed:F0}u/s", _smallStyle);

            _smallStyle.alignment = TextAnchor.MiddleRight;
            _smallStyle.normal.textColor = bgmMuted ? new Color(0.62f, 0.64f, 0.72f) : new Color(1.0f, 0.88f, 0.48f);
            GUI.Label(new Rect(px + panelW - 92f, y + 67f, 81f, 18f), bgmMuted ? "[M] BGM OFF" : "[M] BGM ON", _smallStyle);
        }

        private void DrawStyleRankBadge()
        {
            int hits = _player.TotalChainHits;
            int kos = _player.TotalShatters;
            string rank = (hits >= 14 || kos >= 6) ? "SSS"
                : (hits >= 10 || kos >= 4) ? "SS"
                : (hits >= 7 || kos >= 3) ? "S"
                : (hits >= 4 || kos >= 2) ? "A"
                : (hits >= 2 || kos >= 1) ? "B" : "C";

            Color rankCol = rank switch
            {
                "SSS" => new Color(1.0f, 0.86f, 0.24f),
                "SS" => new Color(1.0f, 0.46f, 0.90f),
                "S" => new Color(0.42f, 0.96f, 1.0f),
                "A" => new Color(0.58f, 1.0f, 0.62f),
                "B" => new Color(0.78f, 0.84f, 1.0f),
                _ => new Color(0.68f, 0.72f, 0.84f)
            };

            float bounce = _rankBounceTimer > 0f ? (1f + Mathf.Sin((_rankBounceTimer / 0.24f) * Mathf.PI) * 0.22f) : 1f;
            float boxW = 172f;
            float boxH = 76f;
            float rx = Screen.width - boxW - 16f;
            float ry = 40f;

            DrawOrnatePixelPanel(new Rect(rx, ry, boxW, boxH), new Color(0.06f, 0.06f, 0.16f, 0.88f), rankCol, Color.white);

            _rankStyle.fontSize = Mathf.RoundToInt(30 * bounce);
            _rankStyle.normal.textColor = rankCol;
            GUI.Label(new Rect(rx + 10f, ry + 3f, 84f, 46f), rank, _rankStyle);

            _boldStyle.fontSize = 12;
            _boldStyle.alignment = TextAnchor.UpperRight;
            _boldStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(rx + 80f, ry + 10f, 80f, 20f), hits > 0 ? $"{hits} HITS" : "READY", _boldStyle);

            _smallStyle.fontSize = 11;
            _smallStyle.alignment = TextAnchor.LowerRight;
            _smallStyle.normal.textColor = new Color(0.78f, 0.92f, 1f);
            GUI.Label(new Rect(rx + 10f, ry + 50f, boxW - 22f, 20f), $"AIR {_player.CurrentNoFloorAirTime:F1}s  ·  KO {kos}", _smallStyle);
        }

        private void DrawObjectiveBanner()
        {
            float w = 410f;
            float h = string.IsNullOrEmpty(_objectiveSub) ? 36f : 54f;
            float x = (Screen.width - w) * 0.5f;
            float y = 14f;

            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.06f, 0.06f, 0.16f, 0.90f), _objectiveAccent, new Color(1f, 0.88f, 0.42f));
            _centerStyle.fontSize = 13;
            _centerStyle.fontStyle = FontStyle.Bold;
            _centerStyle.normal.textColor = _objectiveAccent;
            GUI.Label(new Rect(x + 10f, y + 6f, w - 20f, 22f), _objectiveTitle, _centerStyle);

            if (!string.IsNullOrEmpty(_objectiveSub))
            {
                _centerStyle.fontSize = 11;
                _centerStyle.fontStyle = FontStyle.Normal;
                _centerStyle.normal.textColor = new Color(0.92f, 0.95f, 1f);
                GUI.Label(new Rect(x + 10f, y + 27f, w - 20f, 20f), _objectiveSub, _centerStyle);
            }
        }

        private void DrawNavEdgeArrow()
        {
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7.5f);
            float bounce = Mathf.Sin(Time.unscaledTime * 7.5f) * 6f * _navArrowDir;
            float w = 236f;
            float h = 44f;
            float y = Screen.height * 0.44f;
            float x = _navArrowDir > 0 ? (Screen.width - w - 22f + bounce) : (22f + bounce);

            Color border = new Color(_navArrowColor.r, _navArrowColor.g, _navArrowColor.b, pulse);
            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.07f, 0.06f, 0.18f, 0.92f), border, Color.white);
            _centerStyle.fontSize = 14;
            _centerStyle.fontStyle = FontStyle.Bold;
            _centerStyle.normal.textColor = border;
            GUI.Label(new Rect(x + 8f, y, w - 16f, h), _navArrowLabel, _centerStyle);
        }

        private void DrawBossHpBar()
        {
            float w = Mathf.Min(650f, Screen.width - 100f);
            float h = 48f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 20f;

            Color accent = _bossStaggered
                ? new Color(1.0f, 0.86f, 0.25f)
                : (_bossShielded ? new Color(0.55f, 0.92f, 1.0f) : new Color(1.0f, 0.26f, 0.44f));

            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.07f, 0.04f, 0.13f, 0.95f), accent, new Color(1f, 0.86f, 0.34f));
            GUI.DrawTexture(new Rect(x + 11f, y + 6f, 16f, 16f), _crownIconTex, ScaleMode.ScaleToFit, true);

            string tag = _bossStaggered ? "  [STAGGERED! 2x DMG]"
                : (_bossShielded ? "  [SHIELD — 경량 적을 실로 투척해 파괴!]" : "");
            _boldStyle.fontSize = 12;
            _boldStyle.alignment = TextAnchor.MiddleLeft;
            _boldStyle.normal.textColor = accent;
            GUI.Label(new Rect(x + 32f, y + 5f, w - 44f, 18f), _bossName + tag, _boldStyle);

            DrawPixelMeter(new Rect(x + 12f, y + 25f, w - 24f, 15f), _bossHp01, _bossHpDrain01,
                _bossStaggered ? new Color(1.0f, 0.78f, 0.22f) : new Color(0.95f, 0.18f, 0.36f),
                new Color(1.0f, 0.92f, 0.65f));
        }

        private void DrawStatusToast(string msg)
        {
            float w = Mathf.Min(540f, Screen.width - 40f);
            float h = 28f;
            float x = 16f;
            float y = 114f;

            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.06f, 0.06f, 0.16f, 0.84f), new Color(1f, 0.86f, 0.42f, 0.9f), Color.white);
            _smallStyle.fontSize = 12;
            _smallStyle.alignment = TextAnchor.MiddleLeft;
            _smallStyle.normal.textColor = new Color(1f, 0.95f, 0.68f);
            GUI.Label(new Rect(x + 12f, y, w - 24f, h), msg, _smallStyle);
        }

        private void DrawCutInBanner()
        {
            float u = 1f - Mathf.Clamp01(_cutInTimer / Mathf.Max(0.1f, _cutInDuration));
            float slide = u < 0.14f
                ? Mathf.SmoothStep(0f, 1f, u / 0.14f)
                : (u > 0.80f ? Mathf.SmoothStep(1f, 0f, (u - 0.80f) / 0.20f) : 1f);

            float bannerH = 128f;
            float y = Screen.height * 0.35f;
            float offsetX = (1f - slide) * -Screen.width * 0.62f;

            Color prev = GUI.color;
            GUI.color = new Color(0.06f, 0.03f, 0.16f, 0.90f * slide);
            GUI.DrawTexture(new Rect(0f, y, Screen.width, bannerH), _whiteTex);
            GUI.color = new Color(_cutInAccent.r, _cutInAccent.g, _cutInAccent.b, 0.98f * slide);
            GUI.DrawTexture(new Rect(0f, y, Screen.width, 4f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, y + bannerH - 4f, Screen.width, 4f), _whiteTex);
            GUI.color = prev;

            float contentX = Screen.width * 0.15f + offsetX;
            if (_cutInPortrait != null)
            {
                DrawOrnatePixelPanel(new Rect(contentX, y + 8f, 112f, 112f), new Color(0.10f, 0.07f, 0.22f, 0.96f * slide), _cutInAccent, Color.white);
                GUI.DrawTexture(new Rect(contentX + 6f, y + 14f, 100f, 100f), _cutInPortrait, ScaleMode.ScaleToFit, true);
                contentX += 128f;
            }

            _cutInTitleStyle.normal.textColor = new Color(0.05f, 0.02f, 0.12f, 0.9f * slide);
            GUI.Label(new Rect(contentX + 3f, y + 23f, Screen.width * 0.65f, 48f), _cutInTitle, _cutInTitleStyle);
            _cutInTitleStyle.normal.textColor = new Color(_cutInAccent.r, _cutInAccent.g, _cutInAccent.b, slide);
            GUI.Label(new Rect(contentX, y + 20f, Screen.width * 0.65f, 48f), _cutInTitle, _cutInTitleStyle);

            _boldStyle.fontSize = 15;
            _boldStyle.alignment = TextAnchor.UpperLeft;
            _boldStyle.normal.textColor = new Color(1f, 1f, 1f, slide);
            GUI.Label(new Rect(contentX + 2f, y + 74f, Screen.width * 0.65f, 28f), _cutInSub, _boldStyle);
        }

        private void DrawResultOverlay()
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.03f, 0.09f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _whiteTex);
            GUI.color = prev;

            float w = 480f;
            float h = 316f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;
            Color accent = _resultCleared ? new Color(1f, 0.86f, 0.30f) : new Color(1f, 0.32f, 0.42f);

            DrawOrnatePixelPanel(new Rect(x, y, w, h), new Color(0.07f, 0.07f, 0.18f, 0.96f), accent, Color.white);

            _cutInTitleStyle.alignment = TextAnchor.MiddleCenter;
            _cutInTitleStyle.normal.textColor = accent;
            GUI.Label(new Rect(x, y + 20f, w, 46f), _resultCleared ? "STAGE 1 CLEAR!!" : "STAGE FAILED", _cutInTitleStyle);
            _cutInTitleStyle.alignment = TextAnchor.UpperLeft;

            _rankStyle.fontSize = 48;
            _rankStyle.alignment = TextAnchor.MiddleCenter;
            _rankStyle.normal.textColor = accent;
            GUI.Label(new Rect(x, y + 68f, w, 58f), $"RANK  {_resultRank}", _rankStyle);
            _rankStyle.alignment = TextAnchor.MiddleLeft;

            _centerStyle.fontSize = 14;
            _centerStyle.fontStyle = FontStyle.Normal;
            _centerStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x + 24f, y + 134f, w - 48f, 100f), _resultDetails, _centerStyle);

            Rect btnRect = new Rect(x + (w - 220f) * 0.5f, y + h - 60f, 220f, 40f);
            DrawOrnatePixelPanel(btnRect, new Color(0.18f, 0.24f, 0.46f, 1f), accent, Color.white);
            _centerStyle.fontStyle = FontStyle.Bold;
            if (GUI.Button(btnRect, "▶ 다시 플레이 (RETRY)", _centerStyle))
            {
                _onRetryClicked?.Invoke();
            }
        }

        // ======================================================================
        // ORNATE PIXEL-ART PANEL & ICON HELPERS
        // ======================================================================

        private void DrawOrnatePixelPanel(Rect rect, Color fill, Color border, Color rivetCol)
        {
            Color prev = GUI.color;
            // 1. Crisp 2px dark-ink outer pixel contour
            GUI.color = new Color(0.04f, 0.02f, 0.10f, 0.98f);
            GUI.DrawTexture(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), _whiteTex);
            // 2. Colored luminous pixel border
            GUI.color = border;
            GUI.DrawTexture(rect, _whiteTex);
            // 3. Inner deep pixel panel body
            Rect inner = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            GUI.color = fill;
            GUI.DrawTexture(inner, _whiteTex);
            // 4. Subtle 2px top pixel highlight sheen
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, 2f), _whiteTex);
            // 5. Crisp 4x4 ornate corner pixel rivets!
            GUI.color = rivetCol;
            const float rv = 4f;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rv, rv), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x + rect.width - rv, rect.y, rv, rv), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - rv, rv, rv), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x + rect.width - rv, rect.y + rect.height - rv, rv, rv), _whiteTex);
            GUI.color = prev;
        }

        private void DrawPixelMeter(Rect rect, float value01, float drain01, Color fillCol, Color drainCol)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.03f, 0.08f, 1f);
            GUI.DrawTexture(rect, _whiteTex);
            Rect inner = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            GUI.color = new Color(0.14f, 0.13f, 0.24f, 1f);
            GUI.DrawTexture(inner, _whiteTex);

            if (drain01 > value01 + 0.005f)
            {
                GUI.color = drainCol;
                GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(drain01), inner.height), _whiteTex);
            }
            if (value01 > 0.001f)
            {
                float fw = inner.width * Mathf.Clamp01(value01);
                GUI.color = fillCol;
                GUI.DrawTexture(new Rect(inner.x, inner.y, fw, inner.height), _whiteTex);
                GUI.color = new Color(1f, 1f, 1f, 0.36f);
                GUI.DrawTexture(new Rect(inner.x, inner.y, fw, 2f), _whiteTex);
            }
            GUI.color = prev;
        }

        private void EnsureStyles()
        {
            if (_boldStyle != null) return;
            _boldStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 13 };
            _smallStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 11 };
            _rankStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 30, alignment = TextAnchor.MiddleLeft };
            _centerStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 13, alignment = TextAnchor.MiddleCenter };
            _cutInTitleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 34, alignment = TextAnchor.UpperLeft };
            _titleLogoStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 36, alignment = TextAnchor.MiddleCenter };
        }

        private void BuildPixelTextures()
        {
            _whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _whiteTex.filterMode = FilterMode.Point;
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();

            _heartFullTex = CreatePixelIcon(new[] {
                "................", "..OOOO....OOOO..", ".OFFFFO..OFFFFO.", "OFHHFFFOOFFFFFFO",
                "OFHFFFFFFFFFFFFO", "OFFFFFFFFFFFFFFO", "OFFFFFFFFFFFFFFO", ".OFFFFFFFFFFFFO.",
                "..OFFFFFFFFFFO..", "...OFFFFFFFFO...", "....OFFFFFFO....", ".....OFFFFO.....",
                "......OFFO......", ".......OO.......", "................", "................"
            }, new Color(1f, 0.28f, 0.56f), new Color(1f, 0.86f, 0.94f));

            _heartEmptyTex = CreatePixelIcon(new[] {
                "................", "..OOOO....OOOO..", ".OFFFFO..OFFFFO.", "OFFFFFFOOFFFFFFO",
                "OFFFFFFFFFFFFFFO", "OFFFFFFFFFFFFFFO", "OFFFFFFFFFFFFFFO", ".OFFFFFFFFFFFFO.",
                "..OFFFFFFFFFFO..", "...OFFFFFFFFO...", "....OFFFFFFO....", ".....OFFFFO.....",
                "......OFFO......", ".......OO.......", "................", "................"
            }, new Color(0.20f, 0.18f, 0.32f, 0.72f), new Color(0.30f, 0.28f, 0.44f, 0.72f));

            _starIconTex = CreatePixelIcon(new[] {
                ".......OO.......", "......OHFO......", "......OHFO......", ".....OHFFFO.....",
                ".OOOOOHFFFOOOOO.", "OHHHHFFFFFFFHHHO", ".OFFFFFFFFFFFFO.", "..OFFFFFFFFFFO..",
                "...OFFFFFFFFO...", "...OFFFFFFFFO...", "..OFFFFOOFFFFO..", "..OFFFO..OFFFO..",
                ".OFFFO....OFFFO.", ".OOOO......OOOO.", "................", "................"
            }, new Color(1f, 0.84f, 0.26f), new Color(1f, 0.98f, 0.76f));

            _wingIconTex = CreatePixelIcon(new[] {
                "..........OOOO..", "........OOHFFFO.", "......OOHFFFFFO.", "....OOHFFFFFFO..",
                "...OHFFFFFFFO...", "..OHFFFFFFFO....", ".OFFFFFFFOO.....", ".OFFFFFFO.......",
                "..OFFFFFOO......", "..OFFFFFO.......", "...OFFFFO.......", "....OFFO........",
                "....OOO.........", "................", "................", "................"
            }, new Color(0.42f, 0.94f, 1f), new Color(0.92f, 1f, 1f));

            _crownIconTex = CreatePixelIcon(new[] {
                "................", ".......OO.......", "..OO..OHFO..OO..", ".OHFO.OHFO.OHFO.",
                ".OFFOOHFFFOOFFO.", ".OFFFFFFFFFFFFO.", ".OFFFFRFFRFFFFO.", ".OFFFFFFFFFFFFO.",
                "..OFFFFFFFFFFO..", "..OOHHHHHHHHOO..", "..OFFFFFFFFFFO..", "..OOOOOOOOOOOO..",
                "................", "................", "................", "................"
            }, new Color(1f, 0.80f, 0.22f), new Color(1f, 0.96f, 0.68f));
        }

        private static Texture2D CreatePixelIcon(string[] map, Color fill, Color hi)
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color outline = new Color(0.07f, 0.04f, 0.14f, 1f);
            Color ruby = new Color(1f, 0.20f, 0.36f, 1f);
            for (int y = 0; y < 16; y++)
            {
                string row = map[15 - y];
                for (int x = 0; x < 16; x++)
                {
                    char c = row[x];
                    tex.SetPixel(x, y, c == 'O' ? outline : (c == 'F' ? fill : (c == 'H' ? hi : (c == 'R' ? ruby : Color.clear))));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}

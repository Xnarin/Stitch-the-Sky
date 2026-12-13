using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicalGirl2D
{
    /// <summary>
    /// Dual-Hand Puppeteer Magic Wire Action Controller (Sanabi x Attack on Titan x Spider-Man).
    /// - Movement Hand (Mouse + Q): Shoot -> Lock -> Momentum-Preserving Pendulum Swing / ODM Zip.
    /// - Combat Hand (J/LClick, U/RClick): Works SIMULTANEOUSLY while swinging!
    /// - Light Enemy (U/RClick): Yank enemy straight into your aerial combo!
    /// - Heavy Enemy (U/RClick): ODM Zip-Approach yourself onto the heavy enemy with exit hang-time!
    /// - No Free Flight/Hover: Pure momentum, temporary gravity relief on aerial attacks, and refreshable Air Dash!
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Animator))]
    public class MagicalGirl2DController : MonoBehaviour
    {
        public enum ViewAngle { Angle45 = 0, Side = 1, Front = 2, Back45 = 3, Back = 4 }

        [Header("Animator Override Controllers (Auto-Wired by Setup Tool — Full 8-Dir)")]
        public RuntimeAnimatorController before45deg;
        public RuntimeAnimatorController beforeSide;
        public RuntimeAnimatorController beforeFront;
        public RuntimeAnimatorController beforeBack45;
        public RuntimeAnimatorController beforeBack;
        public RuntimeAnimatorController after45deg;
        public RuntimeAnimatorController afterSide;
        public RuntimeAnimatorController afterFront;
        public RuntimeAnimatorController afterBack45;
        public RuntimeAnimatorController afterBack;

        [Header("128px Pixel-Art HUD Portraits (Auto-Wired by Setup Tool)")]
        public Texture2D portraitBeforeDefault;
        public Texture2D portraitBeforeHappy;
        public Texture2D portraitBeforeAngry;
        public Texture2D portraitBeforeSurprised;
        public Texture2D portraitBeforeSad;
        public Texture2D portraitBeforeSparkle;
        public Texture2D portraitBeforeWink;
        public Texture2D portraitAfterDefault;
        public Texture2D portraitAfterHappy;
        public Texture2D portraitAfterAngry;
        public Texture2D portraitAfterSurprised;
        public Texture2D portraitAfterSad;
        public Texture2D portraitAfterSparkle;
        public Texture2D portraitAfterWink;

        [Header("Initial State & View")]
        [Tooltip("Enable in Aerial Combat Test Scene to start already Transformed.")]
        public bool startTransformed = false;
        [SerializeField] private ViewAngle currentAngle = ViewAngle.Angle45;
        [SerializeField] private bool spritesFaceLeftByDefault = true;

        [Header("1. Ground & Momentum-Preserving Air Physics")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 5.4f;
        [SerializeField] private float jumpVelocity = 7.4f;
        [SerializeField] private float groundGravity = 2.15f;
        [SerializeField] private float airAcceleration = 22f;
        [SerializeField] private float airMaxControlSpeed = 5.6f;
        [SerializeField] private float maxPreservedAirSpeed = 16.5f;
        [SerializeField] private float airMomentumDrag = 0.35f;

        [Header("2. Grappling Swing, Tension Overdrive & ODM Zip (Sanabi / AOT Feel)")]
        [SerializeField] private float wireAnchorMaxRange = 11.5f;
        [SerializeField] private float wireShootLockTime = 0.085f;
        [SerializeField] private float swingTapThreshold = 0.17f;
        [SerializeField] private float swingPumpAccel = 20.5f;
        [SerializeField] private float swingReelSpeed = 4.8f;
        [SerializeField] private float swingReelBoostAccel = 10.0f;
        [SerializeField] private float swingMinLength = 1.25f;
        [SerializeField] private float swingMaxLength = 11.0f;
        [SerializeField] private float swingReleaseBoostMul = 1.18f;
        [SerializeField] private float swingOverdriveBoostMul = 1.35f;
        [SerializeField] private float swingJumpBoostY = 6.6f;
        [SerializeField] private float wireZipSpeed = 16.0f;
        [SerializeField] private float wireZipArriveVaultY = 5.6f;

        [Header("3. Aerial Combo & Fall-Arrest Hang-Time (No Upward Climb!)")]
        [SerializeField] private float groundAttackDuration = 0.50f;
        [SerializeField] private float airAttackDuration = 0.32f;
        [SerializeField] private float airAttackCancelableAfter = 0.14f;
        [SerializeField] private float airComboResetWindow = 0.85f;
        [SerializeField] private float airAttackGravityScale = 0.14f;
        [SerializeField] private float airAttackMaxFallSpeed = 0.45f;
        [SerializeField] private int maxAirComboBeforeWireRefresh = 3;
        [SerializeField] private float combatSlashRange = 4.9f;

        [Header("4. Asymmetric Wire Pull & Sanabi Heavy Ricochet Slow-Mo")]
        [SerializeField] private float wirePullRange = 8.8f;
        [SerializeField] private float lightPullDuration = 0.36f;
        [SerializeField] private float lightEnemyPullSpeed = 18.5f;
        [SerializeField] private float lightPullHoldDistance = 1.35f;
        [SerializeField] private float heavyApproachSpeed = 20.0f;
        [SerializeField] private float heavyApproachStopDist = 1.25f;
        [SerializeField] private float heavyApproachTimeout = 0.55f;
        [SerializeField] private float ricochetWindowDuration = 0.38f;
        [SerializeField] private float ricochetSlowMoScale = 0.28f;
        [SerializeField] private float ricochetLaunchSpeed = 14.5f;

        [Header("4B. Puppeteer Grab & Throw (Inspector Tunable)")]
        [SerializeField] private float puppetHoldMaxDuration = 1.65f;
        [SerializeField] private float puppetThrowSpeed = 21.5f;
        [SerializeField] private float puppetThrowAssistAngleDeg = 30f;
        [SerializeField] private float puppetThrowAssistRange = 15.5f;
        [SerializeField] private int puppetCrashDamage = 3;
        [SerializeField] private float puppetCrashAoeRadius = 3.2f;

        [Header("5. Refreshable Air / Ground Dash & Juice (Hitstop / Shake)")]
        [SerializeField] private float dashSpeed = 12.0f;
        [SerializeField] private float dashDuration = 0.21f;
        [SerializeField] private float dashCooldown = 0.30f;
        [SerializeField] private int maxAirDashes = 1;
        [SerializeField] private bool refreshAirDashOnAnchor = true;
        [SerializeField] private bool refreshAirDashOnEnemyHit = true;
        [SerializeField] private float normalHitstopSec = 0.032f;
        [SerializeField] private float heavyHitstopSec = 0.062f;

        [Header("6. Player HP, Hurt, Invincibility & Perfect Dodge (Inspector Tunable)")]
        [SerializeField] private int maxPlayerHp = 5;
        [SerializeField] private float invincibilityDuration = 1.15f;
        [SerializeField] private float perfectDodgeSlowMoDuration = 0.28f;
        [SerializeField] private float perfectDodgeTimeScale = 0.26f;
        [SerializeField] private float perfectDodgeCooldown = 0.45f;
        [SerializeField] private float slashDeflectRadius = 2.65f;

        [Header("7. Alley Z-Depth & Misc Timings")]
        [SerializeField] private float alleyDepthSpeed = 2.8f;
        [SerializeField] private float alleyDepthRunSpeed = 4.6f;
        [SerializeField] private float hurtDuration = 0.42f;
        [SerializeField] private float downDuration = 1.15f;
        [SerializeField] private float victoryDuration = 0.95f;
        [SerializeField] private float transformPhaseDuration = 0.78f;

        [Header("Ground Detection & HUD")]
        [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.02f);
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.34f, 0.08f);
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField] private bool showDebugHud = true;

        // Animator parameter hashes
        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashVelocityY = Animator.StringToHash("VelocityY");
        private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashIsFlying = Animator.StringToHash("IsFlying");
        private static readonly int HashIsMovingAir = Animator.StringToHash("IsMovingAir");
        private static readonly int HashIsSwinging = Animator.StringToHash("IsSwinging");
        private static readonly int HashIsZipping = Animator.StringToHash("IsZipping");
        private static readonly int HashIsWallSliding = Animator.StringToHash("IsWallSliding");
        private static readonly int HashAttack = Animator.StringToHash("Attack");
        private static readonly int HashAirAttack = Animator.StringToHash("AirAttack");
        private static readonly int HashWirePull = Animator.StringToHash("WirePull");
        private static readonly int HashWireShoot = Animator.StringToHash("WireShoot");
        private static readonly int HashDash = Animator.StringToHash("Dash");
        private static readonly int HashHurt = Animator.StringToHash("Hurt");
        private static readonly int HashDown = Animator.StringToHash("Down");
        private static readonly int HashVictory = Animator.StringToHash("Victory");
        private static readonly int HashTransform = Animator.StringToHash("Transform");
        private static readonly int HashJump = Animator.StringToHash("Jump");
        private static readonly int HashLand = Animator.StringToHash("Land");

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Animator _anim;
        private MagicWireRenderer _wireRenderer;
        private PixelAfterimageTrail _afterimage;
        private PuppeteerActionTrails _actionTrails;
        private MagicalGirl2DCamera _camCtrl;
        private MagicalGirl2DAudio _audio;
        private MagicalGirl2DVfx _vfx;
        private SpriteRenderer _flashOverlay;

        private WireDummyTarget[] _allDummies;
        private WireDummyTarget _highlightedDummy;
        private WireAnchorPoint[] _allAnchors;
        private WireAnchorPoint _aimedAnchor;
        private WireAnchorPoint _attachedAnchor;
        private AlleyDepthZone[] _allAlleys;
        private AlleyDepthZone _activeAlley;

        private bool _isTransformed;
        private bool _isGrounded;
        private bool _wasGrounded;
        private bool _facingRight = true;
        private bool _isBusy; // Full-body lock (Transform / Hurt / Down / Victory / Dash / GroundAttack)
        private bool _isTransformingAnim;
        private bool _isDashing;
        private float _lastAirVy;

        // --- Player HP, Invincibility & Perfect Dodge ---
        private Vector3 _spawnPos;
        private int _currentHp = 5;
        private float _invincibilityTimer;
        private float _evadeGraceTimer;
        private float _perfectDodgeTimer;
        private float _perfectDodgeCooldownTimer;
        private int _perfectDodgeCount;
        private float _damageVignetteAlpha;
        private float _dodgeVignetteAlpha;
        private Texture2D _vignettePixelTex;

        // --- Movement Wire (Channel A) ---
        private bool _isShootingWire;
        private float _wireShootTimer;
        private bool _isSwinging;
        private bool _isZipping;
        private bool _swingButtonHeld;
        private bool _swingReleasedDuringShoot;
        private float _swingHoldTimer;
        private float _swingRopeLength;
        private float _swingTension;
        private float _zipTimer;

        // --- Simultaneous Combat Hand & Sanabi Ricochet Slow-Mo ---
        private bool _isCombatHandActive;
        private float _combatHandTimer;
        private float _combatHandDuration;
        private float _airGravityReliefTimer;
        private int _airComboStep;
        private int _airComboUsedInChain;
        private float _airComboDecayTimer;
        private bool _isApproachingHeavy;
        private WireDummyTarget _heavyApproachTarget;
        private float _heavyApproachTimer;
        private bool _isRicochetWindow;
        private float _ricochetTimer;
        private bool _isPullingLight;
        private WireDummyTarget _lightPullTarget;
        private float _lightPullTimer;

        // --- Hitstop, Dash & Arcade Telemetry ---
        private float _hitstopRemaining;
        private int _airDashesRemaining;
        private float _dashCooldownTimer;
        private float _airTime;
        private float _currentNoFloorAirTime;
        private float _bestNoFloorAirTime;
        private int _totalChainHits;
        private int _totalShatters;
        private float _chainDisplayTimer;

        // --- Visuals & HUD ---
        private float _currentVisualTilt;
        private bool _wasInAlleyDepth;
        private ViewAngle _savedStreetAngle = ViewAngle.Angle45;
        private string _statusMessage = "";
        private float _statusTimer;
        private string _portraitMood = "Default";
        private float _portraitMoodTimer;
        private float _silkGauge = 35f; // Starts with 35% charge so players see the Silk Gauge right away!
        private bool _isUltimateActive;
        private bool _inputLocked;
        private MagicalGirl2DBgm _bgm;
        private MagicalGirl2DHud _hud;

        public bool IsInputLocked { get => _inputLocked; set => _inputLocked = value; }

        public event System.Action<Vector3, float, int> OnUltimateStrikeWorld; // (origin, radius, damage) for Boss hook!
        public event System.Action OnPlayerDefeated; // Hooked by Stage1Director for Game Over / Retry modal!

        public void HealPlayer(int amount)
        {
            if (_currentHp <= 0) return;
            int prev = _currentHp;
            _currentHp = Mathf.Clamp(_currentHp + Mathf.Max(1, amount), 1, MaxHp);
            int gained = _currentHp - prev;
            SetPortraitMood("SmileHappy", 1.1f);
            ShowStatus(gained > 0 ? $"★ 마력 회복 물약! HP +{gained} 회복! ({_currentHp}/{MaxHp})" : "★ HP가 이미 가득 찼습니다! (+실 게이지 25%)");
            if (gained == 0) AddSilkGauge(25f);
        }

        public void PlayVictoryCelebrationPose()
        {
            _inputLocked = true;
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            _rb.linearVelocity = new Vector2(0f, Mathf.Max(0f, _rb.linearVelocity.y * 0.2f));
            _anim.SetTrigger(HashVictory);
            SetPortraitMood("WinkLeft", 4.0f);
            if (_vfx != null)
            {
                Vector3 c = transform.position + Vector3.up * 0.62f;
                _vfx.SpawnMagicCircle(c, new Color(1f, 0.88f, 0.34f, 1f), 2.8f, 0.65f, 180f, transform);
                _vfx.SpawnShockwaveRing(c, new Color(0.45f, 0.96f, 1f, 1f), 3.4f, 0.42f);
            }
            if (_actionTrails != null)
            {
                _actionTrails.PulseRibbon(1.8f, new Color(1f, 0.86f, 0.32f, 1f));
            }
        }

        public bool IsShootingWire => _isShootingWire;
        public bool IsSwinging => _isSwinging;
        public bool IsZipping => _isZipping || _isApproachingHeavy;
        public bool IsTransformed => _isTransformed;
        public bool IsAlive => _currentHp > 0;
        public int CurrentHp => _currentHp;
        public int MaxHp => Mathf.Max(1, maxPlayerHp);
        public int AirDashesRemaining => _airDashesRemaining;
        public int MaxAirDashes => maxAirDashes;
        public int TotalChainHits => _totalChainHits;
        public int TotalShatters => _totalShatters;
        public int PerfectDodgeCount => _perfectDodgeCount;
        public float CurrentNoFloorAirTime => _currentNoFloorAirTime;
        public float BestNoFloorAirTime => _bestNoFloorAirTime;
        public float CurrentSpeed => _rb != null ? _rb.linearVelocity.magnitude : 0f;
        public float SwingTension => _swingTension;
        public bool IsPullingLight => _isPullingLight;
        public bool IsApproachingHeavy => _isApproachingHeavy;
        public bool IsPerfectDodging => _perfectDodgeTimer > 0f;
        public bool IsRicochetWindow => _isRicochetWindow;
        public float SilkGauge01 => Mathf.Clamp01(_silkGauge / 100f);
        public bool IsSilkGaugeFull => _silkGauge >= 99.5f;
        public string StatusMessage => _statusMessage;
        public Texture2D ActivePortraitTexture => GetActivePortraitTexture();
        public WireDummyTarget HighlightedDummy => _highlightedDummy;
        public bool IsEvading => _isDashing || _isShootingWire || _isZipping || _isApproachingHeavy || _evadeGraceTimer > 0f;
        public AlleyDepthZone ActiveAlley => _activeAlley;

        public void AddSilkGauge(float amount)
        {
            _silkGauge = Mathf.Clamp(_silkGauge + amount, 0f, 100f);
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            _wireRenderer = GetComponent<MagicWireRenderer>();
            _afterimage = GetComponent<PixelAfterimageTrail>();
            if (_afterimage == null) _afterimage = gameObject.AddComponent<PixelAfterimageTrail>();
            _actionTrails = GetComponent<PuppeteerActionTrails>();
            if (_actionTrails == null) _actionTrails = gameObject.AddComponent<PuppeteerActionTrails>();

            if (_wireRenderer != null)
            {
                _wireRenderer.OnCombatSlashImpact += HandleCombatSlashImpact;
            }

            _rb.freezeRotation = true;
            _rb.gravityScale = groundGravity;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _isTransformed = startTransformed;
            _airDashesRemaining = maxAirDashes;
            _spawnPos = transform.position;
            _currentHp = Mathf.Max(1, maxPlayerHp);
            _vignettePixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _vignettePixelTex.SetPixel(0, 0, Color.white);
            _vignettePixelTex.Apply();

            CreateFlashOverlay();
            ApplyActiveController(resetToIdle: true);
            UpdateFacingSprite();
        }

        private void Start()
        {
            _allAnchors = FindObjectsByType<WireAnchorPoint>();
            _allAlleys = FindObjectsByType<AlleyDepthZone>();
            _allDummies = FindObjectsByType<WireDummyTarget>();
            _camCtrl = FindAnyObjectByType<MagicalGirl2DCamera>();
            _audio = MagicalGirl2DAudio.EnsureInstance();
            _vfx = MagicalGirl2DVfx.EnsureInstance();
            _bgm = MagicalGirl2DBgm.EnsureInstance();
            _hud = MagicalGirl2DHud.EnsureInstance(this);
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (_audio != null) { _audio.SetSwingTensionHum(0f, false); _audio.SetBulletTimeAudio(false); }
            if (_vfx != null) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);
        }

        private void OnDestroy()
        {
            if (_wireRenderer != null) _wireRenderer.OnCombatSlashImpact -= HandleCombatSlashImpact;
            Time.timeScale = 1f;
            if (_audio != null) { _audio.SetSwingTensionHum(0f, false); _audio.SetBulletTimeAudio(false); }
            if (_vfx != null) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);
        }

        private void HandleCombatSlashImpact(WireDummyTarget target, bool isFinisher, bool defeated)
        {
            Vector3 hitPos = target != null ? target.AttachCenterWorld : (transform.position + Vector3.up * 0.55f);
            Vector2 hitDir = new Vector2(_facingRight ? 1f : -1f, 0.22f);

            if (_vfx != null)
            {
                _vfx.SpawnHitSparks(hitPos, hitDir, target != null && target.IsHeavy, isFinisher || defeated);
            }

            if (defeated)
            {
                _totalShatters++;
                _airComboUsedInChain = 0;
                if (refreshAirDashOnEnemyHit) _airDashesRemaining = maxAirDashes;
                TriggerHitstop(heavyHitstopSec * 1.15f);
                if (_audio != null) _audio.PlayShatter(target != null && target.IsHeavy);
                if (_vfx != null)
                {
                    Color ringCol = (target != null && target.IsHeavy)
                        ? new Color(1f, 0.78f, 0.28f, 1f)
                        : new Color(0.65f, 0.96f, 1f, 1f);
                    _vfx.SpawnShockwaveRing(hitPos, ringCol, (target != null && target.IsHeavy) ? 3.1f : 2.3f, 0.28f);
                }
                TriggerCameraPunch(hitDir, (target != null && target.IsHeavy) ? -1.45f : -1.05f, 0.58f);
                ShowStatus(target != null && target.IsHeavy ? "HEAVY SHATTER!! (Dash & Combo Refreshed!)" : "TARGET SHATTERED!");
            }
            else if (isFinisher)
            {
                TriggerHitstop(heavyHitstopSec * 0.85f);
                if (_audio != null) _audio.PlayHitImpact(true, target != null && target.IsHeavy);
                if (_vfx != null) _vfx.SpawnShockwaveRing(hitPos, new Color(1f, 0.86f, 0.42f, 0.92f), 1.85f, 0.22f);
                TriggerCameraPunch(hitDir, -0.78f, 0.38f);
            }
            else
            {
                TriggerHitstop(normalHitstopSec);
                if (_audio != null) _audio.PlayHitImpact(false, target != null && target.IsHeavy);
                TriggerCameraPunch(hitDir, -0.35f, 0.20f);
            }
        }

        private void TriggerHitstop(float duration)
        {
            _hitstopRemaining = Mathf.Max(_hitstopRemaining, duration);
        }

        private void AddCameraShake(float trauma)
        {
            if (_camCtrl == null) _camCtrl = FindAnyObjectByType<MagicalGirl2DCamera>();
            if (_camCtrl != null) _camCtrl.AddShake(trauma);
        }

        private void TriggerCameraPunch(Vector2 kickDir, float zoomPunchDist, float trauma)
        {
            if (_camCtrl == null) _camCtrl = FindAnyObjectByType<MagicalGirl2DCamera>();
            if (_camCtrl != null) _camCtrl.TriggerImpactPunch(kickDir, zoomPunchDist, trauma);
        }

        private void CreateFlashOverlay()
        {
            var go = new GameObject("TransformFlashFX");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.55f, -0.05f);
            _flashOverlay = go.AddComponent<SpriteRenderer>();
            _flashOverlay.sortingOrder = _sr.sortingOrder + 5;
            _flashOverlay.color = new Color(1f, 0.92f, 1f, 0f);

            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float star = Mathf.Pow(Mathf.Abs(dx) + 0.001f, 0.55f) + Mathf.Pow(Mathf.Abs(dy) + 0.001f, 0.55f);
                    float a = Mathf.Clamp01(Mathf.Exp(-r * r * 3.8f) * 0.85f + (star < 0.95f ? 0.95f : 0f));
                    Color c = Color.Lerp(new Color(0.88f, 0.72f, 1.0f, a), new Color(1f, 0.98f, 0.82f, a), Mathf.Clamp01(1f - r));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _flashOverlay.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 42f);
        }

        private void Update()
        {
            // Decay unscaled screen edge flashes & invincibility blink
            if (_damageVignetteAlpha > 0f) _damageVignetteAlpha = Mathf.Max(0f, _damageVignetteAlpha - Time.unscaledDeltaTime * 2.2f);
            if (_dodgeVignetteAlpha > 0f) _dodgeVignetteAlpha = Mathf.Max(0f, _dodgeVignetteAlpha - Time.unscaledDeltaTime * 2.0f);
            if (_perfectDodgeCooldownTimer > 0f) _perfectDodgeCooldownTimer -= Time.unscaledDeltaTime;
            if (_evadeGraceTimer > 0f) _evadeGraceTimer -= Time.unscaledDeltaTime;
            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer -= Time.unscaledDeltaTime;
                if (_sr != null && !_isBusy)
                {
                    float blink = Mathf.PingPong(Time.unscaledTime * 18f, 1f) > 0.45f ? 1f : 0.42f;
                    _sr.color = new Color(1f, 1f, 1f, blink);
                }
                if (_invincibilityTimer <= 0f && _sr != null)
                {
                    _sr.color = Color.white;
                }
            }

            // Manage crisp unscaled Hitstop, Perfect Dodge Slow-Mo & Sanabi Ricochet Bullet-Time TimeScale!
            if (_hitstopRemaining > 0f)
            {
                _hitstopRemaining -= Time.unscaledDeltaTime;
                Time.timeScale = 0.04f;
                if (_hitstopRemaining <= 0f)
                {
                    if (_isRicochetWindow) Time.timeScale = ricochetSlowMoScale;
                    else if (_perfectDodgeTimer > 0f) Time.timeScale = perfectDodgeTimeScale;
                    else Time.timeScale = 1f;
                }
                return;
            }

            if (_perfectDodgeTimer > 0f)
            {
                _perfectDodgeTimer -= Time.unscaledDeltaTime;
                if (!_isRicochetWindow)
                {
                    Time.timeScale = _perfectDodgeTimer > 0f ? perfectDodgeTimeScale : 1f;
                }
            }

            TickTimers();

            var kb = Keyboard.current;
            if (kb == null) return;

            // SANABI HEAVY RICOCHET BULLET-TIME LAUNCH WINDOW!
            if (_isRicochetWindow)
            {
                UpdateRicochetSlowMoWindow(kb);
                return;
            }

            // Live camera angle preview keys (1..5) & 10-point finger debug toggle (G)
            if (kb.digit1Key.wasPressedThisFrame) SetViewAngle(ViewAngle.Angle45);
            else if (kb.digit2Key.wasPressedThisFrame) SetViewAngle(ViewAngle.Side);
            else if (kb.digit3Key.wasPressedThisFrame) SetViewAngle(ViewAngle.Front);
            else if (kb.digit4Key.wasPressedThisFrame) SetViewAngle(ViewAngle.Back45);
            else if (kb.digit5Key.wasPressedThisFrame) SetViewAngle(ViewAngle.Back);

            if (kb.gKey.wasPressedThisFrame && _wireRenderer != null)
            {
                _wireRenderer.ShowDebugDots = !_wireRenderer.ShowDebugDots;
                ShowStatus($"10-Point Fingertip Debug Overlay: {(_wireRenderer.ShowDebugDots ? "ON" : "OFF")}");
            }

            UpdateDummyTargetHighlight();
            UpdateWireAnchorTargeting();
            UpdateAlleyZoneDetection();
            CheckGrounded();

            // Track airtime, landing cushion, and air-resource refreshes!
            if (!_isGrounded)
            {
                _airTime += Time.deltaTime;
                _currentNoFloorAirTime += Time.deltaTime;
                if (_currentNoFloorAirTime > _bestNoFloorAirTime) _bestNoFloorAirTime = _currentNoFloorAirTime;
                _lastAirVy = _rb != null ? _rb.linearVelocity.y : 0f;
            }
            else
            {
                if (!_wasGrounded && _airTime > 0.20f && !_isBusy && !_isSwinging && !_isZipping && !_isApproachingHeavy)
                {
                    float impactSpd = Mathf.Abs(_lastAirVy);
                    _anim.SetTrigger(HashLand);
                    if (_audio != null) _audio.PlayLand(impactSpd);
                    if (_vfx != null) _vfx.SpawnDustPuff(transform.position, impactSpd > 7.5f ? 7 : 4, impactSpd > 7.5f ? 3.2f : 2.1f);
                    if (_camCtrl != null) _camCtrl.TriggerLandingBounce(impactSpd);
                }
                _airTime = 0f;
                _currentNoFloorAirTime = 0f;
                _lastAirVy = 0f;
                _airDashesRemaining = maxAirDashes;
                _airComboUsedInChain = 0;
                _airComboStep = 0;
            }
            _wasGrounded = _isGrounded;

            // Update active Light-Pull & Heavy-Approach ticks (can overlap with swing!)
            UpdateLightPullTick();
            if (_isApproachingHeavy)
            {
                UpdateHeavyApproachTick();
                return;
            }

            // Read movement axes
            float moveX = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;

            float moveY = 0f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveY -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveY += 1f;

            bool runHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            if (_isBusy || _inputLocked)
            {
                SyncAnimatorBasicParams(0f, false);
                return;
            }

            if (kb.mKey.wasPressedThisFrame && _bgm != null)
            {
                _bgm.ToggleMute();
                ShowStatus(_bgm.IsMuted ? "BGM OFF [M]" : "BGM ON [M]");
            }
            if (_bgm != null)
            {
                _bgm.SetSlowMoDuck(_isRicochetWindow || _perfectDodgeTimer > 0f);
            }

            // Read action inputs
            bool qDown = kb.qKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame);
            bool qUp = kb.qKey.wasReleasedThisFrame || (Mouse.current != null && Mouse.current.middleButton.wasReleasedThisFrame);
            bool lmbDown = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool rmbDown = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
            bool attackDown = kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || lmbDown;
            bool pullDown = kb.uKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || rmbDown;
            bool dashDown = kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame || (!_isGrounded && kb.leftShiftKey.wasPressedThisFrame);

            // --- SIGNATURE PUPPETEER ULTIMATE: [R] "STITCH THE SKY: FINALE!" ---
            if (kb.rKey.wasPressedThisFrame && !_isUltimateActive)
            {
                if (IsSilkGaugeFull)
                {
                    StartCoroutine(PuppeteerFinaleRoutine());
                    return;
                }
                else
                {
                    ShowStatus($"실 게이지가 부족합니다 ({Mathf.RoundToInt(_silkGauge)}% / 100%) — 콤보·회피로 충전!");
                }
            }

            // --- CHANNEL B: SIMULTANEOUS COMBAT HAND (WORKS EVEN WHILE SWINGING!) ---
            if (attackDown && CanTriggerCombatHand())
            {
                TriggerCombatAttack();
                if (_isBusy) return; // Ground melee/before attack locks briefly; air/swing attacks do NOT block swing!
            }

            if (pullDown && (CanTriggerCombatHand() || (_isPullingLight && _lightPullTarget != null && _lightPullTarget.IsAlive)))
            {
                if (!_isTransformed)
                {
                    ShowStatus("Wire Pull / Approach is available ONLY after Transforming (Press T)!");
                }
                else
                {
                    TriggerAsymmetricWirePull();
                    if (_isApproachingHeavy) return;
                }
            }

            // --- AIR / GROUND DASH (Can Dash straight out of a Swing or Air Combo!) ---
            if (dashDown && _dashCooldownTimer <= 0f && (_isGrounded || _airDashesRemaining > 0))
            {
                if (_isSwinging || _isShootingWire) StopWireSwing(applyJumpBoost: false);
                if (_isZipping) FinishWireZip(applyVault: false);
                if (!_isGrounded) _airDashesRemaining--;
                StartCoroutine(DoDashRoutine(moveX, moveY));
                return;
            }

            // --- CHANNEL A: SPIDER-MAN / SANABI WIRE SWING (HOLD Q) & ODM ZIP (TAP Q) ---
            if (qDown && !_isShootingWire && !_isSwinging && !_isZipping)
            {
                if (!_isTransformed)
                {
                    ShowStatus("Wire Swing / Zip is available ONLY after Transforming (Press T)!");
                }
                else if (_aimedAnchor != null)
                {
                    BeginWireShootPhase(_aimedAnchor);
                }
                else
                {
                    ShowStatus("Aim mouse near a glowing Building / Streetlight Anchor and press Q!");
                }
            }

            if (_swingButtonHeld && qUp)
            {
                _swingButtonHeld = false;
                if (_isShootingWire)
                {
                    _swingReleasedDuringShoot = true;
                }
                else if (_isSwinging)
                {
                    if (_swingHoldTimer < swingTapThreshold && _attachedAnchor != null)
                    {
                        ConvertSwingToZip();
                    }
                    else
                    {
                        // Momentum-Preserving Release! Keeps 100% of your swing speed!
                        StopWireSwing(applyJumpBoost: false);
                    }
                }
            }

            // Stage 1: Wire Shoot-Out (0.085s)
            if (_isShootingWire)
            {
                _wireShootTimer += Time.deltaTime;
                _swingHoldTimer += Time.deltaTime;
                _rb.gravityScale = 0.35f; // Tiny crisp mid-air hang while firing anchor!
                SyncAnimatorBasicParams(0f, false);

                if (_wireShootTimer >= wireShootLockTime)
                {
                    _isShootingWire = false;
                    if (_attachedAnchor == null)
                    {
                        StopWireSwing(false);
                    }
                    else if (_swingReleasedDuringShoot)
                    {
                        if (_wireRenderer != null) _wireRenderer.TriggerAnchorLockBurst();
                        ConvertSwingToZip();
                    }
                    else
                    {
                        if (_wireRenderer != null) _wireRenderer.TriggerAnchorLockBurst();
                        EngagePendulumSwing();
                    }
                }
                return;
            }

            // Stage 3B: High-Speed ODM Wire Zip
            if (_isZipping)
            {
                UpdateWireZip();
                return;
            }

            // Stage 3A: Pendulum Swing (NOTE: Combat hand already ran above, so she can attack WHILE swinging!)
            if (_isSwinging)
            {
                _swingHoldTimer += Time.deltaTime;
                // Build Sanabi Wire Tension Overdrive from swing speed + W reel-in boost!
                float speedNorm = Mathf.Clamp01((_rb.linearVelocity.magnitude - 4.5f) / 8.5f);
                float chargeRate = (moveY > 0.1f ? 1.45f : 0.65f) * (0.35f + speedNorm);
                _swingTension = Mathf.Clamp01(_swingTension + chargeRate * Time.deltaTime);
                if (_wireRenderer != null) _wireRenderer.SetMovementWireTension(_swingTension);
                if (_swingTension >= 0.72f && _afterimage != null)
                {
                    _afterimage.TriggerBurst(0.06f, isOverdrive: true);
                }
                if (_actionTrails != null)
                {
                    Color ribbonCol = _swingTension >= 0.62f
                        ? new Color(1.0f, 0.86f, 0.32f, 1f)
                        : new Color(0.42f, 0.94f, 1.0f, 1f);
                    _actionTrails.PulseRibbon(0.12f, ribbonCol);
                }

                // W = ODM Reel-In Boost, S = Extend Rope
                if (Mathf.Abs(moveY) > 0.1f)
                {
                    _swingRopeLength = Mathf.Clamp(_swingRopeLength - moveY * swingReelSpeed * Time.deltaTime, swingMinLength, swingMaxLength);
                }
                // Space = Slingshot Launch Boost (Overdrive when tension >= 65%!)
                if (kb.spaceKey.wasPressedThisFrame)
                {
                    StopWireSwing(applyJumpBoost: true);
                    _anim.SetTrigger(HashJump);
                }
                else
                {
                    if (!_isCombatHandActive && Mathf.Abs(_rb.linearVelocity.x) > 0.5f)
                    {
                        _facingRight = _rb.linearVelocity.x > 0f;
                        UpdateFacingSprite();
                    }
                    SyncAnimatorBasicParams(0f, false);
                }
                return;
            }

            // Utility / Showcase keys
            if (kb.tKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
            {
                StartCoroutine(DoTransformRoutine());
                return;
            }
            if (kb.vKey.wasPressedThisFrame && _isGrounded)
            {
                StartCoroutine(DoVictoryRoutine());
                return;
            }
            if (kb.bKey.wasPressedThisFrame)
            {
                StartCoroutine(DoDownRoutine());
                return;
            }
            if (kb.hKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
            {
                TriggerHurt(_facingRight ? -1f : 1f);
                return;
            }

            // Jump (Ground only — No free flight or hover!)
            if (kb.spaceKey.wasPressedThisFrame && _isGrounded)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity);
                _anim.SetTrigger(HashJump);
                if (_audio != null) _audio.PlayJump();
                if (_vfx != null) _vfx.SpawnDustPuff(transform.position, 4, 2.2f);
            }

            // Update facing (unless combat hand just locked facing onto a target)
            if (!_isCombatHandActive && Mathf.Abs(moveX) > 0.05f)
            {
                _facingRight = moveX > 0f;
                UpdateFacingSprite();
            }

            // Temporary gravity relief ONLY during active mid-air attack / pull!
            _rb.gravityScale = (!_isGrounded && _airGravityReliefTimer > 0f) ? airAttackGravityScale : groundGravity;

            // --- MOVEMENT PHYSICS: CRISP GROUND + MOMENTUM-PRESERVING AIR! ---
            float moveZInput = HandleAlleyDepthMovement(moveX, moveY, runHeld, out bool clampedAlleyX);

            if (_isGrounded)
            {
                float targetVx = clampedAlleyX ? 0f : moveX * (runHeld ? runSpeed : walkSpeed);
                float nextVx = Mathf.MoveTowards(_rb.linearVelocity.x, targetVx, 42f * Time.deltaTime);
                _rb.linearVelocity = new Vector2(nextVx, _rb.linearVelocity.y);
            }
            else
            {
                // SANABI / AOT MOMENTUM PRESERVATION!
                // Never clobber high swing/launch speeds! Steer smoothly and gently apply air drag!
                float vx = _rb.linearVelocity.x;
                if (Mathf.Abs(moveX) > 0.05f)
                {
                    bool pushingSameWayOverCap = (Mathf.Sign(moveX) == Mathf.Sign(vx)) && (Mathf.Abs(vx) > airMaxControlSpeed);
                    if (!pushingSameWayOverCap)
                    {
                        vx += moveX * airAcceleration * Time.deltaTime;
                        if (Mathf.Sign(moveX) == Mathf.Sign(vx) && Mathf.Abs(vx) > airMaxControlSpeed && Mathf.Abs(_rb.linearVelocity.x) <= airMaxControlSpeed)
                        {
                            vx = moveX * airMaxControlSpeed;
                        }
                    }
                    else
                    {
                        // Preserve high swing speed with ultra-light drag while holding forward!
                        vx *= (1f - airMomentumDrag * 0.35f * Time.deltaTime);
                    }
                }
                else
                {
                    vx *= (1f - airMomentumDrag * Time.deltaTime);
                }
                vx = Mathf.Clamp(vx, -maxPreservedAirSpeed, maxPreservedAirSpeed);
                _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);
            }

            float totalMoveMag = Mathf.Max(Mathf.Abs(moveX), Mathf.Abs(moveZInput));
            float normSpeed = totalMoveMag > 0.05f ? (runHeld ? 1.0f : 0.5f) : 0f;
            SyncAnimatorBasicParams(normSpeed, false);
        }

        private void TickTimers()
        {
            if (_statusTimer > 0f)
            {
                _statusTimer -= Time.deltaTime;
                if (_statusTimer <= 0f) _statusMessage = "";
            }
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
            if (_portraitMoodTimer > 0f)
            {
                _portraitMoodTimer -= Time.deltaTime;
                if (_portraitMoodTimer <= 0f) _portraitMood = "Default";
            }
            if (_airGravityReliefTimer > 0f) _airGravityReliefTimer -= Time.deltaTime;
            if (_airComboDecayTimer > 0f)
            {
                _airComboDecayTimer -= Time.deltaTime;
                if (_airComboDecayTimer <= 0f) _airComboStep = 0;
            }
            if (_chainDisplayTimer > 0f)
            {
                _chainDisplayTimer -= Time.deltaTime;
                if (_chainDisplayTimer <= 0f) _totalChainHits = 0;
            }
            if (_isCombatHandActive)
            {
                _combatHandTimer += Time.deltaTime;
                if (_combatHandTimer >= _combatHandDuration)
                {
                    _isCombatHandActive = false;
                }
            }
        }

        // ======================================================================
        // CHANNEL B: SIMULTANEOUS COMBAT HAND (SLASH / AIR COMBO / LIGHT PULL / HEAVY APPROACH)
        // ======================================================================

        private bool CanTriggerCombatHand()
        {
            if (!_isCombatHandActive) return true;
            return _combatHandTimer >= airAttackCancelableAfter;
        }

        private void TriggerCombatAttack()
        {
            if (!_isTransformed)
            {
                StartCoroutine(DoBeforeMeleeAttackRoutine());
                return;
            }

            WireDummyTarget target = FindBestCombatTarget(combatSlashRange);
            if (target != null)
            {
                float dx = target.AttachCenterWorld.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.1f) { _facingRight = dx > 0f; UpdateFacingSprite(); }
            }

            // Wire Slash Projectile Deflection! Slicing incoming magic orbs destroys them for sparks & combo!
            Vector3 slashCenter = transform.position + new Vector3(_facingRight ? 0.9f : -0.9f, 0.62f, 0f);
            int deflected = EnemyAttackProjectile.DeflectNear(slashCenter, slashDeflectRadius);
            if (deflected > 0)
            {
                for (int i = 0; i < deflected; i++) RegisterComboHit();
                if (refreshAirDashOnEnemyHit) _airDashesRemaining = maxAirDashes;
                TriggerHitstop(0.032f);
                TriggerCameraPunch(new Vector2(_facingRight ? 1f : -1f, 0.15f), -0.45f, 0.24f);
                ShowStatus(deflected > 1 ? $"MULTI SLASH DEFLECT x{deflected}!!" : "SLASH DEFLECT!!");
            }

            if (_isGrounded && !_isSwinging)
            {
                // Ground Puppeteer Slash
                _isCombatHandActive = true;
                _combatHandTimer = 0f;
                _combatHandDuration = groundAttackDuration;
                _anim.SetTrigger(HashAttack);
                SetPortraitMood("SparkleStar", groundAttackDuration);
                if (_audio != null) _audio.PlaySlashSwing(0);
                if (_vfx != null) _vfx.SpawnSlashArc(transform.position + Vector3.up * 0.62f, _facingRight, 0, false);
                if (_wireRenderer != null)
                    _wireRenderer.BeginWireSlash(_facingRight, target, groundAttackDuration, comboStep: 0);
                if (target != null) RegisterComboHit();
                return;
            }

            // MID-AIR OR MID-SWING AERIAL WIRE COMBO!
            int step = _airComboStep % 3;
            _airComboStep = (step + 1) % 3;
            _airComboDecayTimer = airComboResetWindow;
            _isCombatHandActive = true;
            _combatHandTimer = 0f;
            _combatHandDuration = airAttackDuration;
            SetPortraitMood("SparkleStar", airAttackDuration + 0.15f);

            // Only trigger animation override when NOT mid-swing (while swinging, keep overhead WireSwing pose
            // OR briefly flash AirAttack while movement wire stays visibly locked to her support hand!)
            _anim.SetTrigger(step == 1 ? HashAttack : HashAirAttack);
            if (_audio != null) _audio.PlaySlashSwing(step);
            if (_vfx != null) _vfx.SpawnSlashArc(transform.position + Vector3.up * 0.62f, _facingRight, step, isFinisher: step == 2);

            if (_wireRenderer != null)
            {
                _wireRenderer.BeginWireSlash(_facingRight, target, airAttackDuration, comboStep: step);
            }

            // FALL-ARREST HANG-TIME ONLY (FIX: NEVER climbs upward when attacking in mid-air!)
            if (!_isSwinging && _airComboUsedInChain < maxAirComboBeforeWireRefresh)
            {
                _airComboUsedInChain++;
                _airGravityReliefTimer = airAttackDuration * 0.78f;
                // Arrest downward fall cleanly without adding upward jump lift!
                float clampedVy = Mathf.Clamp(_rb.linearVelocity.y, -airAttackMaxFallSpeed, 0.25f);
                float vx = _rb.linearVelocity.x * 0.88f;
                if (step == 2 && target != null)
                {
                    // Subtle crisp horizontal recoil on 3rd-hit finisher (no upward climb!)
                    vx = (_facingRight ? -2.4f : 2.4f);
                }
                _rb.linearVelocity = new Vector2(vx, clampedVy);
            }

            if (target != null)
            {
                RegisterComboHit();
                if (refreshAirDashOnEnemyHit) _airDashesRemaining = maxAirDashes;
            }
        }

        private void TriggerAsymmetricWirePull()
        {
            // CASE 0: ALREADY HOLDING A CAPTURED LIGHT PUPPET -> HURL IT AT HIGH SPEED (PUPPET THROW!!)!
            if (_isPullingLight && _lightPullTarget != null && _lightPullTarget.IsAlive)
            {
                ThrowHeldPuppet();
                return;
            }

            WireDummyTarget target = FindBestCombatTarget(wirePullRange);
            if (target != null)
            {
                float dx = target.AttachCenterWorld.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.1f) { _facingRight = dx > 0f; UpdateFacingSprite(); }
            }

            // CASE 1: HEAVY ENEMY -> ODM ZIP-APPROACH YOURSELF TO THE HEAVY ENEMY!
            if (target != null && target.IsHeavy)
            {
                if (_isSwinging || _isShootingWire) StopWireSwing(applyJumpBoost: false);
                if (_isZipping) FinishWireZip(applyVault: false);

                _isApproachingHeavy = true;
                _heavyApproachTarget = target;
                _heavyApproachTimer = 0f;
                _rb.gravityScale = 0f;
                _anim.SetBool(HashIsZipping, true);
                SetPortraitMood("SparkleStar", 0.6f);
                if (_audio != null) _audio.PlayHeavyApproach();
                if (_vfx != null) _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.55f, new Color(1f, 0.80f, 0.32f, 0.95f), 1.9f, 0.22f);
                if (_afterimage != null) _afterimage.TriggerBurst(0.45f, isOverdrive: true);
                if (_wireRenderer != null)
                {
                    _wireRenderer.BeginWirePull(_facingRight, target, heavyApproachTimeout);
                }
                ShowStatus("HEAVY LATCH -> 입체기동 돌진!");
                return;
            }

            // CASE 2: LIGHT ENEMY -> CAPTURE & HOLD AS MARIONETTE PUPPET (Press U/RClick again to THROW!)
            // Works EVEN WHILE SWINGING on a building anchor!
            _isCombatHandActive = true;
            _combatHandTimer = 0f;
            _combatHandDuration = 0.22f;
            _anim.SetTrigger(HashWirePull);
            SetPortraitMood("SparkleStar", lightPullDuration + 0.35f);

            if (target != null)
            {
                _isPullingLight = true;
                _lightPullTarget = target;
                _lightPullTimer = puppetHoldMaxDuration;

                if (_wireRenderer != null)
                {
                    _wireRenderer.BeginWirePull(_facingRight, target, puppetHoldMaxDuration);
                }

                // Refresh air combo & dash so grabbing a light enemy extends your no-floor chain!
                _airComboUsedInChain = 0;
                if (refreshAirDashOnEnemyHit) _airDashesRemaining = maxAirDashes;
                if (!_isGrounded && !_isSwinging)
                {
                    _airGravityReliefTimer = lightPullDuration * 0.80f;
                    // Fall-arrest hang-time ONLY (no upward climb!)
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.65f, Mathf.Clamp(_rb.linearVelocity.y, -0.45f, 0.3f));
                }
                if (_audio != null) _audio.PlayLightPull();
                if (_vfx != null)
                {
                    _vfx.SpawnShockwaveRing(target.AttachCenterWorld, new Color(0.95f, 0.72f, 1f, 0.95f), 1.55f, 0.22f);
                    _vfx.SpawnMagicCircle(target.AttachCenterWorld, new Color(0.88f, 0.52f, 1f, 0.92f), 1.65f, 0.34f, 180f);
                }
                TriggerCameraPunch(new Vector2(_facingRight ? -1f : 1f, 0f), -0.35f, 0.18f);
                RegisterComboHit();
                ShowStatus("PUPPET CAPTURED! [U / 우클릭] 마우스 방향으로 적에게 내던지기!");
            }
            else if (_wireRenderer != null)
            {
                _wireRenderer.BeginWirePull(_facingRight, null, lightPullDuration);
            }
        }

        private Vector2 ComputePuppetThrowDirection(out WireDummyTarget snappedTarget)
        {
            snappedTarget = null;
            Vector3 origin = _lightPullTarget != null ? _lightPullTarget.AttachCenterWorld : (transform.position + Vector3.up * 0.58f);
            Vector3 mouseWorld = GetMouseWorldOnPlayerPlane();
            Vector2 rawDir = (Vector2)(mouseWorld - origin);
            if (rawDir.sqrMagnitude < 0.04f) rawDir = new Vector2(_facingRight ? 1f : -1f, 0.15f);
            rawDir.Normalize();

            // Magnetic smart aim-assist toward Heavy Masks (or other enemies) within assist cone!
            if (_allDummies == null || _allDummies.Length == 0) _allDummies = FindObjectsByType<WireDummyTarget>();
            float bestScore = float.MaxValue;
            foreach (var d in _allDummies)
            {
                if (d == null || !d.IsAlive || d == _lightPullTarget || d.IsThrownPuppet) continue;
                Vector2 toEnemy = (Vector2)(d.AttachCenterWorld - origin);
                float dist = toEnemy.magnitude;
                if (dist < 0.4f || dist > puppetThrowAssistRange) continue;

                float ang = Vector2.Angle(rawDir, toEnemy);
                if (ang <= puppetThrowAssistAngleDeg)
                {
                    // Prioritize Heavy Masks slightly for maximum Puppet Crash satisfaction!
                    float weightBonus = d.IsHeavy ? 0.65f : 1.0f;
                    float score = (ang + dist * 1.4f) * weightBonus;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        snappedTarget = d;
                    }
                }
            }

            if (snappedTarget != null)
            {
                return ((Vector2)(snappedTarget.AttachCenterWorld - origin)).normalized;
            }
            return rawDir;
        }

        private void ThrowHeldPuppet()
        {
            WireDummyTarget puppet = _lightPullTarget;
            if (puppet == null || !puppet.IsAlive)
            {
                ReleaseHeldPuppet();
                return;
            }

            Vector2 throwDir = ComputePuppetThrowDirection(out WireDummyTarget snapped);
            if (Mathf.Abs(throwDir.x) > 0.1f) { _facingRight = throwDir.x > 0f; UpdateFacingSprite(); }

            // Release hold & launch puppet on a taut whipping Puppeteer Silk Sling!
            _isPullingLight = false;
            _lightPullTarget = null;
            _lightPullTimer = 0f;
            if (_vfx != null && !_isRicochetWindow) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);

            _isCombatHandActive = true;
            _combatHandTimer = 0f;
            _combatHandDuration = 0.28f;
            _anim.SetTrigger(HashAttack);
            SetPortraitMood("SparkleStar", 0.55f);

            puppet.LaunchAsThrownPuppet(throwDir, puppetThrowSpeed, puppetCrashDamage, puppetCrashAoeRadius, HandlePuppetCrash);
            if (_wireRenderer != null) _wireRenderer.BeginPuppetThrow(_facingRight, puppet, throwDir, 0.42f);

            if (_audio != null) _audio.PlayPuppetThrow();
            if (_vfx != null)
            {
                _vfx.SpawnShockwaveRing(puppet.AttachCenterWorld, new Color(0.95f, 0.52f, 1f, 1f), 1.95f, 0.24f);
                _vfx.SpawnMagicCircle(transform.position + Vector3.up * 0.58f, new Color(0.96f, 0.56f, 1f, 0.95f), 1.85f, 0.30f, 210f, transform);
                _vfx.SpawnSlashArc(transform.position + Vector3.up * 0.58f, _facingRight, 2, false);
            }
            if (PuppeteerActionTrails.Instance != null)
            {
                float throwAng = Mathf.Atan2(throwDir.y, throwDir.x) * Mathf.Rad2Deg;
                PuppeteerActionTrails.Instance.PulseRibbon(0.36f, new Color(1.0f, 0.56f, 0.92f, 1.0f));
                PuppeteerActionTrails.Instance.SpawnSpaceCut(
                    puppet.AttachCenterWorld + (Vector3)(throwDir * 0.95f),
                    throwAng,
                    length: 3.6f,
                    glowColor: new Color(1.0f, 0.72f, 0.95f, 1.0f),
                    duration: 0.22f,
                    maxWidth: 0.18f
                );
            }
            if (_afterimage != null) _afterimage.TriggerBurst(0.20f, isCombat: true);
            TriggerCameraPunch(-throwDir, -0.45f, 0.26f);
            ShowStatus(snapped != null && snapped.IsHeavy ? "PUPPET THROW -> 중량 가면 직격 투척!!" : "PUPPET THROW!!");
        }

        private void HandlePuppetCrash(WireDummyTarget thrown, WireDummyTarget victim, int kills, Vector3 crashPos)
        {
            _totalShatters += Mathf.Max(1, kills);
            _airComboUsedInChain = 0;
            if (refreshAirDashOnEnemyHit) _airDashesRemaining = maxAirDashes;
            for (int i = 0; i < 4; i++) RegisterComboHit();

            TriggerHitstop(0.075f);
            if (_audio != null) _audio.PlayPuppetCrash();
            if (_vfx != null)
            {
                _vfx.SpawnHitSparks(crashPos, Vector2.up, true, true);
                _vfx.SpawnImpactStar(crashPos, new Color(1.0f, 0.84f, 0.30f, 1.0f), 2.85f, 0.28f);
                _vfx.SpawnMagicCircle(crashPos, new Color(1.0f, 0.42f, 0.88f, 0.98f), 2.95f, 0.42f, 220f);
                _vfx.SpawnShockwaveRing(crashPos, new Color(1.0f, 0.32f, 0.78f, 1.0f), 3.65f, 0.34f);
                _vfx.SpawnShockwaveRing(crashPos, new Color(1.0f, 0.88f, 0.30f, 1.0f), 2.55f, 0.26f);
            }
            if (_afterimage != null) _afterimage.TriggerBurst(0.32f, isOverdrive: true);
            Vector2 away = (Vector2)(crashPos - transform.position);
            TriggerCameraPunch(away.sqrMagnitude > 0.01f ? away.normalized : Vector2.right, -1.55f, 0.65f);
            SetPortraitMood("WinkLeft", 0.85f);
            ShowStatus(victim != null && victim.IsHeavy
                ? "PUPPET CRASH!! (중량 가면 대폭발 + 대시/콤보 리셋!)"
                : "PUPPET CRASH!! (연쇄 폭발 +4 COMBO!)");
        }

        private void ReleaseHeldPuppet()
        {
            if (_lightPullTarget != null) _lightPullTarget.OnWireBindRelease();
            _isPullingLight = false;
            _lightPullTarget = null;
            _lightPullTimer = 0f;
            if (_vfx != null && !_isRicochetWindow) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);
        }

        private void UpdateLightPullTick()
        {
            if (!_isPullingLight) return;
            _lightPullTimer -= Time.deltaTime;
            if (_lightPullTimer <= 0f || _lightPullTarget == null || !_lightPullTarget.IsAlive)
            {
                ReleaseHeldPuppet();
                return;
            }

            float dirX = _facingRight ? 1f : -1f;
            Vector3 desiredEnemyCenter = transform.position + new Vector3(dirX * lightPullHoldDistance, 0.58f, 0f);
            _lightPullTarget.PullLightEnemyToward(desiredEnemyCenter, lightEnemyPullSpeed);

            // Show live lavender-gold Puppet Throw Aim Arrow (snaps magenta-gold onto Heavy/enemies!)
            if (_vfx != null && !_isRicochetWindow)
            {
                Vector2 aimDir = ComputePuppetThrowDirection(out WireDummyTarget snapped);
                _vfx.UpdateRicochetAimArrow(_lightPullTarget.AttachCenterWorld, aimDir, true, 1.5f, isPuppetThrow: true, lockedOntoEnemy: snapped != null);
            }
        }

        private void UpdateHeavyApproachTick()
        {
            _heavyApproachTimer += Time.deltaTime;
            if (_heavyApproachTarget == null || _heavyApproachTimer > heavyApproachTimeout)
            {
                FinishHeavyApproach(arrived: false);
                return;
            }

            Vector2 tgt = _heavyApproachTarget.AttachCenterWorld;
            Vector2 delta = tgt - (_rb.position + new Vector2(0f, 0.52f));
            float dist = delta.magnitude;

            if (Mathf.Abs(delta.x) > 0.1f) { _facingRight = delta.x > 0f; UpdateFacingSprite(); }

            if (dist <= heavyApproachStopDist)
            {
                FinishHeavyApproach(arrived: true);
                return;
            }

            _rb.linearVelocity = delta.normalized * heavyApproachSpeed;
            SyncAnimatorBasicParams(0f, false);
        }

        private void FinishHeavyApproach(bool arrived)
        {
            _isApproachingHeavy = false;
            _anim.SetBool(HashIsZipping, false);
            if (_wireRenderer != null) _wireRenderer.CancelCombatWire();

            if (arrived && _heavyApproachTarget != null)
            {
                Vector3 hitPos = _heavyApproachTarget.AttachCenterWorld;
                Vector2 hitDir = new Vector2(_facingRight ? 1f : -1f, 0.2f);
                bool defeated = _heavyApproachTarget.OnWireSlashHit(hitDir, isFinisher: true, damage: 2);
                if (defeated) _totalShatters++;

                // Refresh air combo & dash, trigger heavy crunch hitstop + SANABI SLOW-MO RICOCHET WINDOW!
                _airComboUsedInChain = 0;
                _airComboStep = 0;
                if (refreshAirDashOnEnemyHit) _airDashesRemaining = maxAirDashes;
                _rb.gravityScale = 0f;
                _rb.linearVelocity = Vector2.zero;
                _anim.SetTrigger(HashAirAttack);
                RegisterComboHit();

                TriggerHitstop(heavyHitstopSec);
                if (_audio != null)
                {
                    _audio.PlayHitImpact(true, true);
                    if (defeated) _audio.PlayShatter(true);
                    _audio.PlayRicochetEnter();
                }
                if (_vfx != null)
                {
                    _vfx.SpawnHitSparks(hitPos, hitDir, true, true);
                    _vfx.SpawnShockwaveRing(hitPos, new Color(1f, 0.84f, 0.28f, 1f), 2.85f, 0.28f);
                }
                TriggerCameraPunch(hitDir, -1.35f, 0.58f);

                _isRicochetWindow = true;
                _ricochetTimer = ricochetWindowDuration;
                ShowStatus("SANABI RICOCHET! [WASD/Mouse] + [Space/J] 원하는 방향으로 튕겨 날아가기!");
            }
            else
            {
                _rb.gravityScale = groundGravity;
            }
            _heavyApproachTarget = null;
        }

        private void UpdateRicochetSlowMoWindow(Keyboard kb)
        {
            Time.timeScale = ricochetSlowMoScale;
            _ricochetTimer -= Time.unscaledDeltaTime;

            float mx = 0f, my = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mx -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mx += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) my -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) my += 1f;

            bool fireLaunch = kb.spaceKey.wasPressedThisFrame
                || kb.jKey.wasPressedThisFrame
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

            Vector2 launchDir;
            if (Mathf.Abs(mx) > 0.1f || Mathf.Abs(my) > 0.1f)
            {
                launchDir = new Vector2(mx, my).normalized;
            }
            else
            {
                Vector3 mw = GetMouseWorldOnPlayerPlane();
                Vector2 toMouse = (Vector2)(mw - (transform.position + new Vector3(0f, 0.55f, 0f)));
                launchDir = toMouse.sqrMagnitude > 0.1f ? toMouse.normalized : new Vector2(_facingRight ? 0.7f : -0.7f, 0.7f);
            }

            // Show glowing directional aim arrow during the slow-mo ricochet window!
            if (_vfx != null)
            {
                _vfx.UpdateRicochetAimArrow(transform.position + Vector3.up * 0.55f, launchDir, !fireLaunch && _ricochetTimer > 0f);
            }

            if (fireLaunch || _ricochetTimer <= 0f)
            {
                _isRicochetWindow = false;
                Time.timeScale = 1f;
                _rb.gravityScale = groundGravity;
                if (_vfx != null) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);

                float spd = fireLaunch ? ricochetLaunchSpeed : (ricochetLaunchSpeed * 0.55f);
                if (Mathf.Abs(launchDir.x) > 0.1f) { _facingRight = launchDir.x > 0f; UpdateFacingSprite(); }
                _rb.linearVelocity = launchDir * spd;
                _anim.SetTrigger(HashJump);

                if (fireLaunch)
                {
                    _evadeGraceTimer = Mathf.Max(_evadeGraceTimer, 0.28f);
                    if (_audio != null) _audio.PlayRicochetLaunch();
                    if (_actionTrails != null) _actionTrails.PulseRibbon(0.45f, new Color(1.0f, 0.86f, 0.30f, 1f));
                    if (_vfx != null)
                    {
                        Vector3 fxPos = transform.position + Vector3.up * 0.55f;
                        _vfx.SpawnShockwaveRing(fxPos, new Color(1f, 0.90f, 0.35f, 1f), 2.9f, 0.26f);
                        _vfx.SpawnMagicCircle(fxPos, new Color(1f, 0.86f, 0.32f, 0.96f), 2.25f, 0.34f, 210f, transform);
                        _vfx.SpawnImpactStar(fxPos, new Color(1f, 0.94f, 0.55f, 1f), 2.15f, 0.22f);
                    }
                    TriggerCameraPunch(-launchDir, 0.85f, 0.45f);
                    if (_afterimage != null) _afterimage.TriggerBurst(0.36f, isOverdrive: true);
                    ShowStatus("RICOCHET BOOST!!");
                }
            }
        }

        private void RegisterComboHit()
        {
            _totalChainHits++;
            _chainDisplayTimer = 2.8f;
            AddSilkGauge(8.5f);
        }

        // ======================================================================
        // CHANNEL A: SPIDER-MAN / SANABI SWING & ODM ZIP PHYSICS
        // ======================================================================

        private void FixedUpdate()
        {
            if (!_isSwinging || _attachedAnchor == null) return;

            var kb = Keyboard.current;
            float pumpX = 0f;
            float reelY = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) pumpX -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) pumpX += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) reelY += 1f;
            }

            Vector2 anchor = _attachedAnchor.AnchorWorldPos;
            Vector2 pos = _rb.position;
            Vector2 toPlayer = pos - anchor;
            float dist = toPlayer.magnitude;

            if (dist > 0.05f)
            {
                Vector2 radial = toPlayer / dist;
                Vector2 tangent = new Vector2(-radial.y, radial.x);
                if (tangent.x < 0f) tangent = -tangent;

                // Responsive swing pumping
                if (Mathf.Abs(pumpX) > 0.05f)
                {
                    _rb.linearVelocity += tangent * (pumpX * swingPumpAccel * Time.fixedDeltaTime);
                }

                // AOT ODM Reel-In Acceleration when holding W!
                if (reelY > 0.1f)
                {
                    float tanSign = Mathf.Abs(_rb.linearVelocity.x) > 0.2f ? Mathf.Sign(_rb.linearVelocity.x) : (_facingRight ? 1f : -1f);
                    _rb.linearVelocity += (-radial * 0.65f + tangent * tanSign * 0.75f) * (swingReelBoostAccel * Time.fixedDeltaTime);
                }

                // Taut pendulum arc constraint preserving full tangential speed!
                if (dist >= _swingRopeLength)
                {
                    _rb.position = anchor + radial * _swingRopeLength;
                    float outwardVel = Vector2.Dot(_rb.linearVelocity, radial);
                    if (outwardVel > 0f)
                    {
                        _rb.linearVelocity -= radial * outwardVel;
                    }
                    _rb.linearVelocity *= 0.997f;
                }

                // Cap max speed cleanly
                if (_rb.linearVelocity.magnitude > maxPreservedAirSpeed)
                {
                    _rb.linearVelocity = _rb.linearVelocity.normalized * maxPreservedAirSpeed;
                }
            }
        }

        private void BeginWireShootPhase(WireAnchorPoint anchor)
        {
            _attachedAnchor = anchor;
            _isShootingWire = true;
            _wireShootTimer = 0f;
            _isSwinging = false;
            _isZipping = false;
            _swingButtonHeld = true;
            _swingReleasedDuringShoot = false;
            _swingHoldTimer = 0f;

            // Refresh air combo & air dash on every building wire reconnect!
            _airComboUsedInChain = 0;
            if (refreshAirDashOnAnchor) _airDashesRemaining = maxAirDashes;

            float dx = anchor.AnchorWorldPos.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.12f)
            {
                _facingRight = dx > 0f;
                if (currentAngle == ViewAngle.Back || currentAngle == ViewAngle.Back45)
                {
                    currentAngle = ViewAngle.Angle45;
                    ApplyActiveController(resetToIdle: false);
                }
                UpdateFacingSprite();
            }

            _anim.SetTrigger(HashWireShoot);
            if (_audio != null) _audio.PlayWireShoot();
            if (_wireRenderer != null)
            {
                _wireRenderer.AttachWorldAnchor(anchor.AnchorWorldPos, "right_index", isZip: false, shootDuration: wireShootLockTime);
            }
            anchor.SetState(WireAnchorPoint.VisualState.Attached);
        }

        private void EngagePendulumSwing()
        {
            if (_attachedAnchor == null) return;
            _isSwinging = true;
            _isZipping = false;
            _swingTension = 0f;
            _rb.gravityScale = groundGravity;
            if (_audio != null) _audio.PlayAnchorLatch();
            if (_vfx != null) _vfx.SpawnShockwaveRing(_attachedAnchor.AnchorWorldPos, new Color(0.55f, 0.96f, 1f, 0.95f), 1.45f, 0.18f);
            AddCameraShake(0.16f);

            float dist = Vector2.Distance(_rb.position, (Vector2)_attachedAnchor.AnchorWorldPos);
            _swingRopeLength = Mathf.Clamp(dist * 0.94f, swingMinLength, swingMaxLength);

            if (_isGrounded)
            {
                float dirX = Mathf.Sign(_attachedAnchor.AnchorWorldPos.x - transform.position.x);
                if (Mathf.Abs(_attachedAnchor.AnchorWorldPos.x - transform.position.x) < 0.25f) dirX = _facingRight ? 1f : -1f;
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x + dirX * 3.4f, 4.8f);
            }
        }

        private void StartWireSwing(WireAnchorPoint anchor)
        {
            BeginWireShootPhase(anchor);
            _isShootingWire = false;
            if (_wireRenderer != null) _wireRenderer.TriggerAnchorLockBurst();
            EngagePendulumSwing();
        }

        private void ConvertSwingToZip()
        {
            _isSwinging = false;
            _isZipping = true;
            _zipTimer = 0f;
            _rb.gravityScale = 0f;
            if (_audio != null) _audio.PlayWireZip();
            if (_vfx != null) _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.55f, new Color(0.58f, 0.92f, 1f, 0.90f), 1.7f, 0.22f);
            AddCameraShake(0.20f);
            if (_afterimage != null) _afterimage.TriggerBurst(0.35f, isOverdrive: false);
            if (_wireRenderer != null && _attachedAnchor != null)
            {
                _wireRenderer.AttachWorldAnchor(_attachedAnchor.AnchorWorldPos, "right_index", isZip: true, shootDuration: 0f);
            }
        }

        private void UpdateWireZip()
        {
            _zipTimer += Time.deltaTime;
            if (_attachedAnchor == null || _zipTimer > 0.65f)
            {
                FinishWireZip(applyVault: false);
                return;
            }

            Vector2 targetPos = (Vector2)_attachedAnchor.AnchorWorldPos + new Vector2(0f, -0.32f);
            Vector2 delta = targetPos - _rb.position;
            float dist = delta.magnitude;

            if (Mathf.Abs(delta.x) > 0.1f) { _facingRight = delta.x > 0f; UpdateFacingSprite(); }

            if (dist <= 0.48f)
            {
                FinishWireZip(applyVault: true);
                return;
            }

            _rb.linearVelocity = delta.normalized * wireZipSpeed;
            float nz = Mathf.MoveTowards(transform.position.z, _attachedAnchor.AnchorWorldPos.z, Time.deltaTime * 10f);
            transform.position = new Vector3(transform.position.x, transform.position.y, nz);
            SyncAnimatorBasicParams(0f, false);
        }

        private void FinishWireZip(bool applyVault)
        {
            _isZipping = false;
            _rb.gravityScale = groundGravity;
            if (applyVault)
            {
                float dirX = _facingRight ? 1f : -1f;
                _rb.linearVelocity = new Vector2(dirX * 5.2f, wireZipArriveVaultY);
                _anim.SetTrigger(HashJump);
            }
            if (_attachedAnchor != null)
            {
                _attachedAnchor.SetState(WireAnchorPoint.VisualState.InRange);
                _attachedAnchor = null;
            }
            if (_wireRenderer != null) _wireRenderer.ReleaseWorldAnchor();
        }

        private void StopWireSwing(bool applyJumpBoost)
        {
            _isShootingWire = false;
            _isSwinging = false;
            _swingButtonHeld = false;
            _rb.gravityScale = groundGravity;

            if (applyJumpBoost)
            {
                bool overdrive = _swingTension >= 0.62f;
                float mul = overdrive ? swingOverdriveBoostMul : swingReleaseBoostMul;
                Vector2 v = _rb.linearVelocity;
                v.x = Mathf.Clamp(v.x * mul, -maxPreservedAirSpeed, maxPreservedAirSpeed);
                v.y = Mathf.Max(v.y + (overdrive ? 4.0f : 3.0f), overdrive ? (swingJumpBoostY * 1.15f) : swingJumpBoostY);
                _rb.linearVelocity = v;

                if (_audio != null) _audio.PlaySlingshot(overdrive);
                _evadeGraceTimer = Mathf.Max(_evadeGraceTimer, overdrive ? 0.28f : 0.20f);

                if (overdrive)
                {
                    TriggerHitstop(0.038f);
                    if (_actionTrails != null) _actionTrails.PulseRibbon(0.50f, new Color(1.0f, 0.86f, 0.30f, 1f));
                    if (_vfx != null)
                    {
                        Vector3 fxPos = transform.position + Vector3.up * 0.55f;
                        _vfx.SpawnShockwaveRing(fxPos, new Color(1f, 0.88f, 0.32f, 1f), 2.75f, 0.28f);
                        _vfx.SpawnMagicCircle(fxPos, new Color(1f, 0.88f, 0.35f, 0.95f), 2.10f, 0.32f, 190f, transform);
                    }
                    TriggerCameraPunch(-v, -0.95f, 0.42f);
                    if (_afterimage != null) _afterimage.TriggerBurst(0.42f, isOverdrive: true);
                    ShowStatus("OVERDRIVE SLINGSHOT!!");
                }
                else
                {
                    if (_vfx != null) _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.55f, new Color(0.65f, 0.96f, 1f, 0.88f), 1.65f, 0.20f);
                    TriggerCameraPunch(-v, -0.35f, 0.18f);
                    if (_afterimage != null) _afterimage.TriggerBurst(0.24f, isOverdrive: false);
                }
            }
            _swingTension = 0f;

            if (_attachedAnchor != null)
            {
                _attachedAnchor.SetState(WireAnchorPoint.VisualState.InRange);
                _attachedAnchor = null;
            }
            if (_wireRenderer != null) _wireRenderer.ReleaseWorldAnchor();
        }

        // ======================================================================
        // TARGETING (MOUSE-AWARE BUILDING ANCHORS + LIGHT/HEAVY COMBAT TARGETS)
        // ======================================================================

        private Vector3 GetMouseWorldOnPlayerPlane()
        {
            Camera cam = Camera.main;
            Vector3 fallback = transform.position + new Vector3(_facingRight ? 3.5f : -3.5f, 2.2f, 0f);
            if (cam == null || Mouse.current == null) return fallback;
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane playerPlane = new Plane(Vector3.forward, new Vector3(0f, 0f, transform.position.z));
            return playerPlane.Raycast(ray, out float enter) ? ray.GetPoint(enter) : fallback;
        }

        private void UpdateWireAnchorTargeting()
        {
            if (_allAnchors == null || _allAnchors.Length == 0) return;
            if (!_isTransformed)
            {
                foreach (var a in _allAnchors) if (a != null) a.SetState(WireAnchorPoint.VisualState.Hidden);
                _aimedAnchor = null;
                return;
            }

            Vector3 mouseWorld = GetMouseWorldOnPlayerPlane();
            WireAnchorPoint best = null;
            float bestScore = float.MaxValue;
            Vector3 origin = transform.position + new Vector3(0f, 0.7f, 0f);

            foreach (var a in _allAnchors)
            {
                if (a == null) continue;
                if (a == _attachedAnchor) { a.SetState(WireAnchorPoint.VisualState.Attached); continue; }

                float playerDist = Vector3.Distance(origin, a.AnchorWorldPos);
                bool validHeight = a.AnchorWorldPos.y > transform.position.y + 0.15f;
                if (playerDist <= wireAnchorMaxRange && validHeight)
                {
                    a.SetState(WireAnchorPoint.VisualState.InRange);
                    float mouseDist = Vector2.Distance((Vector2)mouseWorld, (Vector2)a.AnchorWorldPos);
                    float score = mouseDist + playerDist * 0.16f;
                    if (mouseDist < 6.0f && score < bestScore)
                    {
                        bestScore = score;
                        best = a;
                    }
                }
                else
                {
                    a.SetState(WireAnchorPoint.VisualState.Hidden);
                }
            }

            _aimedAnchor = best;
            if (_aimedAnchor != null && _aimedAnchor != _attachedAnchor)
                _aimedAnchor.SetState(WireAnchorPoint.VisualState.Aimed);
        }

        private WireDummyTarget FindBestCombatTarget(float maxRange)
        {
            if (_allDummies == null || _allDummies.Length == 0)
                _allDummies = FindObjectsByType<WireDummyTarget>();

            Vector3 origin = transform.position + new Vector3(0f, 0.55f, 0f);
            Vector3 mouseWorld = GetMouseWorldOnPlayerPlane();
            WireDummyTarget best = null;
            float bestScore = float.MaxValue;

            foreach (var d in _allDummies)
            {
                if (d == null || !d.IsAlive) continue;
                if (Mathf.Abs(d.transform.position.z - transform.position.z) > 2.6f) continue;

                float dist = Vector2.Distance((Vector2)origin, (Vector2)d.AttachCenterWorld);
                if (dist > maxRange) continue;

                float mouseDist = Vector2.Distance((Vector2)mouseWorld, (Vector2)d.AttachCenterWorld);
                float score = dist * 0.55f + mouseDist * 0.45f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = d;
                }
            }
            return best;
        }

        private void UpdateDummyTargetHighlight()
        {
            WireDummyTarget nearest = _isTransformed ? FindBestCombatTarget(wirePullRange) : null;
            if (_highlightedDummy != nearest)
            {
                if (_highlightedDummy != null) _highlightedDummy.SetRangeHighlight(false);
                _highlightedDummy = nearest;
                if (_highlightedDummy != null) _highlightedDummy.SetRangeHighlight(true);
            }
        }

        // ======================================================================
        // ALLEY Z-DEPTH MOVEMENT & FULL-BODY COROUTINES
        // ======================================================================

        private void UpdateAlleyZoneDetection()
        {
            if (_allAlleys == null || _allAlleys.Length == 0) return;
            AlleyDepthZone found = null;
            foreach (var z in _allAlleys)
            {
                if (z != null && z.ContainsEntrance(transform.position)) { found = z; break; }
            }
            if (found != null && _activeAlley == null && transform.position.z < 0.3f)
            {
                ShowStatus("교차로 골목 구역: [W] 안쪽 골목으로 진입 (8방향 이동 + 시점 전환)");
            }
            _activeAlley = found;
        }

        private float HandleAlleyDepthMovement(float moveX, float moveY, bool runHeld, out bool clampedAlleyX)
        {
            clampedAlleyX = false;
            float moveZInput = 0f;

            if (_activeAlley != null && _activeAlley.ContainsEntrance(transform.position))
            {
                if (Mathf.Abs(moveY) > 0.05f)
                {
                    float zSpd = runHeld ? alleyDepthRunSpeed : alleyDepthSpeed;
                    float nextZ = Mathf.Clamp(transform.position.z + moveY * zSpd * Time.deltaTime, _activeAlley.minZ, _activeAlley.maxZ);
                    transform.position = new Vector3(transform.position.x, transform.position.y, nextZ);
                    moveZInput = moveY;
                }

                if (transform.position.z > _activeAlley.minZ + 0.45f)
                {
                    float clampedX = Mathf.Clamp(transform.position.x, _activeAlley.minX + 0.25f, _activeAlley.maxX - 0.25f);
                    if (Mathf.Abs(clampedX - transform.position.x) > 0.001f)
                    {
                        transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
                        clampedAlleyX = true;
                    }
                }

                if (transform.position.z > 0.35f || Mathf.Abs(moveZInput) > 0.1f)
                {
                    if (!_wasInAlleyDepth) { _savedStreetAngle = currentAngle; _wasInAlleyDepth = true; }
                    ViewAngle desiredAngle = currentAngle;
                    if (moveZInput > 0.15f)
                        desiredAngle = Mathf.Abs(moveX) > 0.15f ? ViewAngle.Back45 : ViewAngle.Back;
                    else if (moveZInput < -0.15f)
                        desiredAngle = Mathf.Abs(moveX) > 0.15f ? ViewAngle.Angle45 : ViewAngle.Front;
                    else if (Mathf.Abs(moveX) > 0.15f)
                        desiredAngle = ViewAngle.Angle45;

                    if (desiredAngle != currentAngle)
                    {
                        currentAngle = desiredAngle;
                        ApplyActiveController(resetToIdle: false);
                        UpdateFacingSprite();
                    }
                }
                else if (_wasInAlleyDepth && transform.position.z <= 0.2f)
                {
                    _wasInAlleyDepth = false;
                    if (currentAngle != _savedStreetAngle)
                    {
                        currentAngle = _savedStreetAngle;
                        ApplyActiveController(resetToIdle: false);
                        UpdateFacingSprite();
                    }
                }
            }
            else if (Mathf.Abs(transform.position.z) > 0.005f)
            {
                float nz = Mathf.MoveTowards(transform.position.z, 0f, Time.deltaTime * 6f);
                transform.position = new Vector3(transform.position.x, transform.position.y, nz);
            }

            return moveZInput;
        }

        private void CheckGrounded()
        {
            Vector2 center = (Vector2)transform.position + groundCheckOffset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, groundCheckSize, 0f, groundLayers);
            _isGrounded = false;
            foreach (var h in hits)
            {
                if (h != null && h.gameObject != gameObject && !h.isTrigger)
                {
                    _isGrounded = true;
                    break;
                }
            }
        }

        private void SyncAnimatorBasicParams(float normSpeed, bool movingAir)
        {
            _anim.SetFloat(HashSpeed, normSpeed);
            _anim.SetFloat(HashVelocityY, _rb != null ? _rb.linearVelocity.y : 0f);
            _anim.SetBool(HashIsGrounded, _isGrounded);
            _anim.SetBool(HashIsFlying, false);
            _anim.SetBool(HashIsMovingAir, movingAir);
            _anim.SetBool(HashIsSwinging, _isSwinging);
            _anim.SetBool(HashIsZipping, _isZipping || _isApproachingHeavy);
        }

        private IEnumerator DoBeforeMeleeAttackRoutine()
        {
            _isBusy = true;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.2f, _rb.linearVelocity.y);
            SetPortraitMood("Angry", groundAttackDuration);
            _anim.SetTrigger(HashAttack);
            yield return new WaitForSeconds(groundAttackDuration);
            _isBusy = false;
        }

        private IEnumerator DoDashRoutine(float inputX, float inputY)
        {
            _isBusy = true;
            _isDashing = true;
            _evadeGraceTimer = Mathf.Max(_evadeGraceTimer, dashDuration + 0.10f);
            _dashCooldownTimer = dashCooldown;
            if (Mathf.Abs(inputX) > 0.1f) { _facingRight = inputX > 0f; UpdateFacingSprite(); }

            Vector2 dashDir = new Vector2(Mathf.Abs(inputX) > 0.1f ? Mathf.Sign(inputX) : (_facingRight ? 1f : -1f),
                                          (!_isGrounded && inputY > 0.2f) ? 0.35f : 0f).normalized;
            // Preserve momentum if already moving faster than dashSpeed in same direction!
            float spd = Mathf.Max(dashSpeed, Mathf.Abs(_rb.linearVelocity.x) * 0.92f);
            float savedG = _rb.gravityScale;
            _rb.gravityScale = 0f;
            _rb.linearVelocity = dashDir * spd;
            _anim.SetTrigger(HashDash);
            SetPortraitMood(_isTransformed ? "SparkleStar" : "Angry", dashDuration + 0.15f);
            if (_audio != null) _audio.PlayDash();
            if (_vfx != null) _vfx.SpawnDustPuff(transform.position + Vector3.up * 0.22f, 4, 2.8f);
            TriggerCameraPunch(-dashDir, -0.35f, 0.16f);
            if (_actionTrails != null) _actionTrails.PulseRibbon(dashDuration + 0.18f, new Color(0.95f, 0.50f, 1.0f, 1f));
            if (_afterimage != null) _afterimage.TriggerBurst(dashDuration + 0.08f, isCombat: true);
            yield return new WaitForSeconds(dashDuration);
            _rb.gravityScale = savedG;
            // Keep smooth carry-over momentum after Air Dash!
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * (_isGrounded ? 0.4f : 0.72f), _rb.linearVelocity.y * 0.65f);
            _isDashing = false;
            _isBusy = false;
        }

        private IEnumerator DoVictoryRoutine()
        {
            _isBusy = true;
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _anim.SetTrigger(HashVictory);
            SetPortraitMood(_isTransformed ? "WinkLeft" : "SmileHappy", victoryDuration + 0.4f);
            yield return new WaitForSeconds(victoryDuration);
            _isBusy = false;
        }

        private IEnumerator DoDownRoutine()
        {
            _isBusy = true;
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            _rb.linearVelocity = new Vector2((_facingRight ? -1f : 1f) * 2.2f, 1.8f);
            _anim.SetTrigger(HashDown);
            SetPortraitMood("Sad", downDuration + 0.3f);
            yield return new WaitForSeconds(downDuration);
            _isBusy = false;
        }

        public void TriggerHurt(float knockbackDirX)
        {
            TakeDamage(1, knockbackDirX, transform.position + Vector3.up * 0.55f);
        }

        /// <summary>
        /// Deals combat damage respecting i-frames, triggers Hurt/Down sprites & expressions,
        /// hitstop, camera punch, red screen flash, and smooth rooftop respawn on 0 HP!
        /// </summary>
        public bool TakeDamage(int amount, float knockbackDirX, Vector3 hitPos)
        {
            if (_invincibilityTimer > 0f || _currentHp <= 0 || _isTransformingAnim) return false;

            _currentHp = Mathf.Max(0, _currentHp - Mathf.Max(1, amount));
            _damageVignetteAlpha = 0.62f;
            _totalChainHits = Mathf.Max(0, _totalChainHits - 2);

            if (_audio != null) _audio.PlayPlayerHurt();
            if (_vfx != null) _vfx.SpawnHitSparks(hitPos, new Vector2(knockbackDirX, 0.25f), true, false);
            TriggerHitstop(0.055f);
            TriggerCameraPunch(new Vector2(knockbackDirX, 0.25f), -0.85f, 0.52f);

            if (_currentHp <= 0)
            {
                StartCoroutine(DoDownAndRespawnRoutine(knockbackDirX));
            }
            else
            {
                _invincibilityTimer = invincibilityDuration;
                StartCoroutine(DoHurtRoutine(knockbackDirX));
            }
            return true;
        }

        /// <summary>
        /// SANABI / Bayonetta-style PERFECT DODGE triggered when evading right through an enemy projectile or Heavy pulse!
        /// Grants brief Witch-Time slow-mo, cyan-gold shockwave, full Air Dash + Air Combo refresh, and +3 Style Combo!
        /// </summary>
        public void TriggerPerfectDodge(Vector3 threatPos)
        {
            if (_perfectDodgeCooldownTimer > 0f || _currentHp <= 0) return;

            _perfectDodgeCooldownTimer = perfectDodgeCooldown;
            _perfectDodgeTimer = perfectDodgeSlowMoDuration;
            _invincibilityTimer = Mathf.Max(_invincibilityTimer, 0.55f);
            _dodgeVignetteAlpha = 0.45f;
            _perfectDodgeCount++;

            // Refresh all aerial mobility & reward style combo!
            _airDashesRemaining = maxAirDashes;
            _airComboUsedInChain = 0;
            AddSilkGauge(22f);
            for (int i = 0; i < 3; i++) RegisterComboHit();

            SetPortraitMood("SparkleStar", 0.75f);
            if (_audio != null) _audio.PlayPerfectDodge();
            if (_afterimage != null) _afterimage.TriggerBurst(0.40f, isOverdrive: true);
            if (_vfx != null)
            {
                Vector3 fxPos = transform.position + Vector3.up * 0.55f;
                _vfx.SpawnShockwaveRing(fxPos, new Color(0.45f, 0.96f, 1.0f, 1.0f), 2.55f, 0.28f);
                _vfx.SpawnShockwaveRing(fxPos, new Color(1.0f, 0.90f, 0.35f, 0.95f), 1.85f, 0.22f);
                _vfx.SpawnMagicCircle(fxPos, new Color(0.48f, 0.96f, 1.0f, 0.98f), 2.55f, 0.38f, 200f, transform);
            }
            Vector2 away = (Vector2)(transform.position - threatPos);
            TriggerCameraPunch(away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up, -0.75f, 0.30f);
            ShowStatus($"PERFECT DODGE!! (x{_perfectDodgeCount} · Slow-Mo + Dash & Combo Refreshed!)");
        }

        private IEnumerator DoDownAndRespawnRoutine(float knockbackDirX)
        {
            _isBusy = true;
            _isDashing = false;
            _isRicochetWindow = false;
            _perfectDodgeTimer = 0f;
            Time.timeScale = 1f;
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            if (_vfx != null) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);

            _rb.gravityScale = groundGravity;
            _rb.linearVelocity = new Vector2(knockbackDirX * 3.2f, 2.8f);
            _anim.SetTrigger(HashDown);
            SetPortraitMood("Sad", downDuration + 0.5f);
            ShowStatus("HP 0 -> DOWN! 옥상에서 자동 회복 리스폰...");

            yield return new WaitForSeconds(downDuration + 0.25f);

            // If Stage1Director is active, let it display the Stage Failed / Retry overlay instead of auto-respawning!
            if (OnPlayerDefeated != null)
            {
                EnemyAttackProjectile.ClearAll();
                OnPlayerDefeated.Invoke();
                yield break;
            }

            // Clean seamless respawn on Launch Rooftop with full HP!
            EnemyAttackProjectile.ClearAll();
            transform.position = _spawnPos;
            _rb.linearVelocity = Vector2.zero;
            _currentHp = Mathf.Max(1, maxPlayerHp);
            _invincibilityTimer = invincibilityDuration;
            _airDashesRemaining = maxAirDashes;
            _airComboUsedInChain = 0;
            _totalChainHits = 0;
            _anim.Play("Idle", 0, 0f);
            SetPortraitMood("SmileHappy", 0.9f);
            if (_vfx != null) _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.55f, new Color(0.75f, 0.96f, 1f, 1f), 2.2f, 0.30f);
            if (_audio != null) _audio.PlayTransform(true);
            ShowStatus("HP FULL RECOVERED! 전투 재개!");
            _isBusy = false;
        }

        /// <summary>
        /// Phase 3 "고군분투" Abyss Fall Rescue — safely silk-vaults the player back up onto the latest rooftop checkpoint!
        /// </summary>
        public void RescueToSafeLedge(Vector3 safePos)
        {
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();

            transform.position = safePos;
            _rb.linearVelocity = new Vector2(0f, 3.8f);
            _invincibilityTimer = Mathf.Max(_invincibilityTimer, 1.35f);
            _airDashesRemaining = maxAirDashes;
            _airComboUsedInChain = 0;
            ShowStatus("심연 추락 (-1 HP)! 체크포인트로 긴급 복귀!");
        }

        /// <summary>
        /// Phase 4 Stage 1 Retry Reset — restores full HP, stats, and position cleanly.
        /// </summary>
        public void ResetForStageRetry(Vector3 startPos)
        {
            StopAllCoroutines();
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            Time.timeScale = 1f;
            _isBusy = false;
            _isUltimateActive = false;
            _isTransformingAnim = false;
            _isDashing = false;
            _isRicochetWindow = false;
            _perfectDodgeTimer = 0f;
            _currentHp = Mathf.Max(1, maxPlayerHp);
            _silkGauge = 35f;
            _totalChainHits = 0;
            _totalShatters = 0;
            _perfectDodgeCount = 0;
            _bestNoFloorAirTime = 0f;
            _currentNoFloorAirTime = 0f;
            _airDashesRemaining = maxAirDashes;
            _airComboUsedInChain = 0;
            _invincibilityTimer = 0.8f;
            transform.position = startPos;
            _rb.gravityScale = groundGravity;
            _rb.linearVelocity = Vector2.zero;
            _anim.Play("Idle", 0, 0f);
            SetPortraitMood("Default", 0.2f);
            RefreshCachedSceneRefs();
        }

        public void RefreshCachedSceneRefs()
        {
            _allAnchors = FindObjectsByType<WireAnchorPoint>();
            _allAlleys = FindObjectsByType<AlleyDepthZone>();
            _allDummies = FindObjectsByType<WireDummyTarget>();
        }

        private IEnumerator DoHurtRoutine(float knockbackDirX)
        {
            _isBusy = true;
            _isDashing = false;
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            _rb.gravityScale = groundGravity;
            _rb.linearVelocity = new Vector2(knockbackDirX * 3.0f, 2.4f);
            _anim.SetTrigger(HashHurt);
            SetPortraitMood("Surprised", hurtDuration + 0.30f);

            Color orig = Color.white;
            _sr.color = new Color(1f, 0.52f, 0.52f, 1f);
            yield return new WaitForSeconds(0.11f);
            _sr.color = orig;
            yield return new WaitForSeconds(Mathf.Max(0.05f, hurtDuration - 0.11f));
            _isBusy = false;
        }

        private IEnumerator DoTransformRoutine()
        {
            _isBusy = true;
            _isTransformingAnim = true;
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            _rb.linearVelocity = Vector2.zero;
            float savedGrav = _rb.gravityScale;
            _rb.gravityScale = 0f;

            if (!_isTransformed)
            {
                _invincibilityTimer = Mathf.Max(_invincibilityTimer, 1.35f);
                _anim.SetTrigger(HashTransform);
                if (_audio != null) _audio.PlayTransform(true);
                if (_bgm != null) _bgm.SetSlowMoDuck(true);
                if (_hud != null)
                {
                    _hud.TriggerCutIn(
                        "MAGICAL TRANSFORMATION!!",
                        "별빛 인형술사 각성 · 마법 실 해방!",
                        portraitAfterSparkle ?? portraitAfterDefault,
                        new Color(1.0f, 0.56f, 0.94f, 1f),
                        0.95f
                    );
                }
                if (_actionTrails != null)
                {
                    _actionTrails.PulseRibbon(0.90f, new Color(1.0f, 0.62f, 0.96f, 1f));
                }
                if (_vfx != null)
                {
                    _vfx.SpawnMagicCircle(transform.position + Vector3.up * 0.58f, new Color(0.98f, 0.72f, 1f, 1f), 2.85f, 0.55f, 180f, transform);
                }

                // Brief dramatic slow-mo beat + bullet clear!
                Time.timeScale = 0.34f;
                EnemyAttackProjectile.DeflectNear(transform.position + Vector3.up * 0.58f, 6.5f);
                yield return new WaitForSecondsRealtime(0.42f);
                Time.timeScale = 1.0f;

                StartCoroutine(PulseFlash(0.32f, 2.5f, new Vector3(0f, 0.58f, -0.05f)));
                if (_vfx != null)
                {
                    _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.58f, new Color(0.96f, 0.78f, 1f, 1f), 3.2f, 0.36f);
                    _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.58f, new Color(0.45f, 0.94f, 1f, 1f), 2.4f, 0.28f);
                    _vfx.SpawnMagicCircle(transform.position + Vector3.up * 0.58f, new Color(1.0f, 0.84f, 0.38f, 1f), 2.95f, 0.52f, 200f, transform);
                }
                if (_actionTrails != null)
                {
                    _actionTrails.SpawnSpaceCut(transform.position + Vector3.up * 0.62f, 18f, 4.4f, new Color(1f, 0.66f, 0.95f, 1f), 0.24f, 0.16f);
                    _actionTrails.SpawnSpaceCut(transform.position + Vector3.up * 0.62f, -18f, 4.4f, new Color(0.48f, 0.96f, 1f, 1f), 0.24f, 0.16f);
                }
                EnemyAttackProjectile.DeflectNear(transform.position + Vector3.up * 0.58f, 8.0f);
                TriggerCameraPunch(Vector2.up, -0.95f, 0.32f);

                _isTransformed = true;
                ApplyActiveController(resetToIdle: false);
                _anim.Play("Transform", 0, 0f);
                SetPortraitMood("WinkLeft", transformPhaseDuration + 0.75f);
                yield return new WaitForSecondsRealtime(0.45f);
                if (_bgm != null) _bgm.SetSlowMoDuck(false);
                ShowStatus("★ MAGICAL TRANSFORMATION!! 양손 마법 실 해방!");
            }
            else
            {
                if (_audio != null) _audio.PlayTransform(false);
                StartCoroutine(PulseFlash(0.28f, 1.9f, new Vector3(0f, 0.55f, -0.05f)));
                yield return new WaitForSeconds(0.14f);
                _isTransformed = false;
                ApplyActiveController(resetToIdle: true);
                yield return new WaitForSeconds(0.16f);
                ShowStatus("Returned to Normal Form");
            }

            _rb.gravityScale = savedGrav;
            _isTransformingAnim = false;
            _isBusy = false;
        }

        // ======================================================================
        // PHASE 2: SIGNATURE PUPPETEER ULTIMATE — [R] "STITCH THE SKY: FINALE!"
        // ======================================================================

        public void TriggerUltimateForShowcase()
        {
            if (!_isUltimateActive)
            {
                _silkGauge = 100f;
                StartCoroutine(PuppeteerFinaleRoutine());
            }
        }

        private IEnumerator PuppeteerFinaleRoutine()
        {
            _isUltimateActive = true;
            _isBusy = true;
            _silkGauge = 0f;
            _invincibilityTimer = Mathf.Max(_invincibilityTimer, 1.85f);

            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();

            // Auto-transform if triggered in Normal form!
            if (!_isTransformed)
            {
                _isTransformed = true;
                ApplyActiveController(resetToIdle: false);
            }

            Vector2 savedVel = _rb.linearVelocity;
            float savedGrav = _rb.gravityScale;
            _rb.linearVelocity = new Vector2(savedVel.x * 0.15f, 0f);
            _rb.gravityScale = 0f;
            _anim.SetTrigger(HashWirePull);
            SetPortraitMood("SparkleStar", 1.5f);

            // BEAT 1: Cosmic Sky Dimming + Time-Freeze Cut-In + Giant Cat's-Cradle Silk Lattice!
            Time.timeScale = 0.14f;
            if (_bgm != null) _bgm.SetSlowMoDuck(true);
            if (_audio != null)
            {
                _audio.PlayUltimateClimax();
                _audio.PlayLightPull();
            }
            if (_hud != null)
            {
                _hud.SetUltimateOverlay(0.95f);
                _hud.TriggerCutIn(
                    "STITCH THE SKY!!",
                    "인형술사 오의 · 천공의 진(眞) 실결계",
                    portraitAfterSparkle ?? portraitAfterDefault,
                    new Color(1.0f, 0.84f, 0.28f, 1f),
                    1.15f
                );
            }

            Vector3 heroCenter = transform.position + new Vector3(0f, 0.62f, 0f);
            EnemyAttackProjectile.DeflectNear(heroCenter, 30f);

            if (_vfx != null)
            {
                _vfx.SpawnMagicCircle(heroCenter, new Color(1.0f, 0.84f, 0.30f, 1f), 3.4f, 0.65f, 220f, transform);
                _vfx.SpawnShockwaveRing(heroCenter, new Color(1.0f, 0.56f, 0.94f, 1f), 5.2f, 0.42f);
                _vfx.SpawnShockwaveRing(heroCenter, new Color(0.45f, 0.96f, 1f, 1f), 3.8f, 0.34f);
            }
            if (_actionTrails != null)
            {
                _actionTrails.PulseRibbon(1.45f, new Color(1.0f, 0.84f, 0.28f, 1f));
            }
            TriggerCameraPunch(Vector2.up, -1.65f, 0.48f);

            // Collect ALL alive enemies within 20m and weave a Giant Cat's-Cradle Sky Silk Web!
            _allDummies = FindObjectsByType<WireDummyTarget>();
            var targets = new System.Collections.Generic.List<WireDummyTarget>();
            var webRoot = new GameObject("PuppeteerFinaleSilkWeb");

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var webMat = new Material(sh);
            if (webMat.HasProperty("_BaseColor")) webMat.SetColor("_BaseColor", Color.white);
            if (webMat.HasProperty("_Surface")) webMat.SetFloat("_Surface", 1f);
            if (webMat.HasProperty("_SrcBlend")) webMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (webMat.HasProperty("_DstBlend")) webMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (webMat.HasProperty("_ZWrite")) webMat.SetFloat("_ZWrite", 0f);
            webMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            webMat.EnableKeyword("_ALPHAPREMULTIPLY_OFF");
            webMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            // Giant Sky-Spanning Cat's-Cradle Golden/Cyan/Magenta Silk Rafters across the viewport!
            for (int r = 0; r < 6; r++)
            {
                var rGo = new GameObject($"SkyCradleStrand_{r}");
                rGo.transform.SetParent(webRoot.transform, false);
                var lr = rGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.sharedMaterial = webMat;
                lr.alignment = LineAlignment.TransformZ;
                lr.sortingOrder = 24;
                lr.positionCount = 2;
                lr.startWidth = 0.052f;
                lr.endWidth = 0.052f;
                Color rc = (r % 3 == 0) ? new Color(1f, 0.86f, 0.32f, 0.92f)
                         : (r % 3 == 1 ? new Color(1f, 0.44f, 0.90f, 0.88f) : new Color(0.45f, 0.96f, 1f, 0.88f));
                lr.startColor = rc;
                lr.endColor = rc;
                float yA = heroCenter.y + Mathf.Lerp(-3.8f, 5.2f, r / 5f);
                float yB = heroCenter.y + Mathf.Lerp(5.4f, -3.4f, r / 5f);
                lr.SetPosition(0, new Vector3(heroCenter.x - 13f, yA, -0.07f));
                lr.SetPosition(1, new Vector3(heroCenter.x + 13f, yB, -0.07f));
            }

            foreach (var d in _allDummies)
            {
                if (d == null || !d.IsAlive) continue;
                if (Vector2.Distance(heroCenter, d.AttachCenterWorld) > 20.0f) continue;
                targets.Add(d);
                d.OnWireBindStart();

                for (int s = 0; s < 2; s++)
                {
                    var go = new GameObject($"FinaleSilk_{targets.Count}_{s}");
                    go.transform.SetParent(webRoot.transform, false);
                    var lr = go.AddComponent<LineRenderer>();
                    lr.useWorldSpace = true;
                    lr.sharedMaterial = webMat;
                    lr.alignment = LineAlignment.TransformZ;
                    lr.sortingOrder = 25;
                    lr.positionCount = 12;
                    lr.startWidth = s == 0 ? 0.095f : 0.052f;
                    lr.endWidth = s == 0 ? 0.060f : 0.036f;
                    Color c = s == 0 ? new Color(1.0f, 0.88f, 0.34f, 0.98f) : new Color(1.0f, 0.48f, 0.92f, 0.95f);
                    lr.startColor = c;
                    lr.endColor = c;

                    Vector3 start = heroCenter;
                    Vector3 end = d.AttachCenterWorld;
                    Vector3 mid = (start + end) * 0.5f + new Vector3(0f, s == 0 ? 0.72f : -0.60f, 0f);
                    for (int k = 0; k < 12; k++)
                    {
                        float t = k / 11f;
                        float omt = 1f - t;
                        Vector3 pt = omt * omt * start + 2f * omt * t * mid + t * t * end;
                        pt.z = -0.07f;
                        lr.SetPosition(k, pt);
                    }
                }
            }

            // Dramatic tension hold while Cat's-Cradle web locks the sky!
            yield return new WaitForSecondsRealtime(0.46f);

            // BEAT 2: 2-Wave Multi-Angle Razor Space-Cut Barrage across the entire skyline!
            _anim.SetTrigger(HashAttack);
            if (_actionTrails != null)
            {
                // Grand full-sky X-slashes framing the hero!
                _actionTrails.SpawnSpaceCut(heroCenter + new Vector3(0f, 0.8f, 0f), 19f, 15.0f, new Color(1f, 0.88f, 0.34f, 1f), 0.38f, 0.26f);
                _actionTrails.SpawnSpaceCut(heroCenter + new Vector3(0f, 0.8f, 0f), -21f, 15.0f, new Color(1f, 0.44f, 0.92f, 1f), 0.38f, 0.26f);
            }
            if (targets.Count == 0 && _actionTrails != null)
            {
                Vector3 center = heroCenter + new Vector3(_facingRight ? 3.2f : -3.2f, 0.6f, 0f);
                _actionTrails.SpawnSpaceCut(center, 36f, 8.2f, new Color(0.45f, 0.96f, 1f, 1f), 0.36f, 0.24f);
                if (_vfx != null) _vfx.SpawnImpactStar(center, new Color(1f, 0.84f, 0.30f, 1f), 3.0f, 0.30f);
                if (_audio != null) _audio.PlaySlashSwing(2);
            }
            else
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    var d = targets[i];
                    if (d == null || !d.IsAlive) continue;
                    Vector3 tc = d.AttachCenterWorld;
                    if (_audio != null) _audio.PlaySlashSwing(2);
                    if (_vfx != null)
                    {
                        _vfx.SpawnSlashArc(tc - new Vector3(0.4f, 0f, 0f), (i % 2 == 0), 2, true);
                        _vfx.SpawnImpactStar(tc, new Color(1.0f, 0.84f, 0.30f, 1f), 2.8f, 0.28f);
                    }
                    if (_actionTrails != null)
                    {
                        _actionTrails.SpawnSpaceCut(tc, 28f, 6.2f, new Color(1.0f, 0.86f, 0.32f, 1f), 0.36f, 0.24f);
                        _actionTrails.SpawnSpaceCut(tc, -32f, 6.2f, new Color(1.0f, 0.44f, 0.92f, 1f), 0.36f, 0.24f);
                        _actionTrails.SpawnSpaceCut(tc, 0f, 5.4f, new Color(0.45f, 0.96f, 1f, 1f), 0.32f, 0.18f);
                    }
                    yield return new WaitForSecondsRealtime(0.06f);
                }
            }

            yield return new WaitForSecondsRealtime(0.18f);

            // BEAT 3: ANIME WHITE-GOLD IMPACT FLASH + GRAND SILK SHATTER DETONATION!
            Destroy(webRoot);
            if (_hud != null) _hud.SetUltimateOverlay(0f, whiteFlashAlpha: 0.78f);
            Time.timeScale = 1.0f;
            if (_bgm != null) _bgm.SetSlowMoDuck(false);
            if (_audio != null) _audio.PlayPuppetCrash();
            TriggerCameraPunch(Vector2.down, -1.75f, 0.68f);

            int kills = 0;
            foreach (var d in targets)
            {
                if (d == null || !d.IsAlive) continue;
                d.OnWireBindRelease();
                Vector2 dir = ((Vector2)(d.AttachCenterWorld - heroCenter)).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                bool defeated = d.OnWireSlashHit(dir, isFinisher: true, damage: 9);
                if (defeated) { kills++; _totalShatters++; }
                RegisterComboHit();
                RegisterComboHit();
            }

            // Notify Boss if present!
            OnUltimateStrikeWorld?.Invoke(heroCenter, 22.0f, 11);

            _airDashesRemaining = maxAirDashes;
            _airComboUsedInChain = 0;
            _rb.gravityScale = savedGrav;
            _rb.linearVelocity = new Vector2(savedVel.x * 0.4f, 3.4f);
            _isBusy = false;
            _isUltimateActive = false;

            ShowStatus(kills > 0
                ? $"★ STITCH THE SKY FINALE!! ({kills}체 일제 격파!!)"
                : "★ STITCH THE SKY FINALE!!");
        }

        private IEnumerator PulseFlash(float duration, float maxScale, Vector3 localPos)
        {
            if (_flashOverlay == null) yield break;
            _flashOverlay.transform.localPosition = localPos;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float env = Mathf.Sin(u * Mathf.PI);
                _flashOverlay.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, maxScale, env);
                _flashOverlay.color = new Color(1f, 0.94f, 1f, env * 0.95f);
                yield return null;
            }
            _flashOverlay.color = new Color(1f, 0.94f, 1f, 0f);
        }

        // ======================================================================
        // VISUAL ORIENTATION, PORTRAIT & ARCADE TELEMETRY HUD
        // ======================================================================

        private void LateUpdate()
        {
            UpdateVisualOrientation();

            if (_audio != null)
            {
                _audio.SetSwingTensionHum(_swingTension, _isSwinging);
                _audio.SetBulletTimeAudio(_isRicochetWindow || _perfectDodgeTimer > 0f);
            }

            if (_camCtrl != null)
            {
                bool hasAnchor = _isSwinging && _attachedAnchor != null;
                bool hasTarget = _highlightedDummy != null && _highlightedDummy.IsAlive;
                _camCtrl.SetActionContext(
                    isSwinging: hasAnchor,
                    attachedAnchorPos: hasAnchor ? _attachedAnchor.AnchorWorldPos : transform.position,
                    hasCombatTarget: hasTarget,
                    combatTargetPos: hasTarget ? _highlightedDummy.AttachCenterWorld : transform.position,
                    isRicochetSlowMo: _isRicochetWindow || _perfectDodgeTimer > 0f,
                    isTransforming: _isTransformingAnim
                );
            }
        }

        private void UpdateVisualOrientation()
        {
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            float targetTilt = 0f;
            if (_isSwinging && _attachedAnchor != null)
            {
                Vector2 dir = (Vector2)_attachedAnchor.AnchorWorldPos - _rb.position;
                float angleFromUp = Mathf.Atan2(-dir.x, Mathf.Max(0.2f, dir.y)) * Mathf.Rad2Deg;
                targetTilt = Mathf.Clamp(angleFromUp * 0.62f, -28f, 28f);
            }
            else if (_isZipping || _isApproachingHeavy)
            {
                targetTilt = _facingRight ? -16f : 16f;
            }
            _currentVisualTilt = Mathf.Lerp(_currentVisualTilt, targetTilt, Time.deltaTime * 14f);
            transform.rotation = Quaternion.Euler(0f, camYaw, _currentVisualTilt);
        }

        public void SetViewAngle(ViewAngle angle)
        {
            currentAngle = angle;
            ApplyActiveController(resetToIdle: false);
            UpdateFacingSprite();
            ShowStatus($"Angle: {angle}");
        }

        private void ApplyActiveController(bool resetToIdle)
        {
            RuntimeAnimatorController target = !_isTransformed
                ? currentAngle switch
                {
                    ViewAngle.Side => beforeSide,
                    ViewAngle.Front => beforeFront,
                    ViewAngle.Back45 => beforeBack45,
                    ViewAngle.Back => beforeBack,
                    _ => before45deg
                }
                : currentAngle switch
                {
                    ViewAngle.Side => afterSide,
                    ViewAngle.Front => afterFront,
                    ViewAngle.Back45 => afterBack45,
                    ViewAngle.Back => afterBack,
                    _ => after45deg
                };

            if (target != null && _anim.runtimeAnimatorController != target)
                _anim.runtimeAnimatorController = target;
            if (resetToIdle)
                _anim.Play("Idle", 0, 0f);
        }

        private void UpdateFacingSprite()
        {
            if (currentAngle == ViewAngle.Front || currentAngle == ViewAngle.Back)
                _sr.flipX = false;
            else
                _sr.flipX = spritesFaceLeftByDefault ? _facingRight : !_facingRight;
        }

        private void SetPortraitMood(string mood, float duration)
        {
            _portraitMood = mood;
            _portraitMoodTimer = duration;
        }

        private void ShowStatus(string msg)
        {
            _statusMessage = msg;
            _statusTimer = 2.4f;
        }

        private Texture2D GetActivePortraitTexture()
        {
            string mood = _portraitMood;
            if (_portraitMoodTimer <= 0f)
            {
                if (_isSwinging || _isZipping || _isShootingWire || _isApproachingHeavy) mood = "SparkleStar";
                else if (!_isGrounded && _rb != null && _rb.linearVelocity.y < -4.2f) mood = "Surprised";
                else mood = "Default";
            }

            if (!_isTransformed)
            {
                return mood switch
                {
                    "SmileHappy" => portraitBeforeHappy ?? portraitBeforeDefault,
                    "Angry" => portraitBeforeAngry ?? portraitBeforeDefault,
                    "Surprised" => portraitBeforeSurprised ?? portraitBeforeDefault,
                    "Sad" => portraitBeforeSad ?? portraitBeforeDefault,
                    "SparkleStar" => portraitBeforeSparkle ?? portraitBeforeDefault,
                    "WinkLeft" => portraitBeforeWink ?? portraitBeforeDefault,
                    _ => portraitBeforeDefault
                };
            }
            return mood switch
            {
                "SmileHappy" => portraitAfterHappy ?? portraitAfterDefault,
                "Angry" => portraitAfterAngry ?? portraitAfterDefault,
                "Surprised" => portraitAfterSurprised ?? portraitAfterDefault,
                "Sad" => portraitAfterSad ?? portraitAfterDefault,
                "SparkleStar" => portraitAfterSparkle ?? portraitAfterDefault,
                "WinkLeft" => portraitAfterWink ?? portraitAfterDefault,
                _ => portraitAfterDefault
            };
        }

        private void OnGUI()
        {
            // Screen-edge combat feedback flash (Red on Hurt, Cyan-Gold on Perfect Dodge!)
            if (_vignettePixelTex != null)
            {
                if (_damageVignetteAlpha > 0.01f)
                {
                    DrawScreenBorderFlash(new Color(1.0f, 0.16f, 0.24f, _damageVignetteAlpha * 0.45f), 24f);
                }
                if (_dodgeVignetteAlpha > 0.01f)
                {
                    DrawScreenBorderFlash(new Color(0.42f, 0.94f, 1.0f, _dodgeVignetteAlpha * 0.42f), 20f);
                }
            }
            // Official Pixel-Art HUD is rendered by MagicalGirl2DHud!
            if (_hud != null) _hud.showHud = showDebugHud;
        }

        private void DrawScreenBorderFlash(Color color, float thickness)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, thickness), _vignettePixelTex);
            GUI.DrawTexture(new Rect(0, Screen.height - thickness, Screen.width, thickness), _vignettePixelTex);
            GUI.DrawTexture(new Rect(0, thickness, thickness, Screen.height - thickness * 2f), _vignettePixelTex);
            GUI.DrawTexture(new Rect(Screen.width - thickness, thickness, thickness, Screen.height - thickness * 2f), _vignettePixelTex);
            GUI.color = prev;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube((Vector2)transform.position + groundCheckOffset, groundCheckSize);
        }
    }
}

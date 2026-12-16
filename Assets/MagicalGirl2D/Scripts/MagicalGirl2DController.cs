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
        [SerializeField] private int maxAirJumps = 1;
        [SerializeField] private float doubleJumpVelocity = 7.1f;
        [SerializeField] private bool refreshAirJumpOnAnchor = true;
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
        [SerializeField] private float alleyDepthSpeed = 4.8f;
        [SerializeField] private float alleyDepthRunSpeed = 7.2f;
        [SerializeField] private float hurtDuration = 0.42f;
        [SerializeField] private float downDuration = 1.15f;
        [SerializeField] private float victoryDuration = 0.95f;
        [SerializeField] private float transformPhaseDuration = 0.78f;
        [SerializeField] private float ultimateCooldown = 16.0f;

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
        private int _airJumpsRemaining;
        private bool _hasDoubleJumped;
        private float _dashCooldownTimer;
        private float _airTime;
        private float _currentNoFloorAirTime;
        private float _bestNoFloorAirTime;
        private int _totalChainHits;
        private int _totalShatters;
        private float _chainDisplayTimer;

        // --- Visuals & HUD ---
        private float _currentVisualTilt;
        private bool _isCollapsedDead;
        private float _deathCollapseTilt;
        private bool _wasInAlleyDepth;
        private ViewAngle _savedStreetAngle = ViewAngle.Angle45;
        private SpriteRenderer _depthFootRingSr;
        private string _statusMessage = "";
        private float _statusTimer;
        private string _portraitMood = "Default";
        private float _portraitMoodTimer;
        private float _silkGauge = 0f; // Starts at 0% — earn your Ultimate through stylish combos & dodges!
        private float _ultimateCooldownTimer;
        private bool _isUltimateActive;
        private bool _inputLocked;
        private MagicalGirl2DBgm _bgm;
        private MagicalGirl2DHud _hud;

        public bool IsInputLocked
        {
            get => _inputLocked;
            set
            {
                _inputLocked = value;
                if (_inputLocked)
                {
                    if (_isSwinging || _isShootingWire) StopWireSwing(false);
                    if (_isZipping) FinishWireZip(false);
                    if (_rb != null) _rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, _rb.linearVelocity.y));
                    if (_anim != null) _anim.SetFloat(HashSpeed, 0f);
                }
            }
        }
        public bool IsPrologueProtected { get; set; }

        public event System.Action<Vector3, float, int> OnUltimateStrikeWorld; // (origin, radius, damage) for Boss hook!
        public event System.Action OnPlayerDefeated; // Hooked by Stage1Director for Game Over / Retry modal!
        public event System.Action<bool> OnTransformedChanged; // Hooked by Prologue / Stage1Director!
        public event System.Action OnPlayerDashed;
        public event System.Action OnPlayerPuppetThrown;
        public event System.Action OnPlayerWireUsed;
        public bool HasDoubleJumped => _hasDoubleJumped;
        public bool IsGrounded => _isGrounded;
        public event System.Action OnBasicAttack;
        public int AirJumpsRemaining => _airJumpsRemaining;

        public void SetTransformedImmediate(bool transformed)
        {
            _isTransformed = transformed;
            ApplyActiveController(resetToIdle: true);
            UpdateFacingSprite();
        }

        public void TriggerStoryTransform()
        {
            if (!_isTransformed && !_isTransformingAnim && !_isUltimateActive && IsAlive)
            {
                StartCoroutine(DoTransformRoutine());
            }
        }

        public void HealPlayer(int amount)
        {
            if (_currentHp <= 0) return;
            int prev = _currentHp;
            _currentHp = Mathf.Clamp(_currentHp + Mathf.Max(1, amount), 1, MaxHp);
            int gained = _currentHp - prev;
            SetPortraitMood("SmileHappy", 1.1f);
            ShowStatus(gained > 0 ? $"★ 마력 회복 물약! HP +{gained} 회복! ({_currentHp}/{MaxHp})" : "★ HP가 이미 가득 찼습니다! (+실 게이지 12%)");
            if (gained == 0) AddSilkGauge(12f);
        }

        public void PlayVictoryCelebrationPose()
        {
            _inputLocked = true;
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            _rb.linearVelocity = new Vector2(0f, Mathf.Max(0f, _rb.linearVelocity.y * 0.2f));
            _wasInAlleyDepth = false;
            _activeAlley = null;
            if (currentAngle == ViewAngle.Back || currentAngle == ViewAngle.Back45)
            {
                currentAngle = ViewAngle.Angle45;
                ApplyActiveController(resetToIdle: false);
                UpdateFacingSprite();
            }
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
        public float UltimateCooldownRemaining => Mathf.Max(0f, _ultimateCooldownTimer);
        public bool CanCastUltimate => IsSilkGaugeFull && _ultimateCooldownTimer <= 0f;
        public string StatusMessage => _statusMessage;
        public Texture2D ActivePortraitTexture => GetActivePortraitTexture();
        public WireDummyTarget HighlightedDummy => _highlightedDummy;
        public bool IsEvading => _isDashing || _isShootingWire || _isZipping || _isApproachingHeavy || _evadeGraceTimer > 0f;
        public AlleyDepthZone ActiveAlley => _activeAlley;
        public bool IsInThreeLaneArena => _activeAlley != null && _activeAlley.isActiveZone && _activeAlley.isThreeLaneArena;
        public int CurrentDepthLane => IsInThreeLaneArena ? _activeAlley.GetClosestLaneIndex(transform.position.z) : 0;

        public void AddSilkGauge(float amount)
        {
            if (_isUltimateActive) return; // Never self-recharge Silk Gauge from Ultimate's own hits!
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
            // Ensure zero side-wall friction on player collider so edges/ledges NEVER snag or freeze movement!
            var col2d = GetComponent<Collider2D>();
            if (col2d != null)
            {
                var noFriction = new PhysicsMaterial2D("PlayerNoStickMat") { friction = 0f, bounciness = 0f };
                col2d.sharedMaterial = noFriction;
            }

            _isTransformed = startTransformed;
            _airDashesRemaining = maxAirDashes;
            _airJumpsRemaining = maxAirJumps;
            _spawnPos = transform.position;
            _currentHp = Mathf.Max(1, maxPlayerHp);
            _vignettePixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _vignettePixelTex.SetPixel(0, 0, Color.white);
            _vignettePixelTex.Apply();

            CreateFlashOverlay();
            CreateDepthFootRingOverlay();
            ApplyActiveController(resetToIdle: true);
            UpdateFacingSprite();
        }

        private void Start()
        {
            _allAnchors = FindObjectsByType<WireAnchorPoint>();
            _allAlleys = FindObjectsByType<AlleyDepthZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _allDummies = FindObjectsByType<WireDummyTarget>();
            _camCtrl = FindAnyObjectByType<MagicalGirl2DCamera>();
            if (_camCtrl != null) _camCtrl.RefreshAlleys();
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
            if (_depthFootRingSr != null) Destroy(_depthFootRingSr.gameObject);
        }

        private void OnDestroy()
        {
            if (_wireRenderer != null) _wireRenderer.OnCombatSlashImpact -= HandleCombatSlashImpact;
            Time.timeScale = 1f;
            if (_audio != null) { _audio.SetSwingTensionHum(0f, false); _audio.SetBulletTimeAudio(false); }
            if (_vfx != null) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);
            if (_depthFootRingSr != null) Destroy(_depthFootRingSr.gameObject);
        }

        private void HandleCombatSlashImpact(WireDummyTarget target, bool isFinisher, bool defeated)
        {
            Vector3 hitPos = target != null ? target.AttachCenterWorld : (transform.position + Vector3.up * 0.55f);
            Vector2 hitDir = new Vector2(_facingRight ? 1f : -1f, 0.22f);

            if (_vfx != null)
            {
                _vfx.SpawnHitSparks(hitPos, hitDir, target != null && target.IsHeavy, isFinisher || defeated);
            }

            if (_vfx && (isFinisher || defeated)) _vfx.StarBreak(hitPos,false);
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
                ShowStatus(target != null && target.IsHeavy ? "중형 인형 격파! 대시 충전!" : "인형 격파!");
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
            if (MagicalGirl2DHud.Instance != null && MagicalGirl2DHud.Instance.IsPaused) return;

            // Decay unscaled screen edge flashes & invincibility blink
            if (_damageVignetteAlpha > 0f) _damageVignetteAlpha = Mathf.Max(0f, _damageVignetteAlpha - Time.unscaledDeltaTime * 2.2f);
            if (_dodgeVignetteAlpha > 0f) _dodgeVignetteAlpha = Mathf.Max(0f, _dodgeVignetteAlpha - Time.unscaledDeltaTime * 2.0f);
            if (_perfectDodgeCooldownTimer > 0f) _perfectDodgeCooldownTimer -= Time.unscaledDeltaTime;
            if (_evadeGraceTimer > 0f) _evadeGraceTimer -= Time.unscaledDeltaTime;
            if (_invincibilityTimer > 0f && !_isCollapsedDead)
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

            if (_isCollapsedDead)
            {
                CheckGrounded();
                return;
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
                _airJumpsRemaining = maxAirJumps;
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
                if (_inputLocked && !_isBusy && _rb != null)
                {
                    _rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, _rb.linearVelocity.y));
                }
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
                if (CanCastUltimate)
                {
                    StartCoroutine(PuppeteerFinaleRoutine());
                    return;
                }
                else if (IsSilkGaugeFull && _ultimateCooldownTimer > 0f)
                {
                    ShowStatus($"필살기 쿨타임 대기 중 ({Mathf.CeilToInt(_ultimateCooldownTimer)}초 남음)");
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
                    ShowStatus("[T]로 변신하고 실을 사용해 봐!");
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
                    ShowStatus("[T]로 변신하면 와이어를 쓸 수 있어!");
                }
                else if (_aimedAnchor != null)
                {
                    BeginWireShootPhase(_aimedAnchor);
                }
                else
                {
                    ShowStatus("빛나는 앵커를 마우스로 겨냥하고 [Q]를 눌러 봐!");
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

            // Ground Jump + Crisp Mid-Air Double Jump (with glowing neon star stepping-circle!)
            if (kb.spaceKey.wasPressedThisFrame)
            {
                if (_isGrounded)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity);
                    _anim.SetTrigger(HashJump);
                    if (_audio != null) _audio.PlayJump();
                    if (_vfx != null) _vfx.SpawnDustPuff(transform.position, 4, 2.2f);
                }
                else if (_airJumpsRemaining > 0)
                {
                    _airJumpsRemaining--;
                    _hasDoubleJumped = true;
                    float nextVx = Mathf.Abs(moveX) > 0.1f ? Mathf.Lerp(_rb.linearVelocity.x, moveX * airMaxControlSpeed, 0.55f) : _rb.linearVelocity.x;
                    _rb.linearVelocity = new Vector2(nextVx, Mathf.Max(_rb.linearVelocity.y * 0.25f, doubleJumpVelocity));
                    _anim.SetTrigger(HashJump);
                    if (_audio != null) _audio.PlayJump();
                    if (_vfx != null)
                    {
                        Color stepCol = _isTransformed ? new Color(0.16f, 0.96f, 1.0f, 1f) : new Color(1.0f, 0.56f, 0.92f, 1f);
                        _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.08f, stepCol, 1.85f, 0.22f);
                        _vfx.SpawnMagicCircle(transform.position + Vector3.up * 0.06f, new Color(1.0f, 0.34f, 0.84f, 0.95f), 1.45f, 0.26f, 240f);
                    }
                    if (_afterimage != null) _afterimage.TriggerBurst(0.18f, isCombat: false);
                }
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
            if (_ultimateCooldownTimer > 0f) _ultimateCooldownTimer = Mathf.Max(0f, _ultimateCooldownTimer - Time.deltaTime);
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
            OnBasicAttack?.Invoke();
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
                ShowStatus(deflected > 1 ? $"연속 패링 ×{deflected}!!" : "패링 성공!");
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
            // CASE 0: ALREADY HOLDING A CAPTURED LIGHT PUPPET -> HURL IT AT HIGH SPEED (인형 투척!)!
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
                ShowStatus("중형 인형에 연결! 돌진!");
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
                if (_vfx) StartCoroutine(_vfx.WindSilk(target,false));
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
                ShowStatus("포획 성공! [U / 우클릭]으로 조준한 곳에 던지기");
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
            if (_vfx) StartCoroutine(_vfx.WindSilk(puppet,true));
            OnPlayerPuppetThrown?.Invoke();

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
            ShowStatus(snapped != null && snapped.IsHeavy ? "중형 인형을 향해 투척!" : "인형 투척!");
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
                ShowStatus("[WASD / 마우스] 조준 후 [Space / J]로 튕겨 나가기!");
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
                    ShowStatus("반동 가속!");
                }
            }
        }

        private void RegisterComboHit(bool grantSilk = true)
        {
            _totalChainHits++;
            _chainDisplayTimer = 2.8f;
            if (grantSilk) AddSilkGauge(3.4f);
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
            if (refreshAirJumpOnAnchor) _airJumpsRemaining = maxAirJumps;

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
            if (_vfx) StartCoroutine(_vfx.ThreadLight(transform,anchor.AnchorWorldPos,wireShootLockTime));
            OnPlayerWireUsed?.Invoke();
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
            if (_vfx && _attachedAnchor) _vfx.SpeedLines(transform.position+Vector3.up*.6f,_attachedAnchor.AnchorWorldPos);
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
                    ShowStatus("와이어 가속!");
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
                float maxZDiff = d.customMaxTargetZDiff > 0.01f ? d.customMaxTargetZDiff : 2.6f;
                if (Mathf.Abs(d.transform.position.z - transform.position.z) > maxZDiff) continue;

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
            if (_allAlleys == null || _allAlleys.Length == 0)
                _allAlleys = FindObjectsByType<AlleyDepthZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            AlleyDepthZone found = null;
            foreach (var z in _allAlleys)
            {
                if (z != null && z.isActiveZone && z.ContainsEntrance(transform.position)) { found = z; break; }
            }
            if (found != null && _activeAlley == null)
            {
                if (found.isThreeLaneArena)
                    ShowStatus("2.5D 깊이 구역 진입! [W/S] 앞뒤 레인 이동 · [W/S+C] 레인 회피 대시!");
                else if (transform.position.z < 0.3f)
                    ShowStatus("교차로 골목 구역: [W] 안쪽 골목으로 진입 (8방향 이동 + 시점 전환)");
            }
            _activeAlley = found;
            UpdateDepthFootRingVisual();
        }

        private void CreateDepthFootRingOverlay()
        {
            var go = new GameObject("DepthLaneFootRing");
            _depthFootRingSr = go.AddComponent<SpriteRenderer>();
            _depthFootRingSr.sortingOrder = 4;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool outer = r >= 0.72f && r <= 0.94f;
                    bool inner = r <= 0.34f;
                    if (outer) tex.SetPixel(x, y, Color.white);
                    else if (inner) tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.38f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            _depthFootRingSr.sprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 20f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.SetActive(false);
        }

        private void UpdateDepthFootRingVisual()
        {
            if (_depthFootRingSr == null) return;
            bool show = IsInThreeLaneArena && IsAlive;
            if (_depthFootRingSr.gameObject.activeSelf != show)
                _depthFootRingSr.gameObject.SetActive(show);
            if (!show) return;

            int lane = _activeAlley.GetClosestLaneIndex(transform.position.z);
            Color laneCol = lane == 0 ? new Color(0.32f, 0.96f, 1.0f, 0.92f)
                          : (lane == 1 ? new Color(1.0f, 0.86f, 0.32f, 0.92f)
                                       : new Color(1.0f, 0.38f, 0.84f, 0.92f));
            float pulse = 1.0f + 0.10f * Mathf.Sin(Time.time * 9f);
            _depthFootRingSr.transform.position = new Vector3(transform.position.x, _activeAlley.deckFloorY + 0.05f, transform.position.z);
            _depthFootRingSr.transform.localScale = new Vector3(1.15f * pulse, 1.15f * pulse, 1f);
            _depthFootRingSr.color = laneCol;
        }

        private float HandleAlleyDepthMovement(float moveX, float moveY, bool runHeld, out bool clampedAlleyX)
        {
            clampedAlleyX = false;
            float moveZInput = 0f;

            if (_activeAlley != null && _activeAlley.isActiveZone && _activeAlley.ContainsEntrance(transform.position))
            {
                if (Mathf.Abs(moveY) > 0.05f)
                {
                    float zSpd = runHeld ? alleyDepthRunSpeed : alleyDepthSpeed;
                    float nextZ = Mathf.Clamp(transform.position.z + moveY * zSpd * Time.deltaTime, _activeAlley.minZ, _activeAlley.maxZ);
                    transform.position = new Vector3(transform.position.x, transform.position.y, nextZ);
                    moveZInput = moveY;
                }

                if (_activeAlley.lockHorizontalWallsWhenDeep && transform.position.z > _activeAlley.minZ + 0.45f)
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
            else
            {
                if (Mathf.Abs(transform.position.z) > 0.005f)
                {
                    float nz = Mathf.MoveTowards(transform.position.z, 0f, Time.deltaTime * 6f);
                    transform.position = new Vector3(transform.position.x, transform.position.y, nz);
                }
                if (_wasInAlleyDepth || currentAngle == ViewAngle.Back || currentAngle == ViewAngle.Back45)
                {
                    _wasInAlleyDepth = false;
                    ViewAngle restore = (_savedStreetAngle == ViewAngle.Back || _savedStreetAngle == ViewAngle.Back45)
                        ? ViewAngle.Angle45
                        : _savedStreetAngle;
                    if (currentAngle != restore)
                    {
                        currentAngle = restore;
                        ApplyActiveController(resetToIdle: false);
                        UpdateFacingSprite();
                    }
                }
            }

            return moveZInput;
        }

        private void CheckGrounded()
        {
            Vector2 center = (Vector2)transform.position + groundCheckOffset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, groundCheckSize, 0f, groundLayers);
            _isGrounded = false;
            bool risingFast = _rb != null && _rb.linearVelocity.y > 0.35f;
            foreach (var h in hits)
            {
                if (h != null && h.gameObject != gameObject && !h.isTrigger)
                {
                    // Never count passing upward through a One-Way platform as grounded!
                    if (risingFast && h.usedByEffector) continue;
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
            OnPlayerDashed?.Invoke();
            if (_vfx != null) _vfx.SpawnDustPuff(transform.position + Vector3.up * 0.22f, 4, 2.8f);
            TriggerCameraPunch(-dashDir, -0.35f, 0.16f);
            if (_actionTrails != null) _actionTrails.PulseRibbon(dashDuration + 0.18f, new Color(0.95f, 0.50f, 1.0f, 1f));
            if (_afterimage != null) _afterimage.TriggerBurst(dashDuration + 0.08f, isCombat: true);

            // Support snappy Z-Lane Depth-Step Dash when holding W/S inside a 3-Lane 2.5D Arena!
            bool depthDash = IsInThreeLaneArena && Mathf.Abs(inputY) > 0.1f;
            float zDashVel = depthDash ? Mathf.Sign(inputY) * 14.5f : 0f;
            if (depthDash && Mathf.Abs(inputX) < 0.15f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.25f, 0f);
            }
            float elapsedDash = 0f;
            while (elapsedDash < dashDuration)
            {
                elapsedDash += Time.deltaTime;
                if (depthDash && _activeAlley != null)
                {
                    float nz = Mathf.Clamp(transform.position.z + zDashVel * Time.deltaTime, _activeAlley.minZ, _activeAlley.maxZ);
                    transform.position = new Vector3(transform.position.x, transform.position.y, nz);
                }
                yield return null;
            }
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

            if (IsPrologueProtected)
            {
                _invincibilityTimer = 0.55f;
                if (_vfx != null) _vfx.SpawnHitSparks(hitPos, new Vector2(knockbackDirX, 0.25f), false, false);
                ShowStatus("★ 연습 모드! [C] 대시로 피해 보자!");
                SetPortraitMood("Surprised", 0.55f);
                return false;
            }

            _currentHp = Mathf.Max(0, _currentHp - Mathf.Max(1, amount));
            _damageVignetteAlpha = 0.62f;
            _totalChainHits = Mathf.Max(0, _totalChainHits - 2);

            if (_audio != null) _audio.PlayPlayerHurt();
            if (_vfx != null) _vfx.SpawnHitSparks(hitPos, new Vector2(knockbackDirX, 0.25f), true, false);
            TriggerCameraPunch(new Vector2(knockbackDirX, 0.25f), -0.85f, 0.52f);

            if (_currentHp <= 0)
            {
                _hitstopRemaining = 0f;
                StartCoroutine(DoDownAndRespawnRoutine(knockbackDirX));
            }
            else
            {
                TriggerHitstop(0.055f);
                _invincibilityTimer = invincibilityDuration;
                StartCoroutine(DoHurtRoutine(knockbackDirX));
            }
            return true;
        }

        public void TriggerDefeatForShowcase()
        {
            if (_isCollapsedDead) return;
            _invincibilityTimer = 0f;
            _currentHp = 1;
            TakeDamage(1, _facingRight ? -1f : 1f, transform.position + Vector3.up * 0.55f);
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
            _airJumpsRemaining = maxAirJumps;
            _hasDoubleJumped = false;
            _airComboUsedInChain = 0;
            AddSilkGauge(9.0f);
            for (int i = 0; i < 3; i++) RegisterComboHit(grantSilk: false);

            SetPortraitMood("SparkleStar", 0.75f);
            if (_audio != null) _audio.PlayPerfectDodge();
            var city = FindAnyObjectByType<NightCityAtmosphere>();
            if (city) city.DodgeFlash();
            if (_afterimage != null) _afterimage.TriggerBurst(0.40f, isCombat: true);
            if (_vfx != null)
            {
                Vector3 fxPos = transform.position + Vector3.up * 0.55f;
                _vfx.SpawnShockwaveRing(fxPos, new Color(0.45f, 0.96f, 1.0f, 1.0f), 2.55f, 0.28f);
                _vfx.SpawnShockwaveRing(fxPos, new Color(1.0f, 0.90f, 0.35f, 0.95f), 1.85f, 0.22f);
                _vfx.SpawnMagicCircle(fxPos, new Color(0.48f, 0.96f, 1.0f, 0.98f), 2.55f, 0.38f, 200f, transform);
            }
            Vector2 away = (Vector2)(transform.position - threatPos);
            TriggerCameraPunch(away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up, -0.75f, 0.30f);
            ShowStatus($"저스트 회피 ×{_perfectDodgeCount} · 대시 충전!");
        }

        /// <summary>
        /// 3-Beat Cinematic Player Defeat & Collapse Sequence ("SILK SEVERED..."):
        ///   Beat 1: Lethal slow-mo impact + 6 snapping magic silk strands bursting loose + knockback arc
        ///   Beat 2: Crumpling onto the rooftop with dust ring + tilting smoothly into collapsed pose (frozen on final frame!)
        ///   Beat 3: Somber "SILK SEVERED..." crimson pixel banner -> hands off to Stage1Director Retry modal!
        /// </summary>
        private IEnumerator DoDownAndRespawnRoutine(float knockbackDirX)
        {
            _isCollapsedDead = true;
            _isBusy = true;
            _inputLocked = true;
            _isDashing = false;
            _isRicochetWindow = false;
            _isUltimateActive = false;
            _perfectDodgeTimer = 0f;
            _hitstopRemaining = 0f;
            _invincibilityTimer = 0f;

            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();
            if (_vfx != null) _vfx.UpdateRicochetAimArrow(Vector3.zero, Vector2.right, false);

            float kbDir = Mathf.Abs(knockbackDirX) > 0.05f ? Mathf.Sign(knockbackDirX) : (_facingRight ? -1f : 1f);
            if (currentAngle == ViewAngle.Back || currentAngle == ViewAngle.Back45)
            {
                currentAngle = ViewAngle.Angle45;
                ApplyActiveController(resetToIdle: false);
            }

            // BEAT 1: Lethal Impact Slow-Mo + Severed Magic Silk Burst + Melancholic Music-Box SFX!
            Time.timeScale = 0.22f;
            if (_bgm != null) _bgm.SetSlowMoDuck(true);
            if (_audio != null) _audio.PlayPlayerDefeat();
            if (_hud != null)
            {
                _hud.SetUltimateOverlay(0f, whiteFlashAlpha: 0.42f);
                _hud.SetDefeatOverlay(0.32f, false);
            }
            _damageVignetteAlpha = 0.95f;
            TriggerCameraPunch(new Vector2(kbDir, 0.35f), -1.35f, 0.65f);

            Vector3 heroCenter = transform.position + Vector3.up * 0.58f;
            if (_vfx != null)
            {
                _vfx.SpawnShockwaveRing(heroCenter, new Color(1.0f, 0.24f, 0.44f, 1f), 3.6f, 0.36f);
                _vfx.SpawnShockwaveRing(heroCenter, new Color(0.55f, 0.92f, 1.0f, 0.9f), 2.4f, 0.28f);
                _vfx.SpawnImpactStar(heroCenter, new Color(1.0f, 0.48f, 0.72f, 1f), 2.5f, 0.30f);
            }
            StartCoroutine(SpawnSeveredSilkBurstRoutine(heroCenter));

            _rb.gravityScale = groundGravity;
            _rb.linearVelocity = new Vector2(kbDir * 3.8f, 3.6f);
            _deathCollapseTilt = -kbDir * 18f;
            _anim.speed = 0.52f;
            _anim.Play("Down", 0, 0f);
            SetPortraitMood("Surprised", 0.55f);
            if (_sr != null) _sr.color = new Color(1f, 0.62f, 0.68f, 1f);
            ShowStatus("SILK SEVERED...");

            yield return new WaitForSecondsRealtime(0.46f);

            // BEAT 2: Crumple Down onto Rooftop & Collapse onto the Ground (Frozen on Final Collapsed Frame!)
            Time.timeScale = 0.78f;
            _anim.speed = 0.85f;
            SetPortraitMood("Sad", 6.0f);
            if (_sr != null) _sr.color = new Color(0.92f, 0.86f, 0.96f, 1f);

            float fallElapsed = 0f;
            bool landedCollapse = false;
            while (fallElapsed < 0.72f)
            {
                fallElapsed += Time.unscaledDeltaTime;
                if (_hud != null) _hud.SetDefeatOverlay(Mathf.Lerp(0.32f, 0.68f, fallElapsed / 0.72f), false);

                if (!landedCollapse && _isGrounded && _rb.linearVelocity.y <= 0.15f && fallElapsed > 0.08f)
                {
                    landedCollapse = true;
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.28f, 0f);
                    if (_audio != null) _audio.PlayLand(5.5f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.12f, new Color(0.82f, 0.72f, 1.0f, 0.85f), 2.0f, 0.30f);
                    }
                    AddCameraShake(0.24f);
                }

                // Progressively slump into a lying/collapsed tilt once touching down!
                float targetTilt = landedCollapse ? (-kbDir * 58f) : (-kbDir * 24f);
                _deathCollapseTilt = Mathf.Lerp(_deathCollapseTilt, targetTilt, Time.unscaledDeltaTime * 7.5f);
                if (landedCollapse)
                {
                    _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, Time.unscaledDeltaTime * 5.5f), _rb.linearVelocity.y);
                }
                yield return null;
            }

            // Lock cleanly into her final collapsed pose on the rooftop!
            Time.timeScale = 1.0f;
            if (_bgm != null) _bgm.SetSlowMoDuck(false);
            _rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, _rb.linearVelocity.y));
            _deathCollapseTilt = -kbDir * 60f;
            _anim.Play("Down", 0, 0.96f);
            _anim.speed = 0f;
            if (_sr != null) _sr.color = new Color(0.76f, 0.72f, 0.88f, 1f);

            // Soft fading magic-silk ember ring rising from her collapsed silhouette
            if (_vfx != null)
            {
                _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.24f, new Color(1.0f, 0.42f, 0.74f, 0.72f), 2.4f, 0.55f);
            }

            // BEAT 3: Somber "SILK SEVERED..." Banner lingering over collapsed hero before Retry Modal!
            if (_hud != null)
            {
                _hud.SetDefeatOverlay(0.76f, true, "★ SILK SEVERED... ★", "마법의 실이 끊어져 쓰러졌습니다...");
            }

            yield return new WaitForSecondsRealtime(1.25f);

            // If Stage1Director is active, keep her collapsed on the rooftop behind the Retry Modal!
            if (OnPlayerDefeated != null)
            {
                EnemyAttackProjectile.ClearAll();
                OnPlayerDefeated.Invoke();
                yield break;
            }

            // Standalone Sandbox Fallback: seamless recovery on Launch Rooftop!
            EnemyAttackProjectile.ClearAll();
            _isCollapsedDead = false;
            _deathCollapseTilt = 0f;
            _inputLocked = false;
            _anim.speed = 1f;
            if (_sr != null) _sr.color = Color.white;
            if (_hud != null) _hud.SetDefeatOverlay(0f, false);
            transform.position = _spawnPos;
            _rb.linearVelocity = Vector2.zero;
            _currentHp = Mathf.Max(1, maxPlayerHp);
            _invincibilityTimer = invincibilityDuration;
            _airDashesRemaining = maxAirDashes;
            _airJumpsRemaining = maxAirJumps;
            _hasDoubleJumped = false;
            _airComboUsedInChain = 0;
            _totalChainHits = 0;
            _anim.Play("Idle", 0, 0f);
            SetPortraitMood("SmileHappy", 0.9f);
            if (_vfx != null) _vfx.SpawnShockwaveRing(transform.position + Vector3.up * 0.55f, new Color(0.75f, 0.96f, 1f, 1f), 2.2f, 0.30f);
            if (_audio != null) _audio.PlayTransform(true);
            ShowStatus("체력 회복! 전투 재개!");
            _isBusy = false;
        }

        private IEnumerator SpawnSeveredSilkBurstRoutine(Vector3 origin)
        {
            var root = new GameObject("SeveredSilkBurst");
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_OFF");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            const int strandCount = 6;
            const int pts = 10;
            var lines = new LineRenderer[strandCount];
            var angles = new float[strandCount];
            var lengths = new float[strandCount];
            var baseColors = new Color[strandCount];

            for (int i = 0; i < strandCount; i++)
            {
                var go = new GameObject($"SeveredStrand_{i}");
                go.transform.SetParent(root.transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.sharedMaterial = mat;
                lr.alignment = LineAlignment.TransformZ;
                lr.sortingOrder = 23;
                lr.positionCount = pts;
                lr.startWidth = 0.052f;
                lr.endWidth = 0.014f;
                angles[i] = (i * 60f + Random.Range(-18f, 18f)) * Mathf.Deg2Rad;
                lengths[i] = Random.Range(2.1f, 3.6f);
                baseColors[i] = (i % 3 == 0) ? new Color(1.0f, 0.34f, 0.62f, 1f)
                              : (i % 3 == 1 ? new Color(0.45f, 0.94f, 1.0f, 1f) : new Color(1.0f, 0.86f, 0.42f, 1f));
                lines[i] = lr;
            }

            float duration = 0.92f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float alpha = 1f - u * u;

                for (int i = 0; i < strandCount; i++)
                {
                    if (lines[i] == null) continue;
                    Color c = baseColors[i];
                    c.a = alpha * 0.95f;
                    lines[i].startColor = c;
                    lines[i].endColor = new Color(c.r, c.g, c.b, 0f);
                    lines[i].startWidth = Mathf.Lerp(0.055f, 0.012f, u);

                    float ang = angles[i];
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    float driftOut = u * 1.45f;

                    for (int k = 0; k < pts; k++)
                    {
                        float t = k / (float)(pts - 1);
                        float dist = driftOut + t * lengths[i] * (0.45f + 0.55f * Mathf.Sin(u * Mathf.PI * 0.65f));
                        float curl = Mathf.Sin(t * 9.5f - u * 10f + i) * (0.14f + u * 0.34f) * t;
                        Vector3 p = origin + (Vector3)(dir * dist + perp * curl) + Vector3.down * (u * u * 1.25f);
                        p.z = -0.06f;
                        lines[i].SetPosition(k, p);
                    }
                }
                yield return null;
            }

            Destroy(root);
            Destroy(mat);
        }

        /// <summary>
        /// Phase 3 "고군분투" Abyss Fall Rescue — safely silk-vaults the player back up onto the latest rooftop checkpoint!
        /// </summary>
        public void RescueToSafeLedge(Vector3 safePos, string customStatus = null)
        {
            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            _isApproachingHeavy = false;
            _isDashing = false;
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();

            transform.position = new Vector3(safePos.x, safePos.y, 0f);
            _rb.gravityScale = groundGravity;
            _rb.linearVelocity = new Vector2(0f, 3.8f);
            _invincibilityTimer = Mathf.Max(_invincibilityTimer, 1.35f);
            _airDashesRemaining = maxAirDashes;
            _airJumpsRemaining = maxAirJumps;
            _hasDoubleJumped = false;
            _airComboUsedInChain = 0;
            if (_sr != null) { _sr.enabled = true; _sr.color = Color.white; }
            _wasInAlleyDepth = false;
            if (currentAngle == ViewAngle.Back || currentAngle == ViewAngle.Back45)
            {
                currentAngle = ViewAngle.Angle45;
                ApplyActiveController(resetToIdle: false);
                UpdateFacingSprite();
            }
            ShowStatus(string.IsNullOrEmpty(customStatus) ? "심연 추락 (-1 HP)! 체크포인트로 긴급 복귀!" : customStatus);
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
            _isCollapsedDead = false;
            _deathCollapseTilt = 0f;
            _currentVisualTilt = 0f;
            _isBusy = false;
            _isUltimateActive = false;
            _isTransformingAnim = false;
            _isDashing = false;
            _isRicochetWindow = false;
            _perfectDodgeTimer = 0f;
            _hitstopRemaining = 0f;
            _currentHp = Mathf.Max(1, maxPlayerHp);
            _silkGauge = 0f;
            _ultimateCooldownTimer = 0f;
            _totalChainHits = 0;
            _totalShatters = 0;
            _perfectDodgeCount = 0;
            _bestNoFloorAirTime = 0f;
            _currentNoFloorAirTime = 0f;
            _airDashesRemaining = maxAirDashes;
            _airJumpsRemaining = maxAirJumps;
            _hasDoubleJumped = false;
            _airComboUsedInChain = 0;
            _invincibilityTimer = 0.8f;
            if (_sr != null) { _sr.enabled = true; _sr.color = Color.white; }
            if (_anim != null) _anim.speed = 1f;
            if (_bgm != null) _bgm.SetSlowMoDuck(false);
            if (_hud != null) _hud.SetDefeatOverlay(0f, false);
            if (_camCtrl != null) _camCtrl.SetUltimateZoomOut(false);
            if (_depthFootRingSr != null) _depthFootRingSr.gameObject.SetActive(false);

            // Restore clean street-facing 2.5D orientation (never stay stuck facing W/Back after Boss Phase 2 clear!)
            _activeAlley = null;
            _wasInAlleyDepth = false;
            _savedStreetAngle = ViewAngle.Angle45;
            currentAngle = ViewAngle.Angle45;
            _facingRight = true;
            ApplyActiveController(resetToIdle: true);
            UpdateFacingSprite();

            transform.position = new Vector3(startPos.x, startPos.y, 0f);
            _rb.gravityScale = groundGravity;
            _rb.linearVelocity = Vector2.zero;
            _anim.Play("Idle", 0, 0f);
            SetPortraitMood("Default", 0.2f);
            RefreshCachedSceneRefs();
        }

        public void RefreshCachedSceneRefs()
        {
            _allAnchors = FindObjectsByType<WireAnchorPoint>();
            _allAlleys = FindObjectsByType<AlleyDepthZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _allDummies = FindObjectsByType<WireDummyTarget>();
            if (_camCtrl != null) _camCtrl.RefreshAlleys();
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
                    _hud.TriggerUltimateSplash(
                        "MAGICAL TRANSFORMATION!!",
                        "별빛 인형술사 각성 · 마법 실 해방!",
                        0.95f,
                        isTransformStyle: true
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
                ShowStatus("★ 변신 완료! 양손 마법 실 해방!");
            }
            else
            {
                if (_audio != null) _audio.PlayTransform(false);
                StartCoroutine(PulseFlash(0.28f, 1.9f, new Vector3(0f, 0.55f, -0.05f)));
                yield return new WaitForSeconds(0.14f);
                _isTransformed = false;
                ApplyActiveController(resetToIdle: true);
                yield return new WaitForSeconds(0.16f);
                ShowStatus("변신 해제");
            }

            _rb.gravityScale = savedGrav;
            _isTransformingAnim = false;
            _isBusy = false;
            OnTransformedChanged?.Invoke(_isTransformed);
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
            _ultimateCooldownTimer = ultimateCooldown;
            _invincibilityTimer = Mathf.Max(_invincibilityTimer, 2.85f);

            if (_isSwinging || _isShootingWire) StopWireSwing(false);
            if (_isZipping) FinishWireZip(false);
            ReleaseHeldPuppet();
            if (_wireRenderer != null) _wireRenderer.CancelActiveWire();

            if (!_isTransformed)
            {
                _isTransformed = true;
                ApplyActiveController(resetToIdle: false);
            }

            Vector2 savedVel = _rb.linearVelocity;
            float savedGrav = _rb.gravityScale;
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = 0f;

            // Hero Choreography Phase 1: Ascend into the starry night sky with Transform Spin!
            _anim.SetTrigger(HashTransform);
            SetPortraitMood("SparkleStar", 2.6f);

            const float ultRadius = 14.0f; // Wide panoramic AoE radius matching full zoomed-out screen!

            // ==================================================================
            // ACT 1 (0.00s - 0.82s): CHIBI CUT-IN SPLASH + PANORAMIC CAMERA ZOOM-OUT!
            // ==================================================================
            Time.timeScale = 0.14f;
            if (_bgm != null) _bgm.SetSlowMoDuck(true);
            if (_camCtrl != null) _camCtrl.SetUltimateZoomOut(true, extraDist: 4.5f, extraFov: 6.5f);
            if (_audio != null)
            {
                _audio.PlayUltimateClimax();
                _audio.PlayLightPull();
            }
            if (_hud != null)
            {
                _hud.SetUltimateOverlay(0.75f, whiteFlashAlpha: 0f);
                _hud.TriggerUltimateSplash("STITCH THE SKY!!", "인형술사 오의 · 천공의 진 실결계", 0.82f, isTransformStyle: false);
            }

            Vector3 startPos = transform.position;
            Vector3 apexPos = startPos + new Vector3(0f, 1.95f, 0f);
            Vector3 heroCenter = apexPos + new Vector3(0f, 0.55f, 0f);
            EnemyAttackProjectile.DeflectNear(heroCenter, 38f);
            TriggerCameraPunch(Vector2.up, -1.1f, 0.32f);

            // Brief crisp hold while Chibi Cut-In shines & camera sweeps out into panoramic skyline view!
            float cutInHold = 0f;
            while (cutInHold < 0.72f)
            {
                cutInHold += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(cutInHold / 0.72f);
                transform.position = Vector3.Lerp(startPos, apexPos, 1f - Mathf.Pow(1f - u, 3f));
                yield return null;
            }

            var finaleRoot = new GameObject("PuppeteerFinale_GrandVfx");

            Shader addSh = Shader.Find("MagicalGirl2D/PixelVfxAdditiveURP");
            if (addSh == null) addSh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (addSh == null) addSh = Shader.Find("Sprites/Default");

            var silkMat = new Material(addSh);
            if (silkMat.HasProperty("_BaseColor")) silkMat.SetColor("_BaseColor", Color.white);
            if (silkMat.HasProperty("_Color")) silkMat.SetColor("_Color", Color.white);
            if (silkMat.HasProperty("_Surface")) silkMat.SetFloat("_Surface", 1f);
            if (silkMat.HasProperty("_SrcBlend")) silkMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (silkMat.HasProperty("_DstBlend")) silkMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (silkMat.HasProperty("_ZWrite")) silkMat.SetFloat("_ZWrite", 0f);
            silkMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 20;

            // Giant Blooming Celestial Clockwork Mandalas filling the zoomed-out sky!
            Texture2D mandalaTex = Resources.Load<Texture2D>("VFX/vfx_ultimate_mandala_hd");
            Transform outerMandalaTf = null;
            Transform innerMandalaTf = null;
            SpriteRenderer outerMandalaSr = null;
            if (mandalaTex != null)
            {
                Sprite mSp = Sprite.Create(mandalaTex, new Rect(0, 0, mandalaTex.width, mandalaTex.height), new Vector2(0.5f, 0.5f), 100f);

                var m1 = new GameObject("GrandCelestialMandala_Outer");
                m1.transform.SetParent(finaleRoot.transform, false);
                m1.transform.position = new Vector3(heroCenter.x, heroCenter.y, 0.18f);
                outerMandalaTf = m1.transform;
                outerMandalaSr = m1.AddComponent<SpriteRenderer>();
                outerMandalaSr.sprite = mSp;
                outerMandalaSr.sharedMaterial = silkMat;
                outerMandalaSr.sortingOrder = 16;
                outerMandalaSr.color = new Color(1.0f, 0.90f, 0.52f, 0.96f);

                var m2 = new GameObject("GrandCelestialMandala_Inner");
                m2.transform.SetParent(finaleRoot.transform, false);
                m2.transform.position = new Vector3(heroCenter.x, heroCenter.y, 0.12f);
                innerMandalaTf = m2.transform;
                var sr2 = m2.AddComponent<SpriteRenderer>();
                sr2.sprite = mSp;
                sr2.sharedMaterial = silkMat;
                sr2.sortingOrder = 17;
                sr2.color = new Color(0.55f, 0.96f, 1.0f, 0.88f);
            }

            // Luminous AoE Domain Boundary Ring clearly framing the entire Ultimate range!
            var domainLr = CreateDomainCircleRenderer(finaleRoot.transform, silkMat, new Color(1f, 0.72f, 0.96f, 0.92f), 56);

            // Collect ALL alive enemies within wide zoomed-out 24m Ultimate Range!
            _allDummies = FindObjectsByType<WireDummyTarget>();
            var targets = new System.Collections.Generic.List<WireDummyTarget>();
            foreach (var d in _allDummies)
            {
                if (d == null || !d.IsAlive) continue;
                if (Vector2.Distance(heroCenter, d.AttachCenterWorld) > 24.0f) continue;
                targets.Add(d);
                d.OnWireBindStart();
            }

            // Prepare 16 Razor-Thin Luminous Additive Celestial Star-Loom Threads + 14 Falling Golden Sewing Needles!
            var strandLrs = new System.Collections.Generic.List<(LineRenderer core, LineRenderer glow, Vector3 a, Vector3 b, float delay)>();
            const int loomCount = 16;
            Color[] pastelPalette =
            {
                new Color(1.0f, 0.90f, 0.42f, 1f), // Butter Gold
                new Color(0.45f, 0.96f, 1.0f, 1f), // Electric Pastel Cyan
                new Color(1.0f, 0.52f, 0.90f, 1f), // Sakura Pink
                new Color(0.76f, 0.62f, 1.0f, 1f), // Dreamy Lavender
            };
            for (int i = 0; i < loomCount; i++)
            {
                float angA = (i / (float)loomCount) * Mathf.PI * 2f + 0.18f;
                float angB = angA + Mathf.PI * (0.68f + (i % 3) * 0.16f);
                Vector3 ptA = heroCenter + new Vector3(Mathf.Cos(angA) * 19.5f, Mathf.Sin(angA) * 11.8f, -0.06f);
                Vector3 ptB = heroCenter + new Vector3(Mathf.Cos(angB) * 19.5f, Mathf.Sin(angB) * 11.8f, -0.06f);
                var pair = CreateAdditiveSilkPair(finaleRoot.transform, $"StarLoom_{i}", silkMat, pastelPalette[i % pastelPalette.Length], 0.030f, 0.095f);
                strandLrs.Add((pair.core, pair.glow, ptA, ptB, 0.05f + i * 0.038f));
            }
            for (int i = 0; i < targets.Count; i++)
            {
                Vector3 tc = targets[i].AttachCenterWorld;
                tc.z = -0.06f;
                var pair = CreateAdditiveSilkPair(finaleRoot.transform, $"TargetBind_{i}", silkMat, new Color(1.0f, 0.92f, 0.46f, 1f), 0.038f, 0.11f);
                strandLrs.Add((pair.core, pair.glow, new Vector3(heroCenter.x, heroCenter.y, -0.06f), tc, 0.15f + i * 0.04f));
            }

            // Prepare 14 Raining Golden Sewing Needles streaking diagonally across the zoomed-out skyline!
            var needles = new System.Collections.Generic.List<(LineRenderer shaft, LineRenderer trail, Vector3 start, Vector3 end, float delay)>();
            for (int n = 0; n < 14; n++)
            {
                float nx = heroCenter.x + Mathf.Lerp(-16.0f, 16.0f, n / 13f) + Random.Range(-0.8f, 0.8f);
                Vector3 ns = new Vector3(nx + 5.2f, heroCenter.y + 12.2f + (n % 3) * 1.4f, -0.05f);
                Vector3 ne = new Vector3(nx - 4.0f, heroCenter.y - 5.4f + Random.Range(-0.6f, 2.2f), -0.05f);
                var npair = CreateAdditiveSilkPair(finaleRoot.transform, $"GoldenNeedle_{n}", silkMat,
                    (n % 2 == 0) ? new Color(1f, 0.92f, 0.44f, 1f) : new Color(1f, 0.56f, 0.92f, 1f), 0.095f, 0.20f);
                needles.Add((npair.core, npair.glow, ns, ne, 0.18f + n * 0.062f));
            }

            // Procedural cute glowing 4-point pop-star sprite for "뿅뿅뿅!" bursts!
            Sprite popStarSpr = CreateSparkleStarSprite();
            var popStars = new System.Collections.Generic.List<(Transform tf, SpriteRenderer sr, float bornTime, float life, float maxScale, float spin)>();

            if (_vfx != null)
            {
                _vfx.SpawnShockwaveRing(heroCenter, new Color(1.0f, 0.88f, 0.36f, 1f), 8.2f, 0.48f);
                _vfx.SpawnShockwaveRing(heroCenter, new Color(0.45f, 0.96f, 1f, 1f), 6.0f, 0.40f);
            }
            if (_actionTrails != null)
                _actionTrails.PulseRibbon(2.2f, new Color(1.0f, 0.88f, 0.36f, 1f));

            // ==================================================================
            // ACT 2 (1.38s UNOBSTRUCTED WIDE PANORAMIC SPECTACLE!):
            //   "뿅! 뿅! 뿅!" 22-POP STARLIGHT FIREWORKS + ANIMATED STAR-LOOM
            //   + 14 RAINING GOLDEN NEEDLES + HERO MULTI-POSE CHOREOGRAPHY!
            // ==================================================================
            float stormElapsed = 0f;
            const float stormDur = 1.38f;
            int popSpawned = 0;
            const int totalPops = 22;
            bool switchedToWirePose = false;
            bool switchedToAirCastPose = false;
            _anim.SetTrigger(HashWireShoot);

            while (stormElapsed < stormDur)
            {
                stormElapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(stormElapsed / stormDur);

                // Hover rhythmically at celestial casting apex + animated pose transitions!
                transform.position = apexPos + new Vector3(0f, Mathf.Sin(stormElapsed * 9f) * 0.16f, 0f);
                if (!switchedToWirePose && stormElapsed > 0.42f)
                {
                    switchedToWirePose = true;
                    _anim.SetTrigger(HashAirAttack);
                }
                if (!switchedToAirCastPose && stormElapsed > 0.92f)
                {
                    switchedToAirCastPose = true;
                    _anim.SetTrigger(HashAirAttack);
                }

                // Expand Giant Dual Celestial Mandalas & Glowing Domain Ring across the zoomed-out screen!
                if (outerMandalaTf != null)
                {
                    float sc = Mathf.Lerp(0.22f, 1.92f, 1f - Mathf.Pow(1f - Mathf.Clamp01(u * 1.6f), 3f));
                    outerMandalaTf.localScale = Vector3.one * sc;
                    outerMandalaTf.Rotate(0f, 0f, 48f * Time.unscaledDeltaTime);
                    outerMandalaSr.color = new Color(1.0f, 0.90f, 0.56f, 0.92f + 0.08f * Mathf.Sin(stormElapsed * 18f));
                }
                if (innerMandalaTf != null)
                {
                    float sc2 = Mathf.Lerp(0.12f, 1.24f, 1f - Mathf.Pow(1f - Mathf.Clamp01(u * 1.8f), 3f));
                    innerMandalaTf.localScale = Vector3.one * sc2;
                    innerMandalaTf.Rotate(0f, 0f, -84f * Time.unscaledDeltaTime);
                }
                UpdateDomainCircle(domainLr, heroCenter, Mathf.Lerp(1.8f, ultRadius, 1f - Mathf.Pow(1f - Mathf.Clamp01(u * 1.8f), 3f)), stormElapsed * 2.0f);

                // Sequential Star-Loom Silk Web Zipping across the wide sky!
                for (int i = 0; i < strandLrs.Count; i++)
                {
                    var s = strandLrs[i];
                    float localT = Mathf.Clamp01((stormElapsed - s.delay) / 0.16f);
                    float ease = 1f - Mathf.Pow(1f - localT, 3f);
                    bool vis = localT > 0.001f;
                    s.core.enabled = vis;
                    s.glow.enabled = vis;
                    if (vis)
                    {
                        Vector3 curEnd = Vector3.Lerp(s.a, s.b, ease);
                        s.core.SetPosition(0, s.a); s.core.SetPosition(1, curEnd);
                        s.glow.SetPosition(0, s.a); s.glow.SetPosition(1, curEnd);
                    }
                }

                // Raining Golden Sewing Needles streaking diagonally through the sky!
                for (int n = 0; n < needles.Count; n++)
                {
                    var nd = needles[n];
                    float nt = Mathf.Clamp01((stormElapsed - nd.delay) / 0.28f);
                    bool vis = nt > 0.001f && nt < 0.99f;
                    nd.shaft.enabled = vis;
                    nd.trail.enabled = vis;
                    if (vis)
                    {
                        Vector3 head = Vector3.Lerp(nd.start, nd.end, nt);
                        Vector3 tail = Vector3.Lerp(nd.start, nd.end, Mathf.Max(0f, nt - 0.30f));
                        Vector3 ribbonTail = Vector3.Lerp(nd.start, nd.end, Mathf.Max(0f, nt - 0.68f));
                        nd.shaft.SetPosition(0, tail); nd.shaft.SetPosition(1, head);
                        nd.trail.SetPosition(0, ribbonTail); nd.trail.SetPosition(1, head);
                    }
                }

                // "뿅! 뿅! 뿅!" 22 Rapid Pastel Pop-Star Bursts across the entire zoomed-out Ultimate AoE!
                int shouldHavePopped = Mathf.Min(totalPops, Mathf.FloorToInt(stormElapsed / 0.056f));
                while (popSpawned < shouldHavePopped)
                {
                    float ang = popSpawned * 2.39996f;
                    float rad = Mathf.Lerp(2.2f, ultRadius * 0.96f, Mathf.Sqrt((popSpawned + 1f) / totalPops));
                    Vector3 popPos = heroCenter + new Vector3(Mathf.Cos(ang) * rad * 1.22f, Mathf.Sin(ang) * rad * 0.65f, -0.08f);
                    if (targets.Count > 0 && popSpawned % 3 == 0)
                    {
                        var tObj = targets[(popSpawned / 3) % targets.Count];
                        if (tObj != null && tObj.IsAlive)
                            popPos = tObj.AttachCenterWorld + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(-1.0f, 1.2f), -0.08f);
                    }

                    Color pCol = pastelPalette[popSpawned % pastelPalette.Length];
                    if (_audio != null) _audio.PlayUltimatePopChime(popSpawned);
                    if (_vfx != null)
                    {
                        _vfx.SpawnShockwaveRing(popPos, pCol, Random.Range(2.6f, 4.8f), 0.32f);
                        if (popSpawned % 2 == 0) _vfx.SpawnImpactStar(popPos, pCol, Random.Range(2.2f, 3.8f), 0.30f);
                    }
                    if (_actionTrails != null && popSpawned % 3 == 1)
                    {
                        _actionTrails.SpawnSpaceCut(popPos, Random.Range(-48f, 48f), Random.Range(5.2f, 9.0f), pCol, 0.28f, 0.22f);
                    }

                    var sGo = new GameObject($"PopStar_{popSpawned}");
                    sGo.transform.SetParent(finaleRoot.transform, false);
                    sGo.transform.position = popPos;
                    var sSr = sGo.AddComponent<SpriteRenderer>();
                    sSr.sprite = popStarSpr;
                    sSr.sharedMaterial = silkMat;
                    sSr.color = pCol;
                    sSr.sortingOrder = 26;
                    popStars.Add((sGo.transform, sSr, stormElapsed, 0.48f, Random.Range(1.8f, 3.3f), Random.Range(-240f, 240f)));

                    popSpawned++;
                }

                // Animate all active bouncy Pop-Stars!
                for (int k = 0; k < popStars.Count; k++)
                {
                    var ps = popStars[k];
                    if (ps.tf == null) continue;
                    float age = (stormElapsed - ps.bornTime) / ps.life;
                    if (age >= 1f) { ps.sr.enabled = false; continue; }
                    float sc = age < 0.24f
                        ? Mathf.Lerp(0.05f, ps.maxScale * 1.28f, age / 0.24f)
                        : Mathf.Lerp(ps.maxScale * 1.28f, ps.maxScale * 0.45f, (age - 0.24f) / 0.76f);
                    ps.tf.localScale = Vector3.one * sc;
                    ps.tf.Rotate(0f, 0f, ps.spin * Time.unscaledDeltaTime);
                    Color c = ps.sr.color;
                    c.a = Mathf.Clamp01(1f - age * age);
                    ps.sr.color = c;
                }

                yield return null;
            }

            // ==================================================================
            // BEAT 3: MULTI-ANGLE RAINBOW SPACE-CUT BARRAGE ACROSS ALL TARGETS!
            // ==================================================================
            _anim.SetTrigger(HashAttack);
            if (_actionTrails != null)
            {
                if (_vfx) _vfx.Constellation(heroCenter);
                _actionTrails.SpawnSpaceCut(heroCenter, 16f, 26.0f, new Color(1f, 0.90f, 0.36f, 1f), 0.42f, 0.26f);
                _actionTrails.SpawnSpaceCut(heroCenter, -18f, 26.0f, new Color(0.45f, 0.96f, 1f, 1f), 0.42f, 0.26f);
                _actionTrails.SpawnSpaceCut(heroCenter, 3f, 28.0f, new Color(1f, 0.48f, 0.92f, 1f), 0.38f, 0.22f);
            }

            for (int i = 0; i < targets.Count; i++)
            {
                var d = targets[i];
                if (d == null || !d.IsAlive) continue;
                Vector3 tc = d.AttachCenterWorld;
                if (_audio != null) _audio.PlaySlashSwing(2);
                if (_vfx != null)
                {
                    _vfx.SpawnSlashArc(tc - new Vector3(0.35f, 0f, 0f), (i % 2 == 0), 2, true);
                    _vfx.SpawnImpactStar(tc, pastelPalette[i % pastelPalette.Length], 3.8f, 0.32f);
                    _vfx.SpawnShockwaveRing(tc, pastelPalette[(i + 1) % pastelPalette.Length], 4.4f, 0.30f);
                }
                if (_actionTrails != null)
                {
                    _actionTrails.SpawnSpaceCut(tc, 30f, 8.5f, new Color(1.0f, 0.88f, 0.36f, 1f), 0.38f, 0.24f);
                    _actionTrails.SpawnSpaceCut(tc, -32f, 8.5f, new Color(1.0f, 0.46f, 0.92f, 1f), 0.38f, 0.24f);
                }
                yield return new WaitForSecondsRealtime(0.05f);
            }

            yield return new WaitForSecondsRealtime(0.14f);

            // ==================================================================
            // BEAT 4: WHITE-GOLD ANIME FLASH + GRAND RAINBOW SHATTER + ZOOM BACK IN!
            // ==================================================================
            Destroy(finaleRoot);
            Destroy(silkMat);
            if (_hud != null) _hud.SetUltimateOverlay(0f, whiteFlashAlpha: 0.88f);
            Time.timeScale = 1.0f;
            if (_bgm != null) _bgm.SetSlowMoDuck(false);
            if (_audio != null) _audio.PlayPuppetCrash();
            TriggerCameraPunch(Vector2.down, -1.95f, 0.78f);

            if (_vfx != null)
            {
                _vfx.SpawnShockwaveRing(heroCenter, new Color(1f, 0.90f, 0.38f, 1f), 14.5f, 0.50f);
                _vfx.SpawnShockwaveRing(heroCenter, new Color(1f, 0.48f, 0.92f, 1f), 10.8f, 0.42f);
                _vfx.SpawnShockwaveRing(heroCenter, new Color(0.45f, 0.96f, 1f, 1f), 7.6f, 0.36f);
            }

            // Finale Cute Victory Flourish pose as camera smoothly zooms back in!
            _anim.SetTrigger(HashVictory);
            if (_camCtrl != null) _camCtrl.SetUltimateZoomOut(false);

            int kills = 0;
            foreach (var d in targets)
            {
                if (d == null || !d.IsAlive) continue;
                // Let OnUltimateStrikeWorld handle NightmareBoss cleanly ONCE (prevents double-hit boss deletion!)
                if (d.GetComponent<NightmareBoss>() != null) continue;
                d.OnWireBindRelease();
                Vector2 dir = ((Vector2)(d.AttachCenterWorld - heroCenter)).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                bool defeated = d.OnWireSlashHit(dir, isFinisher: true, damage: 7);
                if (defeated) { kills++; _totalShatters++; }
                RegisterComboHit(grantSilk: false);
            }

            OnUltimateStrikeWorld?.Invoke(heroCenter, 26.0f, 8);

            _airDashesRemaining = maxAirDashes;
            _airJumpsRemaining = maxAirJumps;
            _hasDoubleJumped = false;
            _airComboUsedInChain = 0;
            _rb.gravityScale = savedGrav;
            _rb.linearVelocity = new Vector2(savedVel.x * 0.4f, 3.2f);
            _isBusy = false;
            _isUltimateActive = false;

            ShowStatus(kills > 0
                ? $"★ STITCH THE SKY FINALE!! ({kills}체 일제 격파!!)"
                : "★ STITCH THE SKY FINALE!!");
        }

        private static LineRenderer CreateDomainCircleRenderer(Transform parent, Material mat, Color col, int segs)
        {
            var go = new GameObject("UltimateDomainRing");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.sharedMaterial = mat;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = 19;
            lr.positionCount = segs;
            lr.startWidth = 0.095f;
            lr.endWidth = 0.095f;
            lr.startColor = col;
            lr.endColor = col;
            return lr;
        }

        private static void UpdateDomainCircle(LineRenderer lr, Vector3 center, float radius, float phase)
        {
            if (lr == null) return;
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n) * Mathf.PI * 2f + phase;
                float pulse = 1f + 0.03f * Mathf.Sin(a * 8f - phase * 4f);
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius * pulse, center.y + Mathf.Sin(a) * radius * 0.62f * pulse, -0.05f));
            }
        }

        private static Sprite CreateSparkleStarSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs((x - half + 0.5f) / half);
                    float dy = Mathf.Abs((y - half + 0.5f) / half);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Crisp radiant 4-point fairy star + soft circular bloom core!
                    float star = Mathf.Pow(dx + 0.001f, 0.42f) + Mathf.Pow(dy + 0.001f, 0.42f);
                    float starGlow = Mathf.Clamp01((1.05f - star) * 2.4f);
                    float coreGlow = Mathf.Pow(Mathf.Clamp01(1f - r * 1.15f), 2.2f);
                    float a = Mathf.Clamp01(Mathf.Max(starGlow, coreGlow * 0.85f));
                    Color col = Color.Lerp(new Color(1f, 1f, 1f, a), new Color(1f, 0.98f, 0.90f, a), coreGlow);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        }

        private static (LineRenderer core, LineRenderer glow) CreateAdditiveSilkPair(Transform parent, string name, Material mat, Color col, float coreW, float glowW)
        {
            var gCore = new GameObject(name + "_Core");
            gCore.transform.SetParent(parent, false);
            var lrCore = gCore.AddComponent<LineRenderer>();
            lrCore.useWorldSpace = true;
            lrCore.sharedMaterial = mat;
            lrCore.alignment = LineAlignment.TransformZ;
            lrCore.sortingOrder = 25;
            lrCore.positionCount = 2;
            lrCore.startWidth = coreW;
            lrCore.endWidth = coreW * 0.7f;
            lrCore.startColor = Color.Lerp(col, Color.white, 0.65f);
            lrCore.endColor = Color.white;
            lrCore.enabled = false;

            var gGlow = new GameObject(name + "_Glow");
            gGlow.transform.SetParent(parent, false);
            var lrGlow = gGlow.AddComponent<LineRenderer>();
            lrGlow.useWorldSpace = true;
            lrGlow.sharedMaterial = mat;
            lrGlow.alignment = LineAlignment.TransformZ;
            lrGlow.sortingOrder = 24;
            lrGlow.positionCount = 2;
            lrGlow.startWidth = glowW;
            lrGlow.endWidth = glowW * 0.7f;
            lrGlow.startColor = new Color(col.r, col.g, col.b, 0.58f);
            lrGlow.endColor = new Color(col.r, col.g, col.b, 0.25f);
            lrGlow.enabled = false;

            return (lrCore, lrGlow);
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
            if (_isCollapsedDead)
            {
                _currentVisualTilt = Mathf.Lerp(_currentVisualTilt, _deathCollapseTilt, Time.unscaledDeltaTime * 9.5f);
                transform.rotation = Quaternion.Euler(0f, camYaw, _currentVisualTilt);
                return;
            }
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

        public void Cheer(string line)
        {
            SetPortraitMood("SmileHappy", .9f);
            ShowStatus("유나  「" + line + "」");
            if (_audio) _audio.Speak(line, 0, line.Length, "SmileHappy", _isTransformed);
        }

        private void ShowStatus(string msg)
        {
            _statusMessage = msg;
            _statusTimer = 2.4f;
        }

        public Texture2D GetStoryPortrait(string mood)
        {
            string m = string.IsNullOrEmpty(mood) ? "Default" : mood;
            if (!_isTransformed)
            {
                return m switch
                {
                    "SmileHappy" => portraitBeforeHappy ?? portraitBeforeDefault,
                    "Angry" => portraitBeforeAngry ?? portraitBeforeDefault,
                    "Surprised" => portraitBeforeSurprised ?? portraitBeforeDefault,
                    "Sad" => portraitBeforeSad ?? portraitBeforeDefault,
                    "SparkleStar" => portraitBeforeSparkle ?? portraitBeforeDefault,
                    "WinkLeft" => portraitBeforeSparkle ?? portraitBeforeHappy ?? portraitBeforeDefault,
                    _ => portraitBeforeDefault
                };
            }
            return m switch
            {
                "SmileHappy" => portraitAfterHappy ?? portraitAfterDefault,
                "Angry" => portraitAfterAngry ?? portraitAfterDefault,
                "Surprised" => portraitAfterSurprised ?? portraitAfterDefault,
                "Sad" => portraitAfterSad ?? portraitAfterDefault,
                "SparkleStar" => portraitAfterSparkle ?? portraitAfterDefault,
                "WinkLeft" => portraitAfterSparkle ?? portraitAfterHappy ?? portraitAfterDefault,
                _ => portraitAfterDefault
            };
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
                    "WinkLeft" => portraitBeforeSparkle ?? portraitBeforeHappy ?? portraitBeforeDefault,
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
                "WinkLeft" => portraitAfterSparkle ?? portraitAfterHappy ?? portraitAfterDefault,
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

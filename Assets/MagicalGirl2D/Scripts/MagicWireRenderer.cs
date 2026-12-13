using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Dual-Hand Independent Real-Time Magic Wire Renderer!
    /// Channel A (Movement Hand): Building Anchor Shoot -> Lock Burst -> Pendulum Swing / ODM Zip (Ice-Blue/Cyan-White).
    /// Channel B (Combat Hand):   Simultaneous Wire Slash / Air Combo / Light-Pull / Heavy-Approach (Lavender-Pink/Gold).
    /// Both channels run INDEPENDENTLY so she can swing on a skyscraper with one hand while slashing or pulling
    /// enemies with her other hand — reusing all 10-point fingertip anchors from fingertip_anchors.json!
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(FingertipAnchorDatabase))]
    public class MagicWireRenderer : MonoBehaviour
    {
        public enum CombatWireMode { None, Slash, PullLight, ApproachHeavy, ThrowPuppet }

        [Header("Pixel-Art Wire Style")]
        [SerializeField] private float primaryWireWidth = 0.048f;
        [SerializeField] private float secondaryWireWidth = 0.030f;
        [SerializeField] private int curveSegments = 16;

        [Header("Dual-Hand Colors")]
        [SerializeField] private Color moveWirePrimaryColor = new Color(0.56f, 0.96f, 1.0f, 1.0f);
        [SerializeField] private Color moveWireEchoColor = new Color(0.86f, 0.98f, 1.0f, 0.78f);
        [SerializeField] private Color combatSlashColor = new Color(1.0f, 0.64f, 0.96f, 1.0f);
        [SerializeField] private Color combatEchoColor = new Color(0.56f, 0.92f, 1.0f, 0.90f);
        [SerializeField] private Color heavyApproachColor = new Color(1.0f, 0.84f, 0.36f, 1.0f);
        [SerializeField] private Color bridgeWireColor = new Color(1.0f, 0.88f, 0.98f, 0.84f);
        [SerializeField] private Color puppetCrossbarColor = new Color(1.0f, 0.88f, 0.42f, 1.0f);
        [SerializeField] private Color puppetCocoonColor = new Color(1.0f, 0.56f, 0.94f, 0.98f);

        [Header("Default Ranges (when attacking into open air)")]
        [SerializeField] private float defaultSlashReach = 2.85f;
        [SerializeField] private float defaultPullReach = 3.20f;

        [Header("Debug")]
        [SerializeField] private bool showAll10FingerDebugDots = false;

        private SpriteRenderer _sr;
        private FingertipAnchorDatabase _db;

        // 16 Independent LineRenderer Strands:
        // [0..1]   Movement Primary & Echo (Building Swing / ODM Zip)
        // [2..6]   Combat Fingertip Silk Strands (Slash / 5-Finger Puppeteer Rig / Heavy Reel / Throw Sling)
        // [7..8]   Floating Golden Marionette Crossbar X-Frame (above captured enemy)
        // [9..12]  4 Vertical Marionette Drop Filaments (crossbar -> enemy crown/wings/base)
        // [13..14] 2 Glowing X-Wrap Silk Cocoon Bind Loops around captured enemy
        // [15]     Extra Whip-Sling Silk Ribbon for Puppet Throw
        private readonly LineRenderer[] _strands = new LineRenderer[16];
        private Material _wireMaterial;

        private SpriteRenderer _moveHandMote;
        private SpriteRenderer _combatHandMote;
        private SpriteRenderer _anchorLockMote;
        private SpriteRenderer _puppetCrossbarMote;
        private readonly Dictionary<string, SpriteRenderer> _debugDots = new Dictionary<string, SpriteRenderer>(10);

        // --- CHANNEL A: MOVEMENT WIRE STATE ---
        private bool _moveWireActive;
        private Vector3 _moveAnchorPos;
        private bool _moveIsZip;
        private float _moveTension;
        private float _moveShootElapsed;
        private float _moveShootDuration;
        private float _anchorLockBurstTimer;

        // --- CHANNEL B: COMBAT WIRE STATE ---
        private CombatWireMode _combatMode = CombatWireMode.None;
        private bool _combatFacingRight = true;
        private WireDummyTarget _combatTarget;
        private Vector3 _combatFallbackDir = Vector3.right;
        private float _combatElapsed;
        private float _combatDuration = 0.50f;
        private int _combatComboStep;
        private bool _combatHitNotified;
        private bool _combatBindNotified;
        private Vector3 _throwLastTargetPos;
        private Vector3 _throwDir;

        public System.Action<WireDummyTarget, bool, bool> OnCombatSlashImpact; // (target, isFinisher, defeated)

        public bool ShowDebugDots
        {
            get => showAll10FingerDebugDots;
            set
            {
                showAll10FingerDebugDots = value;
                if (!value) HideAllDebugDots();
            }
        }

        public bool IsMovementWireActive => _moveWireActive;
        public CombatWireMode CurrentCombatMode => _combatMode;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _db = GetComponent<FingertipAnchorDatabase>();
            EnsureWireVisuals();
        }

        private void EnsureWireVisuals()
        {
            if (_strands != null && _strands.Length > 0 && _strands[0] != null) return;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_db == null) _db = GetComponent<FingertipAnchorDatabase>();
            CreateWireVisuals();
        }

        private void CreateWireVisuals()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _wireMaterial = new Material(shader);
            var threadTex = CreatePixelThreadTexture();
            _wireMaterial.mainTexture = threadTex;
            if (_wireMaterial.HasProperty("_BaseMap")) _wireMaterial.SetTexture("_BaseMap", threadTex);
            if (_wireMaterial.HasProperty("_BaseColor")) _wireMaterial.SetColor("_BaseColor", Color.white);
            if (_wireMaterial.HasProperty("_Surface")) _wireMaterial.SetFloat("_Surface", 1f);
            if (_wireMaterial.HasProperty("_Blend")) _wireMaterial.SetFloat("_Blend", 0f);
            if (_wireMaterial.HasProperty("_ColorMode")) _wireMaterial.SetFloat("_ColorMode", 0f);
            if (_wireMaterial.HasProperty("_SrcBlend")) _wireMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_wireMaterial.HasProperty("_DstBlend")) _wireMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_wireMaterial.HasProperty("_ZWrite")) _wireMaterial.SetFloat("_ZWrite", 0f);
            _wireMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _wireMaterial.EnableKeyword("_ALPHAPREMULTIPLY_OFF");
            _wireMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            var container = new GameObject("MagicWireVisuals_DualHand");
            container.transform.SetParent(transform, false);

            for (int i = 0; i < _strands.Length; i++)
            {
                var go = new GameObject($"WireStrand_{i}");
                go.transform.SetParent(container.transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.material = _wireMaterial;
                lr.textureMode = LineTextureMode.Tile;
                lr.alignment = LineAlignment.TransformZ;
                lr.numCapVertices = 2;
                lr.numCornerVertices = 2;
                lr.positionCount = curveSegments;
                lr.enabled = false;
                _strands[i] = lr;
            }

            Sprite moteSprite = CreateGlowMoteSprite();
            _moveHandMote = CreateMote(container.transform, "MoveHandMote", moteSprite, moveWirePrimaryColor);
            _combatHandMote = CreateMote(container.transform, "CombatHandMote", moteSprite, combatSlashColor);
            _anchorLockMote = CreateMote(container.transform, "AnchorLockBurstMote", moteSprite, new Color(1f, 0.96f, 0.72f, 1f));
            _anchorLockMote.sortingOrder = _sr.sortingOrder + 16;
            _puppetCrossbarMote = CreateMote(container.transform, "PuppetCrossbarKnotMote", moteSprite, new Color(1f, 0.92f, 0.56f, 1f));
            _puppetCrossbarMote.sortingOrder = _sr.sortingOrder + 15;

            Sprite dotSprite = CreateTinyDotSprite();
            foreach (string key in FingertipAnchorDatabase.All10FingerKeys)
            {
                bool isIdx = key == "left_index" || key == "right_index";
                Color c = key.StartsWith("left_")
                    ? (isIdx ? new Color(0.15f, 1.0f, 0.95f, 1f) : new Color(0.35f, 0.78f, 1.0f, 0.85f))
                    : (isIdx ? new Color(1.0f, 0.92f, 0.20f, 1f) : new Color(1.0f, 0.55f, 0.82f, 0.85f));
                var d = CreateMote(container.transform, $"Debug_{key}", dotSprite, c);
                d.sortingOrder = _sr.sortingOrder + 18;
                d.transform.localScale = Vector3.one * (isIdx ? 1.45f : 0.85f);
                _debugDots[key] = d;
            }
        }

        private SpriteRenderer CreateMote(Transform parent, string name, Sprite sp, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = col;
            sr.sortingOrder = _sr.sortingOrder + 4;
            sr.enabled = false;
            return sr;
        }

        // ======================================================================
        // CHANNEL A API: BUILDING ANCHOR MOVEMENT WIRE (DOES NOT CANCEL COMBAT!)
        // ======================================================================

        public void AttachWorldAnchor(Vector3 worldAnchorPos, string fingerKey = "right_index", bool isZip = false, float shootDuration = 0.085f)
        {
            _moveWireActive = true;
            _moveAnchorPos = worldAnchorPos;
            _moveIsZip = isZip;
            _moveShootElapsed = 0f;
            _moveShootDuration = Mathf.Max(0f, shootDuration);
            _anchorLockBurstTimer = 0f;
        }

        public void TriggerAnchorLockBurst()
        {
            _moveShootElapsed = _moveShootDuration;
            _anchorLockBurstTimer = 0.22f;
        }

        public void SetMovementWireTension(float tension01)
        {
            _moveTension = Mathf.Clamp01(tension01);
        }

        public void ReleaseWorldAnchor()
        {
            _moveWireActive = false;
            _moveTension = 0f;
            if (_strands != null)
            {
                if (_strands.Length > 0 && _strands[0] != null) _strands[0].enabled = false;
                if (_strands.Length > 1 && _strands[1] != null) _strands[1].enabled = false;
            }
            if (_moveHandMote != null) _moveHandMote.enabled = false;
        }

        // ======================================================================
        // CHANNEL B API: COMBAT WIRE (WORKS SIMULTANEOUSLY WHILE SWINGING!)
        // ======================================================================

        public void BeginWireSlash(bool facingRight, WireDummyTarget target, float duration = 0.45f, int comboStep = 0)
        {
            ReleaseCombatBindIfAny();
            _combatMode = CombatWireMode.Slash;
            _combatFacingRight = facingRight;
            _combatTarget = target;
            _combatComboStep = comboStep;
            _combatDuration = duration;
            _combatElapsed = 0f;
            _combatHitNotified = false;
            _combatBindNotified = false;
            float dirX = facingRight ? 1f : -1f;
            _combatFallbackDir = new Vector3(dirX, comboStep == 1 ? -0.18f : (comboStep == 2 ? 0.30f : 0.14f), 0f).normalized;
        }

        public void BeginWirePull(bool facingRight, WireDummyTarget target, float duration = 0.55f)
        {
            ReleaseCombatBindIfAny();
            bool isHeavy = target != null && target.IsHeavy;
            _combatMode = isHeavy ? CombatWireMode.ApproachHeavy : CombatWireMode.PullLight;
            _combatFacingRight = facingRight;
            _combatTarget = target;
            _combatDuration = duration;
            _combatElapsed = 0f;
            _combatHitNotified = false;
            _combatBindNotified = false;
            _combatFallbackDir = new Vector3(facingRight ? 1f : -1f, 0.08f, 0f).normalized;
        }

        /// <summary>
        /// Keeps razor-taut luminous Puppeteer Silk Sling strands visibly whipping the thrown enemy forward,
        /// with a traveling whip-crack wave before snapping back elastically!
        /// </summary>
        public void BeginPuppetThrow(bool facingRight, WireDummyTarget thrownTarget, Vector2 throwDir, float duration = 0.42f)
        {
            ReleaseCombatBindIfAny();
            _combatMode = CombatWireMode.ThrowPuppet;
            _combatFacingRight = facingRight;
            _combatTarget = thrownTarget;
            _throwDir = throwDir.sqrMagnitude > 0.01f ? (Vector3)throwDir.normalized : new Vector3(facingRight ? 1f : -1f, 0.1f, 0f);
            _throwLastTargetPos = thrownTarget != null ? thrownTarget.AttachCenterWorld : (transform.position + _throwDir * 2.5f);
            _combatDuration = Mathf.Max(0.24f, duration);
            _combatElapsed = 0f;
            _combatHitNotified = false;
            _combatBindNotified = false;
        }

        public void CancelCombatWire()
        {
            ReleaseCombatBindIfAny();
            _combatMode = CombatWireMode.None;
            HideCombatStrands();
        }

        public void CancelActiveWire()
        {
            ReleaseWorldAnchor();
            CancelCombatWire();
        }

        private void ReleaseCombatBindIfAny()
        {
            if (_combatBindNotified && _combatTarget != null)
            {
                _combatTarget.OnWireBindRelease();
            }
            _combatBindNotified = false;
        }

        // ======================================================================
        // LATE UPDATE: INDEPENDENTLY RENDERS BOTH HANDS AT 1:1 SPRITE FRAME LOCK
        // ======================================================================

        private void LateUpdate()
        {
            string spriteName = _sr.sprite != null ? _sr.sprite.name : "";
            SpriteFrameAnchors frame = null;
            bool hasFrame = _db != null && _db.TryGetFrame(spriteName, out frame);

            if (showAll10FingerDebugDots)
            {
                UpdateDebugDots(hasFrame ? frame : null);
            }

            // Animate luminous silk bead shimmer scrolling gently along all active threads!
            if (_wireMaterial != null)
            {
                Vector2 scroll = new Vector2(-Time.time * 2.4f, 0f);
                _wireMaterial.mainTextureOffset = scroll;
                if (_wireMaterial.HasProperty("_BaseMap_ST"))
                {
                    _wireMaterial.SetVector("_BaseMap_ST", new Vector4(1f, 1f, scroll.x, 0f));
                }
            }

            // Reset all strands cleanly before each active channel draws its assigned strands
            for (int i = 0; i < _strands.Length; i++)
            {
                if (_strands[i] == null) continue;
                _strands[i].enabled = false;
                _strands[i].loop = false;
                if (_strands[i].positionCount != curveSegments) _strands[i].positionCount = curveSegments;
            }
            if (_moveHandMote != null) _moveHandMote.enabled = false;
            if (_combatHandMote != null) _combatHandMote.enabled = false;
            if (_puppetCrossbarMote != null) _puppetCrossbarMote.enabled = false;

            // 1. Render Channel A (Movement Anchor Wire)
            if (_moveWireActive)
            {
                RenderMovementChannel(hasFrame ? frame : null);
            }

            // 2. Render Channel B (Combat Slash / Light-Pull / Heavy-Approach Wire — EVEN WHILE SWINGING!)
            if (_combatMode != CombatWireMode.None)
            {
                _combatElapsed += Time.deltaTime;
                if (_combatElapsed > _combatDuration + 0.05f)
                {
                    CancelCombatWire();
                }
                else
                {
                    RenderCombatChannel(hasFrame ? frame : null);
                }
            }

            // 3. Anchor Lock Star Burst decay
            if (_anchorLockBurstTimer > 0f && _anchorLockMote != null)
            {
                _anchorLockBurstTimer -= Time.deltaTime;
                float u = 1f - Mathf.Clamp01(_anchorLockBurstTimer / 0.22f);
                float env = Mathf.Sin(u * Mathf.PI);
                _anchorLockMote.enabled = true;
                _anchorLockMote.transform.position = _moveAnchorPos + new Vector3(0f, 0f, -0.06f);
                _anchorLockMote.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 2.75f, env);
                _anchorLockMote.color = new Color(1f, 0.96f, 0.72f, env);
            }
            else if (_anchorLockMote != null)
            {
                _anchorLockMote.enabled = false;
            }
        }

        private void RenderMovementChannel(SpriteFrameAnchors frame)
        {
            // When ALSO attacking mid-swing, Movement Wire smoothly anchors to her LEFT/SUPPORT hand
            // while her RIGHT hand fires the combat wire! Otherwise uses her raised RIGHT hand!
            bool dualHandActive = _combatMode != CombatWireMode.None;
            float dirX = (_sr != null && _sr.flipX) ? 1f : -1f;

            Vector3 origin;
            bool inFront = true;
            if (dualHandActive)
            {
                origin = transform.TransformPoint(new Vector3(-dirX * 0.14f, 0.66f, 0f));
                if (frame != null && frame.TryGetDefaultLeft(out var lPt))
                {
                    origin = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, lPt);
                    inFront = lPt.IsInFrontOfBody;
                }
            }
            else
            {
                origin = transform.TransformPoint(new Vector3(dirX * 0.16f, 0.80f, 0f));
                if (frame != null && frame.TryGetDefaultRight(out var rPt))
                {
                    origin = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, rPt);
                    inFront = rPt.IsInFrontOfBody;
                }
            }

            float progress = 1f;
            if (_moveShootDuration > 0.001f && _moveShootElapsed < _moveShootDuration)
            {
                _moveShootElapsed += Time.deltaTime;
                progress = Mathf.Clamp01(_moveShootElapsed / _moveShootDuration);
                if (progress >= 1f && _anchorLockBurstTimer <= 0f)
                {
                    _anchorLockBurstTimer = 0.22f;
                }
            }

            Vector3 tip = Vector3.Lerp(origin, _moveAnchorPos, progress);
            ShowMote(_moveHandMote, origin, inFront, _moveIsZip ? 1.25f : 0.95f);

            if (progress < 1f)
            {
                DrawCurvedStrand(_strands[0], origin, tip, bowHeight: 0.12f * (1f - progress), waveAmp: 0.024f,
                    primaryWireWidth * 1.25f, new Color(0.88f, 0.98f, 1f, 1f), 1.0f, true);
            }
            else if (_moveIsZip)
            {
                DrawCurvedStrand(_strands[0], origin, _moveAnchorPos, bowHeight: 0f, waveAmp: 0.012f,
                    primaryWireWidth * 1.30f, moveWirePrimaryColor, 1.0f, true);
                DrawCurvedStrand(_strands[1], origin + new Vector3(0f, -0.04f, 0f), _moveAnchorPos, bowHeight: 0.04f, waveAmp: 0.016f,
                    secondaryWireWidth, moveWireEchoColor, 0.85f, true);
            }
            else
            {
                float sway = Mathf.Sin(Time.time * (18f + _moveTension * 38f)) * (0.012f + _moveTension * 0.010f);
                Color swingCol = Color.Lerp(moveWirePrimaryColor, heavyApproachColor, Mathf.SmoothStep(0.35f, 1.0f, _moveTension));
                float wMul = Mathf.Lerp(1.15f, 1.55f, _moveTension);
                DrawCurvedStrand(_strands[0], origin, _moveAnchorPos, bowHeight: -0.02f * (1f - _moveTension), waveAmp: 0.005f + _moveTension * 0.008f,
                    primaryWireWidth * wMul, swingCol, 0.98f, inFront);
                DrawCurvedStrand(_strands[1], origin, _moveAnchorPos, bowHeight: sway, waveAmp: 0.011f,
                    secondaryWireWidth * 0.85f, Color.Lerp(moveWireEchoColor, Color.white, _moveTension * 0.5f), 0.72f, inFront);
            }
        }

        private void RenderCombatChannel(SpriteFrameAnchors frame)
        {
            float dirX = _combatFacingRight ? 1f : -1f;
            float u = Mathf.Clamp01(_combatElapsed / Mathf.Max(0.05f, _combatDuration));

            // Determine combat hand fingertip origin (uses exact JSON anchor if on attack/air_attack/wire_pull,
            // or cleanly projects forward-free hand when attacking mid-swing!)
            Vector3 rPos = transform.TransformPoint(new Vector3(dirX * 0.24f, 0.64f, 0f));
            Vector3 lPos = transform.TransformPoint(new Vector3(-dirX * 0.14f, 0.56f, 0f));
            bool rFront = true;
            bool lFront = true;

            if (frame != null && frame.TryGetDefaultRight(out var rPt))
            {
                rPos = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, rPt);
                rFront = rPt.IsInFrontOfBody;
            }
            if (frame != null && frame.TryGetDefaultLeft(out var lPt))
            {
                lPos = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, lPt);
                lFront = lPt.IsInFrontOfBody;
            }

            ShowMote(_combatHandMote, rPos, rFront, 1.10f);

            if (_combatMode == CombatWireMode.Slash)
            {
                Vector3 targetPos = _combatTarget != null
                    ? _combatTarget.AttachCenterWorld
                    : (rPos + _combatFallbackDir * defaultSlashReach);

                // Fast whip-out (0..0.18), active slash impact (0.18..0.72), fade retract (0.72..1.0)
                float extend = Mathf.Clamp01(u / 0.16f);
                float alpha = u < 0.72f ? 1f : Mathf.Clamp01(1f - (u - 0.72f) / 0.28f);
                Vector3 currentEnd = Vector3.Lerp(rPos, targetPos, extend);

                if (u >= 0.16f && !_combatHitNotified && _combatTarget != null)
                {
                    _combatHitNotified = true;
                    Vector2 slashVec = (Vector2)(targetPos - rPos).normalized;
                    if (slashVec.sqrMagnitude < 0.01f) slashVec = new Vector2(dirX, 0.15f);
                    bool fin = _combatComboStep >= 2;
                    bool defeated = _combatTarget.OnWireSlashHit(slashVec, isFinisher: fin, damage: fin ? 2 : 1);
                    OnCombatSlashImpact?.Invoke(_combatTarget, fin, defeated);
                }

                // Dynamic alternating whip curve per combo step (1: high arc, 2: low whip, 3: twin finisher!)
                float whipBow = _combatComboStep == 0 ? 0.34f : (_combatComboStep == 1 ? -0.32f : 0.42f);
                whipBow *= (1f - u * 0.65f);
                Color col = _combatComboStep >= 2 ? new Color(1f, 0.94f, 0.65f, 1f) : combatSlashColor;

                DrawCurvedStrand(_strands[2], rPos, currentEnd, whipBow, 0.030f,
                    primaryWireWidth * (_combatComboStep >= 2 ? 1.4f : 1.2f), col, alpha, rFront);

                // Secondary echo strand from right_middle!
                Vector3 rmPos = rPos + new Vector3(0f, -0.04f, 0f);
                if (frame != null && frame.TryGetFinger("right_middle", out var rmPt))
                {
                    rmPos = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, rmPt);
                }
                Vector3 echoEnd = currentEnd + new Vector3(-dirX * 0.14f, _combatComboStep == 1 ? 0.18f : -0.18f, 0f);
                DrawCurvedStrand(_strands[3], rmPos, echoEnd, whipBow * 0.6f, 0.022f,
                    secondaryWireWidth, combatEchoColor, alpha * 0.85f, rFront);

                // Hand-to-hand puppeteer bridge ONLY when not using left hand for building swing
                if (!_moveWireActive)
                {
                    DrawCurvedStrand(_strands[6], lPos, rPos, -0.05f, 0.010f,
                        secondaryWireWidth * 0.85f, bridgeWireColor, alpha * 0.68f, lFront);
                }
            }
            else if (_combatMode == CombatWireMode.PullLight)
            {
                // ==================================================================
                // FULL MARIONETTE PUPPETEER CAPTURE RIG!
                // 5-Finger Silk Web -> Floating Golden Crossbar -> 4 Drop Filaments
                // + 2 Glowing X-Wrap Silk Cocoon Rings cinched tightly around enemy!
                // ==================================================================
                Vector3 targetCenter = _combatTarget != null
                    ? _combatTarget.AttachCenterWorld
                    : (transform.position + _combatFallbackDir * defaultPullReach);

                float extend = Mathf.Clamp01(_combatElapsed / 0.07f);
                float alpha = u < 0.90f ? 1f : Mathf.Clamp01(1f - (u - 0.90f) / 0.10f);
                Vector3 curTarget = Vector3.Lerp(rPos, targetCenter, extend);

                if (extend >= 0.92f && !_combatBindNotified && _combatTarget != null)
                {
                    _combatBindNotified = true;
                    _combatTarget.OnWireBindStart();
                }

                // Multi-finger anchor points from FingertipAnchorDatabase!
                Vector3 rMid = rPos + new Vector3(-dirX * 0.03f, -0.05f, 0f);
                Vector3 rRing = rPos + new Vector3(-dirX * 0.05f, -0.10f, 0f);
                Vector3 lMid = lPos + new Vector3(dirX * 0.03f, -0.05f, 0f);
                if (frame != null)
                {
                    if (frame.TryGetFinger("right_middle", out var rmPt)) rMid = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, rmPt);
                    if (frame.TryGetFinger("right_ring", out var rrPt)) rRing = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, rrPt);
                    if (frame.TryGetFinger("left_middle", out var lmPt)) lMid = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, lmPt);
                }

                // Floating Puppeteer Marionette Crossbar hovering above the captured enemy!
                float swayX = Mathf.Sin(Time.time * 7.5f) * 0.07f;
                float tiltY = Mathf.Cos(Time.time * 9.0f) * 0.05f;
                Vector3 crossCenter = curTarget + new Vector3(swayX, 0.78f, -0.04f);
                Vector3 barA1 = crossCenter + new Vector3(-0.48f, -0.08f + tiltY, 0f);
                Vector3 barA2 = crossCenter + new Vector3(0.48f, 0.08f - tiltY, 0f);
                Vector3 barB1 = crossCenter + new Vector3(-0.30f, 0.18f - tiltY * 0.5f, 0f);
                Vector3 barB2 = crossCenter + new Vector3(0.30f, -0.18f + tiltY * 0.5f, 0f);

                float vib = Mathf.Sin(Time.time * 42f) * 0.018f;

                // 1) Fingertip-to-Crossbar & Enemy Silk Control Filaments (iridescent pink + cyan + gold!)
                DrawCurvedStrand(_strands[2], rPos, crossCenter, 0.16f + vib, 0.016f,
                    primaryWireWidth * 1.15f, combatSlashColor, alpha, true);
                DrawCurvedStrand(_strands[3], rMid, barA2, 0.22f - vib, 0.014f,
                    secondaryWireWidth * 1.10f, combatEchoColor, alpha * 0.94f, true);
                DrawCurvedStrand(_strands[4], rRing, curTarget + new Vector3(0f, -0.22f, 0f), -0.16f + vib, 0.014f,
                    secondaryWireWidth * 1.05f, puppetCrossbarColor, alpha * 0.92f, true);

                // If NOT swinging on a building, left hand joins for full 2-hand 5-string marionette control!
                if (!_moveWireActive)
                {
                    DrawCurvedStrand(_strands[5], lPos, barA1, 0.24f - vib, 0.014f,
                        primaryWireWidth * 1.05f, moveWirePrimaryColor, alpha, true);
                    DrawCurvedStrand(_strands[6], lMid, barB1, 0.14f + vib, 0.012f,
                        secondaryWireWidth * 0.95f, bridgeWireColor, alpha * 0.88f, true);
                }

                if (extend >= 0.65f)
                {
                    float rigAlpha = alpha * Mathf.Clamp01((extend - 0.65f) / 0.35f);

                    // 2) Luminous Golden-Cyan Marionette Crossbar (X-Cross Frame above enemy!)
                    DrawCurvedStrand(_strands[7], barA1, barA2, 0.03f, 0.004f,
                        primaryWireWidth * 1.18f, puppetCrossbarColor, rigAlpha, true);
                    DrawCurvedStrand(_strands[8], barB1, barB2, -0.02f, 0.004f,
                        primaryWireWidth * 1.05f, new Color(0.75f, 0.98f, 1.0f, 1.0f), rigAlpha, true);

                    // 3) 4 Taut Vertical Marionette Drop Filaments hanging down onto enemy body!
                    DrawCurvedStrand(_strands[9], barA1, curTarget + new Vector3(-0.34f, 0.04f, 0f), -0.03f, 0.008f,
                        secondaryWireWidth * 0.95f, moveWirePrimaryColor, rigAlpha * 0.96f, true);
                    DrawCurvedStrand(_strands[10], barA2, curTarget + new Vector3(0.34f, 0.04f, 0f), 0.03f, 0.008f,
                        secondaryWireWidth * 0.95f, combatSlashColor, rigAlpha * 0.96f, true);
                    DrawCurvedStrand(_strands[11], barB1, curTarget + new Vector3(-0.08f, 0.32f, 0f), 0.01f, 0.006f,
                        secondaryWireWidth * 0.90f, Color.white, rigAlpha * 0.92f, true);
                    DrawCurvedStrand(_strands[12], barB2, curTarget + new Vector3(0.08f, -0.26f, 0f), -0.02f, 0.008f,
                        secondaryWireWidth * 0.90f, puppetCrossbarColor, rigAlpha * 0.92f, true);

                    // 4) 2 Glowing X-Wrap Silk Cocoon Loops cinched tight around the captured enemy!
                    float bindPulse = 1.0f + 0.06f * Mathf.Sin(Time.time * 18f);
                    DrawSilkBindLoop(_strands[13], curTarget, 0.56f * bindPulse, 0.22f * bindPulse, 32f + Mathf.Sin(Time.time * 6f) * 8f,
                        primaryWireWidth * 1.05f, puppetCocoonColor, rigAlpha);
                    DrawSilkBindLoop(_strands[14], curTarget, 0.56f * bindPulse, 0.22f * bindPulse, -32f - Mathf.Sin(Time.time * 6f) * 8f,
                        primaryWireWidth * 0.98f, moveWirePrimaryColor, rigAlpha);

                    // 5) Radiant Silk Knot Star at center of the Marionette Crossbar!
                    ShowMote(_puppetCrossbarMote, crossCenter, true, 1.35f * rigAlpha);
                }
            }
            else if (_combatMode == CombatWireMode.ThrowPuppet)
            {
                // ==================================================================
                // PUPPET THROW WHIP-SLING SILK!
                // Stays visibly tethered to the rocketing enemy with a snapping
                // triple-strand silk whip-wave, then recoils cleanly!
                // ==================================================================
                if (_combatTarget != null && _combatTarget.IsAlive)
                {
                    _throwLastTargetPos = _combatTarget.AttachCenterWorld;
                }

                bool snapBack = u >= 0.72f || (_combatTarget != null && !_combatTarget.IsAlive);
                float whipAlpha = snapBack
                    ? Mathf.Clamp01(1f - (u - 0.72f) / 0.28f)
                    : 1.0f;

                Vector3 slingTip = snapBack
                    ? Vector3.Lerp(_throwLastTargetPos, rPos, Mathf.Clamp01((u - 0.72f) / 0.28f))
                    : _throwLastTargetPos;

                // Secondary fingertip anchors for multi-strand whip fan
                Vector3 rMid = rPos + new Vector3(-dirX * 0.04f, -0.06f, 0f);
                if (frame != null && frame.TryGetFinger("right_middle", out var rmPt))
                {
                    rMid = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, rmPt);
                }

                // Dynamic whip-crack wave traveling from fingertips -> hurtling marionette!
                float whipWave = Mathf.Lerp(0.32f, 0.04f, Mathf.Clamp01(u * 1.8f));
                float bowMain = (dirX >= 0f ? 1f : -1f) * Mathf.Sin(u * Mathf.PI * 2.2f) * 0.42f * (1f - u * 0.55f);

                DrawCurvedStrand(_strands[2], rPos, slingTip, bowMain, whipWave * 0.35f,
                    primaryWireWidth * 1.45f, puppetCrossbarColor, whipAlpha, true);
                DrawCurvedStrand(_strands[3], rMid, slingTip + new Vector3(0f, 0.14f, 0f), -bowMain * 0.75f + 0.14f, whipWave * 0.28f,
                    primaryWireWidth * 1.15f, puppetCocoonColor, whipAlpha * 0.96f, true);
                DrawCurvedStrand(_strands[15], rPos + new Vector3(0f, -0.05f, 0f), slingTip + new Vector3(0f, -0.14f, 0f), bowMain * 0.55f - 0.16f, whipWave * 0.25f,
                    secondaryWireWidth * 1.15f, moveWirePrimaryColor, whipAlpha * 0.90f, true);

                // Tight glowing silk sling loop around the rocketing marionette while tethered!
                if (!snapBack)
                {
                    float spin = Time.time * 520f;
                    DrawSilkBindLoop(_strands[13], slingTip, 0.62f, 0.24f, spin, primaryWireWidth * 1.15f, puppetCrossbarColor, whipAlpha);
                    DrawSilkBindLoop(_strands[14], slingTip, 0.62f, 0.24f, spin + 90f, primaryWireWidth * 1.05f, puppetCocoonColor, whipAlpha);
                }

                ShowMote(_combatHandMote, rPos, true, 1.45f * whipAlpha);
            }
            else if (_combatMode == CombatWireMode.ApproachHeavy)
            {
                // Golden-Lavender High-Tension ODM Reel-In toward Heavy Enemy!
                Vector3 targetCenter = _combatTarget != null
                    ? _combatTarget.AttachCenterWorld
                    : (transform.position + _combatFallbackDir * defaultPullReach);

                if (!_combatBindNotified && _combatTarget != null)
                {
                    _combatBindNotified = true;
                    _combatTarget.OnWireBindStart();
                }

                float vib = Mathf.Sin(Time.time * 95f) * 0.012f;
                DrawCurvedStrand(_strands[2], rPos, targetCenter + new Vector3(0f, 0.06f, 0f), vib, 0.010f,
                    primaryWireWidth * 1.35f, heavyApproachColor, 1.0f, true);
                DrawCurvedStrand(_strands[3], rPos + new Vector3(0f, -0.04f, 0f), targetCenter + new Vector3(0f, -0.08f, 0f), -vib, 0.014f,
                    secondaryWireWidth, combatSlashColor, 0.90f, true);
            }
        }

        private void HideCombatStrands()
        {
            for (int i = 2; i < _strands.Length; i++)
            {
                if (_strands[i] != null) _strands[i].enabled = false;
            }
            if (_combatHandMote != null) _combatHandMote.enabled = false;
            if (_puppetCrossbarMote != null) _puppetCrossbarMote.enabled = false;
        }

        private void DrawSilkBindLoop(LineRenderer lr, Vector3 center, float rx, float ry, float tiltDeg,
            float width, Color baseColor, float alpha)
        {
            const int segs = 22;
            lr.enabled = true;
            lr.loop = true;
            lr.positionCount = segs;
            lr.sortingOrder = _sr.sortingOrder + 14;
            lr.startWidth = width;
            lr.endWidth = width;
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            lr.startColor = c;
            lr.endColor = c;

            float radTilt = tiltDeg * Mathf.Deg2Rad;
            float cosT = Mathf.Cos(radTilt);
            float sinT = Mathf.Sin(radTilt);
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float lx = Mathf.Cos(a) * rx;
                float ly = Mathf.Sin(a) * ry;
                float wx = lx * cosT - ly * sinT;
                float wy = lx * sinT + ly * cosT;
                lr.SetPosition(i, new Vector3(center.x + wx, center.y + wy, center.z - 0.07f));
            }
        }

        // ======================================================================
        // BEZIER CURVE + DEPTH SORTING + PROCEDURAL PIXEL TEXTURES
        // ======================================================================

        private void DrawCurvedStrand(LineRenderer lr, Vector3 start, Vector3 end, float bowHeight, float waveAmp,
            float width, Color baseColor, float alpha, bool isInFrontOfBody)
        {
            lr.enabled = true;
            lr.sortingOrder = isInFrontOfBody ? (_sr.sortingOrder + 2) : (_sr.sortingOrder - 1);
            lr.startWidth = width;
            lr.endWidth = width * 0.65f;

            Color cStart = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            Color cEnd = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha * 0.72f);
            lr.startColor = cStart;
            lr.endColor = cEnd;

            Vector3 mid = (start + end) * 0.5f;
            Vector3 dir = end - start;
            Vector3 perp = dir.sqrMagnitude > 0.0001f
                ? new Vector3(-dir.y, dir.x, 0f).normalized
                : Vector3.up;
            if (perp.y < 0f) perp = -perp;
            Vector3 ctrl = mid + perp * bowHeight;

            float timePhase = Time.time * 44f;
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float omt = 1f - t;
                Vector3 p = (omt * omt) * start + (2f * omt * t) * ctrl + (t * t) * end;
                float env = Mathf.Sin(t * Mathf.PI);
                p += perp * (Mathf.Sin(t * 14f - timePhase) * waveAmp * env);
                p.z = Mathf.Lerp(start.z, end.z, t) + (isInFrontOfBody ? -0.04f : 0.04f);
                lr.SetPosition(i, p);
            }
        }

        private void ShowMote(SpriteRenderer mote, Vector3 pos, bool inFront, float scale)
        {
            if (mote == null) return;
            mote.enabled = true;
            mote.sortingOrder = inFront ? (_sr.sortingOrder + 4) : (_sr.sortingOrder - 1);
            mote.transform.position = new Vector3(pos.x, pos.y, inFront ? -0.05f : 0.05f);
            float pulse = 1f + 0.18f * Mathf.Sin(Time.time * 24f);
            mote.transform.localScale = Vector3.one * (scale * pulse);
        }

        private void UpdateDebugDots(SpriteFrameAnchors frame)
        {
            if (frame == null)
            {
                HideAllDebugDots();
                return;
            }
            foreach (var kv in _debugDots)
            {
                if (frame.TryGetFinger(kv.Key, out var pt))
                {
                    kv.Value.enabled = true;
                    kv.Value.transform.position = FingertipAnchorDatabase.ToWorldPosition(transform, _sr, pt, -0.06f);
                }
                else
                {
                    kv.Value.enabled = false;
                }
            }
        }

        private void HideAllDebugDots()
        {
            foreach (var kv in _debugDots)
            {
                if (kv.Value != null) kv.Value.enabled = false;
            }
        }

        private static Texture2D CreatePixelThreadTexture()
        {
            // 32x12 Point-filtered 192px-style Luminous Puppeteer Silk texture:
            // 1px dark-indigo ink outline along top & bottom edges + pure luminous pearl silk core
            // + traveling diamond glint beads so threads pop razor-sharp against bright neon & dark night!
            int w = 32, h = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool bead = (x % 16 >= 6 && x % 16 <= 9);
                    Color c;
                    if (y == 0 || y == h - 1)
                    {
                        c = new Color(0f, 0f, 0f, 0f);
                    }
                    else if (y == 1 || y == h - 2)
                    {
                        c = new Color(0.08f, 0.05f, 0.20f, bead ? 0.98f : 0.88f); // crisp 1px dark-ink outline!
                    }
                    else if (y == 2 || y == h - 3)
                    {
                        c = bead
                            ? new Color(1.0f, 0.96f, 1.0f, 0.96f)
                            : new Color(0.84f, 0.82f, 0.98f, 0.90f);
                    }
                    else if (y >= 4 && y <= 7)
                    {
                        c = new Color(1.0f, 1.0f, 1.0f, 1.0f); // pure luminous silk core!
                    }
                    else
                    {
                        c = new Color(0.95f, 0.92f, 1.0f, 0.96f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Sprite CreateGlowMoteSprite()
        {
            int s = 16;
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
                    float star = Mathf.Pow(Mathf.Abs(dx) + 0.001f, 0.55f) + Mathf.Pow(Mathf.Abs(dy) + 0.001f, 0.55f);
                    float a = Mathf.Clamp01((r < 0.42f ? 1f : 0f) + (star < 0.85f ? 0.85f : 0f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 110f);
        }

        private static Sprite CreateTinyDotSprite()
        {
            int s = 6;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, (x == 0 || x == s - 1 || y == 0 || y == s - 1) ? new Color(0.08f, 0.08f, 0.12f, 0.9f) : Color.white);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 96f);
        }
    }
}

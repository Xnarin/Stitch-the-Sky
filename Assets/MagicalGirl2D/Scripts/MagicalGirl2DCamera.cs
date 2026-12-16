using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicalGirl2D
{
    /// <summary>
    /// Cinematic 2.5D (HD-2D) Action Camera Controller with:
    /// - Velocity-driven 2D look-ahead (leads ahead of swings, dives, and dashes)
    /// - Context-aware dynamic framing & zoom (Swing wide-arc, Combat midpoint bias, Ricochet bullet-time close-up, Transform push-in)
    /// - Spring-damped Impact Zoom Punch & Directional Camera Kick
    /// - Subtle Dynamic Dutch Tilt on high-speed swings/dashes + Landing Cushion Bounce
    /// - 3D Side-Alley Orbital View Rotation (AlleyDepthZone), [P] 2.5D/Ortho, [N] Time of Day, [O] CamWork Toggle
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MagicalGirl2DCamera : MonoBehaviour
    {
        public enum TimeOfDay { MagicalNight = 0, GoldenSunset = 1, ClearDay = 2 }

        [Header("Target & Street Framing")]
        public Transform target;
        [SerializeField] private float heightOffset = 1.80f;
        [SerializeField] private float streetDistance = 11.4f;
        [SerializeField] private float perspectivePitchDeg = 4.5f;
        [SerializeField] private float perspectiveFov = 28f;
        [SerializeField] private float orthographicSize = 2.85f;

        [Header("Smooth Follow & Bounds")]
        [SerializeField] private float smoothTimeX = 0.14f;
        [SerializeField] private float smoothTimeY = 0.18f;
        [SerializeField] private float smoothTimeZ = 0.18f;
        [SerializeField] private float orbitSmoothSpeed = 4.2f;
        [SerializeField] private float lookAheadDistance = 0.85f;
        [SerializeField] private float lookAheadSmooth = 5.0f;
        [SerializeField] private float minX = -21.5f;
        [SerializeField] private float maxX = 21.5f;
        [SerializeField] private float minY = 1.65f;
        [SerializeField] private float maxY = 8.4f;

        [Header("Cinematic Camera Work (Inspector Tunable)")]
        public bool enableDynamicCameraWork = true;
        [SerializeField] private float velocityLookAheadX = 0.24f;
        [SerializeField] private float velocityLookAheadY = 0.14f;
        [SerializeField] private float maxVelocityLeadX = 2.45f;
        [SerializeField] private float maxVelocityLeadY = 1.35f;
        [SerializeField] private float swingZoomOutDist = 1.65f;
        [SerializeField] private float swingAnchorFocusBias = 0.20f;
        [SerializeField] private float combatTargetFocusBias = 0.20f;
        [SerializeField] private float ricochetZoomInDist = -2.85f;
        [SerializeField] private float ricochetFovDelta = -4.2f;
        [SerializeField] private float transformZoomInDist = -2.10f;
        [SerializeField] private float maxDutchTiltDeg = 2.6f;
        [SerializeField] private float dutchTiltSpeed = 6.5f;
        [SerializeField] private float zoomPunchReturnSpeed = 9.5f;
        [SerializeField] private float kickReturnSpeed = 14.0f;
        [SerializeField] private float landingBounceMaxDip = 0.32f;

        [Header("Game Feel: Screen Shake & Dynamic Speed FOV")]
        [SerializeField] private float maxSpeedFovBonus = 5.5f;
        [SerializeField] private float speedForMaxFov = 14.0f;
        [SerializeField] private float shakeDecayRate = 2.8f;
        [SerializeField] private float maxShakeOffset = 0.28f;

        [Header("Atmosphere Presets (Auto-Wired by City Builder)")]
        public TimeOfDay currentTimeOfDay = TimeOfDay.MagicalNight;
        public bool showCameraDebugBadge = false;
        public Material skyNight;
        public Material skySunset;
        public Material skyDay;
        public Light directionalLight;

        private Camera _cam;
        private SpriteRenderer _targetSr;
        private Rigidbody2D _targetRb;
        private AlleyDepthZone[] _alleys;

        public Transform EmpressFocus { get; set; }
        float theatreZoom, arenaPullback;
        private Vector3 _focusPos;
        private Vector3 _focusVel;
        private Vector2 _currentLookAhead2D;
        private float _currentYaw;
        private float _currentPitch;
        private float _currentRoll;
        private float _currentDistance;
        private float _currentFov;
        private float _speedFovOffset;
        private float _shakeTrauma;
        private bool _isPerspective = true;

        // Cinematic Camera Work Runtime States
        private float _actionDistOffset;
        private float _actionFovOffset;
        private float _zoomPunchOffset;
        private bool _ultimateZoomOutActive;
        private float _ultimateTargetExtraDist = 11.5f;
        private float _ultimateTargetExtraFov = 15.0f;
        private float _ultimateCurrentDist;
        private float _ultimateCurrentFov;
        private float _ultimateCurrentLiftY;
        private Vector2 _directionalKickOffset;
        private float _landingDipOffset;
        private float _landingDipVel;

        // Live Context Fed by MagicalGirl2DController
        private bool _ctxSwinging;
        private Vector3 _ctxAnchorPos;
        private bool _ctxHasCombatTarget;
        private Vector3 _ctxCombatTargetPos;
        private bool _ctxRicochetSlowMo;
        private bool _ctxTransforming;

        public float CurrentOrbitYaw => _currentYaw;

        public void RefreshAlleys()
        {
            _alleys = FindObjectsByType<AlleyDepthZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        public void SetBounds(float newMinX, float newMaxX, float newMinY = 1.65f, float newMaxY = 12.2f)
        {
            minX = newMinX;
            maxX = newMaxX;
            minY = newMinY;
            maxY = newMaxY;
        }

        public void AddShake(float trauma)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + trauma);
        }

        /// <summary>
        /// Triggers a crisp directional camera kick + spring-damped zoom punch + shake on heavy hits,
        /// finishers, shatters, and overdrive slingshot launches!
        /// </summary>
        public void TriggerImpactPunch(Vector2 kickDirection, float zoomPunchDist = -0.85f, float trauma = 0.35f)
        {
            AddShake(trauma);
            if (!enableDynamicCameraWork) return;

            _zoomPunchOffset = Mathf.Clamp(_zoomPunchOffset + zoomPunchDist, -2.2f, 1.4f);
            if (kickDirection.sqrMagnitude > 0.001f)
            {
                Vector2 dir = kickDirection.normalized;
                _directionalKickOffset += dir * Mathf.Clamp(trauma * 0.55f, 0.08f, 0.34f);
                _directionalKickOffset = Vector2.ClampMagnitude(_directionalKickOffset, 0.42f);
            }
        }

        /// <summary>
        /// Subtle elastic downward camera cushion when landing from high aerial chains.
        /// </summary>
        public void TriggerLandingBounce(float impactSpeed)
        {
            if (!enableDynamicCameraWork) return;
            float norm = Mathf.Clamp01((impactSpeed - 4.5f) / 11.0f);
            if (norm <= 0.02f) return;
            _landingDipVel = -Mathf.Lerp(1.6f, 4.8f, norm);
        }

        /// <summary>
        /// Feeds live player combat/swing state so the camera choreographs framing & zoom smoothly.
        /// </summary>
        public void SetUltimateZoomOut(bool active, float extraDist = 4.5f, float extraFov = 6.5f)
        {
            _ultimateZoomOutActive = active;
            _ultimateTargetExtraDist = Mathf.Max(0f, extraDist);
            _ultimateTargetExtraFov = Mathf.Max(0f, extraFov);
        }

        public void SetActionContext(
            bool isSwinging,
            Vector3 attachedAnchorPos,
            bool hasCombatTarget,
            Vector3 combatTargetPos,
            bool isRicochetSlowMo,
            bool isTransforming)
        {
            _ctxSwinging = isSwinging;
            _ctxAnchorPos = attachedAnchorPos;
            _ctxHasCombatTarget = hasCombatTarget;
            _ctxCombatTargetPos = combatTargetPos;
            _ctxRicochetSlowMo = isRicochetSlowMo;
            _ctxTransforming = isTransforming;
        }

        public void ConfigureFraming(float dist, float hOffset, float minCamX, float maxCamX, float minCamY, float maxCamY)
        {
            streetDistance = dist;
            heightOffset = hOffset;
            minX = minCamX;
            maxX = maxCamX;
            minY = minCamY;
            maxY = maxCamY;
            _currentDistance = dist;
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _currentYaw = 0f;
            _currentPitch = perspectivePitchDeg;
            _currentRoll = 0f;
            _currentDistance = streetDistance;
            _currentFov = perspectiveFov;
            ApplyProjectionMode();
            ApplyAtmosphere(currentTimeOfDay);
        }

        private void Start()
        {
            _alleys = FindObjectsByType<AlleyDepthZone>();
            if (target == null)
            {
                var player = FindAnyObjectByType<MagicalGirl2DController>();
                if (player != null) target = player.transform;
            }
            if (target != null)
            {
                _targetSr = target.GetComponent<SpriteRenderer>();
                _targetRb = target.GetComponent<Rigidbody2D>();
                _focusPos = ComputeDesiredFocus(Vector2.zero, 0f);
                ApplyCameraTransform();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.pKey.wasPressedThisFrame)
            {
                _isPerspective = !_isPerspective;
                ApplyProjectionMode();
            }

            if (kb.nKey.wasPressedThisFrame)
            {
                currentTimeOfDay = (TimeOfDay)(((int)currentTimeOfDay + 1) % 3);
                ApplyAtmosphere(currentTimeOfDay);
            }

            if (kb.oKey.wasPressedThisFrame)
            {
                enableDynamicCameraWork = !enableDynamicCameraWork;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);

            // 1. Check if player is entering / inside any 3D AlleyDepthZone!
            float orbitBlend = 0f;
            float targetYaw = 0f;
            float targetPitch = _isPerspective ? perspectivePitchDeg : 0f;
            float targetDist = streetDistance;
            float targetFov = perspectiveFov;

            if (_alleys != null)
            {
                foreach (var z in _alleys)
                {
                    if (z == null) continue;
                    float b = z.GetCameraOrbitBlend(target.position);
                    if (b > orbitBlend)
                    {
                        orbitBlend = b;
                        targetYaw = Mathf.Lerp(0f, z.alleyCameraYawDeg, b);
                        targetPitch = Mathf.Lerp(_isPerspective ? perspectivePitchDeg : 0f, z.alleyCameraPitchDeg, b);
                        targetDist = Mathf.Lerp(streetDistance, z.alleyCameraDistance, b);
                        targetFov = Mathf.Lerp(perspectiveFov, z.alleyCameraFov, b);
                    }
                }
            }

            _currentYaw = Mathf.Lerp(_currentYaw, targetYaw, dt * orbitSmoothSpeed);
            _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, dt * orbitSmoothSpeed);
            _currentDistance = Mathf.Lerp(_currentDistance, targetDist, dt * orbitSmoothSpeed);
            _currentFov = Mathf.Lerp(_currentFov, targetFov, dt * orbitSmoothSpeed);

            // 2. Context-Aware Cinematic Framing Distance, FOV & Dutch Tilt!
            Vector2 vel = _targetRb != null ? _targetRb.linearVelocity : Vector2.zero;
            float targetSpeed = vel.magnitude;

            float desiredActionDist = 0f;
            float desiredActionFov = 0f;
            float desiredRoll = 0f;

            if (enableDynamicCameraWork && orbitBlend < 0.35f)
            {
                if (_ctxRicochetSlowMo)
                {
                    desiredActionDist = ricochetZoomInDist;
                    desiredActionFov = ricochetFovDelta;
                }
                else if (_ctxTransforming)
                {
                    desiredActionDist = transformZoomInDist;
                    desiredActionFov = -2.5f;
                }
                else if (_ctxSwinging || targetSpeed > 8.5f)
                {
                    float speedFactor = Mathf.Clamp01((targetSpeed - 4.0f) / 10.0f);
                    desiredActionDist = swingZoomOutDist * Mathf.Max(_ctxSwinging ? 0.65f : 0f, speedFactor);
                }

                // Subtle Dutch Tilt leaning smoothly into high-speed horizontal motion
                float horizNorm = Mathf.Clamp(vel.x / 13.0f, -1f, 1f);
                desiredRoll = -horizNorm * maxDutchTiltDeg * (_ctxSwinging ? 1.15f : 0.72f);
            }

            float actionZoomRate = _ctxRicochetSlowMo ? 11.0f : 4.2f;
            _actionDistOffset = Mathf.Lerp(_actionDistOffset, desiredActionDist, dt * actionZoomRate);
            _actionFovOffset = Mathf.Lerp(_actionFovOffset, desiredActionFov, dt * actionZoomRate);
            _currentRoll = Mathf.Lerp(_currentRoll, desiredRoll, dt * dutchTiltSpeed);

            // Sweeping Panoramic Ultimate Zoom-Out framing the entire AoE Skyline Domain!
            float ultLerp = _ultimateZoomOutActive ? 6.2f : 4.2f;
            _ultimateCurrentDist = Mathf.Lerp(_ultimateCurrentDist, _ultimateZoomOutActive ? _ultimateTargetExtraDist : 0f, dt * ultLerp);
            _ultimateCurrentFov = Mathf.Lerp(_ultimateCurrentFov, _ultimateZoomOutActive ? _ultimateTargetExtraFov : 0f, dt * ultLerp);
            _ultimateCurrentLiftY = Mathf.Lerp(_ultimateCurrentLiftY, _ultimateZoomOutActive ? 0.65f : 0f, dt * ultLerp);

            // Dynamic Speed FOV rush (suppressed during tight ricochet close-up)
            float desiredSpeedFov = (_ctxRicochetSlowMo || !enableDynamicCameraWork)
                ? 0f
                : Mathf.Clamp01((targetSpeed - 5.5f) / Mathf.Max(1f, speedForMaxFov - 5.5f)) * maxSpeedFovBonus;
            _speedFovOffset = Mathf.Lerp(_speedFovOffset, desiredSpeedFov, dt * 4.5f);

            // Spring-damped Impact Zoom Punch, Directional Kick & Landing Bounce
            _zoomPunchOffset = Mathf.Lerp(_zoomPunchOffset, 0f, dt * zoomPunchReturnSpeed);
            _directionalKickOffset = Vector2.Lerp(_directionalKickOffset, Vector2.zero, dt * kickReturnSpeed);

            // Critically-damped spring for landing cushion dip
            float springForce = -_landingDipOffset * 110f - _landingDipVel * 16f;
            _landingDipVel += springForce * dt;
            _landingDipOffset = Mathf.Clamp(_landingDipOffset + _landingDipVel * dt, -landingBounceMaxDip, landingBounceMaxDip * 0.45f);

            if (_shakeTrauma > 0f)
            {
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - shakeDecayRate * dt);
            }

            // 3. Velocity-Driven 2D Look-Ahead + Context Focus Bias!
            float dirX = (_targetSr != null && _targetSr.flipX) ? 1f : -1f;
            Vector2 desiredLead = new Vector2(dirX * lookAheadDistance, 0f);
            if (enableDynamicCameraWork)
            {
                float vxLead = Mathf.Clamp(vel.x * velocityLookAheadX, -maxVelocityLeadX, maxVelocityLeadX);
                float vyLead = Mathf.Clamp(vel.y * velocityLookAheadY, -maxVelocityLeadY, maxVelocityLeadY);
                desiredLead = new Vector2(dirX * lookAheadDistance * 0.55f + vxLead, vyLead);
            }
            desiredLead *= (1f - orbitBlend);
            _currentLookAhead2D = Vector2.Lerp(_currentLookAhead2D, desiredLead, dt * lookAheadSmooth);

            Vector3 desiredFocus = ComputeDesiredFocus(_currentLookAhead2D, orbitBlend);
            theatreZoom = Mathf.MoveTowards(theatreZoom, EmpressFocus ? 1 : 0, dt*2.6f);
            var boss=Stage1Director.Instance ? Stage1Director.Instance.BossRef : null;
            float separation=0;
            if (EmpressFocus) desiredFocus = EmpressFocus.position + Vector3.up*.22f;
            else if(boss && boss.IsActive && target)
            {
                float dx=boss.transform.position.x-target.position.x;
                separation=Mathf.InverseLerp(3,16,Mathf.Abs(dx));
                desiredFocus.x=Mathf.Lerp(desiredFocus.x,target.position.x+dx*.48f,Mathf.Clamp01(separation*2));
                desiredFocus.y=Mathf.Lerp(desiredFocus.y,Mathf.Max(desiredFocus.y,7.35f),separation);
            }
            arenaPullback=Mathf.MoveTowards(arenaPullback,separation,dt*1.8f);
            float followSpeedMul = _ctxRicochetSlowMo ? 0.55f : 1.0f;
            float fx = Mathf.SmoothDamp(_focusPos.x, desiredFocus.x, ref _focusVel.x, smoothTimeX * followSpeedMul, Mathf.Infinity, dt);
            float fy = Mathf.SmoothDamp(_focusPos.y, desiredFocus.y, ref _focusVel.y, smoothTimeY * followSpeedMul, Mathf.Infinity, dt);
            float fz = Mathf.SmoothDamp(_focusPos.z, desiredFocus.z, ref _focusVel.z, smoothTimeZ, Mathf.Infinity, dt);
            _focusPos = new Vector3(fx, fy, fz);

            ApplyCameraTransform();
        }

        private Vector3 ComputeDesiredFocus(Vector2 lookAhead2D, float orbitBlend)
        {
            float baseX = target.position.x + lookAhead2D.x;
            float baseY = target.position.y + heightOffset + lookAhead2D.y;

            if (enableDynamicCameraWork && orbitBlend < 0.35f)
            {
                // Subtle upward/arc bias toward attached overhead swing anchor
                if (_ctxSwinging)
                {
                    Vector2 toAnchor = (Vector2)(_ctxAnchorPos - target.position);
                    toAnchor = Vector2.ClampMagnitude(toAnchor, 4.5f);
                    baseX += toAnchor.x * swingAnchorFocusBias;
                    baseY += toAnchor.y * swingAnchorFocusBias;
                }

                // Subtle combat midpoint bias toward locked/nearby enemy
                if (_ctxHasCombatTarget)
                {
                    Vector2 toEnemy = (Vector2)(_ctxCombatTargetPos - target.position);
                    toEnemy = Vector2.ClampMagnitude(toEnemy, 5.2f);
                    baseX += toEnemy.x * combatTargetFocusBias;
                    baseY += toEnemy.y * combatTargetFocusBias * 0.8f;
                }
            }

            float tx = Mathf.Clamp(baseX, minX, maxX);
            float ty = Mathf.Clamp(baseY + _ultimateCurrentLiftY, minY, maxY + 3.0f);
            float tz = target.position.z + orbitBlend * 1.15f;
            return new Vector3(tx, ty, tz);
        }

        private void ApplyCameraTransform()
        {
            float effectiveDist = Mathf.Max(5.0f, _currentDistance + _actionDistOffset + _zoomPunchOffset + _ultimateCurrentDist);
            effectiveDist *= 1 - .09f * theatreZoom + .87f * arenaPullback;
            if (_cam != null)
            {
                if (_isPerspective)
                {
                    _cam.fieldOfView = Mathf.Clamp(_currentFov + _speedFovOffset + _actionFovOffset + _ultimateCurrentFov, 18f, 58f);
                }
                else
                {
                    float distRatio = effectiveDist / Mathf.Max(1f, streetDistance);
                    _cam.orthographicSize = Mathf.Clamp(orthographicSize * distRatio, 1.8f, 9.5f);
                }
            }

            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, _currentRoll);
            Vector3 shake = Vector3.zero;
            if (_shakeTrauma > 0.001f)
            {
                float mag = _shakeTrauma * _shakeTrauma * maxShakeOffset;
                shake = new Vector3((Mathf.PerlinNoise(Time.unscaledTime * 42f, 0.3f) - 0.5f) * 2f * mag,
                                    (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 42f) - 0.5f) * 2f * mag, 0f);
            }
            Vector3 dynamicOffset = new Vector3(_directionalKickOffset.x, _directionalKickOffset.y + _landingDipOffset, 0f);
            transform.rotation = rot;
            transform.position = _focusPos + dynamicOffset - (rot * Vector3.forward) * effectiveDist + shake;
        }

        public void ApplyProjectionMode()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _cam.orthographic = !_isPerspective;
            if (_isPerspective)
            {
                _cam.fieldOfView = perspectiveFov;
            }
            else
            {
                _cam.orthographicSize = orthographicSize;
            }
            ApplyCameraTransform();
        }

        public void ApplyAtmosphere(TimeOfDay tod)
        {
            currentTimeOfDay = tod;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;

            if (tod == TimeOfDay.MagicalNight)
            {
                if (skyNight != null) RenderSettings.skybox = skyNight;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.14f, 0.18f, 0.34f);
                RenderSettings.ambientEquatorColor = new Color(0.11f, 0.13f, 0.24f);
                RenderSettings.ambientGroundColor = new Color(0.06f, 0.06f, 0.12f);
                RenderSettings.fogColor = new Color(0.055f, 0.068f, 0.145f);
                RenderSettings.fogStartDistance = 20f;
                RenderSettings.fogEndDistance = 68f;
                if (directionalLight != null)
                {
                    directionalLight.color = new Color(0.68f, 0.78f, 1.0f);
                    directionalLight.intensity = 1.05f;
                    directionalLight.transform.rotation = Quaternion.Euler(32f, -30f, 0f);
                }
            }
            else if (tod == TimeOfDay.GoldenSunset)
            {
                if (skySunset != null) RenderSettings.skybox = skySunset;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.55f, 0.38f, 0.56f);
                RenderSettings.ambientEquatorColor = new Color(0.72f, 0.45f, 0.36f);
                RenderSettings.ambientGroundColor = new Color(0.24f, 0.16f, 0.24f);
                RenderSettings.fogColor = new Color(0.42f, 0.27f, 0.36f);
                RenderSettings.fogStartDistance = 20f;
                RenderSettings.fogEndDistance = 52f;
                if (directionalLight != null)
                {
                    directionalLight.color = new Color(1.0f, 0.72f, 0.48f);
                    directionalLight.intensity = 1.65f;
                    directionalLight.transform.rotation = Quaternion.Euler(22f, -48f, 0f);
                }
            }
            else
            {
                if (skyDay != null) RenderSettings.skybox = skyDay;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.96f);
                RenderSettings.ambientEquatorColor = new Color(0.52f, 0.60f, 0.70f);
                RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.34f);
                RenderSettings.fogColor = new Color(0.66f, 0.78f, 0.92f);
                RenderSettings.fogStartDistance = 22f;
                RenderSettings.fogEndDistance = 56f;
                if (directionalLight != null)
                {
                    directionalLight.color = new Color(1.0f, 0.96f, 0.88f);
                    directionalLight.intensity = 1.75f;
                    directionalLight.transform.rotation = Quaternion.Euler(46f, -36f, 0f);
                }
            }
            DynamicGI.UpdateEnvironment();
        }

        private void OnGUI()
        {
            if (!showCameraDebugBadge) return;
            GUIStyle badge = new GUIStyle(GUI.skin.box);
            badge.alignment = TextAnchor.MiddleRight;
            badge.fontSize = 13;
            badge.normal.textColor = new Color(0.92f, 0.96f, 1f);
            badge.padding = new RectOffset(10, 10, 4, 4);

            string proj = _isPerspective ? "2.5D" : "2D Ortho";
            string tod = currentTimeOfDay switch
            {
                TimeOfDay.MagicalNight => "Night",
                TimeOfDay.GoldenSunset => "Sunset",
                _ => "Day"
            };
            string cw = enableDynamicCameraWork ? "ON" : "OFF";
            string yawStr = Mathf.Abs(_currentYaw) > 3f ? $" | Orbit {_currentYaw:F0}°" : "";
            string msg = $"[P] {proj}{yawStr} | [N] {tod} | [O] CamWork {cw}";
            GUI.Box(new Rect(Screen.width - 390, 14, 376, 32), msg, badge);
        }
    }
}

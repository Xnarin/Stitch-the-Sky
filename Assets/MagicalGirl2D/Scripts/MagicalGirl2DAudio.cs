using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Studio-Grade Stereo Procedural DSP Action SFX Engine for Magical Girl Puppeteer x SANABI Wire Combat.
    /// Zero external audio files required — synthesizes rich 44.1kHz stereo buffers at startup using:
    /// - Karplus-Strong physical plucked silk/harp string modeling (wire shoot, latch, puppet bind, whip-throw)
    /// - Swept resonant State-Variable Filter (SVF) air/silk whooshes (zero harsh raw static!)
    /// - Inharmonic FM crystalline bell & choir shimmer with stereo Haas width & early-reflection reverb tail
    /// - Soft-saturated (tanh) cinematic sub-bass punch for finishers, heavy hits, ricochet, and Puppet Crash
    /// - 6-voice AudioSource pool so overlapping SFX never corrupt each other's pitch!
    /// </summary>
    public partial class MagicalGirl2DAudio : MonoBehaviour
    {
        public static MagicalGirl2DAudio Instance { get; private set; }

        [Header("Audio Mix (Inspector Tunable)")]
        [Range(0f, 1f)] public float masterVolume = 0.78f;
        [Range(0f, 0.14f)] public float sfxPitchVariance = 0.045f;
        public bool enableTensionHum = true;
        public bool muteAudio = false;

        private const int SampleRate = 44100;
        private const int VoicePoolSize = 8;

        private AudioSource[] _voices;
        private int _nextVoiceIndex;
        private AudioSource _tensionSource;

        private AudioClip _clipWireShoot;
        private AudioClip _clipAnchorLatch;
        private AudioClip _clipWireZip;
        private AudioClip _clipSlingshotNormal;
        private AudioClip _clipSlingshotOverdrive;
        private AudioClip _clipSlash1;
        private AudioClip _clipSlash2;
        private AudioClip _clipSlashFinisher;
        private AudioClip _clipHitNormal;
        private AudioClip _clipHitFinisher;
        private AudioClip _clipHitHeavy;
        private AudioClip _clipShatterLight;
        private AudioClip _clipShatterHeavy;
        private AudioClip _clipLightPull;
        private AudioClip _clipHeavyApproach;
        private AudioClip _clipRicochetEnter;
        private AudioClip _clipRicochetLaunch;
        private AudioClip _clipDash;
        private AudioClip _clipJump;
        private AudioClip _clipLand;
        private AudioClip _clipTransformToAfter;
        private AudioClip _clipTransformToBefore;
        private AudioClip _clipTensionLoop;
        private AudioClip _clipEnemyTelegraphLight;
        private AudioClip _clipEnemyTelegraphHeavy;
        private AudioClip _clipEnemyFireLight;
        private AudioClip _clipEnemyFireHeavy;
        private AudioClip _clipPlayerHurt;
        private AudioClip _clipPerfectDodge;
        private AudioClip _clipProjectileDeflect;
        private AudioClip _clipPuppetThrow;
        private AudioClip _clipPuppetCrash;
        private AudioClip _clipHealPotion;
        private AudioClip _clipUltimateClimax;
        private AudioClip _clipVictoryFanfare;
        private AudioClip _clipPlayerDefeat;
        private AudioClip _clipUltimatePopChime;

        private float _tensionTargetVol;
        private float _tensionTargetPitch = 0.88f;
        private bool _bulletTimeAudioActive;

        public static MagicalGirl2DAudio EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<MagicalGirl2DAudio>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }
            var go = new GameObject("MagicalGirl2D_AudioManager");
            Instance = go.AddComponent<MagicalGirl2DAudio>();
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

            _voices = new AudioSource[VoicePoolSize];
            for (int i = 0; i < VoicePoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _voices[i] = src;
            }

            _tensionSource = gameObject.AddComponent<AudioSource>();
            _tensionSource.playOnAwake = false;
            _tensionSource.loop = true;
            _tensionSource.spatialBlend = 0f;
            _tensionSource.volume = 0f;

            BuildAllClips();
            BuildVoices();
            _tensionSource.clip = _clipTensionLoop;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_tensionSource == null) return;

            bool shouldPlay = enableTensionHum && !muteAudio && _tensionTargetVol > 0.01f;
            if (shouldPlay && !_tensionSource.isPlaying)
            {
                _tensionSource.Play();
            }

            float targetVol = shouldPlay ? _tensionTargetVol * masterVolume : 0f;
            _tensionSource.volume = Mathf.MoveTowards(_tensionSource.volume, targetVol, Time.unscaledDeltaTime * 3.8f);
            _tensionSource.pitch = Mathf.Lerp(_tensionSource.pitch, _tensionTargetPitch, Time.unscaledDeltaTime * 10f);

            if (!shouldPlay && _tensionSource.volume <= 0.002f && _tensionSource.isPlaying)
            {
                _tensionSource.Stop();
            }
        }

        public void SetSwingTensionHum(float tension01, bool active)
        {
            if (!active || tension01 < 0.25f)
            {
                _tensionTargetVol = 0f;
                return;
            }
            float norm = Mathf.InverseLerp(0.25f, 1.0f, tension01);
            _tensionTargetVol = Mathf.Lerp(0.06f, 0.28f, norm);
            _tensionTargetPitch = Mathf.Lerp(0.88f, 1.55f, norm);
        }

        public void SetBulletTimeAudio(bool active)
        {
            _bulletTimeAudioActive = active;
        }

        // ======================================================================
        // PUBLIC PLAYBACK API
        // ======================================================================

        public void PlayWireShoot() => PlayVoice(_clipWireShoot, 0.78f, 1.0f);
        public void PlayAnchorLatch() => PlayVoice(_clipAnchorLatch, 0.90f, 1.0f);
        public void PlayWireZip() => PlayVoice(_clipWireZip, 0.84f, 1.0f);

        public void PlaySlingshot(bool overdrive)
        {
            PlayVoice(overdrive ? _clipSlingshotOverdrive : _clipSlingshotNormal, overdrive ? 1.0f : 0.82f, 1.0f);
        }

        public void PlaySlashSwing(int comboStep)
        {
            int idx = Mathf.Abs(comboStep) % 3;
            if (idx == 0) PlayVoice(_clipSlash1, 0.76f, 1.0f);
            else if (idx == 1) PlayVoice(_clipSlash2, 0.80f, 1.0f);
            else PlayVoice(_clipSlashFinisher, 0.92f, 1.0f);
        }

        public void PlayHitImpact(bool isFinisher, bool isHeavy)
        {
            if (isHeavy && isFinisher) PlayVoice(_clipHitHeavy, 1.0f, 0.98f);
            else if (isFinisher) PlayVoice(_clipHitFinisher, 0.96f, 1.02f);
            else PlayVoice(_clipHitNormal, 0.82f, isHeavy ? 0.90f : 1.04f);
        }

        public void PlayShatter(bool isHeavy)
        {
            PlayVoice(isHeavy ? _clipShatterHeavy : _clipShatterLight, isHeavy ? 1.0f : 0.92f, 1.0f);
        }

        public void PlayLightPull() => PlayVoice(_clipLightPull, 0.90f, 1.0f);
        public void PlayHeavyApproach() => PlayVoice(_clipHeavyApproach, 0.90f, 1.0f);
        public void PlayRicochetEnter() => PlayVoice(_clipRicochetEnter, 0.98f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayRicochetLaunch() => PlayVoice(_clipRicochetLaunch, 1.0f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayDash() => PlayVoice(_clipDash, 0.78f, 1.02f);
        public void PlayJump() => PlayVoice(_clipJump, 0.60f, 1.0f);

        public void PlayLand(float impactSpeed)
        {
            float scale = Mathf.Clamp01(impactSpeed / 12f);
            PlayVoice(_clipLand, Mathf.Lerp(0.32f, 0.76f, scale), Mathf.Lerp(1.10f, 0.86f, scale));
        }

        public void PlayTransform(bool toAfter)
        {
            PlayVoice(toAfter ? _clipTransformToAfter : _clipTransformToBefore, 0.94f, 1.0f, ignoreBulletTimePitch: true);
        }

        public void PlayEnemyTelegraph(bool isHeavy)
        {
            PlayVoice(isHeavy ? _clipEnemyTelegraphHeavy : _clipEnemyTelegraphLight, isHeavy ? 0.66f : 0.52f, 1.0f);
        }

        public void PlayEnemyFire(bool isHeavy)
        {
            PlayVoice(isHeavy ? _clipEnemyFireHeavy : _clipEnemyFireLight, isHeavy ? 0.88f : 0.66f, 1.0f);
        }

        public void PlayPlayerHurt() => PlayVoice(_clipPlayerHurt, 0.95f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayPerfectDodge() => PlayVoice(_clipPerfectDodge, 1.0f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayProjectileDeflect() => PlayVoice(_clipProjectileDeflect, 0.92f, 1.04f);
        public void PlayPuppetThrow() => PlayVoice(_clipPuppetThrow, 0.98f, 1.0f);
        public void PlayPuppetCrash() => PlayVoice(_clipPuppetCrash, 1.0f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayHealPotion() => PlayVoice(_clipHealPotion, 0.92f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayUltimateClimax() => PlayVoice(_clipUltimateClimax, 1.0f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayVictoryFanfare() => PlayVoice(_clipVictoryFanfare, 0.96f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayPlayerDefeat() => PlayVoice(_clipPlayerDefeat, 0.98f, 1.0f, ignoreBulletTimePitch: true);
        public void PlayUltimatePopChime(int step)
        {
            // Ascending bright pentatonic "뿅! 뿅! 뿅!" sparkling chime pitches!
            float[] scale = { 0.85f, 0.95f, 1.06f, 1.19f, 1.33f, 1.50f, 1.68f, 1.88f };
            float pitch = scale[Mathf.Abs(step) % scale.Length];
            PlayVoice(_clipUltimatePopChime, 0.68f, pitch, ignoreBulletTimePitch: true);
        }

        private void PlayVoice(AudioClip clip, float volumeScale, float basePitch, bool ignoreBulletTimePitch = false)
        {
            if (muteAudio || clip == null || _voices == null || _voices.Length == 0) return;

            // Pick a free voice first; fallback to round-robin voice stealing
            AudioSource chosen = null;
            for (int i = 0; i < _voices.Length; i++)
            {
                int idx = (_nextVoiceIndex + i) % _voices.Length;
                if (!_voices[idx].isPlaying)
                {
                    chosen = _voices[idx];
                    _nextVoiceIndex = (idx + 1) % _voices.Length;
                    break;
                }
            }
            if (chosen == null)
            {
                chosen = _voices[_nextVoiceIndex];
                _nextVoiceIndex = (_nextVoiceIndex + 1) % _voices.Length;
            }

            float variance = Random.Range(-sfxPitchVariance, sfxPitchVariance);
            float btScale = (_bulletTimeAudioActive && !ignoreBulletTimePitch) ? 0.72f : 1.0f;
            chosen.pitch = Mathf.Clamp((basePitch + variance) * btScale, 0.50f, 1.75f);
            chosen.volume = Mathf.Clamp01(volumeScale * masterVolume);
            chosen.clip = clip;
            chosen.Play();
        }

        // ======================================================================
        // STUDIO DSP SYNTHESIS ENGINE (STEREO BUFFERS + KARPLUS-STRONG + SVF + FM)
        // ======================================================================

        private void BuildAllClips()
        {
            // 1. Wire Shoot — Crisp silk spool-zip + bright plucked magical string transient!
            _clipWireShoot = BuildStereoClip("SFX_WireShoot", 0.22f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.14f, 4800f, 1450f, 3.2f, 0.42f, 0.004f, 24f, bandPass: true);
                AddKarplusPluck(l, r, 0f, 0.18f, 1174.66f, 0.992f, 0.48f, -0.18f); // D6 taut silk flick
                AddFmBell(l, r, 0.012f, 0.16f, 2349.3f, 2.756f, 1.2f, 0.22f, 28f, 0.22f);
            }, reverbMix: 0.14f);

            // 2. Anchor Latch — Iconic SANABI metallic grapple snap + resonant harp-wire lock!
            _clipAnchorLatch = BuildStereoClip("SFX_AnchorLatch", 0.26f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.09f, 280f, 76f, 0.52f, 34f, drive: 1.5f);
                AddFilteredNoiseSweep(l, r, 0f, 0.045f, 5200f, 2600f, 2.4f, 0.65f, 0.001f, 85f, bandPass: true);
                AddKarplusPluck(l, r, 0.008f, 0.22f, 880.0f, 0.995f, 0.45f, 0.15f); // A5 steel-silk ring
                AddFmBell(l, r, 0.010f, 0.20f, 1760.0f, 2.41f, 2.1f, 0.34f, 24f, -0.18f);
                AddFmBell(l, r, 0.022f, 0.18f, 2637.0f, 2.0f, 0.8f, 0.22f, 28f, 0.24f);
            }, reverbMix: 0.18f);

            // 3. ODM Wire Zip — High-speed gas/silk turbine rush + rising crystalline tension!
            _clipWireZip = BuildStereoClip("SFX_WireZip", 0.34f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.30f, 900f, 4400f, 2.8f, 0.62f, 0.025f, 9f, bandPass: true);
                AddFilteredNoiseSweep(l, r, 0.01f, 0.28f, 420f, 1900f, 1.4f, 0.38f, 0.02f, 10f, bandPass: false);
                AddPitchSweepHarmonic(l, r, 0f, 0.28f, 440f, 1760f, 0.28f, 11f, -0.25f);
                AddKarplusPluck(l, r, 0f, 0.22f, 659.25f, 0.994f, 0.32f, 0.20f);
            }, reverbMix: 0.20f);

            // 4. Slingshot Normal — Elastic silk snap + crisp wind launch!
            _clipSlingshotNormal = BuildStereoClip("SFX_Slingshot", 0.28f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.14f, 210f, 62f, 0.56f, 20f, drive: 1.4f);
                AddFilteredNoiseSweep(l, r, 0f, 0.22f, 1200f, 5200f, 2.5f, 0.55f, 0.008f, 16f, bandPass: true);
                AddKarplusPluck(l, r, 0f, 0.24f, 587.33f, 0.995f, 0.44f, -0.20f);
                AddFmBell(l, r, 0.015f, 0.22f, 1760.0f, 2.756f, 1.4f, 0.26f, 18f, 0.22f);
            }, reverbMix: 0.22f);

            // 5. Overdrive Slingshot — Sonic boom + blazing harp arpeggio chord!
            _clipSlingshotOverdrive = BuildStereoClip("SFX_SlingshotOverdrive", 0.52f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.26f, 195f, 42f, 0.85f, 11f, drive: 2.1f);
                AddFilteredNoiseSweep(l, r, 0f, 0.30f, 6800f, 950f, 2.0f, 0.65f, 0.004f, 14f, bandPass: true);
                AddKarplusPluck(l, r, 0.000f, 0.40f, 523.25f, 0.996f, 0.38f, -0.35f); // C5
                AddKarplusPluck(l, r, 0.018f, 0.40f, 783.99f, 0.996f, 0.34f, 0.00f);  // G5
                AddKarplusPluck(l, r, 0.036f, 0.42f, 1046.5f, 0.996f, 0.34f, 0.35f);  // C6
                AddFmBell(l, r, 0.025f, 0.44f, 1567.98f, 2.756f, 1.8f, 0.28f, 9f, -0.28f); // G6
                AddFmBell(l, r, 0.055f, 0.42f, 2093.0f, 2.756f, 1.5f, 0.25f, 10f, 0.30f);  // C7
            }, reverbMix: 0.30f);

            // 6A. Silk Slash 1 — Crisp anime blade-ribbon cut (high-to-mid resonant air slice + silk whisper!)
            _clipSlash1 = BuildStereoClip("SFX_Slash1", 0.20f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.16f, 5400f, 1150f, 3.8f, 0.72f, 0.006f, 22f, bandPass: true);
                AddKarplusPluck(l, r, 0.004f, 0.16f, 1046.5f, 0.990f, 0.34f, -0.22f);
                AddFmBell(l, r, 0.008f, 0.15f, 2093.0f, 3.12f, 1.6f, 0.18f, 30f, 0.22f);
            }, reverbMix: 0.16f);

            // 6B. Silk Slash 2 — Sharper upward reverse silk whip-slice!
            _clipSlash2 = BuildStereoClip("SFX_Slash2", 0.21f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.17f, 2200f, 6200f, 4.0f, 0.72f, 0.005f, 20f, bandPass: true);
                AddKarplusPluck(l, r, 0.004f, 0.17f, 1318.5f, 0.991f, 0.36f, 0.24f);
                AddFmBell(l, r, 0.008f, 0.16f, 2637.0f, 2.756f, 1.8f, 0.20f, 28f, -0.24f);
            }, reverbMix: 0.18f);

            // 6C. Silk Slash 3 Finisher — Twin cross-slash razor ring + gleaming Space-Cut chime!
            _clipSlashFinisher = BuildStereoClip("SFX_SlashFinisher", 0.34f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.20f, 6800f, 1100f, 3.4f, 0.75f, 0.004f, 18f, bandPass: true);
                AddFilteredNoiseSweep(l, r, 0.032f, 0.18f, 1900f, 6400f, 4.2f, 0.62f, 0.004f, 20f, bandPass: true);
                AddKarplusPluck(l, r, 0.000f, 0.28f, 1567.98f, 0.995f, 0.42f, -0.30f);
                AddFmBell(l, r, 0.015f, 0.30f, 2349.3f, 2.756f, 2.4f, 0.32f, 14f, 0.28f); // razor anime steel-crystal ring!
                AddFmBell(l, r, 0.042f, 0.26f, 3135.96f, 2.0f, 1.4f, 0.24f, 16f, -0.28f);
            }, reverbMix: 0.26f);

            // 7. Hit Impact Normal — Tight punchy transient + crisp magical sparkle bite!
            _clipHitNormal = BuildStereoClip("SFX_HitNormal", 0.18f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.11f, 240f, 58f, 0.80f, 28f, drive: 1.9f);
                AddFilteredNoiseSweep(l, r, 0f, 0.075f, 4400f, 1100f, 2.0f, 0.62f, 0.001f, 55f, bandPass: true);
                AddFmBell(l, r, 0.003f, 0.14f, 1975.5f, 2.756f, 1.8f, 0.26f, 32f, 0.20f);
            }, reverbMix: 0.14f);

            // 8. Hit Impact Finisher — Deep space-cut thunder snap + crystalline blade resonance!
            _clipHitFinisher = BuildStereoClip("SFX_HitFinisher", 0.36f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.22f, 220f, 40f, 0.92f, 14f, drive: 2.3f);
                AddFilteredNoiseSweep(l, r, 0f, 0.14f, 6200f, 800f, 2.2f, 0.78f, 0.001f, 26f, bandPass: true);
                AddFmBell(l, r, 0.005f, 0.32f, 1318.5f, 2.756f, 2.6f, 0.34f, 13f, -0.25f);
                AddFmBell(l, r, 0.022f, 0.30f, 2637.0f, 2.756f, 2.0f, 0.28f, 14f, 0.28f);
            }, reverbMix: 0.28f);

            // 9. Hit Heavy Armored Crunch — Heavy bass slam + resonant mask-armor shatter clang!
            _clipHitHeavy = BuildStereoClip("SFX_HitHeavy", 0.40f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.28f, 175f, 34f, 0.96f, 10f, drive: 2.6f);
                AddFilteredNoiseSweep(l, r, 0f, 0.16f, 3400f, 450f, 1.8f, 0.80f, 0.001f, 22f, bandPass: true);
                AddFmBell(l, r, 0.004f, 0.34f, 622.25f, 3.41f, 3.2f, 0.38f, 13f, -0.20f);
                AddFmBell(l, r, 0.014f, 0.30f, 1480.0f, 2.756f, 2.4f, 0.30f, 15f, 0.25f);
            }, reverbMix: 0.26f);

            // 10. Crystal Shatter Light — Sparkling glass-crystal cascade + tight bass pop!
            _clipShatterLight = BuildStereoClip("SFX_ShatterLight", 0.46f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.16f, 195f, 52f, 0.62f, 18f, drive: 1.6f);
                AddFilteredNoiseSweep(l, r, 0f, 0.18f, 7200f, 2600f, 2.2f, 0.48f, 0.002f, 20f, bandPass: true);
                float[] notes = { 1567.98f, 2093.0f, 2637.0f, 3135.96f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float pan = (i % 2 == 0) ? -0.35f : 0.35f;
                    AddFmBell(l, r, i * 0.032f, 0.34f, notes[i], 2.756f, 1.9f, 0.24f, 12f, pan);
                }
            }, reverbMix: 0.32f);

            // 11. Crystal Shatter Heavy — Grand Nightmare Mask collapse + majestic crystal chime burst!
            _clipShatterHeavy = BuildStereoClip("SFX_ShatterHeavy", 0.62f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.34f, 155f, 30f, 0.94f, 8.5f, drive: 2.5f);
                AddFilteredNoiseSweep(l, r, 0f, 0.28f, 5600f, 700f, 1.8f, 0.66f, 0.002f, 13f, bandPass: true);
                float[] notes = { 880f, 1174.66f, 1567.98f, 2093.0f, 2637.0f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float pan = Mathf.Lerp(-0.45f, 0.45f, i / (float)(notes.Length - 1));
                    AddFmBell(l, r, i * 0.038f, 0.42f, notes[i], 2.756f, 2.2f, 0.25f, 10f, pan);
                }
            }, reverbMix: 0.36f);

            // 12. Puppet Capture ("LightPull") — Iconic Puppeteer 4-string taut harp bind chord + silky snare!
            _clipLightPull = BuildStereoClip("SFX_PuppetCapture", 0.34f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.14f, 1800f, 5600f, 3.8f, 0.46f, 0.004f, 24f, bandPass: true);
                // Rapid 4-finger marionette silk harp strum snapping tight!
                AddKarplusPluck(l, r, 0.000f, 0.28f, 587.33f, 0.995f, 0.40f, -0.36f); // D5
                AddKarplusPluck(l, r, 0.018f, 0.28f, 880.00f, 0.995f, 0.38f, -0.12f); // A5
                AddKarplusPluck(l, r, 0.036f, 0.28f, 1174.66f, 0.995f, 0.36f, 0.14f); // D6
                AddKarplusPluck(l, r, 0.054f, 0.28f, 1760.00f, 0.994f, 0.32f, 0.36f); // A6
                AddFmBell(l, r, 0.055f, 0.26f, 2349.3f, 2.0f, 1.2f, 0.24f, 16f, 0.0f);
            }, reverbMix: 0.28f);

            // 13. Heavy Approach Boost — Grapple lock chime + jet-silk ODM surge!
            _clipHeavyApproach = BuildStereoClip("SFX_HeavyApproach", 0.32f, (l, r, n) =>
            {
                AddFmBell(l, r, 0f, 0.16f, 1975.5f, 2.41f, 2.2f, 0.34f, 28f, 0.0f);
                AddFilteredNoiseSweep(l, r, 0.01f, 0.28f, 700f, 4200f, 2.4f, 0.62f, 0.015f, 10f, bandPass: true);
                AddSubPunch(l, r, 0.01f, 0.16f, 140f, 65f, 0.48f, 18f, drive: 1.5f);
                AddPitchSweepHarmonic(l, r, 0.01f, 0.26f, 320f, 1280f, 0.26f, 11f, 0.15f);
            }, reverbMix: 0.22f);

            // 14. SANABI Ricochet Bullet-Time Enter — Deep cinematic time-stop sub-drop + hollow crystal echo!
            _clipRicochetEnter = BuildStereoClip("SFX_RicochetEnter", 0.46f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.42f, 210f, 36f, 0.94f, 5.5f, drive: 1.8f);
                AddFilteredNoiseSweep(l, r, 0f, 0.28f, 3200f, 260f, 2.6f, 0.46f, 0.005f, 10f, bandPass: true);
                AddFmBell(l, r, 0.008f, 0.38f, 1318.5f, 2.756f, 1.2f, 0.26f, 8.5f, -0.32f);
                AddFmBell(l, r, 0.025f, 0.36f, 987.77f, 2.756f, 1.0f, 0.24f, 8.5f, 0.32f);
            }, reverbMix: 0.36f);

            // 15. SANABI Ricochet Rocket Launch — Thunderous kick-off explosion + soaring blade harmonic!
            _clipRicochetLaunch = BuildStereoClip("SFX_RicochetLaunch", 0.40f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.24f, 210f, 44f, 0.95f, 12f, drive: 2.4f);
                AddFilteredNoiseSweep(l, r, 0f, 0.26f, 1100f, 6800f, 2.8f, 0.72f, 0.003f, 15f, bandPass: true);
                AddKarplusPluck(l, r, 0f, 0.30f, 880f, 0.996f, 0.42f, -0.25f);
                AddFmBell(l, r, 0.015f, 0.34f, 2093.0f, 2.756f, 2.2f, 0.30f, 12f, 0.28f);
            }, reverbMix: 0.28f);

            // 16. Air / Ground Dash — Silky feather-step air whoosh + airy chime glint!
            _clipDash = BuildStereoClip("SFX_Dash", 0.22f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.18f, 3800f, 820f, 2.6f, 0.65f, 0.008f, 18f, bandPass: true);
                AddKarplusPluck(l, r, 0f, 0.14f, 1318.5f, 0.988f, 0.22f, 0.18f);
            }, reverbMix: 0.16f);

            // 17. Jump — Nimble airy hop + delicate silk chime!
            _clipJump = BuildStereoClip("SFX_Jump", 0.16f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.11f, 950f, 2800f, 2.2f, 0.34f, 0.006f, 26f, bandPass: true);
                AddPitchSweepHarmonic(l, r, 0f, 0.13f, 290f, 660f, 0.34f, 24f, 0f);
            }, reverbMix: 0.10f);

            // 18. Landing Cushion — Clean rooftop sneaker thud (warm lowpass punch + subtle grit)
            _clipLand = BuildStereoClip("SFX_Land", 0.13f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.09f, 130f, 44f, 0.80f, 32f, drive: 1.4f);
                AddFilteredNoiseSweep(l, r, 0f, 0.06f, 1200f, 380f, 1.1f, 0.34f, 0.002f, 55f, bandPass: false);
            }, reverbMix: 0.06f);

            // 19A. Magical Transformation (Before -> After) — Sparkling anime harp glissando + radiant crystal chord!
            _clipTransformToAfter = BuildStereoClip("SFX_TransformAfter", 0.78f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.42f, 1200f, 6500f, 3.0f, 0.34f, 0.04f, 7f, bandPass: true);
                float[] notes = { 523.25f, 659.25f, 783.99f, 987.77f, 1046.5f, 1318.5f, 1567.98f, 2093.0f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float start = i * 0.048f;
                    float pan = Mathf.Lerp(-0.48f, 0.48f, i / (float)(notes.Length - 1));
                    AddKarplusPluck(l, r, start, 0.38f, notes[i], 0.996f, 0.28f, pan);
                    AddFmBell(l, r, start + 0.01f, 0.38f, notes[i] * 2f, 2.0f, 1.0f, 0.18f, 9f, -pan);
                }
            }, reverbMix: 0.40f);

            // 19B. Magical Transformation (After -> Before) — Soft descending silk harp cadence
            _clipTransformToBefore = BuildStereoClip("SFX_TransformBefore", 0.52f, (l, r, n) =>
            {
                float[] notes = { 1318.5f, 1046.5f, 783.99f, 659.25f, 523.25f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float start = i * 0.052f;
                    float pan = Mathf.Lerp(0.40f, -0.40f, i / (float)(notes.Length - 1));
                    AddKarplusPluck(l, r, start, 0.30f, notes[i], 0.995f, 0.28f, pan);
                    AddFmBell(l, r, start, 0.28f, notes[i], 2.0f, 0.6f, 0.16f, 11f, pan);
                }
            }, reverbMix: 0.34f);

            // 20. Seamless Loopable Wire Tension Hum (warm stereo harmonic fifth silk resonance)
            int loopSamples = SampleRate / 2; // exact integer multiple of 220 Hz
            float[] loopStereo = new float[loopSamples * 2];
            for (int i = 0; i < loopSamples; i++)
            {
                float t = i / (float)SampleRate;
                float baseHum = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.26f
                              + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.18f
                              + Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.10f;
                float shimmerL = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.06f;
                float shimmerR = Mathf.Sin(2f * Mathf.PI * 880f * t + 1.1f) * 0.06f;
                loopStereo[i * 2] = baseHum + shimmerL;
                loopStereo[i * 2 + 1] = baseHum + shimmerR;
            }
            _clipTensionLoop = AudioClip.Create("SFX_TensionLoop", loopSamples, 2, SampleRate, false);
            _clipTensionLoop.SetData(loopStereo, 0);

            // 21. Enemy Telegraph Light — Eerie phantom crystalline double-ping
            _clipEnemyTelegraphLight = BuildStereoClip("SFX_TelegraphLight", 0.26f, (l, r, n) =>
            {
                AddFmBell(l, r, 0.00f, 0.10f, 1244.5f, 2.756f, 1.8f, 0.36f, 28f, -0.22f);
                AddFmBell(l, r, 0.095f, 0.14f, 1661.2f, 2.756f, 2.2f, 0.42f, 24f, 0.22f);
            }, reverbMix: 0.24f);

            // 22. Enemy Telegraph Heavy — Dark gothic ominous charge swell
            _clipEnemyTelegraphHeavy = BuildStereoClip("SFX_TelegraphHeavy", 0.56f, (l, r, n) =>
            {
                AddPitchSweepHarmonic(l, r, 0f, 0.50f, 110f, 440f, 0.44f, 3.2f, -0.20f);
                AddPitchSweepHarmonic(l, r, 0.02f, 0.48f, 155.56f, 622.25f, 0.32f, 3.2f, 0.20f); // tritone gothic tension!
                AddFilteredNoiseSweep(l, r, 0.05f, 0.45f, 350f, 2200f, 3.2f, 0.36f, 0.12f, 4f, bandPass: true);
            }, reverbMix: 0.30f);

            // 23. Enemy Fire Light — Snappy phantom orb launch
            _clipEnemyFireLight = BuildStereoClip("SFX_EnemyFireLight", 0.20f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.15f, 3600f, 680f, 3.0f, 0.48f, 0.004f, 22f, bandPass: true);
                AddPitchSweepHarmonic(l, r, 0f, 0.16f, 1320f, 310f, 0.42f, 20f, 0.12f);
            }, reverbMix: 0.18f);

            // 24. Enemy Fire Heavy — Dark gothic radial shockwave detonation
            _clipEnemyFireHeavy = BuildStereoClip("SFX_EnemyFireHeavy", 0.44f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.34f, 145f, 32f, 0.94f, 8.5f, drive: 2.5f);
                AddFilteredNoiseSweep(l, r, 0f, 0.30f, 2800f, 320f, 1.8f, 0.70f, 0.003f, 12f, bandPass: true);
                AddFmBell(l, r, 0.005f, 0.34f, 311.13f, 3.41f, 3.0f, 0.32f, 10f, 0.0f);
            }, reverbMix: 0.28f);

            // 25. Player Hurt — Heavy low impact + dissonant glass sting
            _clipPlayerHurt = BuildStereoClip("SFX_PlayerHurt", 0.30f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.20f, 190f, 48f, 0.88f, 15f, drive: 2.2f);
                AddFilteredNoiseSweep(l, r, 0f, 0.16f, 2600f, 420f, 1.6f, 0.62f, 0.002f, 22f, bandPass: true);
                AddFmBell(l, r, 0.006f, 0.22f, 466.16f, 3.17f, 2.8f, 0.34f, 16f, -0.18f);
            }, reverbMix: 0.20f);

            // 26. Perfect Dodge — Iconic Witch-Time stereo chime cascade + time-warp breath!
            _clipPerfectDodge = BuildStereoClip("SFX_PerfectDodge", 0.56f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.36f, 260f, 52f, 0.66f, 7.5f, drive: 1.5f);
                AddFilteredNoiseSweep(l, r, 0f, 0.30f, 4600f, 580f, 3.2f, 0.42f, 0.006f, 12f, bandPass: true);
                AddFmBell(l, r, 0.000f, 0.46f, 1318.5f, 2.756f, 1.6f, 0.34f, 8.5f, -0.38f);
                AddFmBell(l, r, 0.036f, 0.44f, 1975.5f, 2.756f, 1.5f, 0.32f, 9.0f, 0.38f);
                AddFmBell(l, r, 0.072f, 0.42f, 2637.0f, 2.0f, 1.2f, 0.28f, 9.5f, 0.0f);
            }, reverbMix: 0.40f);

            // 27. Projectile Slash Deflect — Crisp anime sword/silk PARRY TING!!
            _clipProjectileDeflect = BuildStereoClip("SFX_Deflect", 0.28f, (l, r, n) =>
            {
                AddFilteredNoiseSweep(l, r, 0f, 0.05f, 6400f, 2400f, 3.0f, 0.52f, 0.001f, 70f, bandPass: true);
                AddFmBell(l, r, 0.000f, 0.25f, 1975.5f, 2.756f, 2.6f, 0.48f, 15f, -0.24f);
                AddFmBell(l, r, 0.008f, 0.24f, 2959.96f, 2.41f, 2.0f, 0.38f, 16f, 0.24f);
            }, reverbMix: 0.28f);

            // 28. Puppet Throw — Sharp silk WHIP-CRACK + taut harp snap + soaring magical sling whoosh!
            _clipPuppetThrow = BuildStereoClip("SFX_PuppetThrow", 0.36f, (l, r, n) =>
            {
                // Real whip-crack snap transient!
                AddSubPunch(l, r, 0f, 0.12f, 260f, 68f, 0.62f, 26f, drive: 2.0f);
                AddFilteredNoiseSweep(l, r, 0f, 0.065f, 7600f, 2200f, 3.5f, 0.85f, 0.001f, 52f, bandPass: true);
                // Rising silk sling air-rush!
                AddFilteredNoiseSweep(l, r, 0.015f, 0.28f, 900f, 5400f, 3.0f, 0.60f, 0.010f, 12f, bandPass: true);
                // High-tension marionette silk snap chord!
                AddKarplusPluck(l, r, 0.000f, 0.30f, 783.99f, 0.996f, 0.44f, -0.28f); // G5
                AddKarplusPluck(l, r, 0.014f, 0.30f, 1567.98f, 0.995f, 0.38f, 0.28f); // G6
                AddFmBell(l, r, 0.020f, 0.28f, 2349.3f, 2.756f, 1.8f, 0.28f, 14f, 0.0f);
            }, reverbMix: 0.28f);

            // 29. Puppet Crash Explosion — Thunderous anime double-enemy slam + radiant magical bell fanfare!
            _clipPuppetCrash = BuildStereoClip("SFX_PuppetCrash", 0.68f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.38f, 185f, 30f, 1.0f, 7.5f, drive: 2.6f);
                AddFilteredNoiseSweep(l, r, 0f, 0.32f, 6400f, 550f, 1.9f, 0.80f, 0.002f, 12f, bandPass: true);
                AddKarplusPluck(l, r, 0.000f, 0.48f, 523.25f, 0.996f, 0.36f, -0.40f);
                AddKarplusPluck(l, r, 0.020f, 0.48f, 783.99f, 0.996f, 0.34f, 0.40f);
                float[] chord = { 1046.5f, 1567.98f, 2093.0f, 2637.0f };
                for (int i = 0; i < chord.Length; i++)
                {
                    float pan = Mathf.Lerp(-0.42f, 0.42f, i / (float)(chord.Length - 1));
                    AddFmBell(l, r, 0.015f + i * 0.032f, 0.50f, chord[i], 2.756f, 2.1f, 0.28f, 8.5f, pan);
                }
            }, reverbMix: 0.38f);

            // 30. Healing Potion Chime (bright sparkling heart-crystal recovery arpeggio!)
            _clipHealPotion = BuildStereoClip("SFX_HealPotion", 0.52f, (l, r, n) =>
            {
                float[] notes = { 783.99f, 987.77f, 1174.66f, 1567.98f, 2093.0f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float pan = Mathf.Lerp(-0.38f, 0.38f, i / (float)(notes.Length - 1));
                    AddFmBell(l, r, i * 0.042f, 0.36f, notes[i], 2.0f, 1.1f, 0.26f, 10f, pan);
                    AddKarplusPluck(l, r, i * 0.042f, 0.30f, notes[i] * 0.5f, 0.995f, 0.20f, -pan);
                }
            }, reverbMix: 0.38f);

            // 31. Puppeteer Ultimate Climax ("STITCH THE SKY!!" — cosmic time-stop sub + grand harp flourish + razor slash!)
            _clipUltimateClimax = BuildStereoClip("SFX_UltimateClimax", 0.88f, (l, r, n) =>
            {
                AddSubPunch(l, r, 0f, 0.52f, 240f, 34f, 0.96f, 5.2f, drive: 2.3f);
                AddFilteredNoiseSweep(l, r, 0f, 0.45f, 5400f, 340f, 2.6f, 0.54f, 0.01f, 8f, bandPass: true);
                float[] harp = { 587.33f, 880f, 1174.66f, 1318.5f, 1760f, 2349.3f };
                for (int i = 0; i < harp.Length; i++)
                {
                    float pan = Mathf.Lerp(-0.48f, 0.48f, i / (float)(harp.Length - 1));
                    AddKarplusPluck(l, r, i * 0.028f, 0.55f, harp[i], 0.997f, 0.34f, pan);
                    AddFmBell(l, r, 0.06f + i * 0.032f, 0.55f, harp[i] * 1.5f, 2.756f, 1.8f, 0.22f, 7.5f, -pan);
                }
            }, reverbMix: 0.44f);

            // 32. Boss Victory Fanfare (triumphant radiant magical-girl stage clear chord progression!)
            _clipVictoryFanfare = BuildStereoClip("SFX_VictoryFanfare", 1.65f, (l, r, n) =>
            {
                // Ascending triumphant cadence: C5 -> E5 -> G5 -> B5 -> C6 -> D6 -> E6 -> G6!
                float[] melody = { 523.25f, 659.25f, 783.99f, 987.77f, 1046.5f, 1174.66f, 1318.5f, 1567.98f };
                float[] times  = { 0.00f,   0.10f,   0.20f,   0.30f,   0.42f,   0.56f,   0.70f,   0.86f };
                for (int i = 0; i < melody.Length; i++)
                {
                    float pan = Mathf.Lerp(-0.42f, 0.42f, i / (float)(melody.Length - 1));
                    bool finalNote = (i >= melody.Length - 2);
                    AddKarplusPluck(l, r, times[i], finalNote ? 0.80f : 0.42f, melody[i], 0.997f, finalNote ? 0.34f : 0.26f, pan);
                    AddFmBell(l, r, times[i] + 0.01f, finalNote ? 0.82f : 0.40f, melody[i] * 2f, 2.0f, 1.2f, finalNote ? 0.26f : 0.18f, finalNote ? 4.2f : 8.5f, -pan);
                }
                // Warm triumph bass root C3 + G3 under final chord
                AddSubPunch(l, r, 0.84f, 0.72f, 130.81f, 130.81f, 0.45f, 3.2f, drive: 1.3f);
            }, reverbMix: 0.42f);

            // 33. Player Defeat ("SILK SEVERED..." — snapping magic strings + heavy heart-thud + melancholic descending music-box!)
            _clipPlayerDefeat = BuildStereoClip("SFX_PlayerDefeat", 1.75f, (l, r, n) =>
            {
                // Lethal slow-mo impact thud + sharp snapping silk strings!
                AddSubPunch(l, r, 0f, 0.42f, 175f, 32f, 0.94f, 6.2f, drive: 2.2f);
                AddFilteredNoiseSweep(l, r, 0f, 0.24f, 5200f, 480f, 2.4f, 0.62f, 0.002f, 16f, bandPass: true);
                AddKarplusPluck(l, r, 0.00f, 0.34f, 1318.5f, 0.992f, 0.42f, -0.35f); // E6 snap
                AddKarplusPluck(l, r, 0.05f, 0.34f, 932.33f, 0.991f, 0.38f, 0.35f);  // Bb5 dissonant snap
                AddKarplusPluck(l, r, 0.11f, 0.36f, 622.25f, 0.991f, 0.34f, -0.20f); // Eb5 unravel

                // Melancholic descending minor music-box bell cadence (E5 -> D5 -> B4 -> A4 -> F#4)
                float[] mourn = { 659.25f, 587.33f, 493.88f, 440.0f, 369.99f };
                float[] mTimes = { 0.32f, 0.56f, 0.80f, 1.04f, 1.28f };
                for (int i = 0; i < mourn.Length; i++)
                {
                    float pan = Mathf.Lerp(-0.32f, 0.32f, i / (float)(mourn.Length - 1));
                    bool last = (i == mourn.Length - 1);
                    AddFmBell(l, r, mTimes[i], last ? 0.65f : 0.38f, mourn[i], 2.0f, 1.35f, last ? 0.28f : 0.22f, last ? 3.8f : 7.2f, pan);
                    AddKarplusPluck(l, r, mTimes[i] + 0.01f, last ? 0.62f : 0.34f, mourn[i] * 0.5f, 0.996f, 0.18f, -pan);
                }
            }, reverbMix: 0.48f);

            // 34. Ultimate Pop-Star Chime ("뿅!" sparkly rising pastel bubble-star bell pop!)
            _clipUltimatePopChime = BuildStereoClip("SFX_UltimatePopChime", 0.24f, (l, r, n) =>
            {
                // Cute rising bubble "pyong!" pitch sweep + bright glassy fairy-star sparkle!
                AddPitchSweepHarmonic(l, r, 0f, 0.11f, 520f, 1480f, 0.44f, 18f, 0.05f);
                AddFmBell(l, r, 0.012f, 0.20f, 1567.98f, 2.0f, 1.25f, 0.36f, 14f, -0.22f);
                AddFmBell(l, r, 0.024f, 0.18f, 2349.32f, 2.756f, 0.9f, 0.24f, 16f, 0.22f);
            }, reverbMix: 0.32f);
        }

        // ======================================================================
        // DSP BUILDING BLOCKS (STEREO BUFFER MIXING + REVERB + SOFT LIMITER)
        // ======================================================================

        private static AudioClip BuildStereoClip(string name, float durationSec, System.Action<float[], float[], int> renderFn, float reverbMix = 0.20f)
        {
            int count = Mathf.Max(256, Mathf.RoundToInt(durationSec * SampleRate));
            float[] left = new float[count];
            float[] right = new float[count];

            renderFn(left, right, count);

            if (reverbMix > 0.001f)
            {
                ApplyStereoEarlyReflections(left, right, count, reverbMix);
            }

            // Gentle soft-clipping mastering bus + peak normalization
            float peak = 0.001f;
            int fadeOutSamples = Mathf.Min(count / 4, Mathf.RoundToInt(0.008f * SampleRate));
            for (int i = 0; i < count; i++)
            {
                float tail = (i > count - fadeOutSamples) ? ((count - i) / (float)fadeOutSamples) : 1f;
                float lv = SoftClip(left[i]) * tail;
                float rv = SoftClip(right[i]) * tail;
                left[i] = lv;
                right[i] = rv;
                float m = Mathf.Max(Mathf.Abs(lv), Mathf.Abs(rv));
                if (m > peak) peak = m;
            }

            float gain = peak > 0.92f ? (0.92f / peak) : (peak < 0.55f ? (0.82f / peak) : 1f);
            float[] interleaved = new float[count * 2];
            for (int i = 0; i < count; i++)
            {
                interleaved[i * 2] = Mathf.Clamp(left[i] * gain, -0.98f, 0.98f);
                interleaved[i * 2 + 1] = Mathf.Clamp(right[i] * gain, -0.98f, 0.98f);
            }

            var clip = AudioClip.Create(name, count, 2, SampleRate, false);
            clip.SetData(interleaved, 0);
            return clip;
        }

        /// <summary>
        /// Karplus-Strong physical plucked silk/harp string model (authentic metallic-silk twang!).
        /// </summary>
        private static void AddKarplusPluck(float[] l, float[] r, float startSec, float durSec, float freqHz, float damping, float amp, float pan)
        {
            int startIdx = Mathf.Clamp(Mathf.RoundToInt(startSec * SampleRate), 0, l.Length - 1);
            int len = Mathf.Min(l.Length - startIdx, Mathf.RoundToInt(durSec * SampleRate));
            if (len < 16) return;

            int delayLen = Mathf.Clamp(Mathf.RoundToInt(SampleRate / Mathf.Max(60f, freqHz)), 12, 2048);
            float[] ring = new float[delayLen];

            // Seed delay line with bright silk-pluck impulse (pink-ish filtered burst)
            uint seed = (uint)(freqHz * 131f + startSec * 9973f + 17u);
            float prev = 0f;
            for (int i = 0; i < delayLen; i++)
            {
                float n = NextRand(ref seed);
                prev = prev * 0.35f + n * 0.65f;
                ring[i] = prev;
            }

            float panL = Mathf.Sqrt(0.5f * (1f - Mathf.Clamp(pan, -1f, 1f)));
            float panR = Mathf.Sqrt(0.5f * (1f + Mathf.Clamp(pan, -1f, 1f)));

            int ptr = 0;
            for (int i = 0; i < len; i++)
            {
                float cur = ring[ptr];
                float next = ring[(ptr + 1) % delayLen];
                // Bright silk-string 2-point filter
                ring[ptr] = (cur * 0.54f + next * 0.46f) * damping;
                ptr = (ptr + 1) % delayLen;

                float env = 1f - (i / (float)len);
                float sample = cur * amp * Mathf.Sqrt(env);
                l[startIdx + i] += sample * panL;
                r[startIdx + i] += sample * panR;
            }
        }

        /// <summary>
        /// Swept resonant State-Variable Filter (SVF) noise — produces silky anime whooshes & razor air cuts!
        /// </summary>
        private static void AddFilteredNoiseSweep(float[] l, float[] r, float startSec, float durSec,
            float startFreq, float endFreq, float q, float amp, float attackSec, float decayRate, bool bandPass)
        {
            int startIdx = Mathf.Clamp(Mathf.RoundToInt(startSec * SampleRate), 0, l.Length - 1);
            int len = Mathf.Min(l.Length - startIdx, Mathf.RoundToInt(durSec * SampleRate));
            if (len < 16) return;

            uint seedL = (uint)(startFreq * 37f + endFreq * 11f + 101u);
            uint seedR = seedL ^ 0x5A3C91F3u;
            float lowL = 0f, bandL = 0f;
            float lowR = 0f, bandR = 0f;
            float invQ = 1f / Mathf.Max(0.6f, q);

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float fc = Mathf.Lerp(startFreq, endFreq, u);
                float f = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * Mathf.Clamp(fc, 60f, 14000f) / SampleRate), 0.005f, 0.85f);

                float inL = NextRand(ref seedL);
                float highL = inL - lowL - invQ * bandL;
                bandL += f * highL;
                lowL += f * bandL;

                float inR = NextRand(ref seedR);
                float highR = inR - lowR - invQ * bandR;
                bandR += f * highR;
                lowR += f * bandR;

                float atk = attackSec > 0.0005f ? Mathf.Clamp01(t / attackSec) : 1f;
                float env = atk * Mathf.Exp(-t * decayRate);
                float outL = (bandPass ? bandL : lowL) * env * amp;
                float outR = (bandPass ? bandR : lowR) * env * amp;

                l[startIdx + i] += outL;
                r[startIdx + i] += outR;
            }
        }

        /// <summary>
        /// Inharmonic FM crystalline bell / anime steel-chime voice with lush stereo detune!
        /// </summary>
        private static void AddFmBell(float[] l, float[] r, float startSec, float durSec,
            float carrierHz, float modRatio, float modIndex, float amp, float decayRate, float pan)
        {
            int startIdx = Mathf.Clamp(Mathf.RoundToInt(startSec * SampleRate), 0, l.Length - 1);
            int len = Mathf.Min(l.Length - startIdx, Mathf.RoundToInt(durSec * SampleRate));
            if (len < 16) return;

            float panL = Mathf.Sqrt(0.5f * (1f - Mathf.Clamp(pan, -1f, 1f)));
            float panR = Mathf.Sqrt(0.5f * (1f + Mathf.Clamp(pan, -1f, 1f)));
            float modHz = carrierHz * modRatio;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float atk = Mathf.Clamp01(t / 0.0025f);
                float env = atk * Mathf.Exp(-t * decayRate);
                float modEnv = Mathf.Exp(-t * (decayRate * 1.45f));

                float mod = Mathf.Sin(2f * Mathf.PI * modHz * t) * modIndex * modEnv;
                float vL = Mathf.Sin(2f * Mathf.PI * carrierHz * t + mod) * env * amp;
                float vR = Mathf.Sin(2f * Mathf.PI * (carrierHz * 1.003f) * t + mod) * env * amp;

                l[startIdx + i] += vL * panL + vR * (panR * 0.25f);
                r[startIdx + i] += vR * panR + vL * (panL * 0.25f);
            }
        }

        /// <summary>
        /// Tight soft-saturated cinematic sub-bass impact drop!
        /// </summary>
        private static void AddSubPunch(float[] l, float[] r, float startSec, float durSec,
            float startHz, float endHz, float amp, float decayRate, float drive = 1.6f)
        {
            int startIdx = Mathf.Clamp(Mathf.RoundToInt(startSec * SampleRate), 0, l.Length - 1);
            int len = Mathf.Min(l.Length - startIdx, Mathf.RoundToInt(durSec * SampleRate));
            if (len < 16) return;

            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float freq = endHz + (startHz - endHz) * Mathf.Exp(-u * 6.5f);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float atk = Mathf.Clamp01(t / 0.002f);
                float env = atk * Mathf.Exp(-t * decayRate);
                float s = SoftClip(Mathf.Sin(phase) * drive) * env * amp;
                l[startIdx + i] += s;
                r[startIdx + i] += s;
            }
        }

        /// <summary>
        /// Smooth phase-integrated harmonic pitch sweep (no phase aliasing!).
        /// </summary>
        private static void AddPitchSweepHarmonic(float[] l, float[] r, float startSec, float durSec,
            float startHz, float endHz, float amp, float decayRate, float pan)
        {
            int startIdx = Mathf.Clamp(Mathf.RoundToInt(startSec * SampleRate), 0, l.Length - 1);
            int len = Mathf.Min(l.Length - startIdx, Mathf.RoundToInt(durSec * SampleRate));
            if (len < 16) return;

            float panL = Mathf.Sqrt(0.5f * (1f - Mathf.Clamp(pan, -1f, 1f)));
            float panR = Mathf.Sqrt(0.5f * (1f + Mathf.Clamp(pan, -1f, 1f)));
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float freq = Mathf.Lerp(startHz, endHz, u * u);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-t * decayRate * 0.45f);
                float val = (Mathf.Sin(phase) * 0.68f + Mathf.Sin(phase * 2f) * 0.22f + Mathf.Sin(phase * 3f) * 0.10f) * env * amp;
                l[startIdx + i] += val * panL;
                r[startIdx + i] += val * panR;
            }
        }

        /// <summary>
        /// Lush stereo cross-coupled early-reflection reverb tail for magical studio depth.
        /// </summary>
        private static void ApplyStereoEarlyReflections(float[] l, float[] r, int count, float mix)
        {
            int[] tapsL = { 617, 1361, 2347, 3671 };
            int[] tapsR = { 733, 1523, 2617, 3989 };
            float[] gains = { 0.42f, 0.30f, 0.21f, 0.14f };

            float[] wetL = new float[count];
            float[] wetR = new float[count];

            for (int i = 0; i < count; i++)
            {
                float sumL = 0f;
                float sumR = 0f;
                for (int k = 0; k < tapsL.Length; k++)
                {
                    int idxL = i - tapsL[k];
                    int idxR = i - tapsR[k];
                    if (idxL >= 0) sumL += (k % 2 == 0 ? l[idxL] : r[idxL]) * gains[k];
                    if (idxR >= 0) sumR += (k % 2 == 0 ? r[idxR] : l[idxR]) * gains[k];
                }
                wetL[i] = sumL;
                wetR[i] = sumR;
            }

            // Gentle lowpass warmth on the wet reflections
            float lpL = 0f, lpR = 0f;
            for (int i = 0; i < count; i++)
            {
                lpL = lpL * 0.55f + wetL[i] * 0.45f;
                lpR = lpR * 0.55f + wetR[i] * 0.45f;
                l[i] += lpL * mix;
                r[i] += lpR * mix;
            }
        }

        private static float SoftClip(float x)
        {
            // Fast studio-warm tanh soft saturation
            if (x > 3f) return 1f;
            if (x < -3f) return -1f;
            float x2 = x * x;
            return x * (27f + x2) / (27f + 9f * x2);
        }

        private static float NextRand(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return ((state & 0x00FFFFFFu) / 8388607.5f) - 1f;
        }
    }
}

using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Zero-Dependency Stereo Procedural Night-City Synthwave x Magical Girl BGM Engine!
    /// Synthesizes two seamless 8-bar (128 BPM, 15.0s) stereo loops at startup:
    /// - Track A ("Midnight Skyline"): Driving night-city bass + shimmering magical harp arp + synthwave beat
    /// - Track B ("Marionette Requiem"): Urgent harmonic-minor boss theme with double-time drums & bell lead
    /// Supports smooth crossfade, slow-mo/bullet-time pitch ducking, and [M] mute toggle.
    /// </summary>
    public class MagicalGirl2DBgm : MonoBehaviour
    {
        public static MagicalGirl2DBgm Instance { get; private set; }

        [Header("BGM Mix (Inspector Tunable)")]
        [Range(0f, 1f)] public float bgmVolume = 0.34f;
        public bool muteBgm = false;

        private const int SampleRate = 44100;
        private const float Bpm = 128f;
        private const int TotalBeats = 32; // 8 bars of 4/4 = 15.0s exact loop!

        private AudioSource _normalSource;
        private AudioSource _bossSource;
        private AudioClip _normalClip;
        private AudioClip _bossClip;

        private float _bossMixTarget;
        private float _bossMixCurrent;
        private float _duckScale = 1f;
        private float _targetPitch = 1f;

        public bool IsMuted => muteBgm;

        public static MagicalGirl2DBgm EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<MagicalGirl2DBgm>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }
            var go = new GameObject("MagicalGirl2D_BgmManager");
            Instance = go.AddComponent<MagicalGirl2DBgm>();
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

            _normalSource = CreateLoopSource("BGM_MidnightSkyline");
            _bossSource = CreateLoopSource("BGM_MarionetteRequiem");

            _normalClip = SynthesizeNightCityTrack(isBoss: false);
            _bossClip = SynthesizeNightCityTrack(isBoss: true);

            _normalSource.clip = _normalClip;
            _bossSource.clip = _bossClip;

            _normalSource.Play();
            _bossSource.Play();
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private AudioSource CreateLoopSource(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        public bool CurtainClosed { get; set; }
        public void SetBossTrack(bool bossActive)
        {
            _bossMixTarget = bossActive ? 1f : 0f;
        }

        public void SetSlowMoDuck(bool active)
        {
            _duckScale = active ? 0.58f : 1.0f;
            _targetPitch = active ? 0.84f : 1.0f;
        }

        public void ToggleMute()
        {
            muteBgm = !muteBgm;
            ApplyVolumes();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _bossMixCurrent = Mathf.MoveTowards(_bossMixCurrent, _bossMixTarget, dt * 0.85f);

            float curPitch = Mathf.Lerp(_normalSource.pitch, _targetPitch, dt * 8f);
            _normalSource.pitch = curPitch;
            _bossSource.pitch = curPitch;

            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_normalSource == null || _bossSource == null) return;
            float master = muteBgm || CurtainClosed ? 0f : (bgmVolume * _duckScale);
            _normalSource.volume = master * (1f - _bossMixCurrent);
            _bossSource.volume = master * _bossMixCurrent;
        }

        // ======================================================================
        // PROCEDURAL STEREO SYNTHWAVE x MAGICAL-GIRL LOOP SYNTHESIZER
        // ======================================================================

        private static AudioClip SynthesizeNightCityTrack(bool isBoss)
        {
            float beatSec = 60f / Bpm;
            float totalSec = TotalBeats * beatSec; // 15.0s exact
            int count = Mathf.RoundToInt(totalSec * SampleRate);

            float[] left = new float[count];
            float[] right = new float[count];

            // 8-bar chord progressions (A minor night city / harmonic minor boss)
            int[] normalRoots = { 45, 41, 48, 43, 45, 41, 48, 40 }; // A2, F2, C3, G2, A2, F2, C3, E2
            int[] bossRoots   = { 45, 45, 50, 48, 41, 40, 45, 40 }; // A2, A2, D3, C3, F2, E2, A2, E2
            int[][] normalChords = {
                new[] { 69, 72, 76, 81 }, // Am
                new[] { 65, 69, 72, 77 }, // F
                new[] { 67, 72, 76, 79 }, // C
                new[] { 67, 71, 74, 79 }, // G
                new[] { 69, 72, 76, 81 }, // Am
                new[] { 65, 69, 72, 77 }, // F
                new[] { 67, 72, 76, 79 }, // C
                new[] { 64, 68, 71, 76 }  // E
            };
            int[][] bossChords = {
                new[] { 69, 72, 76, 81 }, // Am
                new[] { 69, 72, 76, 83 }, // Am(add9)
                new[] { 74, 77, 81, 86 }, // Dm
                new[] { 72, 76, 79, 84 }, // C
                new[] { 65, 69, 72, 77 }, // F
                new[] { 64, 68, 71, 76 }, // E7
                new[] { 69, 72, 76, 81 }, // Am
                new[] { 64, 68, 71, 79 }  // E7#5 tension
            };

            int[] roots = isBoss ? bossRoots : normalRoots;
            int[][] chords = isBoss ? bossChords : normalChords;

            float step16 = beatSec * 0.25f;
            int total16ths = TotalBeats * 4; // 128 sixteenth-note steps

            // 1. Driving Synthwave Rolling Bass (16th-note pulse)
            for (int step = 0; step < total16ths; step++)
            {
                int bar = step / 16;
                int inBar = step % 16;
                int midi = roots[bar] + ((inBar % 4 == 2 && isBoss) ? 12 : ((inBar == 14) ? 7 : 0));
                float freq = MidiToHz(midi);
                float start = step * step16;
                float dur = step16 * (isBoss ? 0.92f : 0.85f);
                float amp = (inBar % 4 == 0) ? 0.26f : 0.19f;
                AddBassNote(left, right, start, dur, freq, amp, isBoss);
            }

            // 2. Warm Stereo Night-City Pad (1 chord per bar, ducking gently on kick)
            for (int bar = 0; bar < 8; bar++)
            {
                float start = bar * beatSec * 4f;
                float dur = beatSec * 4f;
                var notes = chords[bar];
                for (int k = 0; k < 3; k++)
                {
                    float freq = MidiToHz(notes[k] - 12);
                    float pan = (k == 0) ? -0.45f : (k == 1 ? 0.45f : 0.0f);
                    AddPadTone(left, right, start, dur, freq, isBoss ? 0.065f : 0.080f, beatSec, pan);
                }
            }

            // 3. Magical Puppeteer Crystal Harp Arpeggio (signature sparkling motif!)
            int[] arpPattern = isBoss
                ? new[] { 0, 2, 3, 1, 2, 3, 1, 3, 0, 2, 3, 2, 1, 3, 2, 0 }
                : new[] { 0, 1, 2, 3, 2, 1, 2, 3, 0, 2, 3, 2, 1, 2, 3, 1 };
            for (int step = 0; step < total16ths; step++)
            {
                if (!isBoss && (step % 2 == 1) && (step % 8 != 7)) continue; // breezy 8th+syncopated feel in normal theme
                int bar = step / 16;
                int inBar = step % 16;
                int chordIdx = arpPattern[inBar];
                int midi = chords[bar][chordIdx] + (isBoss && inBar >= 12 ? 12 : 0);
                float pan = Mathf.Sin(step * 0.65f) * 0.48f;
                AddCrystalPluck(left, right, step * step16, beatSec * 0.65f, MidiToHz(midi), isBoss ? 0.125f : 0.115f, pan);
            }

            // 4. Lead Melody Phrase (catchy anime night-skyline hook!)
            int[] normalLead = {
                81, 0, 84, 83, 81, 0, 79, 76,   // Bar 1-2
                77, 0, 81, 79, 76, 0, 74, 0,    // Bar 3-4
                81, 0, 84, 86, 84, 83, 81, 79,  // Bar 5-6
                76, 0, 79, 81, 80, 0, 76, 0     // Bar 7-8
            };
            int[] bossLead = {
                81, 81, 84, 83, 81, 79, 76, 80,
                81, 0,  86, 84, 83, 81, 80, 76,
                86, 86, 89, 88, 86, 84, 81, 83,
                84, 83, 81, 80, 83, 81, 80, 76
            };
            int[] lead = isBoss ? bossLead : normalLead;
            float leadStep = beatSec; // quarter-note melodic phrases
            for (int i = 0; i < lead.Length; i++)
            {
                if (lead[i] <= 0) continue;
                float start = i * leadStep;
                float dur = leadStep * (isBoss ? 0.85f : 1.15f);
                AddBellLead(left, right, start, dur, MidiToHz(lead[i]), isBoss ? 0.14f : 0.115f, isBoss ? -0.15f : 0.15f);
            }

            // 5. Tight Synthwave Drum Groove (Kick, Snare, Crisp Hi-Hat)
            for (int beat = 0; beat < TotalBeats; beat++)
            {
                float tBeat = beat * beatSec;
                // Four-on-the-floor kick (+ extra syncopated kick on boss!)
                AddKick(left, right, tBeat, isBoss ? 0.36f : 0.30f);
                if (isBoss && beat % 2 == 1)
                {
                    AddKick(left, right, tBeat + beatSec * 0.75f, 0.22f);
                }

                // Punchy gated snare on 2 and 4
                if (beat % 2 == 1)
                {
                    AddSnare(left, right, tBeat, isBoss ? 0.24f : 0.20f);
                }

                // Crisp hi-hats (8ths in normal, 16ths in boss!)
                int hats = isBoss ? 4 : 2;
                for (int h = 0; h < hats; h++)
                {
                    float ht = tBeat + h * (beatSec / hats);
                    float hAmp = (h == 0) ? 0.06f : (h == 2 ? 0.11f : 0.075f);
                    AddHiHat(left, right, ht, hAmp, (h % 2 == 0) ? -0.25f : 0.25f);
                }
            }

            // 6. Gentle stereo mastering limiter + normalization
            float peak = 0.001f;
            for (int i = 0; i < count; i++)
            {
                float lv = SoftClip(left[i]);
                float rv = SoftClip(right[i]);
                left[i] = lv;
                right[i] = rv;
                float m = Mathf.Max(Mathf.Abs(lv), Mathf.Abs(rv));
                if (m > peak) peak = m;
            }
            float gain = 0.86f / peak;
            float[] interleaved = new float[count * 2];
            for (int i = 0; i < count; i++)
            {
                interleaved[i * 2] = left[i] * gain;
                interleaved[i * 2 + 1] = right[i] * gain;
            }

            var clip = AudioClip.Create(isBoss ? "BGM_Boss" : "BGM_NightCity", count, 2, SampleRate, false);
            clip.SetData(interleaved, 0);
            return clip;
        }

        private static void AddBassNote(float[] l, float[] r, float startSec, float durSec, float freq, float amp, bool gritty)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float saw = 2f * ((freq * t) - Mathf.Floor(freq * t + 0.5f));
                float sub = Mathf.Sin(2f * Mathf.PI * freq * t);
                float raw = saw * (gritty ? 0.58f : 0.42f) + sub * 0.65f;
                // Plucky lowpass envelope
                float alpha = Mathf.Lerp(gritty ? 0.24f : 0.16f, 0.05f, u);
                lp += alpha * (raw - lp);
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((durSec - t) / 0.015f) * Mathf.Exp(-t * 3.5f);
                float val = lp * env * amp;
                l[idx] += val;
                r[idx] += val;
            }
        }

        private static void AddPadTone(float[] l, float[] r, float startSec, float durSec, float freq, float amp, float beatSec, float pan)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            float panL = Mathf.Sqrt(0.5f * (1f - pan));
            float panR = Mathf.Sqrt(0.5f * (1f + pan));
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float beatFrac = (t % beatSec) / beatSec;
                float sidechain = Mathf.Lerp(0.32f, 1.0f, Mathf.Clamp01(beatFrac / 0.35f));
                float fade = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((durSec - t) / 0.22f);
                float v = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                         + Mathf.Sin(2f * Mathf.PI * (freq * 1.004f) * t) * 0.35f
                         + Mathf.Sin(2f * Mathf.PI * (freq * 2.0f) * t) * 0.16f) * sidechain * fade * amp;
                l[idx] += v * panL;
                r[idx] += v * panR;
            }
        }

        private static void AddCrystalPluck(float[] l, float[] r, float startSec, float durSec, float freq, float amp, float pan)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            float panL = Mathf.Sqrt(0.5f * (1f - pan));
            float panR = Mathf.Sqrt(0.5f * (1f + pan));
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 9.5f);
                float mod = Mathf.Sin(2f * Mathf.PI * freq * 2.0f * t) * 1.2f * Mathf.Exp(-t * 16f);
                float v = Mathf.Sin(2f * Mathf.PI * freq * t + mod) * env * amp;
                l[idx] += v * panL;
                r[idx] += v * panR;
            }
        }

        private static void AddBellLead(float[] l, float[] r, float startSec, float durSec, float freq, float amp, float pan)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            float panL = Mathf.Sqrt(0.5f * (1f - pan));
            float panR = Mathf.Sqrt(0.5f * (1f + pan));
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float vib = Mathf.Sin(2f * Mathf.PI * 5.6f * t) * 0.0035f;
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Clamp01((durSec - t) / 0.04f) * Mathf.Exp(-t * 3.8f);
                float mod = Mathf.Sin(2f * Mathf.PI * freq * 2.756f * t) * 0.85f * Mathf.Exp(-t * 12f);
                float v = (Mathf.Sin(2f * Mathf.PI * freq * (1f + vib) * t + mod) * 0.72f
                         + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.22f) * env * amp;
                l[idx] += v * panL;
                r[idx] += v * panR;
            }
        }

        private static void AddKick(float[] l, float[] r, float startSec, float amp)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(0.16f * SampleRate);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float freq = 46f + 135f * Mathf.Exp(-t * 36f);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 19f);
                float s = SoftClip(Mathf.Sin(phase) * 1.6f) * env * amp;
                l[idx] += s;
                r[idx] += s;
            }
        }

        private static void AddSnare(float[] l, float[] r, float startSec, float amp)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(0.18f * SampleRate);
            uint seed = (uint)(startSec * 7919f + 41u);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float n = NextRand(ref seed);
                lp = lp * 0.45f + n * 0.55f;
                float body = Mathf.Sin(2f * Mathf.PI * (185f - 60f * (t / 0.18f)) * t) * Mathf.Exp(-t * 28f) * 0.48f;
                float snap = (n - lp * 0.5f) * Mathf.Exp(-t * 18f) * 0.85f;
                float v = (body + snap) * amp;
                l[idx] += v;
                r[idx] += v;
            }
        }

        private static void AddHiHat(float[] l, float[] r, float startSec, float amp, float pan)
        {
            int s0 = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(0.045f * SampleRate);
            uint seed = (uint)(startSec * 12347f + 97u);
            float prev = 0f;
            float panL = Mathf.Sqrt(0.5f * (1f - pan));
            float panR = Mathf.Sqrt(0.5f * (1f + pan));
            for (int i = 0; i < len; i++)
            {
                int idx = (s0 + i) % l.Length;
                float t = i / (float)SampleRate;
                float n = NextRand(ref seed);
                float hp = n - prev * 0.82f;
                prev = n;
                float v = hp * Mathf.Exp(-t * 78f) * amp;
                l[idx] += v * panL;
                r[idx] += v * panR;
            }
        }

        private static float MidiToHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        private static float SoftClip(float x)
        {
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

using UnityEngine;

namespace MagicalGirl2D
{
    // Short, voiced vowels. The formant peaks stay put as the fundamental glides.
    public partial class MagicalGirl2DAudio
    {
        public enum QueenCue { MusicBox, Whisper, Cut, Cry, Spiral, Dive, Curtain, Fall }
        readonly AudioClip[] vowels = new AudioClip[10];
        readonly AudioClip[] queen = new AudioClip[8];
        AudioSource speech, queenVoice;
        float nextSyllable;
        int lastVowel;

        void BuildVoices()
        {
            speech = gameObject.AddComponent<AudioSource>();
            queenVoice = gameObject.AddComponent<AudioSource>();
            speech.playOnAwake = queenVoice.playOnAwake = false;
            speech.priority = queenVoice.priority = 32;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Unity 6.7 WebGL scales playbackRate by clip.frequency / 44100
            // even with a 48 kHz AudioContext. Let Web Audio handle output resampling.
            const int dialogueRate = SampleRate;
#else
            const int dialogueRate = Rate;
#endif
            for (int i = 0; i < vowels.Length; i++)
                vowels[i] = Vowel(i % 5, i >= 5, dialogueRate);
            for (int i = 0; i < queen.Length; i++) queen[i] = Score((QueenCue)i);
        }

        const int Rate = 24000;
        static float Tone(float cycles) => Mathf.Sin(6.2831853f * cycles);
        static AudioClip MakeMono(string label, float[] data, int sampleRate = Rate)
        {
            var clip = AudioClip.Create(label, data.Length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Vowel(int id, bool magic, int sampleRate)
        {
            // Bake the high register into the PCM for both dialogue portraits.
            int[] first = { 1210, 780, 550, 695, 580 };
            int[] second = { 1990, 3010, 3580, 1350, 1560 };
            float hz = (magic ? 650 : 608) + id * 11;
            var samples = new float[sampleRate * 74 / 1000];
            for (int k = 1; k <= 8; k++)
            {
                float weight = 0.27f / k + 0.25f * Mathf.Exp(-Mathf.Pow((k*hz-first[id])/360, 2))
                    + 0.17f * Mathf.Exp(-Mathf.Pow((k*hz-second[id])/480, 2));
                for (int i = 0; i < samples.Length; i++)
                {
                    float u = i / (float)samples.Length;
                    float phase = i * hz / sampleRate * (0.97f + u * (0.24f - 0.16f * u));
                    samples[i] += weight * Tone(k * phase);
                }
            }
            for (int i = 0; i < samples.Length; i++)
            {
                float u = i / (float)samples.Length;
                float sparkle = magic ? 0.06f * Tone(i * hz * 3.01f / sampleRate) : 0;
                samples[i] = (Mathf.Clamp(samples[i], -1, 1) * 0.8f + sparkle) * Tone(0.5f*u);
            }
            return MakeMono((magic ? "Silk" : "Yuna") + id, samples, sampleRate);
        }

        public void EndSpeech()
        {
            if (speech) speech.Stop();
            nextSyllable = 0;
        }

        public void Speak(string text, int start, int end, string mood, bool magic)
        {
            if (muteAudio || speech == null || Time.unscaledTime < nextSyllable) return;
            for (int i = start; i < end; i++)
            {
                char c = text[i];
                if ("…,.!?~".IndexOf(c) >= 0) { nextSyllable = Time.unscaledTime + 0.10f; return; }
                if (c < '가' || c > '힣') continue;
                int vowel = ((c-'가')/28)%21;
                int id = vowel < 4 ? 0 : vowel < 8 ? 1 : vowel < 13 ? 3 : vowel < 19 ? 4 : 2;
                if (id == lastVowel) id = (id+2)%5;
                lastVowel = id;
                float pitch = mood == "Surprised" ? 1.10f : mood == "Sad" ? 0.93f :
                    mood == "Angry" ? 0.97f : mood == "SmileHappy" ? 1.06f : 1;
                if (i+1 < text.Length && text[i+1]=='?') pitch *= 1.10f;
                speech.clip = vowels[id + (magic ? 5 : 0)];
                speech.pitch = Mathf.Clamp(pitch * (1 + 0.07f * Mathf.Sin(i * 1.7f)), 0.95f, 1.14f);
                speech.volume = masterVolume * 0.41f;
                speech.Play();
                nextSyllable = Time.unscaledTime + (mood == "Sad" ? 0.105f : 0.068f);
                return;
            }
        }

        static AudioClip Score(QueenCue cue)
        {
            float[] lengths = { 1.85f, 1.13f, 0.28f, 1.52f, 0.52f, 0.46f, 0.61f, 1.32f };
            float[] box = { 1174.66f, 880, 1046.5f, 659.25f, 698.46f };
            float[] motif = { 174.6f, 220, 130.8f, 146.8f };
            var data = new float[(int)(Rate*lengths[(int)cue])];
            var rng = new System.Random(41);
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i/(float)Rate, u = i/(float)data.Length, sample = 0;
                if (cue == QueenCue.MusicBox)
                {
                    for (int j=0; j<box.Length; j++)
                    {
                        float a = t-j*0.265f;
                        if (a<0) break;
                        float p = a*box[j];
                        sample += (0.46f*Tone(p)+0.18f*Tone(2.008f*p)+0.09f*Tone(4.16f*p))
                            * Mathf.Min(1,a*400)*Mathf.Exp(-4*a);
                    }
                }
                else if (cue == QueenCue.Cut)
                {
                    sample = (0.5f*Tone(2150*t-3200*t*t)+0.35f*((float)rng.NextDouble()*2-1)
                        +0.3f*Tone(182*t))*Mathf.Exp(-17*t);
                }
                else
                {
                    bool vocal = cue == QueenCue.Cry || cue == QueenCue.Fall || cue == QueenCue.Whisper;
                    float hz = cue == QueenCue.Fall ? 255-189*u : cue == QueenCue.Cry ? 158+184*Tone(0.42f*u) :
                        cue == QueenCue.Whisper ? motif[(int)(u*4)] : cue == QueenCue.Spiral ? 440+370*u :
                        cue == QueenCue.Dive ? 510-370*u : 130+90*u;
                    phase += hz * (1 + 0.019f*Tone(6*t))/Rate;
                    float vibrato = 0.12f*Tone(phase*2.01f);
                    float syllable = cue == QueenCue.Whisper ? Mathf.Abs(Tone(2*u)) : 1;
                    sample = syllable*(0.31f*Tone(phase+vibrato)+0.19f*Tone(phase*0.501f)
                        +0.14f*Tone(phase*3.02f)+0.11f*Tone(phase*(vocal ? 5.01f : 1.5f)))
                        * Mathf.Min(1,u*9);
                    if (vocal && i>3280) sample += data[i-3280]*0.32f;
                }
                data[i] = Mathf.Clamp(sample,-0.96f,0.96f)*Mathf.Min(1,Mathf.Min(t*800,(1-u)*5));
            }
            return MakeMono("Empress "+cue,data);
        }

        public void Queen(QueenCue cue)
        {
            if (muteAudio || !queenVoice) return;
            var clip = queen[(int)cue];
            if (cue == QueenCue.Cut) { PlayVoice(clip,0.82f,1,true); return; }
            queenVoice.clip = clip;
            queenVoice.volume = masterVolume * (cue == QueenCue.Cry ? 0.86f : 0.64f);
            queenVoice.Play();
        }

        public void StopQueen() { if (queenVoice) queenVoice.Stop(); }
    }
}

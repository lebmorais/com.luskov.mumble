using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MumbleSynth : MonoBehaviour
{
    // Formantes (F1, F2, F3) das 6 vogais
    static readonly float[,] Formants = {
        {800,1200,2500}, // a
        {400,2000,2600}, // e
        {600,1800,2500}, // é
        {300,2300,3000}, // i
        {500, 900,2500}, // o
        {350, 700,2400}, // u
    };

    struct Biquad
    {
        float b0, b1, b2, a1, a2, z1, z2;
        public void SetBandpass(float f, float q, float sr)
        {
            float w = 2f * Mathf.PI * f / sr, al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
            b0 = al / a0; b1 = 0; b2 = -al / a0;
            a1 = -2f * Mathf.Cos(w) / a0; a2 = (1f - al) / a0;
        }
        public float Process(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            return y;
        }
    }

    // Escritos pela main thread, lidos pela audio thread
    volatile int triggerId;
    float pitch, vowelF1, vowelF2, vowelF3, tract = 1f, breath, jitter, tremHz, tremDepth, vol = 0.5f;
    float openness = 1f;
    float noiseLp;

    // Estado da audio thread
    int lastTrigger;
    Biquad f1, f2, f3;
    float phase, tremPhase, env;
    int envStage; // 0 = parado, 1 = ataque, 2 = sustain, 3 = release
    int sustainLeft;
    System.Random rng = new System.Random();
    float sr;

    void Awake() { sr = AudioSettings.outputSampleRate; }

    /// <summary>Dispara uma vogal (0..5) com um multiplicador de tom.</summary>
    volatile bool stopFlag;

    public void Trigger(int vowel, float pitchMul, MumbleVoiceProfile p, float volMul = 1f)
    {
        pitch = p.basePitch * pitchMul;
        tract = p.tractScale;
        breath = p.breath; jitter = p.jitter;
        tremHz = p.tremorHz; tremDepth = p.tremorDepth;
        openness = p.openness; vol = p.volume * volMul;   // <- mudou
        vowelF1 = Formants[vowel, 0]; vowelF2 = Formants[vowel, 1]; vowelF3 = Formants[vowel, 2];
        triggerId++;
    }

    public void Stop() { stopFlag = true; }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (sr <= 0) sr = AudioSettings.outputSampleRate;
        if (stopFlag) { stopFlag = false; if (envStage != 0) envStage = 3; }
        if (lastTrigger != triggerId)
        {
            lastTrigger = triggerId;
            f1.SetBandpass(vowelF1 * tract, 8f, sr);
            f2.SetBandpass(vowelF2 * tract, 10f, sr);
            f3.SetBandpass(vowelF3 * tract, 12f, sr);
            envStage = 1;
            sustainLeft = (int)(0.05f * sr);
        }

        for (int i = 0; i < data.Length; i += channels)
        {
            float s = 0f;
            if (envStage != 0)
            {
                // Envelope: sobe, sustenta, desce
                switch (envStage)
                {
                    case 1: env += 1f / (0.015f * sr); if (env >= 1f) { env = 1f; envStage = 2; } break;
                    case 2: if (--sustainLeft <= 0) envStage = 3; break;
                    case 3: env -= 1f / (0.06f * sr); if (env <= 0f) { env = 0f; envStage = 0; } break;
                }

                // Vibrato/tremor + jitter
                tremPhase += 2f * Mathf.PI * tremHz / sr;
                float mod = 1f + Mathf.Sin(tremPhase) * tremDepth
                              + ((float)rng.NextDouble() - 0.5f) * jitter;
                phase += pitch * mod / sr;
                if (phase >= 1f) phase -= 1f;

                float saw = phase * 2f - 1f; // pregas vocais

                float white = (float)rng.NextDouble() * 2f - 1f;
                noiseLp += 0.35f * (white - noiseLp);
                float glottal = 1f - phase;
                float aspiration = noiseLp * breath * (0.3f + 0.7f * glottal);

                float src = saw + aspiration;
                float voiced = f1.Process(src) + 0.7f * f2.Process(src) + 0.4f * f3.Process(src);
                s = voiced * 0.35f * env * vol * openness;
            }
            for (int c = 0; c < channels; c++) data[i + c] = s;
        }
    }
}
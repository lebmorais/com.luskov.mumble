using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

public class MumbleTypewriter : MonoBehaviour
{
    [Serializable] public class Sfx { public string key; public AudioClip clip; }
    enum Kind { Statement, Question, Exclamation, Ellipsis }
    struct Sentence { public Kind kind; public int end; }

    [Header("Referências")]
    public TMP_Text textUI;
    public MumbleSynth synth;
    public AudioSource sfxSource;          // PRECISA ser outro AudioSource (o do synth sobrescreve o buffer)
    public List<Sfx> sfxList = new List<Sfx>();

    [Header("Ritmo")]
    public float baseDelay = 0.035f;
    public float commaMul = 3f;
    public float stopMul = 6f;
    public float ellipsisMul = 10f;

    [Header("Entonação")]
    public float startPitch = 1.1f;
    public float exclamationStart = 1.3f;
    public float declinePerVowel = 0.01f;
    public float minPitch = 0.75f;
    public float questionRise = 0.07f;     // subida por vogal nas últimas ~10 letras
    public float shoutPitch = 1.25f;
    public float shoutVolume = 1.2f;

    const char SfxMark = '\u200B';         // caractere invisível que marca onde tocar o efeito
    static readonly Regex SfxTag = new Regex(@"\{sfx:([^}]+)\}");

    Coroutine routine;
    public bool IsSaying => routine != null;
    public event Action Finished;

    public void Say(string text, MumbleVoiceProfile profile)
    {
        CancelCurrent();
        routine = StartCoroutine(Run(text, profile));
    }

    public void Skip()   // jogador pulou: mostra tudo e silencia a voz
    {
        if (routine == null) return;
        CancelCurrent();
        textUI.maxVisibleCharacters = int.MaxValue;
        Finished?.Invoke();
    }

    void CancelCurrent()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        synth.Stop();
    }

    IEnumerator Run(string raw, MumbleVoiceProfile p)
    {
        // {sfx:nome} vira um caractere invisível; os nomes ficam numa fila
        var sfxQueue = new Queue<string>();
        string text = SfxTag.Replace(raw, m => { sfxQueue.Enqueue(m.Groups[1].Value); return SfxMark.ToString(); });

        textUI.text = text;
        textUI.maxVisibleCharacters = 0;
        textUI.ForceMeshUpdate();
        var ch = textUI.textInfo.characterInfo;   // já ignora tags de rich text
        int count = textUI.textInfo.characterCount;

        Sentence cur = default;
        bool needSentence = true, prevVowel = false;
        float pitch = startPitch;

        for (int i = 0; i < count; i++)
        {
            char raw_c = ch[i].character;

            if (raw_c == SfxMark) { PlaySfx(sfxQueue); continue; }

            if (needSentence)
            {
                cur = Analyze(ch, i, count);
                pitch = cur.kind == Kind.Exclamation ? exclamationStart : startPitch;
                needSentence = false;
            }

            textUI.maxVisibleCharacters = i + 1;
            char c = char.ToLowerInvariant(raw_c);
            float delay = baseDelay;

            int v = VowelIndex(c);
            if (v >= 0 && !prevVowel)   // só no início do grupo de vogais
            {
                int remaining = cur.end - i;
                float volMul = 1f;

                if (cur.kind == Kind.Question && remaining <= 10) pitch += questionRise;      // ? sobe no final
                else pitch = Mathf.Max(minPitch, pitch - declinePerVowel);                      // frase cai

                if (cur.kind == Kind.Ellipsis) volMul = Mathf.Clamp01(remaining / 12f);         // ... some

                float finalPitch = pitch;
                if (IsShoutWord(ch, i, count)) { finalPitch *= shoutPitch; volMul *= shoutVolume; }

                synth.Trigger(v, finalPitch, p, volMul);
            }
            prevVowel = v >= 0;

            if (c == ',' || c == ';' || c == ':') { delay *= commaMul; pitch = startPitch; }
            else if (IsStop(c))
            {
                bool nextIsStop = i + 1 < count && IsStop(ch[i + 1].character);
                if (!nextIsStop)
                {
                    delay *= cur.kind == Kind.Ellipsis ? ellipsisMul : stopMul;
                    needSentence = true;
                }
            }

            yield return new WaitForSeconds(delay);
        }

        routine = null;
        Finished?.Invoke();
    }

    void PlaySfx(Queue<string> queue)
    {
        if (queue.Count == 0 || sfxSource == null) return;
        string key = queue.Dequeue();
        foreach (var s in sfxList)
            if (s.key == key && s.clip != null) { sfxSource.PlayOneShot(s.clip); return; }
    }

    static bool IsStop(char c) => c == '.' || c == '!' || c == '?' || c == '…';

    // Olha à frente para saber como a frase termina
    static Sentence Analyze(TMP_CharacterInfo[] ch, int from, int count)
    {
        for (int j = from; j < count; j++)
        {
            char c = ch[j].character;
            if (c == '?') return new Sentence { kind = Kind.Question, end = j };
            if (c == '!') return new Sentence { kind = Kind.Exclamation, end = j };
            if (c == '…') return new Sentence { kind = Kind.Ellipsis, end = j };
            if (c == '.')
            {
                bool ell = j + 1 < count && ch[j + 1].character == '.';
                return new Sentence { kind = ell ? Kind.Ellipsis : Kind.Statement, end = j };
            }
        }
        return new Sentence { kind = Kind.Statement, end = count - 1 };
    }

    // Grito = palavra inteira em maiúsculas com 2+ letras
    static bool IsShoutWord(TMP_CharacterInfo[] ch, int i, int count)
    {
        int s = i, e = i;
        while (s > 0 && char.IsLetter(ch[s - 1].character)) s--;
        while (e < count - 1 && char.IsLetter(ch[e + 1].character)) e++;
        if (e - s < 1) return false;
        for (int k = s; k <= e; k++) if (!char.IsUpper(ch[k].character)) return false;
        return true;
    }

    static int VowelIndex(char c)
    {
        switch (c)
        {
            case 'a': case 'á': case 'â': case 'ã': case 'à': return 0;
            case 'e': case 'ê': return 1;
            case 'é': return 2;
            case 'i': case 'í': return 3;
            case 'o': case 'ó': case 'ô': case 'õ': return 4;
            case 'u': case 'ú': return 5;
            default: return -1;
        }
    }
}
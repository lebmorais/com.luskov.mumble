# Mumble Speech

Fala balbuciada (mumble speech) **procedural** para Unity. O som é sintetizado em tempo real a partir do texto da caixa de diálogo, sem nenhuma gravação de voz.

## Recursos

- Síntese de vogais por formantes, sem arquivos de áudio
- Ritmo por pontuação (pausas em vírgulas, pontos e reticências)
- Entonação: a frase cai, `?` sobe no final, `!` começa mais alta, `...` some, PALAVRAS EM MAIÚSCULAS viram grito
- Vozes configuráveis por `ScriptableObject` (grave, aguda, idosa, "boca fechada" etc.)
- Efeitos sonoros em letras específicas, com a marcação `{sfx:nome}`
- Compatível com TextMeshPro, incluindo tags de rich text

## Requisitos

- Unity 2021.3 ou superior
- TextMeshPro

## Instalação

*Window → Package Manager → + → Add package from git URL…*

```
https://github.com/lebmorais/mumble.git#0.1.3
```

Ou, para usar uma cópia local: *Add package from disk…* e escolha o `package.json`.

## Como usar

### 1. Montar a cena

```
DialogueSystem
├─ MumbleTypewriter
├─ MumbleVoice    (AudioSource + MumbleSynth)
└─ MumbleSfx      (AudioSource)
```

- No `AudioSource` do `MumbleVoice`: *Play On Awake* e *Loop* ligados, *Spatial Blend* em 0.
- O `AudioSource` de efeitos (`MumbleSfx`) precisa estar em **outro GameObject**, porque o synth sobrescreve o áudio do objeto em que está.
- No `MumbleTypewriter`, arraste o TMP em *Text UI*, o `MumbleVoice` em *Synth* e o `MumbleSfx` em *Sfx Source*.

### 2. Criar uma voz

*Create → Mumble → Voice Profile* e ajuste os valores.

### 3. Falar

```csharp
typewriter.Say("Olá, {sfx:gato}viajante! Cuidado com o LOBO... você ouviu?", perfilDaVoz);
```

```csharp
typewriter.Skip();                    // completa o texto e silencia a voz
bool falando = typewriter.IsSaying;   // true enquanto o texto está sendo digitado
typewriter.Finished += () => { };     // evento ao terminar (ou ao pular)
```

## Voice Profile

| Campo | Descrição |
|---|---|
| `basePitch` | Tom base em Hz (menor = mais grave) |
| `tractScale` | Tamanho do tubo vocal (< 1 = voz mais fina, feminina ou infantil) |
| `breath` | Quantidade de ar na voz (0 a 1; comece entre 0.25 e 0.5) |
| `jitter` | Imperfeição aleatória do tom, evita o som robótico |
| `tremorHz` / `tremorDepth` | Oscilação lenta do tom (idosos: ~2 Hz) |
| `openness` | Abertura da boca (valores baixos = voz abafada) |
| `volume` | Volume geral da voz |

## Efeitos sonoros

1. Cadastre as chaves e os clips na lista `Sfx List` do `MumbleTypewriter`.
2. Escreva `{sfx:chave}` no texto, logo antes da letra onde o som deve tocar.

## Licença

Defina a licença do projeto aqui.
using UnityEngine;

[CreateAssetMenu(menuName = "Mumble/Voice Profile")]
public class MumbleVoiceProfile : ScriptableObject
{
    public float basePitch = 120f;                 // Hz (grave = grande/guarda)
    [Range(0.6f, 1.6f)] public float tractScale = 1f; // <1 = tubo menor (feminina/infantil)
    [Range(0f, 0.5f)] public float breath = 0.08f;
    [Range(0f, 0.1f)] public float jitter = 0.03f;    // imperfeição
    public float tremorHz = 0f;                    // idosos: ~2
    [Range(0f, 0.2f)] public float tremorDepth = 0f;
    [Range(0.3f, 1f)] public float openness = 1f;  // <0.3 = "boca fechada" (pirata mudo)
    public float volume = 0.5f;
}

using UnityEngine;

public enum SFXType
{
    Matched,
    Parked,
    PanelWin,
    PanelLose,
    ButtonClick,
    GenerationMap
}

[RequireComponent(typeof(AudioSource))]
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Audio Clips")]
    [SerializeField] private AudioClip matched;
    [SerializeField] private AudioClip parked;
    [SerializeField] private AudioClip panelWin;
    [SerializeField] private AudioClip panelLose;
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip generationMap;

    private AudioSource audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        audioSource = GetComponent<AudioSource>();
    }

    public void Play(SFXType type)
    {
        AudioClip clip = type switch
        {
            SFXType.Matched => matched,
            SFXType.Parked => parked,
            SFXType.PanelWin => panelWin,
            SFXType.PanelLose => panelLose,
            SFXType.ButtonClick => buttonClick,
            SFXType.GenerationMap => generationMap,
            _ => null
        };

        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}

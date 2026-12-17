
using System.Collections;
using UnityEngine;

public enum SFXType
{
    Matched,
    Parked,
    PanelWin,
    PanelLose,
    ButtonClick,
    GenerationMap,
    PlanetClick,
    beforeMatch
}

[RequireComponent(typeof(AudioSource))]
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Audio Clips")]
    [SerializeField] private AudioClip matched, beforeMatch;
    [SerializeField] private AudioClip parked;
    [SerializeField] private AudioClip panelWin;
    [SerializeField] private AudioClip panelLose;
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip generationMap;
    [SerializeField] private AudioClip planetClick;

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
        AudioClip clip = GetClip(type);
        if (clip != null) audioSource.PlayOneShot(clip);
    }

    public void Play(SFXType type, float time)
    {
        StartCoroutine(PlayDelayed(type, time));
    }

    private IEnumerator PlayDelayed(SFXType type, float time)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, time));
        Play(type);
    }
    public void PlayButtonClick()
    {
        audioSource.PlayOneShot(buttonClick);
    }

    private AudioClip GetClip(SFXType type)
    {
        return type switch
        {
            SFXType.Matched => matched,
            SFXType.Parked => parked,
            SFXType.PanelWin => panelWin,
            SFXType.PanelLose => panelLose,
            SFXType.GenerationMap => generationMap,
            SFXType.PlanetClick => planetClick,
            SFXType.beforeMatch => beforeMatch,

            _ => null
        };
    }
}

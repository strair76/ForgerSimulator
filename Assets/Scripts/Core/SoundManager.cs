using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Источники звука")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource ambientSource;
    [SerializeField] private AudioSource furnaceLoopSource;
    [SerializeField] private AudioSource quenchLoopSource;

    [Header("Вариации коротких звуков")]
    [SerializeField] private AudioClip[] bellowsClips;
    [SerializeField] private AudioClip[] pourMetalClips;
    [SerializeField] private AudioClip[] hammerHitClips;
    [SerializeField] private AudioClip[] pageFlipClips;
    [SerializeField] private AudioClip[] tutorialHintClips;

    [Header("Зацикленные звуки")]
    [SerializeField] private AudioClip ambientClip;
    [SerializeField] private AudioClip furnaceFireClip;
    [SerializeField] private AudioClip quenchHissClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (furnaceLoopSource != null && furnaceFireClip != null)
        {
            furnaceLoopSource.clip = furnaceFireClip;
            furnaceLoopSource.loop = true;
        }

        if (quenchLoopSource != null && quenchHissClip != null)
        {
            quenchLoopSource.clip = quenchHissClip;
            quenchLoopSource.loop = true;
        }

        if (ambientSource != null && ambientClip != null)
        {
            ambientSource.clip = ambientClip;
            ambientSource.loop = true;
            ambientSource.Play();
        }
    }

    public void PlayBellows() => PlayRandomClip(bellowsClips, 0.92f, 1.08f);

    public void PlayPourMetal() => PlayRandomClip(pourMetalClips, 0.95f, 1.05f);

    public void PlayHammerHit() => PlayRandomClip(hammerHitClips, 0.9f, 1.1f);

    public void PlayPageFlip() => PlayRandomClip(pageFlipClips, 0.94f, 1.06f);

    public void PlayTutorialHint() => PlayRandomClip(tutorialHintClips, 0.96f, 1.04f);

    public void SetFurnaceRunning(bool isRunning)
    {
        if (furnaceLoopSource == null || furnaceFireClip == null) return;

        if (isRunning && !furnaceLoopSource.isPlaying)
            furnaceLoopSource.Play();
        else if (!isRunning && furnaceLoopSource.isPlaying)
            furnaceLoopSource.Stop();
    }

    public void StartQuenchHiss()
    {
        if (quenchLoopSource != null && quenchHissClip != null && !quenchLoopSource.isPlaying)
            quenchLoopSource.Play();
    }

    public void StopQuenchHiss()
    {
        if (quenchLoopSource != null && quenchLoopSource.isPlaying)
            quenchLoopSource.Stop();
    }

    private void PlayRandomClip(AudioClip[] clips, float minPitch, float maxPitch)
    {
        if (sfxSource == null || clips == null || clips.Length == 0) return;

        AudioClip chosen = clips[Random.Range(0, clips.Length)];
        if (chosen == null) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(chosen);
    }
}
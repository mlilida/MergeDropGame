using UnityEngine;
using UnityEngine.Audio;

/// <summary>씬 전환과 일시정지 중에도 같은 믹서와 재생 위치를 유지한다.</summary>
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    private const string BgmKey = "BgmVolume";
    private const string SfxKey = "SfxVolume";

    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioClip music;
    [SerializeField] private AudioClip click;

    public float BgmVolume { get; private set; }
    public float SfxVolume { get; private set; }
    private AudioSource bgm;
    private AudioSource ui;
    private readonly AudioSource[] voices = new AudioSource[3];
    private bool pendingSave;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey, 0.8f));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 0.8f));
        bgm = CreateSource(bgmGroup);
        bgm.loop = true;
        ui = CreateSource(sfxGroup);
        for (int i = 0; i < voices.Length; i++) voices[i] = CreateSource(sfxGroup);
    }

    private AudioSource CreateSource(AudioMixerGroup group)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = group;
        return source;
    }

    private void Start()
    {
        if (Instance != this) return;
        ApplyVolumes();
        PlayMusic(music);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (!clip || (bgm.clip == clip && bgm.isPlaying)) return;
        bgm.clip = clip;
        bgm.Play();
    }

    public void PlayClick()
    {
        if (click) ui.PlayOneShot(click);
    }

    public bool PlayEffect(AudioClip clip, float pitch = 1f)
    {
        if (!clip || SfxVolume <= 0f) return false;
        foreach (var source in voices)
        {
            if (source.isPlaying) continue;
            source.pitch = pitch;
            source.PlayOneShot(clip);
            return true;
        }
        return false;
    }

    /// <summary>빈 채널이 없으면 첫 채널을 끊고라도 재생한다. 연쇄 머지 소리에 묻히면 안 되는 소리용.</summary>
    public void PlayImportant(AudioClip clip)
    {
        if (PlayEffect(clip) || !clip || SfxVolume <= 0f) return;
        voices[0].Stop();
        voices[0].pitch = 1f;
        voices[0].PlayOneShot(clip);
    }

    // 결과음이 연쇄 머지에 밀리지 않게 하고, 팡파르는 종료음의 마지막 박 뒤에 예약한다.
    public void PlayResult(AudioClip ending, AudioClip fanfare)
    {
        StopEffects();
        if (SfxVolume <= 0f || !ending) return;
        bgm.volume = 0.18f;
        voices[0].PlayOneShot(ending);
        if (!fanfare) return;
        voices[1].clip = fanfare;
        voices[1].PlayScheduled(AudioSettings.dspTime + ending.length);
    }

    public void StopEffects()
    {
        if (bgm) bgm.volume = 1f;
        foreach (var source in voices)
        {
            source.Stop();
            source.clip = null;
            source.pitch = 1f;
        }
    }

    public void SetBgm(float value)
    {
        BgmVolume = Mathf.Clamp01(value);
        UpdateVolume(BgmKey, BgmVolume);
    }

    public void SetSfx(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        UpdateVolume(SfxKey, SfxVolume);
    }

    private void UpdateVolume(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        pendingSave = true;
        ApplyVolumes();
    }

    private static float Decibels(float value) => value <= 0 ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(value));

    private void ApplyVolumes()
    {
        bgmGroup.audioMixer.SetFloat(BgmKey, Decibels(BgmVolume));
        sfxGroup.audioMixer.SetFloat(SfxKey, Decibels(SfxVolume));
        bgm.mute = BgmVolume == 0f;
        ui.mute = SfxVolume == 0f;
        foreach (var source in voices) source.mute = ui.mute;
    }

    public void SaveVolumes()
    {
        if (!pendingSave) return;
        PlayerPrefs.Save();
        pendingSave = false;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveVolumes();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SaveVolumes();
        Instance = null;
    }
}

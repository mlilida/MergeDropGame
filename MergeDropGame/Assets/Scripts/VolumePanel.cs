using UnityEngine;
using UnityEngine.UI;

public sealed class VolumePanel : MonoBehaviour
{
    [SerializeField] private Slider bgm;
    [SerializeField] private Slider sfx;
    private AudioManager audioManager;

    private void Start()
    {
        audioManager = AudioManager.Instance;
        Sync();
        bgm.onValueChanged.AddListener(audioManager.SetBgm);
        sfx.onValueChanged.AddListener(audioManager.SetSfx);
    }

    private void Sync()
    {
        bgm.SetValueWithoutNotify(audioManager.BgmVolume);
        sfx.SetValueWithoutNotify(audioManager.SfxVolume);
    }

    private void OnEnable()
    {
        if (audioManager) Sync();
    }

    private void OnDisable()
    {
        if (audioManager) audioManager.SaveVolumes();
    }
}

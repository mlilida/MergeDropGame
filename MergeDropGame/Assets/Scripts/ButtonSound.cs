using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class ButtonSound : MonoBehaviour
{
    private void Awake() => GetComponent<Button>().onClick.AddListener(Play);

    private static void Play()
    {
        if (AudioManager.Instance) AudioManager.Instance.PlayClick();
    }
}

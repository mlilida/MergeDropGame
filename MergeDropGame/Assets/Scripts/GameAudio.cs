using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>씬별 게임 이벤트를 공용 오디오 재생기에 연결한다.</summary>
[RequireComponent(typeof(AudioManager))]
public sealed class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioClip drop;
    [SerializeField] private AudioClip merge;
    [SerializeField] private AudioClip shake;
    [SerializeField] private AudioClip expand;
    [SerializeField] private AudioClip gameOver;
    [SerializeField] private AudioClip record;

    private GameManager game;
    private ItemShop shop;
    private AudioManager player;

    private void OnEnable()
    {
        player = GetComponent<AudioManager>();
        SceneManager.sceneLoaded += Bind;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= Bind;
        Unbind();
    }

    private void Bind(Scene scene, LoadSceneMode mode)
    {
        if (AudioManager.Instance != player) return;
        Unbind();
        player.StopEffects();
        game = FindFirstObjectByType<GameManager>();
        if (!game) return;
        game.Dropped += OnDrop;
        game.Merged += OnMerge;
        game.GameEnded += OnEnd;
        shop = FindFirstObjectByType<ItemShop>();
        if (!shop) return;
        shop.ShakeStarted += OnShake;
        shop.ExpandStarted += OnExpand;
    }

    private void Unbind()
    {
        if (game)
        {
            game.Dropped -= OnDrop;
            game.Merged -= OnMerge;
            game.GameEnded -= OnEnd;
        }
        if (shop)
        {
            shop.ShakeStarted -= OnShake;
            shop.ExpandStarted -= OnExpand;
        }
    }

    private void OnDrop(int tier, Vector2 position) => player.PlayEffect(drop);
    private void OnMerge(int tier, Vector2 position) =>
        player.PlayEffect(merge, Mathf.Lerp(1.2f, 0.7f, tier / (float)Mathf.Max(1, game.Config.MaxTier)));
    private void OnShake() => player.PlayEffect(shake);
    private void OnExpand() => player.PlayEffect(expand);

    private void OnEnd(int score)
    {
        bool isRecord = BestScoreStore.UpdateIfHigher(score);
        if (game.State == GameState.GameOver)
            player.PlayResult(gameOver, isRecord ? record : null);
    }
}

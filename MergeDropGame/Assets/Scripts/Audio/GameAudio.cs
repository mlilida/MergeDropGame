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
    [SerializeField] private AudioClip showcase;
    [Tooltip("확장 중 뚝딱거리는 공사 소리. 확장음과 함께 재생한다")]
    [SerializeField] private AudioClip construct;

    private GameManager game;
    private ItemShop shop;
    private HighTierShowcase spotlight;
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
        spotlight = FindFirstObjectByType<HighTierShowcase>();
        if (spotlight) spotlight.Shown += OnShowcase;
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
        if (spotlight) spotlight.Shown -= OnShowcase;
        spotlight = null;
    }

    private void OnDrop(int tier, Vector2 position) => player.PlayEffect(drop);
    private void OnMerge(int tier, Vector2 position) =>
        player.PlayEffect(merge, Mathf.Lerp(1.2f, 0.7f, tier / (float)Mathf.Max(1, game.Config.MaxTier)));
    private void OnShake() => player.PlayEffect(shake);
    private void OnExpand()
    {
        player.PlayEffect(expand);
        player.PlayEffect(construct);
    }
    // 연쇄 머지 소리가 채널을 다 쓰고 있어도 고단계 등장음은 들려야 한다
    private void OnShowcase(int tier) => player.PlayImportant(showcase);

    private void OnEnd(int score)
    {
        bool isRecord = BestScoreStore.UpdateIfHigher(score);
        if (game.State == GameState.GameOver)
            player.PlayResult(gameOver, isRecord ? record : null);
    }
}

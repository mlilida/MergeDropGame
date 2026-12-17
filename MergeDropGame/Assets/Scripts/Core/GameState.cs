/// <summary>한 판의 진행 상태. <see cref="GameManager.State"/>로 읽고 <see cref="GameManager.StateChanged"/>로 변화를 받는다.</summary>
public enum GameState
{
    Playing,
    Paused,
    GameOver,
    Guide,
}

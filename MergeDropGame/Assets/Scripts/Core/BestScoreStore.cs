using UnityEngine;

public static class BestScoreStore
{
    private const string Key = "BestScore";
    public static int BestScore => PlayerPrefs.GetInt(Key, 0);

    public static bool UpdateIfHigher(int score)
    {
        if (score <= BestScore) return false;
        PlayerPrefs.SetInt(Key, score);
        PlayerPrefs.Save();
        return true;
    }
}

using UnityEngine;

/// <summary>
/// ハイスコア管理 - PlayerPrefs でローカル保存
/// Renのリクエスト: 「継続率を上げるには達成感が必要。ベストスコアの可視化から」
/// </summary>
public class HighScoreManager : MonoBehaviour
{
    public static HighScoreManager Instance { get; private set; }

    private const string KEY_HIGHSCORE = "MushroomGame_HighScore";
    private const string KEY_BEST_COMBO = "MushroomGame_BestCombo";
    private const string KEY_CLEARS     = "MushroomGame_TotalClears";

    [Header("UI (任意)")]
    public TMPro.TextMeshProUGUI highScoreText;
    public TMPro.TextMeshProUGUI bestComboText;
    public TMPro.TextMeshProUGUI totalClearsText;

    public int HighScore    => PlayerPrefs.GetInt(KEY_HIGHSCORE, 0);
    public int BestCombo    => PlayerPrefs.GetInt(KEY_BEST_COMBO, 0);
    public int TotalClears  => PlayerPrefs.GetInt(KEY_CLEARS, 0);

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        RefreshUI();

        // GameManager のイベント購読
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += OnStateChanged;
    }

    void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.AllClear || state == GameManager.GameState.GameOver)
        {
            int score = GameManager.Instance.GetTotalScore();
            // ゲームオーバー（失敗）は「クリア回数」に数えない
            bool isClear = state == GameManager.GameState.AllClear;
            TryUpdateHighScore(score, isClear);
            RefreshUI();
        }
    }

    public bool TryUpdateHighScore(int newScore, bool countAsClear = true)
    {
        bool isNewRecord = newScore > HighScore;

        if (isNewRecord)
        {
            PlayerPrefs.SetInt(KEY_HIGHSCORE, newScore);
            PlayerPrefs.Save();
            Debug.Log($"[HighScore] 🏆 新記録！ {newScore}点");
        }

        // コンボ記録
        var mc = MelodyChallenge.Instance;
        if (mc != null)
        {
            int combo = mc.GetCurrentCombo();
            if (combo > BestCombo)
            {
                PlayerPrefs.SetInt(KEY_BEST_COMBO, combo);
                PlayerPrefs.Save();
            }
        }

        // クリア回数（全曲クリア時のみカウント）
        if (countAsClear)
        {
            int clears = TotalClears + 1;
            PlayerPrefs.SetInt(KEY_CLEARS, clears);
        }
        PlayerPrefs.Save();

        return isNewRecord;
    }

    public void ResetAll()
    {
        PlayerPrefs.DeleteKey(KEY_HIGHSCORE);
        PlayerPrefs.DeleteKey(KEY_BEST_COMBO);
        PlayerPrefs.DeleteKey(KEY_CLEARS);
        PlayerPrefs.Save();
        RefreshUI();
        Debug.Log("[HighScore] データをリセットしました");
    }

    void RefreshUI()
    {
        if (highScoreText != null)
            highScoreText.text = $"🏆 ベスト: {HighScore}点";
        if (bestComboText != null)
            bestComboText.text = $"🔥 最高コンボ: {BestCombo}";
        if (totalClearsText != null)
            totalClearsText.text = $"✅ クリア回数: {TotalClears}";
    }
}

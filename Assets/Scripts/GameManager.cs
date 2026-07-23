using UnityEngine;
using System.Collections;

/// <summary>
/// ゲーム全体の状態管理（Kenjiアーキテクチャ設計）
/// タイトル → ゲーム中 → クリア/ゲームオーバー の遷移を管理
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState
    {
        Title,
        Countdown,
        Playing,
        Paused,
        LevelClear,
        AllClear,
        GameOver
    }

    [Header("State")]
    public GameState currentState = GameState.Title;

    [Header("UI Panels (任意)")]
    public GameObject titlePanel;
    public GameObject gamePanel;
    public GameObject clearPanel;
    public GameObject allClearPanel;

    [Header("Settings")]
    public int maxMistakes = 3;   // このミス数でゲームオーバー

    private int mistakeCount = 0;
    private int totalScore = 0;

    // イベント
    public System.Action<GameState> OnStateChanged;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        ChangeState(GameState.Title);

        // MelodyChallenge のイベントを購読
        StartCoroutine(BindMelodyChallengeEvents());
    }

    IEnumerator BindMelodyChallengeEvents()
    {
        yield return new WaitForSeconds(0.2f);
        var mc = MelodyChallenge.Instance;
        if (mc != null)
        {
            mc.OnMelodyComplete += HandleLevelClear;
            mc.OnMistake        += HandleMistake;
        }
    }

    void HandleLevelClear(int score)
    {
        totalScore += score;
        mistakeCount = 0;

        var mc = MelodyChallenge.Instance;
        bool isLastMelody = mc != null &&
            mc.GetCurrentMelodyTitle() == mc.melodies[mc.melodies.Length - 1].title;

        ChangeState(isLastMelody ? GameState.AllClear : GameState.LevelClear);
    }

    void HandleMistake()
    {
        mistakeCount++;
        if (mistakeCount >= maxMistakes)
        {
            ChangeState(GameState.GameOver);
        }
    }

    public void ChangeState(GameState newState)
    {
        currentState = newState;
        OnStateChanged?.Invoke(newState);

        // パネル切り替え
        titlePanel?.SetActive(newState == GameState.Title);
        gamePanel?.SetActive(newState == GameState.Playing || newState == GameState.Countdown);
        clearPanel?.SetActive(newState == GameState.LevelClear);
        allClearPanel?.SetActive(newState == GameState.AllClear);

        Debug.Log($"[GameManager] 状態変化: {newState}  総スコア:{totalScore}");

        if (newState == GameState.Title)
        {
            Time.timeScale = 0f; // タイトル中は停止
        }
        else if (newState == GameState.Countdown)
        {
            Time.timeScale = 1f;
            StartCoroutine(StartCountdown());
        }
        else if (newState == GameState.Playing)
        {
            Time.timeScale = 1f;
        }
        else if (newState == GameState.GameOver)
        {
            Time.timeScale = 0f;
            StartCoroutine(ShowGameOver());
        }
    }

    IEnumerator StartCountdown()
    {
        // 3,2,1,スタート！のカウントダウン
        Debug.Log("[GameManager] 3...");
        yield return new WaitForSecondsRealtime(1f);
        Debug.Log("[GameManager] 2...");
        yield return new WaitForSecondsRealtime(1f);
        Debug.Log("[GameManager] 1...");
        yield return new WaitForSecondsRealtime(1f);
        Debug.Log("[GameManager] スタート！");
        ChangeState(GameState.Playing);
    }

    IEnumerator ShowGameOver()
    {
        Debug.Log($"[GameManager] ゲームオーバー。総スコア: {totalScore}");
        yield return new WaitForSecondsRealtime(2f);
        // リスタート
        Restart();
    }

    // --- 外部から呼ぶメソッド ---

    public void StartGame()
    {
        mistakeCount = 0;
        totalScore = 0;
        ChangeState(GameState.Countdown);
    }

    public void QuitGame()
    {
        QuitHotkey.QuitNow();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public int GetTotalScore() => totalScore;
    public int GetMistakeCount() => mistakeCount;
    public int GetRemainingLives() => maxMistakes - mistakeCount;
}

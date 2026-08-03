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
    public System.Action<int> OnCountdownTick; // 3,2,1,0(=スタート合図)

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
        // [バグ監査] 固定0.2秒待ちの一発チェックだと、MelodyChallengeの生成が
        // 端末の負荷等で0.2秒を超えて遅れた場合に永久に購読漏れ（クリア/ゲームオーバー判定が動かない）
        // になっていたため、ポーリング＋タイムアウトに変更する。
        float waited = 0f;
        while (MelodyChallenge.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        var mc = MelodyChallenge.Instance;
        if (mc != null)
        {
            mc.OnMelodyComplete += HandleLevelClear;
            mc.OnMistake        += HandleMistake;
        }
        else
        {
            Debug.LogWarning("[GameManager] MelodyChallengeが見つからず、クリア/ミス判定を購読できませんでした");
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
        else if (newState == GameState.Paused)
        {
            Time.timeScale = 0f;
        }
        else if (newState == GameState.GameOver)
        {
            Time.timeScale = 0f;
            StartCoroutine(ShowGameOver());
        }
    }

    IEnumerator StartCountdown()
    {
        // 3,2,1,スタート！のカウントダウン（画面表示は GameUI が OnCountdownTick を購読）
        for (int n = 3; n >= 1; n--)
        {
            Debug.Log($"[GameManager] {n}...");
            OnCountdownTick?.Invoke(n);
            yield return new WaitForSecondsRealtime(1f);
        }
        Debug.Log("[GameManager] スタート！");
        OnCountdownTick?.Invoke(0);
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

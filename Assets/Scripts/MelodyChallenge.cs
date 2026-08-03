using UnityEngine;
using System.Collections;

/// <summary>
/// メロディチャレンジ - お題のメロディをキノコで再現するゲームモード
/// MushroomNote.cs からは独立して、ゲームロジックをここに集約
/// </summary>
public class MelodyChallenge : MonoBehaviour
{
    public static MelodyChallenge Instance { get; private set; }

    public enum Difficulty { Easy, Normal, Hard }

    [Header("Difficulty")]
    public Difficulty difficulty = Difficulty.Normal;

    [Header("Challenge Settings")]
    public float noteDisplayInterval = 0.9f;  // お題表示の間隔(秒)※Difficultyで上書き
    public float inputTimeLimit = 4.0f;        // 各音符の入力制限時間
    public float retryDelay = 1.5f;            // ミス後の再挑戦までの待機時間

    [Header("UI References")]
    public TMPro.TextMeshProUGUI titleText;    // 曲名表示(任意)
    public TMPro.TextMeshProUGUI statusText;   // ステータス表示(任意)

    // お題メロディデータ
    [System.Serializable]
    public class Melody
    {
        public string title;
        [Tooltip("noteIndex の配列 (0=ド, 1=レ, 2=ミ, 3=ファ, 4=ソ, 5=ラ, 6=シ, 7=ド♪)")]
        public int[] noteSequence;
    }

    [Header("Melodies")]
    public Melody[] melodies = new Melody[]
    {
        new Melody { title = "きらきら星",
            noteSequence = new int[] { 0, 0, 4, 4, 5, 5, 4 } },          // ドドソソララソ
        new Melody { title = "かえるの歌",
            noteSequence = new int[] { 0, 1, 2, 3, 2, 1, 0 } },          // ドレミファミレド
        new Melody { title = "喜びの歌",
            noteSequence = new int[] { 2, 2, 3, 4, 4, 3, 2, 1 } },       // ミミファソソファミレ
        new Melody { title = "ハッピーバースデー",
            noteSequence = new int[] { 0, 0, 1, 0, 3, 2 } },             // ドドレドファミ
        new Melody { title = "森の魔法 (オリジナル)",
            noteSequence = new int[] { 0, 2, 4, 7, 4, 2, 5, 3 } },       // オリジナル8音
    };

    // 状態（MelodyProgressUI から参照できるよう public）
    [HideInInspector] public int currentMelodyIndex = 0;
    private int currentNoteIndex = 0;

    /// <summary>現在の入力ターゲットノートIndex（NoteCompass 用）</summary>
    public int currentNotePublic => currentNoteIndex;
    private bool isShowingChallenge = false;
    private bool isListening = false;
    private int score = 0;
    private int combo = 0;
    private Coroutine inputTimeoutCoroutine;

    // イベント
    public System.Action<int> OnCorrectNote;    // 正解した noteIndex（見た目/音のフィードバック用。リトライ時も毎回発火）
    public System.Action<int> OnMelodyComplete; // クリアしたメロディのスコア
    public System.Action OnMistake;             // ミス
    public System.Action<int> OnStartListening; // 入力待機開始（引数=最初のターゲットnoteIndex）

    /// <summary>EP付与のみに使う「このメロディで初めて到達した進捗」の通知。
    /// ミス→リトライで既に正解済みの音を再度当てても連打でEPを稼げないようにするため、
    /// OnCorrectNoteとは分離している（[パフォーマンス/経済バランス] レビュー指摘）。</summary>
    public System.Action<int> OnEPEligibleNote;
    private int highestNoteIndexThisMelody = -1;

    // [ユーモア注入] 毎回同じ一言だと味気ないので、いくつかの言い回しからランダムに選ぶ
    private static readonly string[] WatchLines = {
        "👀 よく見てて！", "👀 目を離さないでね", "👀 森が歌うよ、集中！",
    };
    private static readonly string[] ListenLines = {
        "🍄 キノコを叩いて！", "🍄 さあ、同じ歌を返して！", "🍄 覚えてる？順番どおりに！",
    };
    private static readonly string[] RetryLines = {
        "😅 もう一度！", "😅 惜しい、いやこれっぽっちも惜しくない！", "😅 森はやり直しに寛容です",
    };
    private static readonly string[] TimeoutLines = {
        "⌛ 時間切れ！ もう一度！", "⌛ キノコも待ちくたびれました…", "⌛ のんびりしすぎ！ もう一度！",
    };

    string RandomLine(string[] lines) => lines[Random.Range(0, lines.Length)];

    // RetryAfterDelay()が「直前のミスは入力時間切れだったか」を判定するためのフラグ。
    // 以前はstatusText.textに"時間切れ"という文字列が含まれるかで判定していたが、
    // メッセージのバリエーションを増やしたことで文字列判定が壊れるため、明示的なboolに変更した。
    private bool lastMistakeWasTimeout;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // 難易度に応じてインターバルを調整
        switch (difficulty)
        {
            case Difficulty.Easy:
                noteDisplayInterval = 1.2f;
                retryDelay = 2.0f;
                break;
            case Difficulty.Normal:
                noteDisplayInterval = 0.9f;
                retryDelay = 1.5f;
                break;
            case Difficulty.Hard:
                noteDisplayInterval = 0.55f;
                retryDelay = 1.0f;
                break;
        }

        // タイトル画面が終わるまで待ってから最初のメロディを開始
        StartCoroutine(WaitForPlayThenStart());
    }

    IEnumerator WaitForPlayThenStart()
    {
        // GameManager が Playing になるまで待つ（タイトル／カウントダウン中は開始しない）
        while (GameManager.Instance != null &&
               GameManager.Instance.currentState != GameManager.GameState.Playing)
        {
            yield return null;
        }
        // GameManager が無い場合は従来どおり少し待って開始
        if (GameManager.Instance == null)
            yield return new WaitForSeconds(2f);
        else
            yield return new WaitForSeconds(0.5f);

        StartChallenge(0);
    }

    public void StartChallenge(int melodyIndex)
    {
        currentMelodyIndex = Mathf.Clamp(melodyIndex, 0, melodies.Length - 1);
        currentNoteIndex = 0;
        combo = 0;
        highestNoteIndexThisMelody = -1;

        if (statusText != null)
            statusText.text = $"♪ {melodies[currentMelodyIndex].title}";

        StartCoroutine(ShowMelody());
    }

    /// <summary>お題メロディをキノコの光で表示する</summary>
    IEnumerator ShowMelody()
    {
        isListening = false;
        isShowingChallenge = true;

        if (statusText != null)
            statusText.text = RandomLine(WatchLines);

        yield return new WaitForSeconds(0.5f);

        var melody = melodies[currentMelodyIndex];
        foreach (int noteIdx in melody.noteSequence)
        {
            MushroomManager.Instance?.HighlightMushroom(noteIdx);
            yield return new WaitForSeconds(noteDisplayInterval);
        }

        yield return new WaitForSeconds(0.3f);
        isShowingChallenge = false;
        isListening = true;

        if (statusText != null)
            statusText.text = RandomLine(ListenLines);

        // コンパス・ビジュアライザーに通知
        if (melody.noteSequence.Length > 0)
            OnStartListening?.Invoke(melody.noteSequence[0]);

        StartInputTimeout();
    }

    /// <summary>MushroomNote.cs からキノコが踏まれた時に呼ぶ</summary>
    public void OnMushroomActivated(int noteIndex)
    {
        if (!isListening) return;

        var melody = melodies[currentMelodyIndex];
        int expected = melody.noteSequence[currentNoteIndex];

        if (noteIndex == expected)
        {
            // 正解！
            combo++;
            int noteScore = 100 + (combo - 1) * 50; // コンボボーナス
            score += noteScore;

            // ミス→リトライで既に通過済みの音を再び正解しても、EPは初回到達時のみ付与する
            bool isNewProgress = currentNoteIndex > highestNoteIndexThisMelody;
            if (isNewProgress) highestNoteIndexThisMelody = currentNoteIndex;

            OnCorrectNote?.Invoke(noteIndex);
            if (isNewProgress) OnEPEligibleNote?.Invoke(noteIndex);
            Debug.Log($"[MelodyChallenge] ✅ 正解！ note={noteIndex}, combo={combo}, +{noteScore}点");

            currentNoteIndex++;

            if (currentNoteIndex >= melody.noteSequence.Length)
            {
                // メロディクリア！
                isListening = false;
                StopInputTimeout();
                StartCoroutine(HandleMelodyComplete());
            }
            else
            {
                // 次の音も同じ猶予時間で入力できるよう、タイマーをリセットする。
                StartInputTimeout();
            }
        }
        else
        {
            // ミス
            combo = 0;
            OnMistake?.Invoke();
            Debug.Log($"[MelodyChallenge] ❌ ミス！ expected={expected}, got={noteIndex}");

            isListening = false;
            StopInputTimeout();
            lastMistakeWasTimeout = false;
            StartCoroutine(RetryAfterDelay());
        }
    }

    /// <summary>
    /// 各音符に設定された入力猶予を適用する。コルーチンを1本に保つことで、
    /// 正解後の古いタイマーが次の音符を誤って失敗扱いにすることを防ぐ。
    /// </summary>
    void StartInputTimeout()
    {
        StopInputTimeout();
        if (inputTimeLimit > 0f)
            inputTimeoutCoroutine = StartCoroutine(WaitForInputTimeout());
    }

    void StopInputTimeout()
    {
        if (inputTimeoutCoroutine == null) return;
        StopCoroutine(inputTimeoutCoroutine);
        inputTimeoutCoroutine = null;
    }

    IEnumerator WaitForInputTimeout()
    {
        yield return new WaitForSeconds(inputTimeLimit);

        // 直前の正解・ミス・クリアで入力待機を終えているなら何もしない。
        if (!isListening) yield break;

        combo = 0;
        isListening = false;
        inputTimeoutCoroutine = null;
        OnMistake?.Invoke();

        if (statusText != null)
            statusText.text = RandomLine(TimeoutLines);

        Debug.Log("[MelodyChallenge] ⌛ 入力時間切れ");
        lastMistakeWasTimeout = true;
        StartCoroutine(RetryAfterDelay());
    }

    IEnumerator HandleMelodyComplete()
    {
        int finalScore = score;
        OnMelodyComplete?.Invoke(finalScore);
        Debug.Log($"[MelodyChallenge] 🎉 クリア！ '{melodies[currentMelodyIndex].title}' スコア:{finalScore}");
        // 全キノコ虹色エフェクト（Momoデザイン）
        MushroomManager.Instance?.PlayRainbowAll(3.0f);

        if (statusText != null)
            statusText.text = $"🎉 クリア！ {finalScore}点";

        yield return new WaitForSeconds(3.0f);

        // 次のメロディへ
        int nextIndex = currentMelodyIndex + 1;
        if (nextIndex < melodies.Length)
        {
            score = 0;
            // GameManager は HandleLevelClear() で LevelClear 状態に遷移したままなので、
            // 次の曲を裏で始める前に Playing へ戻して2つの状態機械を同期させる
            GameManager.Instance?.ChangeState(GameManager.GameState.Playing);
            StartChallenge(nextIndex);
        }
        else
        {
            if (statusText != null)
                statusText.text = "🏆 全曲クリア！すごい！";
        }
    }

    IEnumerator RetryAfterDelay()
    {
        if (statusText != null && !lastMistakeWasTimeout)
            statusText.text = RandomLine(RetryLines);

        yield return new WaitForSeconds(retryDelay);
        currentNoteIndex = 0;
        StartCoroutine(ShowMelody());
    }

    void OnDisable()
    {
        StopInputTimeout();
    }

    public int GetCurrentScore() => score;
    public int GetCurrentCombo() => combo;
    public string GetCurrentMelodyTitle() => melodies[currentMelodyIndex].title;
}

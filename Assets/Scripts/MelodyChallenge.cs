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

    // イベント
    public System.Action<int> OnCorrectNote;    // 正解した noteIndex
    public System.Action<int> OnMelodyComplete; // クリアしたメロディのスコア
    public System.Action OnMistake;             // ミス
    public System.Action<int> OnStartListening; // 入力待機開始（引数=最初のターゲットnoteIndex）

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
            statusText.text = "👀 よく見てて！";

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
            statusText.text = "🍄 キノコを叩いて！";

        // コンパス・ビジュアライザーに通知
        if (melody.noteSequence.Length > 0)
            OnStartListening?.Invoke(melody.noteSequence[0]);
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

            OnCorrectNote?.Invoke(noteIndex);
            Debug.Log($"[MelodyChallenge] ✅ 正解！ note={noteIndex}, combo={combo}, +{noteScore}点");

            currentNoteIndex++;

            if (currentNoteIndex >= melody.noteSequence.Length)
            {
                // メロディクリア！
                isListening = false;
                StartCoroutine(HandleMelodyComplete());
            }
        }
        else
        {
            // ミス
            combo = 0;
            OnMistake?.Invoke();
            Debug.Log($"[MelodyChallenge] ❌ ミス！ expected={expected}, got={noteIndex}");

            isListening = false;
            StartCoroutine(RetryAfterDelay());
        }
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
        if (statusText != null)
            statusText.text = "😅 もう一度！";

        yield return new WaitForSeconds(retryDelay);
        currentNoteIndex = 0;
        StartCoroutine(ShowMelody());
    }

    public int GetCurrentScore() => score;
    public int GetCurrentCombo() => combo;
    public string GetCurrentMelodyTitle() => melodies[currentMelodyIndex].title;
}

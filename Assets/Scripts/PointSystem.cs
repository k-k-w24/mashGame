using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 探索ポイント（EP）の永続管理
/// ・キノコを踏む / メロディクリア / オーブ収集でEPが加算される
/// ・EPが貯まるとレベルアップ → 新しいメロディやビジュアルがアンロック
/// チームメモ(NeuroBurst): ユーザー継続率UP施策 — レベルという「軸」を作って毎セッションに目標を持たせる
/// </summary>
public class PointSystem : MonoBehaviour
{
    public static PointSystem Instance { get; private set; }

    // PlayerPrefs keys
    private const string KEY_EP           = "EP_Total";
    private const string KEY_LEVEL        = "EP_Level";
    private const string KEY_ORBS         = "EP_TotalOrbs";
    private const string KEY_UNLOCKS      = "EP_Unlocks";      // カンマ区切りで unlockId を保存
    private const string KEY_DAILY_DATE   = "EP_DailyDate";    // 直近にEPを加算した日付(yyyyMMdd)
    private const string KEY_DAILY_EARNED = "EP_DailyEarned";  // その日に稼いだEP

    [Header("Daily Cap（インフレ防止・game-designer決定）")]
    [Tooltip("1日に稼げるEPの上限を設けるか。DESIGN_PROPOSAL.md セクションAで議論した結果、" +
             "「やり込みたい日はしっかり伸ばせるが、極端な連続狩りだけは抑える」ラインとして導入する。")]
    public bool enableDailyCap = true;
    [Tooltip("1日の上限EP。Lv2到達(200EP)を2-3セッションで超えられる程度の余裕を持たせた値。")]
    public int dailyEPCap = 800;

    [Header("Level Config")]
    [Tooltip("各レベルに必要な累積EP")]
    public int[] levelThresholds = { 0, 200, 500, 1000, 2000, 3500, 5500, 8000, 11000, 15000 };

    [Header("Rewards per Level")]
    public Color[] unlockColors = {
        new Color(0.3f, 1f, 0.5f),   // Lv1 - lime green
        new Color(1f, 0.4f, 0.9f),   // Lv2 - pink
        new Color(0.4f, 0.9f, 1f),   // Lv3 - cyan
        new Color(1f, 0.85f, 0.2f),  // Lv4 - gold
        new Color(0.9f, 0.3f, 0.3f), // Lv5 - red
        new Color(0.6f, 0.3f, 1f),   // Lv6 - purple
        new Color(1f, 0.6f, 0.2f),   // Lv7 - orange
        new Color(0.2f, 0.7f, 1f),   // Lv8 - sky blue
        new Color(1f, 1f, 1f),        // Lv9 - white / rainbow
    };

    [Header("EP Values")]
    public int epPerOrb = 10;
    public int epPerNote = 20;         // 1音正解ごと
    public int epPerMelodyClear = 150; // メロディクリア

    [Header("UI (任意)")]
    public TMPro.TextMeshProUGUI epText;
    public TMPro.TextMeshProUGUI levelText;
    public TMPro.TextMeshProUGUI levelUpBanner;  // 一時的に表示するLvUPバナー

    // Public properties
    public int TotalEP     => PlayerPrefs.GetInt(KEY_EP, 0);
    public int Level       => PlayerPrefs.GetInt(KEY_LEVEL, 1);
    public int TotalOrbs   => PlayerPrefs.GetInt(KEY_ORBS, 0);

    // Events
    public System.Action<int> OnEPGained;          // 加算されたEP量
    public System.Action<int> OnLevelUp;           // 新しいレベル
    public System.Action<string> OnUnlockGained;   // アンロックID

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        RefreshUI();

        // MelodyChallengeのイベントを購読
        StartCoroutine(BindEvents());
    }

    System.Collections.IEnumerator BindEvents()
    {
        yield return new WaitForSeconds(0.3f);

        var mc = MelodyChallenge.Instance;
        if (mc != null)
        {
            mc.OnCorrectNote    += (_) => AddEP(epPerNote, "Note");
            mc.OnMelodyComplete += (_) => AddEP(epPerMelodyClear, "MelodyClear");
        }
    }

    /// <summary>EPを追加して、レベルアップ判定を行う</summary>
    public void AddEP(int amount, string source = "")
    {
        if (amount <= 0) return;

        if (enableDailyCap)
        {
            amount = ClampToDailyCap(amount);
            if (amount <= 0)
            {
                Debug.Log($"[PointSystem] 本日のEP上限({dailyEPCap})に到達済みのため加算なし ({source})");
                return;
            }
        }

        int current = TotalEP + amount;
        PlayerPrefs.SetInt(KEY_EP, current);
        PlayerPrefs.Save();

        OnEPGained?.Invoke(amount);
        Debug.Log($"[PointSystem] +{amount} EP ({source}) → 累計 {current} EP");

        // レベルアップ判定
        CheckLevelUp(current);
        RefreshUI();
    }

    /// <summary>日付が変わっていたら日次カウンタをリセットし、上限を超える分を切り詰めた加算量を返す</summary>
    int ClampToDailyCap(int amount)
    {
        string today = System.DateTime.Now.ToString("yyyyMMdd");
        string lastDate = PlayerPrefs.GetString(KEY_DAILY_DATE, "");
        int earnedToday = lastDate == today ? PlayerPrefs.GetInt(KEY_DAILY_EARNED, 0) : 0;

        int allowance = Mathf.Max(0, dailyEPCap - earnedToday);
        int granted = Mathf.Min(amount, allowance);

        PlayerPrefs.SetString(KEY_DAILY_DATE, today);
        PlayerPrefs.SetInt(KEY_DAILY_EARNED, earnedToday + granted);
        return granted;
    }

    /// <summary>オーブを拾ったときに呼ぶ</summary>
    public void CollectOrb()
    {
        int orbs = TotalOrbs + 1;
        PlayerPrefs.SetInt(KEY_ORBS, orbs);
        AddEP(epPerOrb, "Orb");
    }

    void CheckLevelUp(int totalEP)
    {
        int currentLevel = Level;
        int newLevel = currentLevel;

        for (int i = levelThresholds.Length - 1; i >= 0; i--)
        {
            if (totalEP >= levelThresholds[i])
            {
                newLevel = i + 1;
                break;
            }
        }

        if (newLevel > currentLevel)
        {
            PlayerPrefs.SetInt(KEY_LEVEL, newLevel);
            PlayerPrefs.Save();
            OnLevelUp?.Invoke(newLevel);
            StartCoroutine(ShowLevelUpBanner(newLevel));
            Debug.Log($"[PointSystem] 🎉 Lv UP! {currentLevel} → {newLevel}");

            // アンロック付与
            GrantUnlockForLevel(newLevel);
        }
    }

    void GrantUnlockForLevel(int level)
    {
        string unlockId = $"level_{level}";
        AddUnlock(unlockId);
        OnUnlockGained?.Invoke(unlockId);
    }

    public void AddUnlock(string id)
    {
        string current = PlayerPrefs.GetString(KEY_UNLOCKS, "");
        if (!current.Contains(id))
        {
            current = string.IsNullOrEmpty(current) ? id : current + "," + id;
            PlayerPrefs.SetString(KEY_UNLOCKS, current);
            PlayerPrefs.Save();
        }
    }

    public bool HasUnlock(string id)
    {
        string current = PlayerPrefs.GetString(KEY_UNLOCKS, "");
        return current.Contains(id);
    }

    public List<string> GetAllUnlocks()
    {
        string raw = PlayerPrefs.GetString(KEY_UNLOCKS, "");
        if (string.IsNullOrEmpty(raw)) return new List<string>();
        return new List<string>(raw.Split(','));
    }

    /// <summary>現在のレベルに対応するキノコ色を返す（MushroomManagerで使う）</summary>
    public Color GetLevelColor()
    {
        int idx = Mathf.Clamp(Level - 1, 0, unlockColors.Length - 1);
        return unlockColors[idx];
    }

    /// <summary>次のレベルまでの残りEP</summary>
    public int EPToNextLevel()
    {
        int nextIdx = Level; // level は1始まりなので、thresholdsのindex = Level
        if (nextIdx >= levelThresholds.Length) return 0; // maxレベル
        return levelThresholds[nextIdx] - TotalEP;
    }

    /// <summary>現在レベルのEP進捗 (0.0～1.0)</summary>
    public float LevelProgress()
    {
        int idx = Level - 1;
        if (idx + 1 >= levelThresholds.Length) return 1f;
        int start = levelThresholds[idx];
        int end   = levelThresholds[idx + 1];
        return Mathf.Clamp01((float)(TotalEP - start) / (end - start));
    }

    System.Collections.IEnumerator ShowLevelUpBanner(int level)
    {
        if (levelUpBanner == null) yield break;
        levelUpBanner.text = $"🌟 Level Up! → Lv {level}";
        levelUpBanner.gameObject.SetActive(true);
        yield return new WaitForSeconds(3f);
        levelUpBanner.gameObject.SetActive(false);
    }

    void RefreshUI()
    {
        if (epText != null)
            epText.text = $"✨ EP: {TotalEP}  (Lv {Level})";
        if (levelText != null)
        {
            int toNext = EPToNextLevel();
            float pct  = LevelProgress() * 100f;
            levelText.text = toNext > 0
                ? $"Lv {Level}  [{pct:F0}%]  次まで {toNext} EP"
                : $"Lv {Level}  MAX!";
        }
    }

    // NOTE (game-designer決定): ポイントのリセットはユーザーの喪失感が強いため
    // UI・ホットキーからは意図的に一切呼び出さない。デバッグ/開発用途としてのみ残す。
    public void ResetAll()
    {
        PlayerPrefs.DeleteKey(KEY_EP);
        PlayerPrefs.DeleteKey(KEY_LEVEL);
        PlayerPrefs.DeleteKey(KEY_ORBS);
        PlayerPrefs.DeleteKey(KEY_UNLOCKS);
        PlayerPrefs.DeleteKey(KEY_DAILY_DATE);
        PlayerPrefs.DeleteKey(KEY_DAILY_EARNED);
        PlayerPrefs.Save();
        RefreshUI();
        Debug.Log("[PointSystem] 全データをリセットしました");
    }
}

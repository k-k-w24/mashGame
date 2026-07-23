using UnityEngine;
using System.Collections;

/// <summary>
/// メロディ進捗表示 - お題の音符を●で表示し、正解するたびに光る
/// Sonaのフィードバック: 「今何番目の音符か視覚的にわかるようにしてほしい」
/// </summary>
public class MelodyProgressUI : MonoBehaviour
{
    [Header("Note Indicator Settings")]
    public GameObject noteIndicatorPrefab; // 円形インジケーター（なければ自動生成）
    public float indicatorSpacing = 60f;
    public Color defaultColor  = new Color(0.3f, 0.3f, 0.3f, 0.8f); // 未演奏
    public Color activeColor   = new Color(1f, 1f, 0.3f, 1f);        // 現在の音符
    public Color completedColor = new Color(0.3f, 1f, 0.5f, 1f);     // 正解済み
    public Color mistakeColor  = new Color(1f, 0.3f, 0.3f, 1f);      // ミス

    private UnityEngine.UI.Image[] indicators;
    private int currentIndex = 0;
    private int totalNotes = 0;

    void Start()
    {
        StartCoroutine(InitAfterChallenge());
    }

    IEnumerator InitAfterChallenge()
    {
        yield return new WaitForSeconds(0.3f);

        var mc = MelodyChallenge.Instance;
        if (mc == null) yield break;

        mc.OnCorrectNote    += OnCorrect;
        mc.OnMistake        += OnMistake;
        mc.OnMelodyComplete += OnComplete;

        BuildIndicators(mc.melodies[0].noteSequence.Length);
    }

    void BuildIndicators(int count)
    {
        // 既存インジケーターをクリア
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        totalNotes = count;
        currentIndex = 0;
        indicators = new UnityEngine.UI.Image[count];

        float totalWidth = (count - 1) * indicatorSpacing;
        float startX = -totalWidth / 2f;

        for (int i = 0; i < count; i++)
        {
            var dot = new GameObject($"Note_{i}");
            dot.transform.SetParent(transform, false);

            var rect = dot.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(36f, 36f);
            rect.anchoredPosition = new Vector2(startX + i * indicatorSpacing, 0f);

            var img = dot.AddComponent<UnityEngine.UI.Image>();
            img.color = i == 0 ? activeColor : defaultColor;

            // 丸くする（Image type = Filled + circle trick はシンプルに正方形でOK）
            indicators[i] = img;
        }
    }

    void OnCorrect(int noteIndex)
    {
        if (indicators == null || currentIndex >= indicators.Length) return;

        indicators[currentIndex].color = completedColor;
        currentIndex++;

        if (currentIndex < indicators.Length)
            indicators[currentIndex].color = activeColor;
    }

    void OnMistake()
    {
        if (indicators == null || currentIndex >= indicators.Length) return;

        StartCoroutine(FlashMistake());
    }

    IEnumerator FlashMistake()
    {
        if (currentIndex < indicators.Length)
            indicators[currentIndex].color = mistakeColor;

        yield return new WaitForSeconds(0.4f);

        // リセット（最初からやり直し）
        currentIndex = 0;
        for (int i = 0; i < indicators.Length; i++)
            indicators[i].color = i == 0 ? activeColor : defaultColor;
    }

    void OnComplete(int score)
    {
        // 全部完了色に
        foreach (var ind in indicators)
            ind.color = completedColor;

        // 次のメロディのためにリビルド
        StartCoroutine(RebuildForNext());
    }

    IEnumerator RebuildForNext()
    {
        yield return new WaitForSeconds(3.5f);

        var mc = MelodyChallenge.Instance;
        if (mc == null) yield break;

        // 現在のメロディのノート数で再構築
        int idx = Mathf.Clamp(mc.currentMelodyIndex, 0, mc.melodies.Length - 1);
        BuildIndicators(mc.melodies[idx].noteSequence.Length);
    }
}

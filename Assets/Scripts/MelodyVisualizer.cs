using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// メロディビジュアライザー - お題メロディをキノコの色で表示する
/// 「どのキノコを踏めばいいか」が一目でわかる
/// Momoデザイン: 「色で直感的にわかるUIが大事🍄✨」
/// </summary>
public class MelodyVisualizer : MonoBehaviour
{
    [Header("Layout")]
    public float blockSize   = 50f;
    public float blockSpacing = 8f;

    // キノコの色（MushroomGameSetup.NoteColors と同じ順序）
    private static readonly Color[] NoteColors = {
        new Color(1f, 0.2f, 0.2f),   // 0:ド - 赤
        new Color(1f, 0.6f, 0.1f),   // 1:レ - オレンジ
        new Color(1f, 1f, 0.1f),     // 2:ミ - 黄
        new Color(0.2f, 1f, 0.2f),   // 3:ファ - 緑
        new Color(0.1f, 0.8f, 1f),   // 4:ソ - 水色
        new Color(0.2f, 0.2f, 1f),   // 5:ラ - 青
        new Color(0.7f, 0.1f, 1f),   // 6:シ - 紫
        new Color(1f, 0.2f, 0.8f),   // 7:ド♪ - ピンク
    };

    private static readonly string[] NoteNames = {
        "ド", "レ", "ミ", "ファ", "ソ", "ラ", "シ", "ド♪"
    };

    private Image[] blocks;
    private TMPro.TextMeshProUGUI[] labels;
    private int highlightIndex = -1;

    void Start()
    {
        StartCoroutine(Init());
    }

    IEnumerator Init()
    {
        yield return new WaitForSeconds(0.2f);

        var mc = MelodyChallenge.Instance;
        if (mc == null) yield break;

        mc.OnCorrectNote += OnCorrect;
        mc.OnMistake     += ResetHighlight;
        mc.OnMelodyComplete += _ => StartCoroutine(RebuildForNext());

        BuildBlocks(mc.melodies[0].noteSequence);
    }

    void BuildBlocks(int[] sequence)
    {
        // 既存ブロックをクリア
        foreach (Transform child in transform) Destroy(child.gameObject);
        highlightIndex = -1;

        blocks = new Image[sequence.Length];
        labels = new TMPro.TextMeshProUGUI[sequence.Length];

        float totalWidth = sequence.Length * (blockSize + blockSpacing) - blockSpacing;
        float startX = -totalWidth / 2f + blockSize / 2f;

        for (int i = 0; i < sequence.Length; i++)
        {
            int noteIdx = sequence[i];
            Color c = NoteColors[noteIdx % NoteColors.Length];

            // ブロック本体
            var blockObj = new GameObject($"Block_{i}");
            blockObj.transform.SetParent(transform, false);

            var rect = blockObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(blockSize, blockSize);
            rect.anchoredPosition = new Vector2(startX + i * (blockSize + blockSpacing), 0f);

            var img = blockObj.AddComponent<Image>();
            img.color = new Color(c.r, c.g, c.b, 0.5f); // 最初は半透明
            blocks[i] = img;

            // 音名ラベル
            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(blockObj.transform, false);
            var labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.sizeDelta = new Vector2(blockSize, blockSize);
            labelRect.anchoredPosition = Vector2.zero;

            var tmp = labelObj.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.text = NoteNames[noteIdx % NoteNames.Length];
            tmp.fontSize = 14;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            labels[i] = tmp;

            // 現在の音符をハイライト
            if (i == 0) SetHighlight(0);
        }
    }

    void SetHighlight(int index)
    {
        if (blocks == null) return;

        for (int i = 0; i < blocks.Length; i++)
        {
            if (blocks[i] == null) continue;
            var mc = MelodyChallenge.Instance;
            int noteIdx = mc?.melodies[mc.currentMelodyIndex].noteSequence[i] ?? 0;
            Color c = NoteColors[noteIdx % NoteColors.Length];

            if (i < index)
                blocks[i].color = new Color(c.r, c.g, c.b, 0.25f); // 済み：薄く
            else if (i == index)
                blocks[i].color = new Color(c.r, c.g, c.b, 1f);    // 現在：鮮やか
            else
                blocks[i].color = new Color(c.r, c.g, c.b, 0.5f);  // 未来：半透明
        }
        highlightIndex = index;
    }

    void OnCorrect(int noteIndex)
    {
        int next = highlightIndex + 1;
        if (next < blocks.Length) SetHighlight(next);
    }

    void ResetHighlight()
    {
        SetHighlight(0);
    }

    IEnumerator RebuildForNext()
    {
        yield return new WaitForSeconds(3.5f);
        var mc = MelodyChallenge.Instance;
        if (mc != null)
        {
            int idx = Mathf.Clamp(mc.currentMelodyIndex, 0, mc.melodies.Length - 1);
            BuildBlocks(mc.melodies[idx].noteSequence);
        }
    }
}

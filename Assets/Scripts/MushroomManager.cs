using UnityEngine;
using System.Collections;

/// <summary>
/// キノコ全体の管理クラス
/// MelodyChallenge からの「このキノコを光らせて」命令を受け取る
/// </summary>
public class MushroomManager : MonoBehaviour
{
    public static MushroomManager Instance { get; private set; }

    private MushroomNote[] mushrooms;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // シーン上の全キノコを取得（noteIndex 順にソート）
        var objs = GameObject.FindGameObjectsWithTag("Mushroom");
        mushrooms = new MushroomNote[8];

        foreach (var obj in objs)
        {
            var note = obj.GetComponent<MushroomNote>();
            if (note != null && note.noteIndex < 8)
            {
                mushrooms[note.noteIndex] = note;
            }
        }

        Debug.Log($"[MushroomManager] {objs.Length} 本のキノコを登録しました");

        StartCoroutine(BindLevelUpEvent());
    }

    // game-designer決定: レベルアップ報酬は「キノコの色」をアンロックする方式に統一
    IEnumerator BindLevelUpEvent()
    {
        float waited = 0f;
        while (PointSystem.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        if (PointSystem.Instance != null)
            PointSystem.Instance.OnLevelUp += OnLevelUp;
    }

    void OnDestroy()
    {
        if (PointSystem.Instance != null)
            PointSystem.Instance.OnLevelUp -= OnLevelUp;
    }

    void OnLevelUp(int newLevel)
    {
        Color unlockColor = PointSystem.Instance.GetLevelColor();
        foreach (var m in mushrooms)
        {
            if (m != null)
                StartCoroutine(m.PlayRainbow(1.2f)); // 簡易セレブレーション（色そのものはUI側のLevelUpバナーで提示）
        }
        Debug.Log($"[MushroomManager] Lv{newLevel} 到達 — 新しいキノコカラーをアンロック: {unlockColor}");
    }

    /// <summary>指定した noteIndex のキノコをお題として光らせる（音は鳴らさない）</summary>
    public void HighlightMushroom(int noteIndex)
    {
        if (noteIndex < 0 || noteIndex >= mushrooms.Length) return;
        if (mushrooms[noteIndex] == null) return;

        StartCoroutine(mushrooms[noteIndex].ShowHint());
    }

    /// <summary>全キノコを虹色エフェクトで光らせる（クリア演出）</summary>
    public void PlayRainbowAll(float duration = 2.5f)
    {
        foreach (var m in mushrooms)
        {
            if (m != null)
                StartCoroutine(m.PlayRainbow(duration));
        }
    }

    /// <summary>指定した noteIndex のキノコの Transform を返す（NoteCompass 用）</summary>
    public Transform GetMushroomTransform(int noteIndex)
    {
        if (noteIndex < 0 || noteIndex >= mushrooms.Length) return null;
        return mushrooms[noteIndex]?.transform;
    }

    /// <summary>指定位置から最も近いキノコを返す（Xキーの「攻撃」= 手動発動用）</summary>
    public MushroomNote GetNearestMushroom(Vector3 position)
    {
        MushroomNote nearest = null;
        float nearestDist = float.MaxValue;
        foreach (var m in mushrooms)
        {
            if (m == null) continue;
            float d = Vector3.Distance(position, m.transform.position);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearest = m;
            }
        }
        return nearest;
    }
}

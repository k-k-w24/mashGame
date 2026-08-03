using UnityEngine;

/// <summary>
/// [Round3: モバイル対応] ノッチ・パンチホール・ジェスチャーナビゲーションバーのある
/// Android実機で、UIがシステムUIと重ならないよう Screen.safeArea に追従させる。
/// このRectTransformを持つオブジェクトの子として、隠したくない要素を配置する。
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private RectTransform rt;
    private Rect lastSafeArea;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        Apply();
    }

    void Update()
    {
        // 回転やジェスチャーバーの表示切替でSafeAreaが変わることがあるため、変化した時だけ再計算する
        if (Screen.safeArea != lastSafeArea) Apply();
    }

    void Apply()
    {
        lastSafeArea = Screen.safeArea;

        Vector2 min = lastSafeArea.position;
        Vector2 max = lastSafeArea.position + lastSafeArea.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}

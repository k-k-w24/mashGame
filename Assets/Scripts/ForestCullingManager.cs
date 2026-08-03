using UnityEngine;

/// <summary>
/// [パフォーマンス/Android] キノコの森は3000体超(small1200+medium600+large250+cluster/ring合計約1100+giant10)
/// あり、DecoMushroomAnim.Update()が距離に関係なく全個体で毎フレーム走っていた。
/// プレイヤーから離れた個体は見た目上の寄与がほとんど無いため、ラウンドロビンで少しずつ距離判定し、
/// 遠い個体だけ描画・演出を止める。巨大ランドマーク(isGiant)は「遠景の灯台」の意図があるため対象外。
/// </summary>
public class ForestCullingManager : MonoBehaviour
{
    [Tooltip("この距離より遠い個体は非表示・演出停止にする")]
    public float cullDistance = 45f;

    [Tooltip("1フレームに何体ずつ距離判定するか（全個体を毎フレーム見ると逆に重いため間引く）")]
    public int scanPerFrame = 200;

    private Transform playerTransform;
    private int scanIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (Object.FindAnyObjectByType<ForestCullingManager>() != null) return;
        var go = new GameObject("[ForestCullingManager]");
        go.AddComponent<ForestCullingManager>();
    }

    void Update()
    {
        if (playerTransform == null)
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
            else return;
        }

        var list = DecoMushroomAnim.ActiveInstances;
        int count = list.Count;
        if (count == 0) return;

        float sqrCull = cullDistance * cullDistance;
        Vector3 playerPos = playerTransform.position;

        for (int n = 0; n < scanPerFrame && n < count; n++)
        {
            int i = (scanIndex + n) % count;
            var m = list[i];
            if (m == null) continue;

            float sqrDist = (m.transform.position - playerPos).sqrMagnitude;
            m.SetCulled(sqrDist > sqrCull);
        }

        scanIndex = (scanIndex + scanPerFrame) % count;
    }
}

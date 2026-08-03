using UnityEngine;
using System.Collections;
// (再保存: Unityのファイル検知タイミング問題でGameSystemsBootstrap.csから見つからなかったのを解消するため)

/// <summary>
/// [美しい自然の景色] キノコの森(forestRadius内)だけで世界が完結して見えないよう、
/// その外周にPoly Haven(CC0)の山岳アセットを大きく配置し、「森の外にも世界が続いている」
/// 遠景を作る。プレイヤーは近づけない距離に置くため、コライダー等は不要。
/// </summary>
public class DistantScenerySpawner : MonoBehaviour
{
    [Header("Mountains")]
    public int mountainCount = 10;
    [Tooltip("forestRadiusにこの値を足した距離を最小半径にする")]
    public float extraRadiusMin = 50f;
    public float extraRadiusMax = 140f;
    public float minScale = 18f;
    public float maxScale = 34f;
    [Tooltip("山の根元を地面より低く沈めて、境目の隙間を隠す")]
    public float sinkDepth = 6f;

    private float forestRadius = 70f;

    void Start()
    {
        var forestSpawner = FindObjectOfType<MushroomForestSpawner>();
        if (forestSpawner != null) forestRadius = forestSpawner.forestRadius;

        // [バグ修正] MushroomForestSpawner.EnsureGround()の地面半径は山の最小配置距離より
        // 内側で終わっており、霧が薄い時間帯だと地面の切れ目(何もない空白)が見えてしまっていた。
        ExtendGroundToMeetMountains();

        StartCoroutine(SpawnDelayed());
    }

    void ExtendGroundToMeetMountains()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null) return;

        float neededHalfExtent = forestRadius + extraRadiusMin;
        float neededScale = neededHalfExtent / 5f; // Unity標準Planeの半径は5(scale=1のとき)
        var s = ground.transform.localScale;
        if (s.x < neededScale)
            ground.transform.localScale = new Vector3(neededScale, 1f, neededScale);
    }

    IEnumerator SpawnDelayed()
    {
        // 地面・森の生成が落ち着くまで少し待つ
        yield return new WaitForSeconds(1.2f);

        var prefab = Resources.Load<GameObject>("PolyHaven/mountainside/mountainside_1k");
        if (prefab == null)
        {
            Debug.LogWarning("[DistantScenerySpawner] mountainsideモデルが見つかりません（Assets/Resources/PolyHaven/mountainside を確認）");
            yield break;
        }

        var mat = BuildMaterial();

        for (int i = 0; i < mountainCount; i++)
        {
            float angle = (float)i / mountainCount * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            float dist = forestRadius + Random.Range(extraRadiusMin, extraRadiusMax);
            Vector3 pos = new Vector3(Mathf.Sin(angle) * dist, -sinkDepth, Mathf.Cos(angle) * dist);

            var instance = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            instance.name = "DistantMountain";
            float scale = Random.Range(minScale, maxScale);
            instance.transform.localScale = Vector3.one * scale;

            foreach (var r in instance.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // 遠景なので影は不要（負荷軽減）
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }
            foreach (var c in instance.GetComponentsInChildren<Collider>())
                c.enabled = false; // 届かない距離なので当たり判定は不要

            yield return null; // 1体ずつ生成してスパイクを避ける
        }

        Debug.Log($"[DistantScenerySpawner] 遠景の山を{mountainCount}体配置しました");
    }

    Material BuildMaterial()
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var diff = Resources.Load<Texture2D>("PolyHaven/mountainside/textures/mountainside_diff_1k");
        var nor  = Resources.Load<Texture2D>("PolyHaven/mountainside/textures/mountainside_nor_gl_1k");
        var ao   = Resources.Load<Texture2D>("PolyHaven/mountainside/textures/mountainside_ao_1k");

        if (diff != null) mat.SetTexture("_BaseMap", diff);
        if (nor != null)
        {
            mat.SetTexture("_BumpMap", nor);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (ao != null) mat.SetTexture("_OcclusionMap", ao);
        mat.SetFloat("_Smoothness", 0.15f);
        mat.enableInstancing = true;
        return mat;
    }
}

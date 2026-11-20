using UnityEngine;

// Draws soft animated smoke that closes in from the left and right sides of the screen.
// It only reads SmokeManager.Smoke, so the existing fire / tree mechanics drive it.
public class SmokeVisual : MonoBehaviour
{
    [Header("Links")]
    [Tooltip("The SmokeManager to read from. Found automatically if left empty.")]
    [SerializeField] private SmokeManager smokeManager;
    [Tooltip("Camera the smoke covers. Uses the Main Camera if left empty.")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Shader smokeShader;

    [Header("Smoke Range (match SmokeManager's Min/Max Smoke)")]
    [SerializeField] private float minSmoke = 0f;
    [SerializeField] private float maxSmoke = 1f;

    [Header("Look")]
    [SerializeField] private Color smokeColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    [SerializeField] private float driftSpeed = 0.15f;
    [Tooltip("Alpha at smoke = 0.")]
    [Range(0f, 1f)] [SerializeField] private float minAlpha = 0.05f;
    [Tooltip("Alpha at smoke = max.")]
    [Range(0f, 1f)] [SerializeField] private float maxAlpha = 0.95f;

    [Header("Closing In")]
    [Tooltip("How far in from each side the smoke reaches at smoke = 0. 0 = screen edge, 1 = center.")]
    [Range(0f, 1f)] [SerializeField] private float startCoverage = 0.1f;
    [Tooltip("How far in from each side the smoke reaches at max smoke. Above 1 = fully closed.")]
    [Range(0f, 1.5f)] [SerializeField] private float endCoverage = 1.25f;
    [Range(0.01f, 0.5f)] [SerializeField] private float edgeSoftness = 0.2f;
    [Tooltip("How fast the picture catches up to the smoke value. Higher = snappier.")]
    [SerializeField] private float smoothing = 3f;

    [Header("Vertical Band")]
    [Tooltip("0 = smoke fills the whole height. 0.5 = only the top half, and so on.")]
    [Range(0f, 0.95f)] [SerializeField] private float bandBottom = 0f;

    [Header("Rendering")]
    [SerializeField] private int sortingOrder = 32000;

    [Header("Testing")]
    [Tooltip("Tick to preview the look with the slider below instead of the real smoke value.")]
    [SerializeField] private bool usePreview = false;
    [Range(0f, 1f)] [SerializeField] private float previewValue = 0.5f;

    private const int MaskWidth = 128;

    private Transform quad;
    private Material material;
    private Texture2D maskTex;
    private byte[] bytes;
    private float[] wobbleLeft;
    private float[] wobbleRight;
    private int mw, mh;
    private float shown;

    private void Reset()
    {
        smokeShader = Shader.Find("Custom/SimpleSmoke");
    }

    private void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (smokeManager == null) smokeManager = FindFirstObjectByType<SmokeManager>();
        if (smokeShader == null) smokeShader = Shader.Find("Custom/SimpleSmoke");

        if (targetCamera == null || smokeShader == null)
        {
            Debug.LogError("SmokeVisual: needs a camera (tagged MainCamera) and the SimpleSmoke shader.");
            enabled = false;
            return;
        }
        if (smokeManager == null)
            Debug.LogWarning("SmokeVisual: no SmokeManager found, smoke will stay at its lowest.");

        mw = MaskWidth;
        mh = Mathf.Max(16, Mathf.RoundToInt(mw / targetCamera.aspect));
        bytes = new byte[mw * mh];
        wobbleLeft = new float[mh];
        wobbleRight = new float[mh];

        maskTex = new Texture2D(mw, mh, TextureFormat.R8, false, true);
        maskTex.wrapMode = TextureWrapMode.Clamp;
        maskTex.filterMode = FilterMode.Bilinear;

        material = new Material(smokeShader);
        material.SetTexture("_MaskTex", maskTex);
        BuildQuad();

        shown = ReadTarget();
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
        if (maskTex != null) Destroy(maskTex);
        if (quad != null) Destroy(quad.gameObject);
    }

    private void Update()
    {
        FitQuad();

        float target = ReadTarget();
        shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

        BuildMask(shown);

        material.SetColor("_Color", smokeColor);
        material.SetFloat("_Speed", driftSpeed);
        material.SetFloat("_Opacity", Mathf.Lerp(minAlpha, maxAlpha, shown));
        material.SetFloat("_Aspect", targetCamera.aspect);
    }

    private float ReadTarget()
    {
        if (usePreview) return previewValue;
        if (smokeManager == null) return 0f;
        return Mathf.InverseLerp(minSmoke, maxSmoke, smokeManager.Smoke);
    }

    private void BuildMask(float t)
    {
        float reach = Mathf.Lerp(startCoverage, endCoverage, t);
        float time = Time.time * 0.25f;

        // the front of each side billows in and out row by row
        for (int y = 0; y < mh; y++)
        {
            wobbleLeft[y] = (Mathf.PerlinNoise(y * 0.07f, time) - 0.5f) * 0.3f;
            wobbleRight[y] = (Mathf.PerlinNoise(y * 0.07f + 50f, time + 20f) - 0.5f) * 0.3f;
        }

        for (int y = 0; y < mh; y++)
        {
            float fy = (float)y / (mh - 1);
            float band = bandBottom > 0f ? Smooth(bandBottom - 0.08f, bandBottom + 0.08f, fy) : 1f;

            for (int x = 0; x < mw; x++)
            {
                float fx = (float)x / (mw - 1);
                float fromLeft = fx * 2f;            // 0 at left edge, 1 at center
                float fromRight = (1f - fx) * 2f;    // 0 at right edge, 1 at center

                float left = 1f - Smooth(reach - edgeSoftness, reach + edgeSoftness, fromLeft + wobbleLeft[y]);
                float right = 1f - Smooth(reach - edgeSoftness, reach + edgeSoftness, fromRight + wobbleRight[y]);

                float d = Mathf.Max(left, right) * band;
                bytes[y * mw + x] = (byte)(Mathf.Clamp01(d) * 255f);
            }
        }

        maskTex.LoadRawTextureData(bytes);
        maskTex.Apply(false);
    }

    private void BuildQuad()
    {
        var go = new GameObject("Smoke Visual");
        go.layer = targetCamera.gameObject.layer;
        quad = go.transform;
        quad.SetParent(targetCamera.transform, false);

        var mesh = new Mesh();
        mesh.vertices = new Vector3[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
        };
        mesh.uv = new Vector2[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateBounds();

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = sortingOrder;
        FitQuad();
    }

    private void FitQuad()
    {
        Camera cam = targetCamera;
        float dist = cam.nearClipPlane + 0.01f;
        float h = cam.orthographic
            ? cam.orthographicSize * 2f
            : 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        quad.localPosition = new Vector3(0f, 0f, dist);
        quad.localRotation = Quaternion.identity;
        quad.localScale = new Vector3(h * cam.aspect, h, 1f);
    }

    private static float Smooth(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
}

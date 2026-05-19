using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// Burst sao bằng GPU (giống SpriteShiny): 1 SpriteRenderer + shader, không spawn object / DOTween.
/// Gắn trên child của Circle; gọi Play() khi cần.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[ExecuteAlways]
public class ShaderStar : MonoBehaviour
{
    private static readonly int BurstTimeId = Shader.PropertyToID("_BurstTime");
    private static readonly int BurstActiveId = Shader.PropertyToID("_BurstActive");
    private static readonly int StarCountId = Shader.PropertyToID("_StarCount");
    private static readonly int RandomSeedId = Shader.PropertyToID("_RandomSeed");
    private static readonly int BurstParamsId = Shader.PropertyToID("_BurstParams");
    private static readonly int BurstParams2Id = Shader.PropertyToID("_BurstParams2");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int Color2Id = Shader.PropertyToID("_Color2");
    private static readonly int StarTexId = Shader.PropertyToID("_StarTex");
    private static readonly int ColorGradientId = Shader.PropertyToID("_UseColorGradient");

    private const string ShaderName = "OsMeta/SpriteStarBurst";

    [Header("Material")]
    [SerializeField] private Material starMaterial;
    [Tooltip("Sprite sao (ưu tiên). Gán star_mat từ Project.")]
    [SerializeField] private Sprite starSprite;
    [Tooltip("Fallback nếu chưa gán starSprite.")]
    [SerializeField] private Texture2D starTexture;
    [SerializeField] private float pixelsPerUnit = 100f;
    [SerializeField] private int sortingOrderOffset = 2;
    [Tooltip("Kích thước vùng vẽ burst (world scale của quad).")]
    [SerializeField] private float burstWorldSize = 1.2f;

    [Header("Màu sắc")]
    [ColorUsage(true, true)]
    [SerializeField] private Color starTint = new Color(1f, 0.94f, 0f, 1f);
    [Tooltip("Màu phụ — các sao blend ngẫu nhiên giữa starTint và starTintSecondary.")]
    [ColorUsage(true, true)]
    [SerializeField] private Color starTintSecondary = new Color(1f, 0.55f, 0.1f, 1f);
    [SerializeField] private bool useColorGradient;
    [SerializeField, Range(0f, 3f)] private float brightness = 1f;
    [SerializeField, Range(0f, 1f)] private float alpha = 1f;

    [Header("Burst")]
    [SerializeField] private int starCount = 8;
    [SerializeField] private float scaleFrom = 0.14f;
    [SerializeField] private float scaleTo = 0.32f;
    [SerializeField] private float scaleDownToMultiplier = 0.55f;
    [SerializeField] private float growDuration = 0.35f;
    [SerializeField] private float flyDuration = 0.55f;
    [SerializeField] private float flyDistance = 0.5f;
    [SerializeField] private float spawnRadius = 0.06f;
    [SerializeField] private float spinTurns = 1f;
    [SerializeField] private bool randomizeSeedOnPlay = true;
    [SerializeField] private float randomSeed;

    [Header("Playback")]
    [SerializeField] private bool playOnAwake;

    private SpriteRenderer _spriteRenderer;
    private Material _instancedMaterial;
    private bool _ownsMaterial;
    private float _playTime;
    private bool _isPlaying;
    private float _duration;

    public bool IsPlaying => _isPlaying;
    public Color StarTint => starTint;

    /// <summary>Đổi màu sao (có hiệu lực ngay nếu đang play).</summary>
    public void SetStarColor(Color tint, Color? secondary = null)
    {
        starTint = tint;
        if (secondary.HasValue)
        {
            starTintSecondary = secondary.Value;
        }

        ApplyMaterialProperties();
    }

    public void Play(Color tint)
    {
        starTint = tint;
        Play();
    }

    private void OnEnable()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _duration = Mathf.Max(0.05f, growDuration + flyDuration);
        SyncSortingWithParent();
        EnsureMaterial();
        EnsureBurstSprite();
        ApplyMaterialProperties();

        if (Application.isPlaying && playOnAwake)
        {
            Play();
        }
        else if (!Application.isPlaying)
        {
            SetBurstActive(false);
        }
        else
        {
            SetBurstActive(false);
        }
    }

    private void OnDisable()
    {
        _isPlaying = false;
    }

    private void Update()
    {
        if (!Application.isPlaying || !_isPlaying)
        {
            return;
        }

        _playTime += Time.deltaTime;
        float t = _duration > 1e-5f ? _playTime / _duration : 1f;

        if (t >= 1f)
        {
            _isPlaying = false;
            SetBurstActive(false);
            ApplyMaterialProperties();
            return;
        }

        ApplyMaterialProperties();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _spriteRenderer = _spriteRenderer ? _spriteRenderer : GetComponent<SpriteRenderer>();
        _duration = Mathf.Max(0.05f, growDuration + flyDuration);
        TryResolveStarSpriteInEditor();
        EnsureMaterial();
        EnsureBurstSprite();
        ApplyMaterialProperties();
    }

    private void TryResolveStarSpriteInEditor()
    {
        if (starSprite != null || starTexture == null)
        {
            return;
        }

        string path = UnityEditor.AssetDatabase.GetAssetPath(starTexture);
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        foreach (Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
            {
                starSprite = sprite;
                break;
            }
        }
    }
#endif

    [Button]
    public void Play()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (!EnsureMaterial() || !EnsureBurstSprite())
        {
            Debug.LogError("[ShaderStar] Play() thất bại: gán starMaterial có texture 2D.");
            return;
        }

        if (randomizeSeedOnPlay)
        {
            randomSeed = Random.Range(0f, 1000f);
        }

        _playTime = 0f;
        _isPlaying = true;
        SyncSortingWithParent();
        SetBurstActive(true);
        ApplyMaterialProperties();
    }

    public void Stop()
    {
        _isPlaying = false;
        _playTime = 0f;
        SetBurstActive(false);
        ApplyMaterialProperties();
    }

    public void StopAndHide()
    {
        Stop();
    }

    private void SetBurstActive(bool active)
    {
        if (_instancedMaterial != null && _instancedMaterial.HasProperty(BurstActiveId))
        {
            _instancedMaterial.SetFloat(BurstActiveId, active ? 1f : 0f);
        }

        if (_spriteRenderer != null)
        {
            _spriteRenderer.enabled = active;
        }
    }

    private void ApplyMaterialProperties()
    {
        if (_instancedMaterial == null)
        {
            return;
        }

        float t = _duration > 1e-5f ? Mathf.Clamp01(_playTime / _duration) : 0f;
        float growFrac = growDuration / _duration;

        _instancedMaterial.SetFloat(BurstTimeId, t);
        _instancedMaterial.SetFloat(BurstActiveId, _isPlaying ? 1f : 0f);
        _instancedMaterial.SetFloat(StarCountId, Mathf.Clamp(starCount, 1, 16));
        _instancedMaterial.SetFloat(RandomSeedId, randomSeed);
        _instancedMaterial.SetVector(BurstParamsId, new Vector4(scaleFrom, scaleTo, flyDistance, growFrac));
        _instancedMaterial.SetVector(BurstParams2Id, new Vector4(scaleDownToMultiplier, spinTurns, spawnRadius, 0.02f));
        ApplyColorToMaterial();

        Texture2D tex = ResolveStarTexture();
        if (tex != null)
        {
            _instancedMaterial.SetTexture(StarTexId, tex);
        }
    }

    private bool EnsureMaterial()
    {
        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (_spriteRenderer == null)
        {
            return false;
        }

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"[ShaderStar] Không tìm thấy shader '{ShaderName}'.");
            return false;
        }

        Texture2D tex = ResolveStarTexture(starMaterial);
        if (tex == null)
        {
            Debug.LogError("[ShaderStar] Thiếu starTexture hoặc texture trên starMaterial.");
            return false;
        }

        if (_instancedMaterial == null || _instancedMaterial.shader != shader)
        {
            ReleaseMaterial();
            _instancedMaterial = new Material(shader);
            _ownsMaterial = true;
        }

        _instancedMaterial.SetTexture(StarTexId, tex);
        ApplyColorToMaterial();
        _spriteRenderer.sharedMaterial = _instancedMaterial;
        SyncSortingWithParent();
        return true;
    }

    private bool EnsureBurstSprite()
    {
        if (_spriteRenderer == null)
        {
            return false;
        }

        if (ResolveStarTexture() == null)
        {
            return false;
        }

        Sprite areaSprite = ResolveStarSprite();
        if (areaSprite == null)
        {
            return false;
        }

        _spriteRenderer.sprite = areaSprite;
        _spriteRenderer.color = Color.white;
        transform.localScale = Vector3.one * Mathf.Max(0.1f, burstWorldSize);
        return true;
    }

    private void SyncSortingWithParent()
    {
        if (_spriteRenderer == null)
        {
            return;
        }

        var parentRenderer = transform.parent != null
            ? transform.parent.GetComponent<SpriteRenderer>()
            : null;

        if (parentRenderer != null)
        {
            _spriteRenderer.sortingLayerID = parentRenderer.sortingLayerID;
            _spriteRenderer.sortingOrder = parentRenderer.sortingOrder + sortingOrderOffset;
        }
        else
        {
            _spriteRenderer.sortingOrder = sortingOrderOffset;
        }
    }

    private void ApplyColorToMaterial()
    {
        if (_instancedMaterial == null)
        {
            return;
        }

        Color primary = starTint;
        Color secondary = starTintSecondary;
        primary.r *= brightness;
        primary.g *= brightness;
        primary.b *= brightness;
        secondary.r *= brightness;
        secondary.g *= brightness;
        secondary.b *= brightness;
        primary.a *= alpha;
        secondary.a *= alpha;

        _instancedMaterial.SetColor(ColorId, primary);
        if (_instancedMaterial.HasProperty(Color2Id))
        {
            _instancedMaterial.SetColor(Color2Id, secondary);
        }

        if (_instancedMaterial.HasProperty(ColorGradientId))
        {
            _instancedMaterial.SetFloat(ColorGradientId, useColorGradient ? 1f : 0f);
        }
    }

    private Sprite ResolveStarSprite()
    {
        if (starSprite != null)
        {
            return starSprite;
        }

        return null;
    }

    private Texture2D ResolveStarTexture(Material source = null)
    {
        Sprite spr = ResolveStarSprite();
        if (spr != null)
        {
            return spr.texture;
        }

        if (starTexture != null)
        {
            return starTexture;
        }

        if (source == null)
        {
            source = starMaterial;
        }

        if (source != null)
        {
            if (source.HasProperty(StarTexId))
            {
                var starTex = source.GetTexture(StarTexId);
                if (starTex is Texture2D starTex2D)
                {
                    return starTex2D;
                }
            }

            if (source.mainTexture is Texture2D texFromMat)
            {
                return texFromMat;
            }
        }

        return null;
    }

    private void ReleaseMaterial()
    {
        if (_ownsMaterial && _instancedMaterial != null)
        {
            DestroySafe(_instancedMaterial);
        }

        _instancedMaterial = null;
        _ownsMaterial = false;
    }

    private static void DestroySafe(Object obj)
    {
        if (obj == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }

    private void OnDestroy()
    {
        _isPlaying = false;
        ReleaseMaterial();
    }
}

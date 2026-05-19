using UnityEngine;
using UnityEngine.Serialization;
using AnimatorUpdateMode = UnityEngine.AnimatorUpdateMode;

namespace Coffee.UIEffects
{
    /// <summary>
    /// Hiệu ứng shiny cho SpriteRenderer (tương đương UIShiny trên UI).
    /// Không dùng ParameterTexture / Canvas — tham số đẩy trực tiếp vào material.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [ExecuteAlways]
    [AddComponentMenu("Coffee/UI Effects/Sprite Shiny")]
    public class SpriteShiny : MonoBehaviour
    {
        static readonly int ShinyEffectRectId = Shader.PropertyToID("_ShinyEffectRect");
        static readonly int ShinyDirId = Shader.PropertyToID("_ShinyDir");
        static readonly int ShinyParam1Id = Shader.PropertyToID("_ShinyParam1");
        static readonly int ShinyGlossId = Shader.PropertyToID("_ShinyGloss");

        const string ShaderName = "Hidden/Sprites/Default (SpriteShiny)";

        SpriteRenderer _spriteRenderer;
        Material _instancedMaterial;
        bool _ownsMaterial;

        [Tooltip("Location for shiny effect.")] [FormerlySerializedAs("m_Location")] [SerializeField] [Range(0, 1)]
        float m_EffectFactor = 0.5f;

        [Tooltip("Width for shiny effect.")] [SerializeField] [Range(0, 1)]
        float m_Width = 0.25f;

        [Tooltip("Rotation for shiny effect.")] [SerializeField] [Range(-180, 180)]
        float m_Rotation = 135f;

        [Tooltip("Softness for shiny effect.")] [SerializeField] [Range(0.01f, 1)]
        float m_Softness = 1f;

        [Tooltip("Brightness for shiny effect.")] [FormerlySerializedAs("m_Alpha")] [SerializeField] [Range(0, 1)]
        float m_Brightness = 1f;

        [Tooltip("Gloss factor for shiny effect.")] [FormerlySerializedAs("m_Highlight")] [SerializeField] [Range(0, 1)]
        float m_Gloss = 1f;

        [Header("Advanced Option")] [Tooltip("The area for effect.")] [SerializeField]
        EffectArea m_EffectArea = EffectArea.RectTransform;

        [Header("Effect Player")] [SerializeField] bool m_Play;
        [SerializeField] [Range(0f, 10f)] float m_InitialPlayDelay;
        [SerializeField] [Range(0.01f, 10f)] float m_Duration = 1f;
        [SerializeField] bool m_Loop;
        [SerializeField] [Range(0f, 10f)] float m_LoopDelay;
        [SerializeField] AnimatorUpdateMode m_UpdateMode = AnimatorUpdateMode.Normal;

        [Header("Blink Player")] [SerializeField] bool m_BlinkPlay;
        [SerializeField] [Range(0f, 10f)] float m_BlinkInitialDelay;
        [SerializeField] [Range(0.1f, 20f)] float m_BlinkFrequency = 4f;

        float _lastRotation;
        EffectArea _lastEffectArea;
        float _playerTime;
        float _blinkTime;
        float _blinkStrength = 0f;

        public float effectFactor
        {
            get => m_EffectFactor;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(m_EffectFactor, value)) return;
                m_EffectFactor = value;
                ApplyMaterialProperties();
            }
        }

        public float width
        {
            get => m_Width;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(m_Width, value)) return;
                m_Width = value;
                ApplyMaterialProperties();
            }
        }

        public float softness
        {
            get => m_Softness;
            set
            {
                value = Mathf.Clamp(value, 0.01f, 1f);
                if (Mathf.Approximately(m_Softness, value)) return;
                m_Softness = value;
                ApplyMaterialProperties();
            }
        }

        public float brightness
        {
            get => m_Brightness;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(m_Brightness, value)) return;
                m_Brightness = value;
                ApplyMaterialProperties();
            }
        }

        public float gloss
        {
            get => m_Gloss;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(m_Gloss, value)) return;
                m_Gloss = value;
                ApplyMaterialProperties();
            }
        }

        public float rotation
        {
            get => m_Rotation;
            set
            {
                if (Mathf.Approximately(m_Rotation, value)) return;
                m_Rotation = value;
                _lastRotation = m_Rotation;
                ApplyMaterialProperties();
            }
        }

        public EffectArea effectArea
        {
            get => m_EffectArea;
            set
            {
                if (m_EffectArea == value) return;
                m_EffectArea = value;
                _lastEffectArea = m_EffectArea;
                ApplyMaterialProperties();
            }
        }

        void OnEnable()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _lastRotation = m_Rotation;
            _lastEffectArea = m_EffectArea;
            EnsureMaterial();
            if (Application.isPlaying && m_Play)
                _playerTime = -m_InitialPlayDelay;
            else
                _playerTime = 0f;

            if (Application.isPlaying && m_BlinkPlay)
                _blinkTime = -m_BlinkInitialDelay;
            else
                _blinkTime = 0f;
            _blinkStrength = m_BlinkPlay ? 0f : 1f;
            ApplyMaterialProperties();
        }

        void OnDisable()
        {
            ReleaseMaterial();
        }

        void Update()
        {
            if (!isActiveAndEnabled || !Application.isPlaying) return;
            TickEffectPlayer();
            TickBlinkPlayer();
        }

        void OnDidApplyAnimationProperties()
        {
            if (!isActiveAndEnabled) return;
            if (!Mathf.Approximately(_lastRotation, m_Rotation) || _lastEffectArea != m_EffectArea)
            {
                _lastRotation = m_Rotation;
                _lastEffectArea = m_EffectArea;
            }

            ApplyMaterialProperties();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!isActiveAndEnabled) return;
            _spriteRenderer = _spriteRenderer ? _spriteRenderer : GetComponent<SpriteRenderer>();
            EnsureMaterial();
            ApplyMaterialProperties();
        }
#endif

        void TickEffectPlayer()
        {
            if (!m_Play) return;

            float dt = m_UpdateMode == AnimatorUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _playerTime += dt;

            if (_playerTime < 0f)
            {
                ApplyMaterialProperties();
                return;
            }

            float current = m_Duration > 0.0001f ? _playerTime / m_Duration : 1f;

            if (m_Duration <= _playerTime)
            {
                m_Play = m_Loop;
                _playerTime = m_Loop ? -m_LoopDelay : 0f;
            }

            m_EffectFactor = Mathf.Clamp01(current);
            ApplyMaterialProperties();
        }

        void TickBlinkPlayer()
        {
            if (!m_BlinkPlay) return;

            float dt = m_UpdateMode == AnimatorUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _blinkTime += dt;

            if (_blinkTime < 0f)
            {
                _blinkStrength = 0f;
                ApplyMaterialProperties();
                return;
            }

            float wave = Mathf.PingPong(_blinkTime * Mathf.Max(0.1f, m_BlinkFrequency), 1f);
            _blinkStrength = wave;
            ApplyMaterialProperties();
        }

        /// <summary>Vùng hiệu ứng (local space), cùng ý với RectTransform.rect / Fit trên UI.</summary>
        Rect GetEffectRect(Sprite sprite)
        {
            if (!sprite)
                return new Rect(-0.5f, -0.5f, 1f, 1f);

            switch (m_EffectArea)
            {
                case EffectArea.Fit:
                {
                    var verts = sprite.vertices;
                    if (verts == null || verts.Length == 0)
                        goto case EffectArea.RectTransform;

                    float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        var v = verts[i];
                        xMin = Mathf.Min(xMin, v.x);
                        yMin = Mathf.Min(yMin, v.y);
                        xMax = Mathf.Max(xMax, v.x);
                        yMax = Mathf.Max(yMax, v.y);
                    }

                    return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
                }
                case EffectArea.Character:
                case EffectArea.RectTransform:
                default:
                {
                    var b = sprite.bounds;
                    return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
                }
            }
        }

        void EnsureMaterial()
        {
            if (!_spriteRenderer) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (!_spriteRenderer) return;

            var shader = Shader.Find(ShaderName);
            if (!shader)
            {
                Debug.LogError($"SpriteShiny: không tìm thấy shader '{ShaderName}'.");
                return;
            }

            if (_spriteRenderer.sharedMaterial && _spriteRenderer.sharedMaterial.shader == shader)
            {
                _instancedMaterial = _spriteRenderer.sharedMaterial;
                _ownsMaterial = false;
                return;
            }

            if (_instancedMaterial && _instancedMaterial.shader == shader)
            {
                _spriteRenderer.sharedMaterial = _instancedMaterial;
                _ownsMaterial = true;
                return;
            }

            ReleaseMaterial();
            _instancedMaterial = new Material(shader);
            _spriteRenderer.sharedMaterial = _instancedMaterial;
            _ownsMaterial = true;
        }

        void ReleaseMaterial()
        {
            if (_ownsMaterial && _instancedMaterial)
            {
                if (Application.isPlaying)
                    Destroy(_instancedMaterial);
                else
                    DestroyImmediate(_instancedMaterial);
            }

            _instancedMaterial = null;
            _ownsMaterial = false;
        }

        void ApplyMaterialProperties()
        {
            if (!_spriteRenderer) return;
            var mat = _spriteRenderer.sharedMaterial;
            if (!mat || !mat.HasProperty(ShinyParam1Id)) return;

            var sprite = _spriteRenderer.sprite;
            var rect = GetEffectRect(sprite);

            var rad = m_Rotation * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            if (rect.width > 1e-6f && rect.height > 1e-6f)
                dir.x *= rect.height / rect.width;
            dir.Normalize();

            mat.SetVector(ShinyEffectRectId, new Vector4(rect.xMin, rect.yMin, rect.width, rect.height));
            mat.SetVector(ShinyDirId, new Vector4(dir.x, dir.y, 0f, 0f));
            mat.SetVector(ShinyParam1Id,
                new Vector4(m_EffectFactor, m_Width, m_Softness, m_Brightness * _blinkStrength));
            mat.SetFloat(ShinyGlossId, m_Gloss);
        }

        public void Play(bool reset = true)
        {
            if (reset) _playerTime = 0f;
            m_Play = true;
        }

        public void Stop(bool reset = true)
        {
            m_Play = false;
            if (reset)
            {
                _playerTime = 0f;
                m_EffectFactor = 0f;
                ApplyMaterialProperties();
            }
        }

        public void PlayBlink(bool reset = true)
        {
            if (reset)
            {
                _blinkTime = 0f;
                _blinkStrength = 0f;
            }
            m_BlinkPlay = true;
            ApplyMaterialProperties();
        }

        public void StopBlink(bool reset = true)
        {
            m_BlinkPlay = false;
            if (reset)
            {
                _blinkTime = 0f;
                _blinkStrength = 0f;
                ApplyMaterialProperties();
            }
        }
    }
}

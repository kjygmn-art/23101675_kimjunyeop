using UnityEngine;
using UnityEngine.Rendering;

namespace VRRhythmBeat.Gameplay
{
    /// <summary>
    /// 2차 피드백(노드 파괴 시 파란색/초록색 파티클 폭발 + 원형 네온 충격파 링)을
    /// 런타임 GC 할당 0으로 재생하는 오브젝트 풀러.
    /// </summary>
    public class VfxPooler : MonoBehaviour
    {
        [Header("Particle Prefabs")]
        [SerializeField] private ParticleSystem perfectBurstPrefab;
        [SerializeField] private ParticleSystem goodBurstPrefab;
        [SerializeField, Range(8, 48)] private int poolSizePerType = 20;

        [Header("Shockwave Ring & Vertical Light Pillar Pool")]
        [SerializeField, Range(12, 36)] private int shockwavePoolSize = 24;
        [SerializeField] private float shockwaveDuration = 0.38f;
        [SerializeField] private float lightPillarDuration = 0.34f;

        private struct RingSlot
        {
            public Transform transform;
            public Renderer renderer;
            public MaterialPropertyBlock mpb;
            public Color baseColor;
            public float elapsed;
            public float duration;
            public float startScale;
            public float endScale;
            public bool active;
        }

        private struct PillarSlot
        {
            public Transform transform;
            public Renderer renderer;
            public MaterialPropertyBlock mpb;
            public Color baseColor;
            public float elapsed;
            public float duration;
            public float startWidth;
            public float endWidth;
            public float height;
            public bool active;
        }

        private ParticleSystem[] _perfectPool;
        private ParticleSystem[] _goodPool;
        private RingSlot[] _ringPool;
        private PillarSlot[] _pillarPool;
        private int _perfectCursor;
        private int _goodCursor;
        private int _ringCursor;
        private int _pillarCursor;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _perfectPool = CreatePool(perfectBurstPrefab, "PerfectVfx", new Color(0.15f, 0.78f, 1f));
            _goodPool = CreatePool(goodBurstPrefab, "GoodVfx", new Color(0.22f, 1f, 0.48f));
            CreateShockwaveRingPool();
            CreateLightPillarPool();
        }

        private ParticleSystem[] CreatePool(ParticleSystem prefab, string label, Color fallbackColor)
        {
            ParticleSystem[] pool = new ParticleSystem[poolSizePerType];

            for (int i = 0; i < poolSizePerType; i++)
            {
                ParticleSystem ps;
                if (prefab != null)
                {
                    ps = Instantiate(prefab, transform);
                    ps.name = $"{label}_{i:00}";
                }
                else
                {
                    ps = CreateFallbackParticleSystem($"{label}_Fallback_{i:00}", fallbackColor);
                }

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                pool[i] = ps;
            }

            return pool;
        }

        private void CreateShockwaveRingPool()
        {
            Mesh ringMesh = BuildRingMesh(36, 0.34f, 0.50f);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            Material sharedRingMat = null;
            if (shader != null)
            {
                sharedRingMat = new Material(shader);
                sharedRingMat.SetFloat("_Surface", 1f);
                sharedRingMat.SetFloat("_Blend", 0f);
                sharedRingMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                sharedRingMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                sharedRingMat.SetFloat("_ZWrite", 0f);
                sharedRingMat.SetFloat("_Cull", 0f);
                sharedRingMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                sharedRingMat.renderQueue = 3100;
            }

            _ringPool = new RingSlot[shockwavePoolSize];
            for (int i = 0; i < shockwavePoolSize; i++)
            {
                GameObject go = new GameObject($"ShockwaveRing_{i:00}");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sharedRingMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);

                _ringPool[i] = new RingSlot
                {
                    transform = go.transform,
                    renderer = mr,
                    mpb = new MaterialPropertyBlock(),
                    active = false
                };
            }
        }

        private void CreateLightPillarPool()
        {
            Mesh pillarMesh = BuildVerticalBeamMesh(18, 0.14f, 1.0f);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            Material sharedPillarMat = null;
            if (shader != null)
            {
                sharedPillarMat = new Material(shader);
                sharedPillarMat.SetFloat("_Surface", 1f);
                sharedPillarMat.SetFloat("_Blend", 2f);
                sharedPillarMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                sharedPillarMat.SetFloat("_DstBlend", (float)BlendMode.One);
                sharedPillarMat.SetFloat("_ZWrite", 0f);
                sharedPillarMat.SetFloat("_Cull", 0f);
                sharedPillarMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                sharedPillarMat.EnableKeyword("_BLENDMODE_ADD");
                sharedPillarMat.SetTexture("_BaseMap", CreateVerticalBeamFadeTexture());
                sharedPillarMat.renderQueue = 3110;
            }

            _pillarPool = new PillarSlot[shockwavePoolSize];
            for (int i = 0; i < shockwavePoolSize; i++)
            {
                GameObject go = new GameObject($"HitLightPillar_{i:00}");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = pillarMesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sharedPillarMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);

                _pillarPool[i] = new PillarSlot
                {
                    transform = go.transform,
                    renderer = mr,
                    mpb = new MaterialPropertyBlock(),
                    active = false
                };
            }
        }

        private static Texture2D CreateVerticalBeamFadeTexture()
        {
            const int h = 64;
            Texture2D tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float a = Mathf.Pow(1f - v, 1.85f) * Mathf.SmoothStep(0f, 0.08f, v);
                Color c = new Color(1f, 1f, 1f, a);
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Mesh BuildVerticalBeamMesh(int segments, float radius, float height)
        {
            Mesh m = new Mesh { name = "ProceduralLightPillar" };
            int cols = segments + 1;
            Vector3[] verts = new Vector3[cols * 2];
            Vector2[] uvs = new Vector2[cols * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i] = new Vector3(c * radius, 0f, s * radius);
                verts[cols + i] = new Vector3(c * radius * 1.35f, height, s * radius * 1.35f);
                uvs[i] = new Vector2(u, 0f);
                uvs[cols + i] = new Vector2(u, 1f);

                if (i < segments)
                {
                    int ti = i * 6;
                    tris[ti] = i;
                    tris[ti + 1] = cols + i;
                    tris[ti + 2] = i + 1;
                    tris[ti + 3] = i + 1;
                    tris[ti + 4] = cols + i;
                    tris[ti + 5] = cols + i + 1;
                }
            }

            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildRingMesh(int segments, float innerR, float outerR)
        {
            Mesh m = new Mesh { name = "ProceduralShockwaveRing" };
            Vector3[] verts = new Vector3[segments * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);

                int next = (i + 1) % segments;
                int ti = i * 6;
                tris[ti] = i * 2;
                tris[ti + 1] = next * 2;
                tris[ti + 2] = i * 2 + 1;
                tris[ti + 3] = i * 2 + 1;
                tris[ti + 4] = next * 2;
                tris[ti + 5] = next * 2 + 1;
            }

            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private ParticleSystem CreateFallbackParticleSystem(string objName, Color burstColor)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 5.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = burstColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    mat.color = burstColor;
                    renderer.sharedMaterial = mat;
                }
            }

            return ps;
        }

        /// <summary>
        /// 지정된 월드 위치에서 Perfect(파란색) 또는 Good(초록색) 폭발 파티클 + 네온 충격파 링을 재생합니다.
        /// </summary>
        public void PlayHitBurst(Vector3 worldPosition, bool isPerfect, Quaternion? surfaceRotation = null)
        {
            Quaternion rot = surfaceRotation ?? Quaternion.identity;

            ParticleSystem[] pool = isPerfect ? _perfectPool : _goodPool;
            if (pool != null && pool.Length > 0)
            {
                int index = isPerfect
                    ? (_perfectCursor++ % pool.Length)
                    : (_goodCursor++ % pool.Length);

                ParticleSystem ps = pool[index];
                if (ps != null)
                {
                    ps.transform.SetPositionAndRotation(worldPosition + Vector3.up * 0.02f, rot);
                    ps.Clear(true);
                    ps.Play(true);
                }
            }

            // 1) 샤프한 네온 원형 파장 링 (PERFECT=파랑, GOOD=초록)
            Color outerHaloColor = isPerfect
                ? new Color(0.28f, 0.78f, 1.00f, 0.88f)
                : new Color(0.26f, 0.94f, 0.56f, 0.82f);

            PlayShockwaveRing(worldPosition + Vector3.up * 0.015f, rot, outerHaloColor, shockwaveDuration, 0.36f, isPerfect ? 1.65f : 1.38f);

            // 2) 하늘로 시원하게 솟구치는 수직 빛기둥(Vertical Light Pillar) — 아케이드 리듬 타격감 핵심!
            Color pillarColor = isPerfect
                ? new Color(0.26f, 0.76f, 1.00f, 0.58f)
                : new Color(0.24f, 0.92f, 0.54f, 0.48f);
            PlayLightPillar(worldPosition, pillarColor, lightPillarDuration, 0.95f, isPerfect ? 1.45f : 1.25f, isPerfect ? 2.55f : 1.85f);
        }

        private void PlayLightPillar(Vector3 pos, Color color, float duration, float startW, float endW, float height)
        {
            if (_pillarPool == null || _pillarPool.Length == 0) return;

            int idx = _pillarCursor++ % _pillarPool.Length;
            ref PillarSlot slot = ref _pillarPool[idx];

            slot.active = true;
            slot.elapsed = 0f;
            slot.duration = Mathf.Max(0.10f, duration);
            slot.startWidth = startW;
            slot.endWidth = endW;
            slot.height = height;
            slot.baseColor = color;
            slot.transform.SetPositionAndRotation(pos, Quaternion.identity);
            slot.transform.localScale = new Vector3(startW, height * 0.35f, startW);
            slot.transform.gameObject.SetActive(true);
        }

        private void PlayShockwaveRing(Vector3 pos, Quaternion rot, Color color, float duration, float startScale, float endScale)
        {
            if (_ringPool == null || _ringPool.Length == 0) return;

            int idx = _ringCursor++ % _ringPool.Length;
            ref RingSlot slot = ref _ringPool[idx];

            slot.active = true;
            slot.elapsed = 0f;
            slot.duration = Mathf.Max(0.10f, duration);
            slot.startScale = startScale;
            slot.endScale = endScale;
            slot.baseColor = color;
            slot.transform.SetPositionAndRotation(pos, rot);
            slot.transform.localScale = new Vector3(startScale, 1f, startScale);
            slot.transform.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_ringPool == null) return;
            float dt = Time.deltaTime;

            for (int i = 0; i < _ringPool.Length; i++)
            {
                if (!_ringPool[i].active) continue;

                _ringPool[i].elapsed += dt;
                float u = _ringPool[i].elapsed / _ringPool[i].duration;
                if (u >= 1f)
                {
                    _ringPool[i].active = false;
                    _ringPool[i].transform.gameObject.SetActive(false);
                    continue;
                }

                float easeOut = 1f - Mathf.Pow(1f - u, 2.4f);
                float scale = Mathf.Lerp(_ringPool[i].startScale, _ringPool[i].endScale, easeOut);
                _ringPool[i].transform.localScale = new Vector3(scale, 1f, scale);

                float alpha = _ringPool[i].baseColor.a * (1f - u) * (1f - u);
                Color c = new Color(_ringPool[i].baseColor.r, _ringPool[i].baseColor.g, _ringPool[i].baseColor.b, alpha);
                _ringPool[i].renderer.GetPropertyBlock(_ringPool[i].mpb);
                _ringPool[i].mpb.SetColor(BaseColorId, c);
                _ringPool[i].mpb.SetColor(ColorId, c);
                _ringPool[i].mpb.SetColor(EmissionColorId, c);
                _ringPool[i].renderer.SetPropertyBlock(_ringPool[i].mpb);
            }

            if (_pillarPool != null)
            {
                for (int i = 0; i < _pillarPool.Length; i++)
                {
                    if (!_pillarPool[i].active) continue;

                    _pillarPool[i].elapsed += dt;
                    float u = _pillarPool[i].elapsed / _pillarPool[i].duration;
                    if (u >= 1f)
                    {
                        _pillarPool[i].active = false;
                        _pillarPool[i].transform.gameObject.SetActive(false);
                        continue;
                    }

                    float ease = 1f - Mathf.Pow(1f - u, 2.2f);
                    float wScale = Mathf.Lerp(_pillarPool[i].startWidth, _pillarPool[i].endWidth, ease);
                    float hScale = _pillarPool[i].height * Mathf.Lerp(0.45f, 1.0f, ease);
                    _pillarPool[i].transform.localScale = new Vector3(wScale, hScale, wScale);

                    float alpha = _pillarPool[i].baseColor.a * (1f - u) * (1f - u);
                    Color c = new Color(_pillarPool[i].baseColor.r, _pillarPool[i].baseColor.g, _pillarPool[i].baseColor.b, alpha);
                    _pillarPool[i].renderer.GetPropertyBlock(_pillarPool[i].mpb);
                    _pillarPool[i].mpb.SetColor(BaseColorId, c);
                    _pillarPool[i].mpb.SetColor(ColorId, c);
                    _pillarPool[i].renderer.SetPropertyBlock(_pillarPool[i].mpb);
                }
            }
        }

        public void ConfigurePrefabs(ParticleSystem perfectPrefab, ParticleSystem goodPrefab, int sizePerType = 20)
        {
            perfectBurstPrefab = perfectPrefab;
            goodBurstPrefab = goodPrefab;
            poolSizePerType = Mathf.Clamp(sizePerType, 8, 48);
        }
    }
}

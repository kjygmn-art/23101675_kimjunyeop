using System.Collections;
using UnityEngine;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// VR 헤드셋(Single-Pass Instanced OpenXR) 환경에서 애디티브 씬 전환 시
    /// 화면 끊김이나 컴포지터 깜빡임 없이 부드러운 암전/페이드인을 제공하는 카메라 부착형 페이더.
    /// 알파가 0일 때는 렌더러를 비활성화해 GPU 오버드로우 비용을 0으로 유지합니다.
    /// </summary>
    public class VRScreenFader : MonoBehaviour
    {
        [SerializeField] private Renderer fadeQuadRenderer;
        [SerializeField] private Color fadeColor = new Color(0.03f, 0.045f, 0.08f, 1f);

        private MaterialPropertyBlock _mpb;
        private float _currentAlpha;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (fadeQuadRenderer == null)
            {
                fadeQuadRenderer = GetComponentInChildren<Renderer>(true);
            }
            SetAlpha(0f);
        }

        public void SetAlpha(float alpha)
        {
            _currentAlpha = Mathf.Clamp01(alpha);
            if (fadeQuadRenderer == null) return;

            if (_currentAlpha <= 0.002f)
            {
                fadeQuadRenderer.enabled = false;
                return;
            }

            fadeQuadRenderer.enabled = true;
            Color c = new Color(fadeColor.r, fadeColor.g, fadeColor.b, _currentAlpha);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            fadeQuadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(ColorId, c);
            fadeQuadRenderer.SetPropertyBlock(_mpb);
        }

        public IEnumerator FadeTo(float targetAlpha, float duration)
        {
            float startAlpha = _currentAlpha;
            if (duration <= 0.001f)
            {
                SetAlpha(targetAlpha);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
                yield return null;
            }

            SetAlpha(targetAlpha);
        }

        public void Configure(Renderer quadRenderer)
        {
            fadeQuadRenderer = quadRenderer;
        }
    }
}

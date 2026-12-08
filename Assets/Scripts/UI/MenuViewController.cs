using System.Collections;
using UnityEngine;

namespace VRRhythmBeat.UI
{
    public enum MenuPage
    {
        None,
        Lobby,
        SongSelect,
        Result
    }

    /// <summary>
    /// 00_VRCore 씬 내부의 로비 / 곡 선택 / 결과 3개 VR 월드 스페이스 패널을
    /// 씬 재로딩 없이 0ms 즉각 전환 + 부드러운 CanvasGroup 페이드로 관리하는 통합 메뉴 컨트롤러.
    /// </summary>
    public class MenuViewController : MonoBehaviour
    {
        [Header("Root & Ambient Menu Prop")]
        [SerializeField] private GameObject menuStageRoot;
        [SerializeField] private GameObject menuDecorativeArch;

        [Header("Unified Menu Panels")]
        [SerializeField] private CanvasGroup lobbyGroup;
        [SerializeField] private CanvasGroup songSelectGroup;
        [SerializeField] private CanvasGroup resultGroup;

        [Header("Transition")]
        [SerializeField] private float crossfadeDuration = 0.16f;

        private MenuPage _currentPage = MenuPage.Lobby;
        private Coroutine _fadeRoutine;

        public MenuPage CurrentPage => _currentPage;

        public void SetMenuStageVisible(bool visible)
        {
            if (menuStageRoot != null)
            {
                menuStageRoot.SetActive(visible);
            }

            if (menuDecorativeArch != null)
            {
                menuDecorativeArch.SetActive(visible);
            }

            if (!visible)
            {
                if (_fadeRoutine != null)
                {
                    StopCoroutine(_fadeRoutine);
                    _fadeRoutine = null;
                }
                SetGroupImmediate(lobbyGroup, false);
                SetGroupImmediate(songSelectGroup, false);
                SetGroupImmediate(resultGroup, false);
                _currentPage = MenuPage.None;
            }
        }

        public void ShowPage(MenuPage targetPage, bool immediate = false)
        {
            SetMenuStageVisible(targetPage != MenuPage.None);
            if (targetPage == MenuPage.None) return;

            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }

            _currentPage = targetPage;

            if (immediate || !isActiveAndEnabled)
            {
                SetGroupImmediate(lobbyGroup, targetPage == MenuPage.Lobby);
                SetGroupImmediate(songSelectGroup, targetPage == MenuPage.SongSelect);
                SetGroupImmediate(resultGroup, targetPage == MenuPage.Result);
                return;
            }

            _fadeRoutine = StartCoroutine(CrossfadeToPage(targetPage));
        }

        private IEnumerator CrossfadeToPage(MenuPage targetPage)
        {
            CanvasGroup target = GetGroup(targetPage);
            CanvasGroup[] all = { lobbyGroup, songSelectGroup, resultGroup };

            // 전환 시작 즉시 기존 패널 상호작용 잠금
            foreach (CanvasGroup g in all)
            {
                if (g == null || g == target) continue;
                g.interactable = false;
                g.blocksRaycasts = false;
            }

            if (target != null)
            {
                target.gameObject.SetActive(true);
                target.interactable = false;
                target.blocksRaycasts = false;
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, crossfadeDuration);
            float[] startAlphas = new float[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                startAlphas[i] = (all[i] != null && all[i].gameObject.activeSelf) ? all[i].alpha : 0f;
            }

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                for (int i = 0; i < all.Length; i++)
                {
                    CanvasGroup g = all[i];
                    if (g == null) continue;
                    float goal = (g == target) ? 1f : 0f;
                    g.alpha = Mathf.Lerp(startAlphas[i], goal, t);
                }
                yield return null;
            }

            for (int i = 0; i < all.Length; i++)
            {
                CanvasGroup g = all[i];
                if (g == null) continue;
                bool active = (g == target);
                SetGroupImmediate(g, active);
            }

            _fadeRoutine = null;
        }

        private CanvasGroup GetGroup(MenuPage page)
        {
            switch (page)
            {
                case MenuPage.Lobby: return lobbyGroup;
                case MenuPage.SongSelect: return songSelectGroup;
                case MenuPage.Result: return resultGroup;
                default: return null;
            }
        }

        private static void SetGroupImmediate(CanvasGroup group, bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.gameObject.SetActive(visible);
        }

        public void Configure(
            GameObject stageRoot,
            GameObject decorativeArch,
            CanvasGroup lobby,
            CanvasGroup songSelect,
            CanvasGroup result)
        {
            menuStageRoot = stageRoot;
            menuDecorativeArch = decorativeArch;
            lobbyGroup = lobby;
            songSelectGroup = songSelect;
            resultGroup = result;
        }
    }
}

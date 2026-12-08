using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRRhythmBeat.Interaction;
using VRRhythmBeat.UI;

namespace VRRhythmBeat.Core
{
    public enum VRAppState
    {
        Lobby,
        SongSelect,
        Playing,
        Result
    }

    /// <summary>
    /// 영속 코어(00_VRCore) + 애디티브 스테이지(01_GameStage) 전환을 총괄하는 세션 매니저.
    /// - 로비 <-> 곡 선택 <-> 결과: 씬 재로딩 없는 0ms 즉각 패널 전환(CanvasGroup 크로스페이드)
    /// - 메뉴 <-> 게임 스테이지: XR Origin/환경을 유지한 채 01_GameStage만 비동기 애디티브 로드/언로드 + VR 페이드
    /// </summary>
    public class GameSessionManager : MonoBehaviour
    {
        private static GameSessionManager _instance;

        public static GameSessionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("GameSessionManager");
                    _instance = go.AddComponent<GameSessionManager>();
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        [Header("Persistent Core References")]
        [SerializeField] private MenuViewController menuViewController;
        [SerializeField] private VRScreenFader screenFader;
        [SerializeField] private VRStickRigBootstrap stickRigBootstrap;

        [Header("Transition Timing")]
        [SerializeField] private float stageFadeOutSeconds = 0.18f;
        [SerializeField] private float stageFadeInSeconds = 0.22f;

        [Header("Current Session State")]
        [SerializeField] private BeatmapData selectedBeatmap;
        [SerializeField] private float selectedNoteSpeed = 8.0f;

        public BeatmapData SelectedBeatmap => selectedBeatmap;
        public float SelectedNoteSpeed => selectedNoteSpeed;
        public PlayResultData LastResult { get; private set; }
        public bool HasResult { get; private set; }
        public VRAppState CurrentState { get; private set; } = VRAppState.Lobby;

        private bool _isTransitioning;
        private bool _pendingResultSave;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            ResolveCoreReferences();
        }

        private void Start()
        {
            ResolveCoreReferences();

            // 에디터에서 01_GameStage를 단독 실행해 00_VRCore가 애디티브로 올라온 경우 바로 플레이 모드 동기화
            Scene gameStage = SceneManager.GetSceneByName(SceneNames.GameStage);
            if (gameStage.isLoaded)
            {
                NotifyStandaloneGameStageReady();
                return;
            }

            CurrentState = VRAppState.Lobby;
            if (stickRigBootstrap != null) stickRigBootstrap.SetGameplayMode(false);
            if (menuViewController != null) menuViewController.ShowPage(MenuPage.Lobby, immediate: true);
            if (screenFader != null) screenFader.SetAlpha(0f);
        }

        private void ResolveCoreReferences()
        {
            if (menuViewController == null) menuViewController = FindAnyObjectByType<MenuViewController>(FindObjectsInactive.Include);
            if (screenFader == null) screenFader = FindAnyObjectByType<VRScreenFader>(FindObjectsInactive.Include);
            if (stickRigBootstrap == null) stickRigBootstrap = FindAnyObjectByType<VRStickRigBootstrap>(FindObjectsInactive.Include);
        }

        public void ConfigureCoreReferences(
            MenuViewController menuView,
            VRScreenFader fader,
            VRStickRigBootstrap stickBootstrap)
        {
            menuViewController = menuView;
            screenFader = fader;
            stickRigBootstrap = stickBootstrap;
        }

        public void NotifyStandaloneGameStageReady()
        {
            ResolveCoreReferences();
            CurrentState = VRAppState.Playing;
            if (menuViewController != null) menuViewController.SetMenuStageVisible(false);
            if (stickRigBootstrap != null) stickRigBootstrap.SetGameplayMode(true);
            if (screenFader != null) screenFader.SetAlpha(0f);
        }

        public void SelectSong(BeatmapData beatmap)
        {
            selectedBeatmap = beatmap;
            if (beatmap != null)
            {
                selectedNoteSpeed = beatmap.recommendedNoteSpeed;
            }
        }

        public void SetNoteSpeed(float speed)
        {
            selectedNoteSpeed = Mathf.Clamp(speed, 4.0f, 16.0f);
        }

        public bool ConsumePendingResultSave()
        {
            if (!_pendingResultSave) return false;
            _pendingResultSave = false;
            return true;
        }

        public void GoToLobby()
        {
            NavigateToMenu(MenuPage.Lobby, VRAppState.Lobby);
        }

        public void GoToSongSelect()
        {
            NavigateToMenu(MenuPage.SongSelect, VRAppState.SongSelect);
        }

        public void StartSelectedSong()
        {
            if (_isTransitioning) return;

            Scene stageScene = SceneManager.GetSceneByName(SceneNames.GameStage);
            if (stageScene.isLoaded)
            {
                // 이미 게임 스테이지가 로드되어 있으면 씬 재로드 없이 0ms 즉시 재시작
                RhythmConductor conductor = FindAnyObjectByType<RhythmConductor>();
                if (conductor != null)
                {
                    conductor.RestartSong();
                    return;
                }
            }

            StartCoroutine(LoadGameStageAdditiveRoutine());
        }

        public void StartSong(BeatmapData beatmap)
        {
            SelectSong(beatmap);
            StartSelectedSong();
        }

        public void CompleteStageAndShowResult(PlayResultData result)
        {
            LastResult = result;
            HasResult = true;
            _pendingResultSave = true;
            NavigateToMenu(MenuPage.Result, VRAppState.Result);
        }

        private void NavigateToMenu(MenuPage page, VRAppState targetState)
        {
            if (_isTransitioning) return;
            ResolveCoreReferences();

            Scene stageScene = SceneManager.GetSceneByName(SceneNames.GameStage);
            if (stageScene.isLoaded)
            {
                StartCoroutine(UnloadGameStageAndShowMenuRoutine(page, targetState));
                return;
            }

            // 메뉴 간 이동(로비 <-> 곡 선택 <-> 결과): 씬 로딩 없이 0ms 즉각 크로스페이드
            CurrentState = targetState;
            if (stickRigBootstrap != null) stickRigBootstrap.SetGameplayMode(false);
            if (menuViewController != null) menuViewController.ShowPage(page, immediate: false);
        }

        private IEnumerator LoadGameStageAdditiveRoutine()
        {
            _isTransitioning = true;
            ResolveCoreReferences();

            if (screenFader != null)
            {
                yield return screenFader.FadeTo(1f, stageFadeOutSeconds);
            }

            if (menuViewController != null)
            {
                menuViewController.SetMenuStageVisible(false);
            }

            if (stickRigBootstrap != null)
            {
                stickRigBootstrap.SetGameplayMode(true);
            }

            Scene existing = SceneManager.GetSceneByName(SceneNames.GameStage);
            if (!existing.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(SceneNames.GameStage, LoadSceneMode.Additive);
                if (loadOp != null)
                {
                    while (!loadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            // 조명·안개·스카이박스를 소유한 00_VRCore를 항상 Active Scene으로 유지
            Scene coreScene = SceneManager.GetSceneByName(SceneNames.Core);
            if (coreScene.IsValid() && coreScene.isLoaded)
            {
                SceneManager.SetActiveScene(coreScene);
            }

            CurrentState = VRAppState.Playing;

            // 첫 프레임 안정화 후 부드러운 페이드인
            yield return null;

            if (screenFader != null)
            {
                yield return screenFader.FadeTo(0f, stageFadeInSeconds);
            }

            _isTransitioning = false;
        }

        private IEnumerator UnloadGameStageAndShowMenuRoutine(MenuPage targetPage, VRAppState targetState)
        {
            _isTransitioning = true;
            ResolveCoreReferences();

            if (screenFader != null)
            {
                yield return screenFader.FadeTo(1f, stageFadeOutSeconds);
            }

            Scene stageScene = SceneManager.GetSceneByName(SceneNames.GameStage);
            if (stageScene.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(stageScene);
                if (unloadOp != null)
                {
                    while (!unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            if (stickRigBootstrap != null)
            {
                stickRigBootstrap.SetGameplayMode(false);
            }

            CurrentState = targetState;

            if (menuViewController != null)
            {
                menuViewController.ShowPage(targetPage, immediate: true);
            }

            yield return null;

            if (screenFader != null)
            {
                yield return screenFader.FadeTo(0f, stageFadeInSeconds);
            }

            _isTransitioning = false;
        }

        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

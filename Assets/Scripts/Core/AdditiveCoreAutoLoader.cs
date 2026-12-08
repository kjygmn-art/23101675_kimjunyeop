using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// Unity 에디터에서 01_GameStage 씬만 단독으로 열어 Play를 눌렀을 때도
    /// 영속 코어 씬(00_VRCore)을 자동으로 애디티브 로드해 XR Rig·조명·세션을 즉시 연결하는 개발 편의 부트스트래퍼.
    /// </summary>
    public class AdditiveCoreAutoLoader : MonoBehaviour
    {
        private void Awake()
        {
            Scene coreScene = SceneManager.GetSceneByName(SceneNames.Core);
            if (!coreScene.isLoaded)
            {
                StartCoroutine(BootstrapCoreAndEnterPlay());
            }
        }

        private IEnumerator BootstrapCoreAndEnterPlay()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(SceneNames.Core, LoadSceneMode.Additive);
            if (loadOp == null) yield break;

            while (!loadOp.isDone)
            {
                yield return null;
            }

            Scene coreScene = SceneManager.GetSceneByName(SceneNames.Core);
            if (coreScene.IsValid())
            {
                SceneManager.SetActiveScene(coreScene);
            }

            // 코어 씬의 메뉴를 숨기고 이미 열려 있는 01_GameStage를 플레이 모드로 동기화
            if (GameSessionManager.HasInstance)
            {
                GameSessionManager.Instance.NotifyStandaloneGameStageReady();
            }
        }
    }
}

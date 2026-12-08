using UnityEngine;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// 6레일(곡선 아치 레일 또는 직선 레일)을 따라 다가오는 노트 큐브.
    /// - AudioSettings.dspTime 기반 호 길이 등속 보간
    /// - 지평선 끝에서 자연스럽게 커지며 나타나는 Scale-In 연출
    /// - 왼손(0~2)/오른손(3~5) 미세 컬러 힌트 & 양손 동시타 골드 하이라이트
    /// </summary>
    public class NoteController : MonoBehaviour
    {
        public NoteData Data { get; private set; }
        public int LaneIndex => Data.laneIndex;
        public double TargetTime => Data.targetTime;
        public bool IsActiveInLane { get; private set; }
        public bool IsSimultaneous { get; private set; }

        /// <summary>
        /// 타격 버튼(HitPad) 중심까지의 부호 있는 레일 진행 거리(m).
        /// 양수: 버튼 접근 중, 0: 정확히 버튼 중심, 음수: 버튼을 지나쳐 Miss 구간 진입.
        /// </summary>
        public float SignedDistanceToHitPad { get; private set; }

        private CurvedLaneTrack _curvedTrack;
        private float _hitButtonLocalZ;
        private float _noteHeightOffset;
        private float _noteSpeed;
        private float _trackSpawnDist = 16f;
        private Vector3 _baseScale;
        private bool _hasBaseScale;

        private Renderer _renderer;
        private Renderer _auraRenderer;
        private MaterialPropertyBlock _mpb;
        private MaterialPropertyBlock _auraMpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        // 미니멀 코스믹 글래스 & 정밀 에너지 세이버 통일 2색:
        // 단일 타격(1개) = 일렉트릭 아이스 사파이어 / 동시 타격(2개) = 스타라이트 화이트 골드
        private static readonly Color SingleBlueBase = new Color(0.42f, 0.88f, 1.00f);
        private static readonly Color SingleBlueEmission = new Color(0.32f, 0.82f, 1.00f) * 1.45f;
        private static readonly Color SingleBlueAura = new Color(0.24f, 0.78f, 1.00f, 0.30f);
        private static readonly Color DoubleYellowBase = new Color(1.00f, 0.88f, 0.44f);
        private static readonly Color DoubleYellowEmission = new Color(1.00f, 0.82f, 0.32f) * 1.50f;
        private static readonly Color DoubleYellowAura = new Color(1.00f, 0.80f, 0.32f, 0.32f);

        private void Awake()
        {
            _baseScale = transform.localScale;
            _hasBaseScale = true;
            Transform core = transform.Find("NoteCoreBar");
            _renderer = core != null ? core.GetComponent<Renderer>() : GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            Transform aura = transform.Find("NoteAuraShell");
            _auraRenderer = aura != null ? aura.GetComponent<Renderer>() : null;
            if (_auraRenderer != null)
            {
                _auraMpb = new MaterialPropertyBlock();
            }
        }

        public void Initialize(
            NoteData data,
            Transform laneParent,
            float hitButtonLocalZ,
            float noteHeightOffset,
            float noteSpeed,
            double currentSongPosition,
            bool isSimultaneous = false)
        {
            if (!_hasBaseScale)
            {
                _baseScale = transform.localScale;
                _hasBaseScale = true;
            }

            Data = data;
            IsSimultaneous = isSimultaneous;
            _hitButtonLocalZ = hitButtonLocalZ;
            _noteHeightOffset = noteHeightOffset;
            _noteSpeed = noteSpeed;
            IsActiveInLane = true;

            _curvedTrack = laneParent != null ? laneParent.GetComponent<CurvedLaneTrack>() : null;
            _trackSpawnDist = _curvedTrack != null ? _curvedTrack.TrackLength : 16f;

            transform.SetParent(laneParent, false);
            transform.localRotation = Quaternion.identity;

            ApplyVisualStyle(data.laneIndex, isSimultaneous);
            SyncPosition(currentSongPosition);
            gameObject.SetActive(true);
        }

        private void ApplyVisualStyle(int laneIndex, bool isSimultaneous)
        {
            if (_renderer != null && _mpb != null)
            {
                Color baseCol = isSimultaneous ? DoubleYellowBase : SingleBlueBase;
                Color emiCol = isSimultaneous ? DoubleYellowEmission : SingleBlueEmission;

                _renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, baseCol);
                _mpb.SetColor(EmissionColorId, emiCol);
                _renderer.SetPropertyBlock(_mpb);
            }

            if (_auraRenderer != null && _auraMpb != null)
            {
                Color auraCol = isSimultaneous ? DoubleYellowAura : SingleBlueAura;
                _auraRenderer.GetPropertyBlock(_auraMpb);
                _auraMpb.SetColor(BaseColorId, auraCol);
                _auraRenderer.SetPropertyBlock(_auraMpb);
            }
        }

        public void SyncPosition(double songPosition)
        {
            if (!IsActiveInLane) return;

            double timeRemaining = Data.targetTime - songPosition;
            float dist = (float)(timeRemaining * _noteSpeed);
            SignedDistanceToHitPad = dist;

            // 지평선 끝에서 2.2m 구간 동안 0.08 -> 1.0으로 부드럽게 Scale-In 등장
            float fadeSpan = 2.2f;
            float appearFactor = Mathf.Clamp01((_trackSpawnDist - dist) / fadeSpan);
            float scaleMul = Mathf.Lerp(0.08f, 1.0f, appearFactor * appearFactor);
            transform.localScale = _baseScale * scaleMul;

            if (_curvedTrack != null)
            {
                _curvedTrack.EvaluateAtDistance(dist, _noteHeightOffset, out Vector3 worldPos, out Quaternion worldRot);
                transform.SetPositionAndRotation(worldPos, worldRot);
            }
            else
            {
                float localZ = _hitButtonLocalZ + dist;
                transform.localPosition = new Vector3(0f, _noteHeightOffset, localZ);
            }
        }

        public void Deactivate()
        {
            IsActiveInLane = false;
            IsSimultaneous = false;
            _curvedTrack = null;
            if (_hasBaseScale) transform.localScale = _baseScale;
            gameObject.SetActive(false);
        }
    }
}

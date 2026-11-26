using UnityEngine;

/// <summary>
/// 작동하는 기믹(생성기, 발사기, 장치 등)의 부모 클래스.
/// 시작/정지 조건(트리거, 정지 트리거)을 여기서 한 번만 구현하고,
/// 자식 클래스는 OnActivated / OnDeactivated 만 구현하면 된다.
/// (맞으면 아픈 쪽은 HazardHitBox, 작동시키는 쪽은 GimmickController 로 역할을 분리)
/// </summary>
public abstract class GimmickController : MonoBehaviour
{
    [Header("작동 조건")]
    [Tooltip("체크: TriggerZone 에 플레이어가 닿아야 작동\n해제: 시작하자마자 작동")]
    [SerializeField] protected bool requireTrigger = true;

    [Tooltip("requireTrigger 가 체크일 때 연결할 시작용 트리거")]
    [SerializeField] protected TriggerZone triggerZone;

    [Tooltip("체크: 플레이어가 시작용 트리거 구역을 벗어나면 작동 중지")]
    [SerializeField] protected bool stopWhenPlayerLeaves = false;

    [Header("정지 조건 (선택)")]
    [Tooltip("체크: 정지 트리거(발판/버튼 등)에 플레이어가 닿으면 작동을 멈춤\n해제: 사용하지 않음")]
    [SerializeField] protected bool useStopTrigger = false;

    [Tooltip("useStopTrigger 가 체크일 때 연결할 정지용 트리거")]
    [SerializeField] protected TriggerZone stopTriggerZone;

    public bool IsActive { get; private set; }

    protected virtual void OnEnable()
    {
        // 정지 트리거는 시작 조건(requireTrigger)과 상관없이 독립적으로 동작
        if (useStopTrigger)
        {
            if (stopTriggerZone == null)
                Debug.LogWarning($"[{name}] useStopTrigger 가 켜져 있는데 정지용 TriggerZone 이 연결되지 않았습니다.", this);
            else
                stopTriggerZone.PlayerEntered += HandleStopTriggerEntered;
        }

        if (requireTrigger)
        {
            if (triggerZone == null)
            {
                Debug.LogWarning($"[{name}] requireTrigger 가 켜져 있는데 TriggerZone 이 연결되지 않았습니다.", this);
                return;
            }
            triggerZone.PlayerEntered += HandlePlayerEntered;
            triggerZone.PlayerExited += HandlePlayerExited;
        }
        else
        {
            Activate();
        }
    }

    protected virtual void OnDisable()
    {
        if (triggerZone != null)
        {
            triggerZone.PlayerEntered -= HandlePlayerEntered;
            triggerZone.PlayerExited -= HandlePlayerExited;
        }
        if (stopTriggerZone != null)
        {
            stopTriggerZone.PlayerEntered -= HandleStopTriggerEntered;
        }
        Deactivate();
    }

    private void HandleStopTriggerEntered() => Deactivate();

    private void HandlePlayerEntered() => Activate();

    private void HandlePlayerExited()
    {
        if (stopWhenPlayerLeaves) Deactivate();
    }

    public void Activate()
    {
        if (IsActive) return;
        IsActive = true;
        OnActivated();
    }

    public void Deactivate()
    {
        if (!IsActive) return;
        IsActive = false;
        OnDeactivated();
    }

    protected abstract void OnActivated();
    protected abstract void OnDeactivated();
}
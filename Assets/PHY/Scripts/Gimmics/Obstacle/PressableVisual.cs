using System.Collections;
using UnityEngine;

/// <summary>
/// 버튼 연출 전용. TriggerZone 에 플레이어가 들어오면 스프라이트(visual)를 아래로 pressDepth 만큼 내리고,
/// (옵션) 플레이어가 벗어나면 원래 위치로 복귀시킨다.
/// 정지 기능 자체는 GimmickController 의 useStopTrigger 가 같은 TriggerZone 으로 처리한다.
///
/// 주의: triggerZone(감지용)은 visual 의 자식이면 안 된다.
///       스프라이트와 같이 내려가면 플레이어와 영역이 겹치지 않게 되어 눌림/복귀가 반복(깜빡임)된다.
///       Button ─┬ Visual   (이 스크립트가 움직임)
///               └ PressZone (TriggerZone + Collider2D, 움직이지 않음)
/// </summary>
public class PressableVisual : MonoBehaviour
{
    [Header("연결")]
    [Tooltip("눌림 감지용 TriggerZone (visual 의 자식이 아닌 별도 오브젝트)")]
    [SerializeField] private TriggerZone triggerZone;
    [Tooltip("내려갔다 올라올 스프라이트 오브젝트")]
    [SerializeField] private Transform visual;

    [Header("연출")]
    [Tooltip("눌렸을 때 내려가는 거리 (부모 기준 로컬 Y)")]
    [SerializeField] private float pressDepth = 0.5f;
    [SerializeField, Min(0.01f)] private float moveDuration = 0.08f;
    [Tooltip("체크: 플레이어가 벗어나면 다시 올라옴\n해제: 한 번 눌리면 눌린 채로 유지")]
    [SerializeField] private bool returnWhenReleased = true;

    private Vector3 releasedLocalPos;
    private Coroutine moveRoutine;

    private void Awake()
    {
        if (visual != null) releasedLocalPos = visual.localPosition;
    }

    private void OnEnable()
    {
        if (triggerZone == null || visual == null)
        {
            Debug.LogWarning($"[{name}] triggerZone 또는 visual 이 연결되지 않았습니다.", this);
            return;
        }
        triggerZone.PlayerEntered += HandleEntered;
        triggerZone.PlayerExited += HandleExited;
    }

    private void OnDisable()
    {
        if (triggerZone == null) return;
        triggerZone.PlayerEntered -= HandleEntered;
        triggerZone.PlayerExited -= HandleExited;
    }

    private void HandleEntered()
    {
        MoveTo(releasedLocalPos + Vector3.down * pressDepth);
    }

    private void HandleExited()
    {
        if (returnWhenReleased) MoveTo(releasedLocalPos);
    }

    private void MoveTo(Vector3 targetLocalPos)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveRoutine(targetLocalPos));
    }

    private IEnumerator MoveRoutine(Vector3 target)
    {
        Vector3 start = visual.localPosition;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            visual.localPosition = Vector3.Lerp(start, target, elapsed / moveDuration);
            yield return null;
        }

        visual.localPosition = target;
        moveRoutine = null;
    }
}
using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 플레이어가 구역에 들어오고/나가는 것을 감지해서 이벤트로 알려주는 공용 트리거.
/// - 구역 크기는 같은 오브젝트의 Collider2D 로 조절 (Is Trigger 필요)
/// - 플레이어 판별은 PlayerController 컴포넌트 유무로 한다.
/// - 이 오브젝트는 Player 와 충돌하는 레이어(Default 등)에 두어야 한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TriggerZone : MonoBehaviour
{
    [Header("설정")]
    [Tooltip("체크: 처음 한 번만 발동. 해제: 들어올 때마다 발동")]
    [SerializeField] private bool oneShot = false;

    [Header("인스펙터 이벤트(선택)")]
    public UnityEvent onPlayerEnter = new UnityEvent();
    public UnityEvent onPlayerExit = new UnityEvent();

    // 코드에서 구독하는 이벤트 (GimmickController 가 사용)
    public event Action PlayerEntered;
    public event Action PlayerExited;

    private int contactCount;      // 플레이어 콜라이더가 여러 개여도 한 번만 발동하기 위한 카운트
    private bool hasFired;         // oneShot 용
    private bool enterWasFired;    // Enter 가 실제로 발동된 상태에서만 Exit 를 발동

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnDisable()
    {
        contactCount = 0;
        enterWasFired = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;

        contactCount++;
        if (contactCount != 1) return;
        if (oneShot && hasFired) return;

        hasFired = true;
        enterWasFired = true;
        PlayerEntered?.Invoke();
        onPlayerEnter.Invoke();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;

        contactCount = Mathf.Max(0, contactCount - 1);
        if (contactCount != 0 || !enterWasFired) return;

        enterWasFired = false;
        PlayerExited?.Invoke();
        onPlayerExit.Invoke();
    }

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;
        Gizmos.color = new Color(0f, 1f, 1f, 0.2f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        Gizmos.color = new Color(0f, 1f, 1f, 0.8f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 모든 장애물/함정이 공용으로 쓰는 히트박스.
/// - 플레이어에게 닿으면 PlayerController.EvaluateAttack(데미지, 공격자 위치)를 호출한다.
///   (가드/패링/내상HP/피격 상태 전환은 EvaluateAttack 안에서 플레이어 쪽이 처리함)
/// - 콜라이더 모양/크기는 같은 오브젝트의 Collider2D 를 인스펙터에서 직접 조절한다.
/// - 플레이어 판별은 태그/레이어가 아니라 PlayerController 컴포넌트 유무로 한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class HazardHitBox : MonoBehaviour
{
    [Header("데미지")]
    [SerializeField] private float damage = 10f;

    [Header("가드 설정")]
    [Tooltip("체크: 플레이어가 앞에서 오는 공격을 가드/패링할 수 있음 (좌우 발사체용)\n" +
             "해제: 가드 불가 (위에서 떨어지는 화살 등)")]
    [SerializeField] private bool canBeGuarded = false;

    [Header("이벤트")]
    [Tooltip("플레이어에게 닿았을 때 호출 (Projectile 이 코드로 자동 구독하므로 보통 비워 둠)")]
    public UnityEvent onHitPlayer = new UnityEvent();

    /// <summary>
    /// 이 히트박스가 날아가는 방향. 발사체가 설정해 준다.
    /// canBeGuarded 일 때 "어느 쪽에서 날아왔는지"를 계산하는 데 사용.
    /// </summary>
    public Vector2 TravelDirection { get; set; }

    [Header("애니메이션 이벤트용 (선택)")]
    [Tooltip("체크(기본): 시작할 때부터 히트박스가 켜져 있음 (발사체 등)\n" +
             "해제: 시작할 때 꺼져 있고, 클립의 애니메이션 이벤트가 EnableHitBox() 를 호출하는 구간에만 켜짐")]
    [SerializeField] private bool enabledOnStart = true;

    // 같은 프레임에 여러 발이 동시에 닿아도 데미지/히트스톱은 한 번만 처리하기 위한 기록.
    // (PlayerController.HitStopRoutine 이 중첩 호출되면 timeScale 이 0 으로 고정될 수 있음)
    private static int lastDamageFrame = -1;

    private Collider2D[] colliders;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        colliders = GetComponents<Collider2D>();
        if (!enabledOnStart) SetCollidersEnabled(false);
    }

    /// <summary>애니메이션 이벤트에서 호출: 히트박스(같은 오브젝트의 콜라이더)를 켠다.</summary>
    public void EnableHitBox() => SetCollidersEnabled(true);

    /// <summary>애니메이션 이벤트에서 호출: 히트박스를 끈다.</summary>
    public void DisableHitBox() => SetCollidersEnabled(false);

    private void SetCollidersEnabled(bool on)
    {
        foreach (Collider2D c in colliders) c.enabled = on;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnCollisionEnter2D(Collision2D collision) => TryHit(collision.collider);

    private void TryHit(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        if (lastDamageFrame != Time.frameCount)
        {
            lastDamageFrame = Time.frameCount;
            player.EvaluateAttack(damage, GetAttackerPosition(player));
        }

        onHitPlayer.Invoke();
    }

    /// <summary>
    /// EvaluateAttack 은 "공격자의 x 위치가 플레이어 앞쪽인가"로 가드 가능 여부를 판단한다.
    /// 그 규칙에 맞춰 공격자 위치를 만들어서 넘긴다.
    /// </summary>
    private Vector2 GetAttackerPosition(PlayerController player)
    {
        Vector2 playerPos = player.transform.position;

        // 가드 불가: 플레이어 '뒤쪽'에서 맞은 것으로 처리 → 항상 쌩 피격
        if (!canBeGuarded)
        {
            float facing = player.isFacingRight ? 1f : -1f;
            return playerPos - new Vector2(facing, 0f);
        }

        // 가드 가능 + 좌우로 날아오는 발사체: 날아온 쪽(진행 방향 반대)을 공격자 위치로
        if (Mathf.Abs(TravelDirection.x) > 0.01f)
        {
            return playerPos - new Vector2(Mathf.Sign(TravelDirection.x), 0f);
        }

        // 그 외(움직이지 않는 함정 등): 실제 위치 사용
        return transform.position;
    }
}
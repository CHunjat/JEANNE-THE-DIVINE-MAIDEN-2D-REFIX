using System;
using UnityEngine;

/// <summary>
/// 직선으로 이동하는 발사체 1개 (화살, 바위, 좌우 발사체 등). 아래 조건 중 먼저 오는 것으로 사라진다.
///   1) 바닥(groundMask 레이어)에 닿음
///   2) 플레이어에게 명중 (destroyOnPlayerHit 체크 시)
///   3) 안전장치: maxLifetime 초 경과
/// 데미지/가드는 같은 오브젝트의 HazardHitBox 가 처리한다.
/// 낙하: moveDirection = (0,-1), HazardHitBox.canBeGuarded 해제
/// 좌우: moveDirection = (±1,0), HazardHitBox.canBeGuarded 체크
///
/// 풀링: 생성기가 SetPoolRelease 로 반납 함수를 연결해 주면 Destroy 대신 반납(비활성화)한다.
///       재사용될 때마다 OnEnable 에서 상태를 초기화한다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(HazardHitBox))]
public class Projectile : MonoBehaviour
{
    [Header("이동")]
    [SerializeField] private Vector2 moveDirection = Vector2.down;
    [SerializeField] private float speed = 8f;

    [Header("소멸 조건")]
    [Tooltip("이 레이어에 닿으면 사라짐 (Ground, Stairs 를 선택)")]
    [SerializeField] private LayerMask groundMask;
    [Tooltip("생성 직후 이 시간(초) 동안 닿는 바닥은 '출발지'로 보고 무시.\n" +
             "바닥/천장 안에 숨어 있다가 튀어나오는 발사체가 생성되자마자 사라지는 것을 방지.\n" +
             "(이미 겹쳐 있는 바닥은 빠져나오기 전까지 다시 감지되지 않으므로 두꺼운 천장도 문제없음)")]
    [SerializeField, Min(0f)] private float ignoreGroundTime = 0.1f;
    [Tooltip("체크: 플레이어에게 맞으면 그 자리에서 사라짐\n해제: 관통해서 계속 이동")]
    [SerializeField] private bool destroyOnPlayerHit = true;
    [Tooltip("안전장치: 아무것도 안 닿아도 이 시간(초) 뒤에 사라짐")]
    [SerializeField, Min(0.1f)] private float maxLifetime = 6f;

    private Rigidbody2D rb;
    private HazardHitBox hitBox;
    private bool despawned;
    private float spawnTime;
    private Action<Projectile> releaseToPool;   // null 이면 풀링을 쓰지 않는 것 → Destroy

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hitBox = GetComponent<HazardHitBox>();

        // 인스펙터 실수 방지: 직접 이동시키는 물리 오브젝트이므로 Kinematic 고정
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // 빠를 때 통과 방지

        hitBox.TravelDirection = moveDirection.normalized;
        hitBox.onHitPlayer.AddListener(HandleHitPlayer);
    }

    /// <summary>생성기(풀)가 호출. 이후 소멸 시 Destroy 대신 이 함수로 반납한다.</summary>
    public void SetPoolRelease(Action<Projectile> release)
    {
        releaseToPool = release;
    }

    // 활성화될 때마다 실행 = 새로 생성되든 풀에서 재사용되든 항상 초기 상태로 시작
    private void OnEnable()
    {
        despawned = false;
        spawnTime = Time.time;
        rb.linearVelocity = moveDirection.normalized * speed;
    }

    private void OnDisable()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void Update()
    {
        if (!despawned && Time.time - spawnTime >= maxLifetime) Despawn();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if ((groundMask.value & (1 << other.gameObject.layer)) == 0) return;

        // 생성 직후 겹쳐 있던 바닥(천장 등)은 출발지이므로 무시.
        // 유니티는 겹친 채로 있는 동안 Enter 를 다시 호출하지 않으므로,
        // 그 바닥을 완전히 벗어난 뒤 다시 닿을 때만 소멸 처리된다.
        if (Time.time - spawnTime < ignoreGroundTime) return;

        Despawn();
    }

    private void HandleHitPlayer()
    {
        if (destroyOnPlayerHit) Despawn();
    }

    private void Despawn()
    {
        if (despawned) return;
        despawned = true;

        if (releaseToPool != null) releaseToPool(this);
        else Destroy(gameObject);
    }
}
using System.Collections;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;

/// <summary>
/// 발사체를 N개 한 묶음으로 일정 주기마다 생성하는 기믹 (예: 위에서 떨어지는 화살 3개).
/// 이 오브젝트의 위치가 생성 기준점이다.
/// 시작/정지 조건(트리거, 정지 트리거)은 GimmickController 의 설정을 따른다.
/// </summary>
public class ProjectileSpawner : GimmickController
{
    [Header("발사체")]
    [FormerlySerializedAs("arrowPrefab")]
    [SerializeField] private Projectile projectilePrefab;
    [FormerlySerializedAs("arrowCount")]
    [SerializeField, Min(1)] private int count = 3;
    [Tooltip("발사체 사이 간격(x, y). 위에서 떨어지는 경우는 가로 간격 (예: 1.0, 0)\n" +
             "값 = 발사체 폭 + 원하는 여백. Scene 뷰의 빨간 원 간격으로 확인")]
    [SerializeField] private Vector2 spacing = new Vector2(0.6f, 0f);

    [Header("생성 주기 (초)")]
    [Tooltip("다음 묶음까지 최소/최대 대기 시간. 같게 두면 고정 간격")]
    [SerializeField, Min(0.1f)] private float intervalMin = 1.5f;
    [SerializeField, Min(0.1f)] private float intervalMax = 2.0f;
    [Tooltip("작동 시작 후 첫 묶음이 나오기까지의 지연 (여러 생성기의 박자를 어긋나게 할 때)")]
    [SerializeField, Min(0f)] private float startDelay = 0f;

    [Header("풀링")]
    [Tooltip("체크: 발사체를 매번 생성/파괴하지 않고 재사용 (문제가 생기면 해제해서 확인)")]
    [SerializeField] private bool usePooling = true;
    [Tooltip("풀에 보관해 둘 최대 개수 (초과분은 파괴). 보통 묶음 수 x 2 이상이면 충분")]
    [SerializeField, Min(1)] private int poolMaxSize = 20;

    [Header("정리용 (선택)")]
    [Tooltip("생성된 발사체를 이 오브젝트 아래에 모아둠 (비우면 씬 최상단)")]
    [SerializeField] private Transform projectileRoot;

    private Coroutine spawnRoutine;
    private ObjectPool<Projectile> pool;

    private void OnValidate()
    {
        if (intervalMax < intervalMin) intervalMax = intervalMin;
    }

    private void Awake()
    {
        if (!usePooling) return;

        pool = new ObjectPool<Projectile>(
            createFunc: CreateProjectile,
            actionOnGet: null,                 // 위치를 정한 뒤 직접 켜므로 여기서는 켜지 않음
            actionOnRelease: ReleaseProjectile,
            actionOnDestroy: DestroyProjectile,
            collectionCheck: false,
            defaultCapacity: Mathf.Max(1, count * 2),
            maxSize: poolMaxSize);
    }

    protected override void OnActivated()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError($"[{name}] projectilePrefab 이 비어 있습니다.", this);
            return;
        }
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    protected override void OnDeactivated()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }

    private IEnumerator SpawnLoop()
    {
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);

        while (true)
        {
            SpawnVolley();
            yield return new WaitForSeconds(Random.Range(intervalMin, intervalMax));
        }
    }

    private void SpawnVolley()
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = GetSpawnPosition(i);
            Projectile projectile;

            if (usePooling)
            {
                projectile = pool.Get();   // 비활성 상태로 나옴
                projectile.transform.SetPositionAndRotation(pos, Quaternion.identity);
            }
            else
            {
                projectile = Instantiate(projectilePrefab, pos, Quaternion.identity, projectileRoot);
            }

            projectile.gameObject.SetActive(true);   // 활성화 시 Projectile.OnEnable 이 상태를 초기화
        }
    }

    // ───── 풀 콜백 ─────
    private Projectile CreateProjectile()
    {
        Projectile projectile = Instantiate(projectilePrefab, projectileRoot);
        projectile.SetPoolRelease(pool.Release);
        projectile.gameObject.SetActive(false);
        return projectile;
    }

    private void ReleaseProjectile(Projectile projectile)
    {
        projectile.gameObject.SetActive(false);
    }

    private void DestroyProjectile(Projectile projectile)
    {
        if (projectile != null) Destroy(projectile.gameObject);
    }

    // 기준점을 중심으로 좌우(또는 상하)로 균등 배치
    private Vector3 GetSpawnPosition(int index)
    {
        Vector2 offset = spacing * (index - (count - 1) * 0.5f);
        return transform.position + (Vector3)offset;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        for (int i = 0; i < count; i++)
        {
            Gizmos.DrawWireSphere(GetSpawnPosition(i), 0.15f);
        }
    }
}
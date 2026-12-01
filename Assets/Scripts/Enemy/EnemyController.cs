using UnityEngine;
using UnityEngine.Pool;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Дані")]
    [SerializeField] private EnemyStatsSO stats;

    [Header("Точки")]
    [SerializeField] private Transform groundCheck; // під ступнею
    [SerializeField] private Transform edgeCheck;   // перед носком, НИЖЧЕ ступні
    [SerializeField] private Transform wallCheck;   // перед носком, на рівні тулуба
    [SerializeField] private Transform attackPoint; // звідки йде удар

    [Header("Шари")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask damageableLayers;

    [Header("Звук")]
    [SerializeField] private AudioSource audioSource;

    [Header("Стрільба")]
    [SerializeField] private Projectile projectilePrefab;

    public EnemyStatsSO Stats    => stats;
    public Rigidbody2D  Body     { get; private set; }
    public Animator     Animator { get; private set; }
    public StateMachine Machine  { get; private set; }
    public Transform    Target   { get; private set; }

    public PatrolState PatrolState { get; private set; }
    public ChaseState  ChaseState  { get; private set; }
    public HurtState   HurtState   { get; private set; }
    public DeadState   DeadState   { get; private set; }
    public IState      AttackState { get; private set; }

    public int Facing { get; private set; } = 1;

    private ObjectPool<Projectile> pool;

    // Названі структурні константи, а не магічні числа
    private const float FacingDeadZone = 0.1f;
    private const float ProbeRadius    = 0.1f;

    private void Awake()
    {
        Body     = GetComponent<Rigidbody2D>();
        Animator = GetComponentInChildren<Animator>();
        Machine  = new StateMachine();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            Target = playerObj.transform;

        GetComponent<Health>().Configure(stats.maxHealth);

        GetComponentInChildren<SpriteRenderer>().color = stats.tint;
        ApplyScale();

        PatrolState = new PatrolState(this);
        ChaseState  = new ChaseState(this);
        HurtState   = new HurtState(this);
        DeadState   = new DeadState(this);

        AttackState = stats.ranged
            ? (IState)new RangedAttackState(this)
            : new MeleeAttackState(this);

        if (projectilePrefab != null)
        {
            pool = new ObjectPool<Projectile>(
                createFunc:      () => Instantiate(projectilePrefab),
                actionOnGet:     p => p.gameObject.SetActive(true),
                actionOnRelease: p => p.gameObject.SetActive(false),
                actionOnDestroy: p => Destroy(p.gameObject),
                defaultCapacity: 20);
        }
    }

    private void Start() => Machine.ChangeState(PatrolState);

    private void Update()
    {
        if (Target == null) return;
        Machine.Tick();
    }

    // Відстань міряємо ПО ГОРИЗОНТАЛІ: висоту окремо перевіряє TargetOnSameLevel
    public float DistanceToTarget =>
        Target != null ? Mathf.Abs(Target.position.x - transform.position.x) : float.MaxValue;

    // Рівень порівнюємо по СТУПНЯХ, а не по початках координат
    public bool TargetOnSameLevel =>
        Target != null &&
        Mathf.Abs(Target.position.y - groundCheck.position.y) <= stats.verticalTolerance;

    public void Move(float speed)
    {
        Body.linearVelocity = new Vector2(Facing * speed, Body.linearVelocity.y);
        Animator.SetFloat("Speed", Mathf.Abs(Body.linearVelocity.x));
    }

    public void Stop()
    {
        Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
        Animator.SetFloat("Speed", 0f);
    }

    public void Flip()
    {
        Facing = -Facing;
        ApplyScale();
    }

    // Масштаб і дзеркалення задаються разом: інакше розворот скидав би sizeScale
    private void ApplyScale() =>
        transform.localScale = new Vector3(stats.sizeScale * Facing, stats.sizeScale, 1f);

    public void FaceTarget()
    {
        if (Target == null) return;
        float dx = Target.position.x - transform.position.x;

        if (Mathf.Abs(dx) < FacingDeadZone) return;

        int dir = dx > 0f ? 1 : -1;
        if (dir != Facing) Flip();
    }

    public bool IsGrounded =>
        Physics2D.OverlapCircle(groundCheck.position, ProbeRadius, groundLayer);

    public bool AtEdge() =>
        !Physics2D.OverlapCircle(edgeCheck.position, ProbeRadius, groundLayer);

    public bool AtWall() =>
        Physics2D.OverlapCircle(wallCheck.position, ProbeRadius, groundLayer);

    public void PlayTelegraph()
    {
        if (audioSource != null && stats.telegraphSfx != null)
            audioSource.PlayOneShot(stats.telegraphSfx);
    }

    public void DealDamage()
    {
        Collider2D hit = Physics2D.OverlapCircle(
            attackPoint.position, stats.attackRadius, damageableLayers);

        if (hit != null && hit.TryGetComponent(out IDamageable target))
            target.TakeDamage(stats.damage, transform.position);
    }

    public void Shoot()
    {
        if (pool == null) return;
        Projectile p = pool.Get();

        // Стан скидаємо ЯВНО: перевикористаний снаряд пам'ятає старий
        p.transform.position = attackPoint.position;
        p.OnFinished = Release;
        p.Launch(new Vector2(Facing, 0f), stats.damage);
    }

    private void Release(Projectile p)
    {
        p.OnFinished = null;
        pool.Release(p);
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(attackPoint.position,
                stats != null ? stats.attackRadius : 0.5f);
        }

        Gizmos.color = Color.cyan;
        if (groundCheck != null) Gizmos.DrawWireSphere(groundCheck.position, ProbeRadius);
        if (edgeCheck != null)   Gizmos.DrawWireSphere(edgeCheck.position, ProbeRadius);
        if (wallCheck != null)   Gizmos.DrawWireSphere(wallCheck.position, ProbeRadius);
    }
}

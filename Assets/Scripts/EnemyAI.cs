using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
public sealed class EnemyAI : MonoBehaviour
{
    [SerializeField, Min(0)] private float speed = 1.45f;
    [SerializeField, Min(1)] private int damage = 15;
    [SerializeField, Min(0.01f)] private float attackDelay = 1f;
    [SerializeField, Tooltip("Расстояние от центра врага до коллайдера игрока")]
    private float attackRadius = 1f;
    private Rigidbody2D body;
    private PlayerHealth target;
    private Collider2D targetCollider;
    private float attackTimer;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    public void Initialize(PlayerHealth player)
    {
        target = player;
        targetCollider = player.GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        if (!target || target.IsDead) return;

        // Для единственной цели достаточно проверить ближайшую точку её коллайдера.
        Vector2 point = targetCollider.ClosestPoint(body.position);
        if (Vector2.Distance(body.position, point) > attackRadius)
        {
            Vector2 direction = (Vector2)target.transform.position - body.position;
            body.MovePosition(body.position + direction.normalized * speed * Time.fixedDeltaTime);
            return;
        }

        // Вне досягаемости накопленное время сохраняется, как в Colony13.
        attackTimer += Time.fixedDeltaTime;
        if (attackTimer < attackDelay) return;
        attackTimer = 0f;
        target.TakeDamage(damage);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerHealth))]
public sealed class PlayerCombat : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 10;
    [SerializeField, Min(0.01f)] private float attackRadius = 0.7f;
    [SerializeField, Tooltip("Смещение центра удара в сторону курсора")]
    private float attackDistance = 0.8f;
    [SerializeField, Min(0)] private float attackCooldown = 0.45f;
    [SerializeField] private Transform hitArea;
    private PlayerHealth health;
    private Camera mainCamera;
    private Vector2 lastDirection = Vector2.down;
    private float nextAttackTime;
    private float hideTime;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        mainCamera = Camera.main;
        hitArea.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (health.IsDead || Time.time >= hideTime)
        {
            if (hitArea.gameObject.activeSelf) hitArea.gameObject.SetActive(false);
        }
        var mouse = Mouse.current;
        if (health.IsDead || mouse == null || Time.time < nextAttackTime) return;
        if (!mouse.leftButton.wasPressedThisFrame) return;

        Vector2 cursor = mainCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        Vector2 direction = cursor - (Vector2)transform.position;
        // Курсор на игроке сохраняет предыдущее направление.
        if (direction.sqrMagnitude >= 0.01f) lastDirection = direction.normalized;
        Attack((Vector2)transform.position + lastDirection * attackDistance);
        nextAttackTime = Time.time + attackCooldown;
    }

    private void Attack(Vector2 center)
    {
        // Круг показывает место проверки, сам урон наносится один раз.
        hitArea.position = center;
        hitArea.localScale = Vector3.one * (2 * attackRadius);
        hitArea.gameObject.SetActive(true);
        hideTime = Time.time + 0.14f;

        var damaged = new HashSet<EnemyHealth>();
        foreach (var hit in Physics2D.OverlapCircleAll(center, attackRadius))
        {
            var enemy = hit.GetComponentInParent<EnemyHealth>();
            // Даже несколько коллайдеров одной цели дают одно попадание.
            if (enemy && damaged.Add(enemy)) enemy.TakeDamage(damage);
        }
    }
}

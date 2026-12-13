using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerHealth))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0)] private float speed = 5f;
    private Rigidbody2D body;
    private Vector2 movement;

    private PlayerHealth health;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        var keys = Keyboard.current;
        movement = Vector2.zero;
        if (keys == null) return;
        if (keys.wKey.isPressed) movement.y++;
        if (keys.sKey.isPressed) movement.y--;
        if (keys.aKey.isPressed) movement.x--;
        if (keys.dKey.isPressed) movement.x++;
        // По диагонали скорость остаётся той же.
        movement.Normalize();
    }

    private void FixedUpdate()
    {
        if (health.IsDead) return;
        body.MovePosition(body.position + movement * speed * Time.fixedDeltaTime);
    }
}

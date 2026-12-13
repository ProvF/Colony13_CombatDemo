using UnityEngine;

public sealed class EnemyHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 40;
    public int CurrentHealth { get; private set; }

    private void Awake() => CurrentHealth = maxHealth;

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || CurrentHealth == 0) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        if (CurrentHealth == 0)
        {
            // До конца кадра объект ещё существует. Сразу выключаем его ИИ и коллайдер.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}

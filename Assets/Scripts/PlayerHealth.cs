using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField] private Text healthText;
    [SerializeField] private GameObject defeatPanel;
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth == 0;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        defeatPanel.SetActive(false);
        Refresh();
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        Refresh();
        // Остальные компоненты останавливаются по общему признаку IsDead.
        if (IsDead) defeatPanel.SetActive(true);
    }

    private void Refresh() => healthText.text = $"HP   {CurrentHealth} / {maxHealth}";

    private void Update()
    {
        // Перезагрузка заново создаёт игрока и запускает спавнер.
        if (IsDead && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

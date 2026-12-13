using System.Collections.Generic;
using UnityEngine;

public sealed class EnemySpawner : MonoBehaviour
{
    [SerializeField] private EnemyAI enemyPrefab;
    [SerializeField] private PlayerHealth target;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField, Min(0)] private int count = 4;
    [SerializeField, Tooltip("Радиус проверки свободного места для круга врага")]
    private float clearance = 0.5f;

    private void Start()
    {
        if (!enemyPrefab || !target || spawnPoints == null || !target.GetComponent<Collider2D>())
        {
            Debug.LogError("Проверьте префаб, точки и игрока с Collider2D", this);
            return;
        }

        // Выбираем случайный индекс, каждую точку проверяем не более раза.
        var candidates = new List<Transform>(spawnPoints);
        int spawned = 0;
        Physics2D.SyncTransforms();
        while (spawned < count && candidates.Count > 0)
        {
            int index = Random.Range(0, candidates.Count);
            Transform point = candidates[index];
            candidates.RemoveAt(index);
            if (!point || Physics2D.OverlapCircle(point.position, clearance)) continue;

            var enemy = Instantiate(enemyPrefab, point.position, Quaternion.identity);
            enemy.Initialize(target);
            spawned++;
            Physics2D.SyncTransforms();
        }
        if (spawned < count)
            Debug.LogWarning($"Свободных точек не хватило. Создано {spawned} из {count}", this);
    }
}

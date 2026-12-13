# GUIDE-002 · Ближний бой в Colony13

Соберём арену с камерой, которая следует за игроком. Синий квадрат управляется клавишами WASD. Четыре красных круга появляются в случайных точках, сближаются с игроком и наносят урон. Чтобы ударить, наведите курсор в сторону близкого противника и нажмите левую кнопку мыши. Курсор задаёт направление. Дальность фиксирована. После поражения нажмите R.

![Старт арены в Play Mode](GuideScreenshots/01-Spawn.png)

## 1. Создание проекта

Для запуска готовой версии откройте папку Colony13_CombatDemo через Unity Hub → Add project from disk и перейдите к разделу 8. Для самостоятельного повторения урока используйте отдельную пустую папку, например E:\CombatLesson.

1. В Unity Hub → Installs выберите Unity **6000.3.15f1**. Потребуется редактор для Windows с поддержкой сборки Windows x86_64 на Mono.
2. Projects → New project → 2D (Built-In Render Pipeline). Укажите имя CombatLesson, нажмите Create project, дождитесь импорта.
3. Откройте Window → Package Management → Package Manager. Проверьте 2D Sprite 1.0.0, Input System 1.19.0 и Unity UI 2.0.0. Для недостающего пакета используйте + → Install package by name и соответствующее имя com.unity.2d.sprite, com.unity.inputsystem или com.unity.ugui. Встроенный модуль Physics 2D должен быть включён.
4. Edit → Project Settings → Player → Other Settings → Configuration → Active Input Handling → **Input System Package (New)**. Если Unity предложит перезапуск, согласитесь. В этом примере код читает устройства напрямую, создавать Input Actions не нужно.
5. В Project нажмите правой кнопкой на Assets → Create → Folder. Подготовьте папки Scripts, Prefabs и Scenes. Папки с такими именами можно использовать повторно. File → New Scene → Empty. Сохраните через File → Save As в Assets/Scenes/CombatDemo.unity.
6. В Game выберите 1280 × 720 или 16:9. Новое разрешение добавляется кнопкой + в списке разрешений. Камера и границы арены рассчитаны на 16:9. В узком окне края могут выйти за кадр.

## 2. Создание скриптов

В Assets/Scripts повторите для каждого из семи файлов ниже. Нажмите правую кнопку → Create → Scripting → MonoBehaviour Script. Введите имя класса без расширения. Откройте файл двойным щелчком, замените **весь** шаблон кодом соответствующего блока, сохраните в UTF-8. После сохранения вернитесь в Unity и дождитесь компиляции. Имена файлов и классов должны совпадать, включая регистр. При наличии красных сообщений в Window → General → Console начните с первого. Объекты сцены настраивайте после создания всех файлов.

### 2.1. PlayerHealth.cs

Awake выполняется при загрузке компонента. Свойство CurrentHealth доступно другим скриптам только для чтения. TakeDamage отбрасывает неположительные значения и повторный урон после поражения. Mathf.Max не позволяет HP стать отрицательными. Refresh вызывается при старте и изменении HP. При нуле появляется панель, а Update продолжает принимать R. Перезагрузка требует включённой сцены в списке сборки.

```csharp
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
```

### 2.2. PlayerMovement.cs

В Update считываем направления. Противоположные клавиши компенсируются, нормализация убирает прибавку скорости по диагонали. FixedUpdate выполняется с шагом физики. При шаге 0,02 секунды и скорости 5 игрок перемещается на 0,1 единицы за шаг. MovePosition позволяет учитывать границы. После поражения позиция больше не изменяется скриптом.

```csharp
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
```

### 2.3. EnemyHealth.cs

У каждого экземпляра префаба свой запас HP. Из 40 вычитается 10 за попадание. При достижении нуля SetActive(false) сразу прекращает работу компонентов, Destroy освобождает объект в конце кадра.

```csharp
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
```

### 2.4. PlayerCombat.cs

ScreenToWorldPoint переводит позицию мыши из пикселей в координаты мира ортографической камеры. Разность позиций даёт направление. Если мышь ближе 0,1 единицы к центру игрока, используется последний вектор, изначально вниз. В точке (0, 0) при наведении вправо центр удара равен (0.8, 0). Радиус 0.7 даёт правую границу 1.5. Для врага с радиусом 0.4 имеет значение пересечение окружностей. OverlapCircleAll находит все подходящие коллайдеры. HashSet пропускает каждую цель один раз. Даже промах запускает задержку. Удержание кнопки не создаёт серию ударов.

```csharp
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
```

### 2.5. EnemyAI.cs

Initialize получает цель от спавнера. ClosestPoint возвращает ближайшую к врагу точку квадрата игрока. Вне радиуса враг движется к центру игрока. В радиусе враг прекращает преследование и накапливает время до удара. Например, если до выхода из зоны прошло 0,6 секунды, при возвращении остаётся примерно 0,4 секунды. После удара счётчик обнуляется. Каждый противник ведёт собственный таймер.

```csharp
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
```

### 2.6. EnemySpawner.cs

Start выполняется один раз. Список кандидатов создаётся из ссылок Inspector. Random.Range для целых исключает верхнюю границу, поэтому индекс всегда внутри списка. Каждая проверенная точка удаляется только из рабочей копии. Проверка круга отсекает занятые места, включая совпадающие позиции разных маркеров. SyncTransforms синхронизирует физику с созданными объектами. При нехватке мест цикл заканчивается с предупреждением.

```csharp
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
```

### 2.7. CameraFollow.cs

В Assets/Scripts создайте ещё один MonoBehaviour Script с именем CameraFollow. Замените содержимое файла следующим кодом и сохраните его. Назначение компонента показано ниже, после создания Player.

```csharp
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float zOffset = -10f;
    [SerializeField, Min(0.01f), Tooltip("Время сглаживания в секундах. Чем меньше, тем быстрее камера догоняет игрока.")]
    private float transitionTime = 0.22f;

    // SmoothDamp сохраняет скорость между кадрами.
    private Vector2 velocity;

    private void Awake()
    {
        // Масштаб задаётся стандартным полем Size компонента Camera.
        GetComponent<Camera>().orthographic = true;
    }

    private void LateUpdate()
    {
        if (!target) return;

        // Следуем после перемещения игрока, сохраняя глубину камеры.
        Vector2 position = Vector2.SmoothDamp(transform.position, target.position,
            ref velocity, transitionTime);
        transform.position = new Vector3(position.x, position.y, zOffset);
    }
}
```

Компонент адаптирован из Assets/Scripts/World/CameraFollow.cs проекта Colony13. В исходнике Follow сразу копирует координаты игрока, а SmoothDamp применяется для обзора базы. Здесь сглаживание работает при обычном слежении. Стратегический режим, управление строительством, перемещение карты вручную и зависимость от PixelPerfectCamera исключены.

RequireComponent гарантирует наличие Camera. В Awake включается ортографическая проекция. LateUpdate выполняется после Update и берёт текущую позицию игрока. Если цель ещё не назначена, камера остаётся на месте. Vector2.SmoothDamp постепенно приближает X и Y к цели. Параметр ref позволяет методу обновлять скорость, которая понадобится на следующем кадре. Координата Z всегда задаётся отдельно. Масштаб не перезаписывается скриптом.

## 3. Камера, арена и игрок

Hierarchy показывает объекты сцены, Project — файлы на диске, Inspector — свойства выбранного объекта. Для всех объектов мира оставьте Rotation (0, 0, 0), Scale (1, 1, 1), Layer Default, Z = 0, если ниже не указано другое. Для сброса координат используйте меню компонента Transform → Reset. Цвет вводите в Hexadecimal палитры Color. Для непрозрачных цветов Alpha = 255.

1. В Hierarchy создайте Camera. Назовите Main Camera и установите Tag **MainCamera**. Position (0, 0, −10), Projection Orthographic, Size 6, Clear Flags Solid Color, Background #E4EDF2. Камера смотрит на плоскость XY и плавно следует за игроком.
2. Создайте четыре пустых корневых объекта через Create Empty. На каждом нажмите Add Component → Box Collider 2D. Введите Size именно в коллайдере. Offset (0, 0), Is Trigger выключен, Rigidbody 2D отсутствует. Это невидимые границы поля, которые не дают выйти за экран или под HUD.

| Объект | Position X, Y | Size X, Y |
|---|---|---|
| Left | −11, 0 | 1, 14 |
| Right | 11, 0 | 1, 14 |
| Top | 0, 5.2 | 23, 1 |
| Bottom | 0, −6.3 | 23, 1 |

3. В Hierarchy → 2D Object → Sprites → Square создайте **Player**. Положение (0, 0, 0), цвет Sprite Renderer #1763EF, Sorting Layer Default, Order in Layer 0. Добавьте Box Collider 2D с Size (1, 1), Offset (0, 0), Is Trigger выключен.
4. На Player добавьте Rigidbody 2D. Дальше те же параметры понадобятся противнику. Выбирайте компоненты с суффиксом 2D.

| Rigidbody 2D | Значение |
|---|---|
| Body Type / Simulated | Dynamic / включено |
| Mass / Gravity Scale | 1 / 0 |
| Linear Damping / Angular Damping | 0 / 0.05 |
| Collision Detection / Interpolate | Discrete / None |
| Constraints | Freeze Rotation Z включено, Position X и Y свободны |

Нулевая гравитация нужна для вида сверху. Запрет поворота удерживает квадрат ровно при контактах. Оставьте столкновения Default с Default включёнными в Physics 2D.

5. Добавьте на Player компоненты Player Health, Player Movement и Player Combat. RequireComponent может добавить зависимость автоматически. Достаточно одного экземпляра каждого компонента. Задайте Max Health 100 и Speed 5. Два поля HUD заполним в разделе 6.
6. В корне сцены создайте через 2D Object → Sprites → Circle объект **HitArea**. Укажите Position (0, 0, 0), Sprite Renderer → Color #1763EF с Alpha 90 из 255, Order in Layer −1. Коллайдер и Rigidbody не нужны. Выключите объект флажком слева от его имени. Оставьте его отдельным корневым объектом, чтобы круг оставался в точке удара при перемещении игрока.
7. На Player → Player Combat заполните поля ниже. Поле Hit Area принимает Transform. Перетащите туда выключенный объект из Hierarchy. Размер круга задаёт код при каждом ударе.

| Поле | Значение |
|---|---|
| Damage | 10 |
| Attack Radius | 0.7 |
| Attack Distance | 0.8 |
| Attack Cooldown | 0.45 секунды |
| Hit Area | HitArea |

### Настройка слежения за игроком

1. Выйдите из Play Mode. В Hierarchy выберите **Main Camera**. Оставьте её в корне сцены, вне Player. Задайте Tag MainCamera, Position (0, 0, −10), Rotation (0, 0, 0).
2. В компоненте Camera выберите Projection → Orthographic и **Size = 6**. Это половина видимой высоты мира. При 6 в кадр помещаются 12 единиц по вертикали. Уменьшите Size до 4 для приближения или увеличьте до 8 для более широкого обзора. Перемещение камеры по Z в ортографическом режиме не меняет масштаб.
3. Нажмите Add Component → Camera Follow. Перетащите объект **Player** из Hierarchy в Target. Укажите Z Offset = −10 и Transition Time = 0.22. Меньшее время ускоряет слежение. Это параметр сглаживания, а не фиксированная пауза перед движением.
4. Сохраните сцену Ctrl+S. Когда дойдёте до создания HUD, оставьте Canvas отдельным объектом с Render Mode → **Screen Space - Overlay**. Панель будет привязана к экрану при перемещении и изменении масштаба камеры.
5. После сборки сцены нажмите Play. Пройдите по диагонали W+D, затем отпустите клавиши. Камера плавно догонит игрока, а верхняя панель останется на месте. Измените Size с 6 на 4 в Play Mode. Объекты мира должны стать крупнее, размеры и положение HUD останутся прежними. После выхода проверьте, что Size снова равен 6.

Камера следует за игроком до края арены. При приближении к границе за ней виден фон. Если игрок движется, а кадр остаётся неподвижным, проверьте Target и флажок компонента Camera Follow.

## 4. Префаб противника

1. Создайте корневой Circle, имя Enemy. Position (0, 0, 0), Scale (0.8, 0.8, 1), Sprite Renderer → Color #E54150, Order in Layer 0.
2. Добавьте Circle Collider 2D, Offset (0, 0), Radius 0.5, Is Trigger выключен. Масштаб объекта даёт физический радиус 0.4. Добавьте Rigidbody 2D с параметрами из раздела 3.
3. Добавьте Enemy Health и Enemy AI. Выставьте значения из таблицы. Ссылку на игрока передаст спавнер во время запуска. Ссылки на объекты сцены внутри файла префаба не нужны.

| Компонент | Поле | Значение |
|---|---|---|
| Enemy Health | Max Health | 40 |
| Enemy AI | Speed | 1.45 |
| Enemy AI | Damage | 15 |
| Enemy AI | Attack Delay | 1 секунда |
| Enemy AI | Attack Radius | 1 |

4. Перетащите Enemy из Hierarchy в Assets/Prefabs. Убедитесь, что появился Enemy.prefab, и уберите из сцены временный экземпляр. Пустая арена до Play — ожидаемое состояние. Префаб в Project оставьте.
5. Если хотите изменить параметры всех противников, откройте Enemy.prefab двойным щелчком, измените компонент и сохраните. Стрелка вверху Hierarchy возвращает к сцене.

## 5. Допустимые точки и спавнер

Создайте пустой корневой Spawner в (0, 0, 0). Правой кнопкой на нём → Create Empty, назовите дочерний объект P0. Сделайте ещё семь дочерних объектов с помощью Ctrl+D. У всех только Transform. Положение задаётся относительно Spawner.

| Имя | X | Y |
|---|---:|---:|
| P0 | −8 | 3 |
| P1 | −4 | 3.8 |
| P2 | 4 | 3.8 |
| P3 | 8 | 3 |
| P4 | −8 | −4 |
| P5 | −4 | −4.5 |
| P6 | 4 | −4.5 |
| P7 | 8 | −4 |

Добавьте на Spawner компонент Enemy Spawner. В Enemy Prefab перетащите **Assets/Prefabs/Enemy.prefab**. В Target перетащите Player из Hierarchy. Раскройте Spawn Points, установите размер 8 и заполните Element 0–7 объектами P0–P7 по порядку. Count = 4, Clearance = 0.5. Значение Clearance немного больше физического радиуса врага. Точки задают разрешённые места вручную, поэтому размещайте их внутри границ и на расстоянии от старта игрока. Спавнер проверяет занятость, сам границы карты не вычисляет.

## 6. Здоровье и экран поражения

1. Hierarchy → UI → Canvas, имя **HUD**. Render Mode Screen Space - Overlay. Canvas Scaler → UI Scale Mode Scale With Screen Size, Reference Resolution 1280 × 720, Screen Match Mode Match Width Or Height, Match 0 (Width). Интерфейс выводит текст. Кнопки и обработчики UI не нужны.
2. В HUD создайте UI → Image с именем **Bar**, Source Image пустой, Color #15283F. Rect Transform → Anchors Min (0, 1), Max (1, 1), Pivot (0.5, 1), Left и Right 0, Pos Y 0, Height 72.
3. Внутри Bar создайте три дочерних элемента через UI → Legacy → Text. Используйте именно UnityEngine.UI.Text. В каждом Rect Transform задайте Anchors Min = Max = Pivot = (0, 1), Height 72. Шрифт LegacyRuntime, Font Style Bold, Best Fit выключен. Остальные параметры в таблице.
4. Внутри HUD рядом с Bar создайте ещё один Image **Defeat**. Source Image пустой, Color #15283F. Anchors Min = Max = Pivot = (0.5, 0.5), Pos X и Y 0, Width 560, Height 144. Внутри него добавьте два Legacy Text с теми же якорями текста и высотой, что у строк Bar.

| Родитель / имя | X, Y | Width | Размер, выравнивание | Цвет | Строка |
|---|---|---:|---|---|---|
| Bar / Title | 34, 0 | 370 | 26, Middle Left | #79BAFF | COLONY  /  13 |
| Bar / Health | 370, 0 | 300 | 26, Middle Left | #FFFFFF | HP   100 / 100 |
| Bar / Keys | 735, 0 | 540 | 26, Middle Left | #C3D7EE | WASD   Движение       ЛКМ   Удар |
| Defeat / Result | 0, 0 | 560 | 34, Middle Center | #FF7984 | ПОРАЖЕНИЕ |
| Defeat / Restart | 0, −72 | 560 | 26, Middle Center | #FFFFFF | R   /   Начать заново |

5. Выберите Player → Player Health. В Health Text перетащите HUD/Bar/Health. В Defeat Panel перетащите HUD/Defeat целиком. Выключите Defeat флажком в Inspector, оставив его детей включёнными. При старте Awake дополнительно скрывает панель.
6. Сохраните сцену Ctrl+S. Откройте File → Build Profiles → Scene List. Нажмите Add Open Scenes и оставьте только CombatDemo включённой под индексом 0. Это нужно уже сейчас для перезапуска по R.

## 7. Что происходит за один удар

Сценарий ниже удобно проследить в Play Mode. После паузы можно выбирать экземпляры Enemy(Clone) в Hierarchy. В коде CurrentHealth является свойством. Чтобы увидеть значение, поставьте точку останова в TakeDamage в подключённой среде разработки либо временно добавьте в учебной копии после вычитания строку `Debug.Log(CurrentHealth);`.

1. ЛКМ создаёт новое нажатие. Если время следующего удара ещё не наступило, нажатие пропускается.
2. PlayerCombat строит круг в направлении курсора. Полупрозрачная область видна 0,14 секунды. Проверка попадания выполняется один раз в момент нажатия.
3. Для каждого уникального EnemyHealth в области выполняется TakeDamage(10). Последовательность HP одной цели при четырёх попаданиях — 40 → 30 → 20 → 10 → 0. После четвёртого попадания круг противника исчезает.
4. Одновременно EnemyAI измеряет расстояние до игрока. Достигнув зоны атаки, он ждёт заданное время и вызывает PlayerHealth.TakeDamage(15). Здоровье отображается сразу. Седьмой такой удар оставляет 0 HP. У нескольких врагов время ударов может совпасть.
5. После поражения чтение R продолжает работать. Перезагрузка уничтожает старые объекты сцены, Awake восстанавливает HP, Start снова выбирает точки. После устранения всех врагов арена остаётся пустой до нового запуска.

![Направленный удар вправо](GuideScreenshots/02-Attack.png)

## 8. Проверка в редакторе

Откройте Assets/Scenes/CombatDemo.unity, нажмите Play и щёлкните в Game. После каждого эксперимента верните учебные значения. Изменения объектов сцены в Play Mode обычно пропадают при выходе, изменения самого файла префаба могут сохраниться.

| Действие | Ожидаемый результат |
|---|---|
| Начните игру дважды | По четыре красных круга на разных свободных точках внутри одного запуска. Два запуска могут случайно совпасть. |
| Нажимайте WASD и пары клавиш | Игрок движется, не ускоряется по диагонали и не выходит за границы. Враги следуют к нему. |
| Подведите врага справа и нажмите ЛКМ слева, затем справа через 0,5 с | Первый удар направлен от цели, второй при достаточной близости попадает. |
| Удерживайте ЛКМ, затем сделайте отдельные клики | Удержание не повторяет удар. При кликах чаще одного раза в 0,45 с часть нажатий пропускается. |
| Для удобства поставьте Count 1 до Play и нанесите четыре точных удара | Враг исчезает. Новый автоматически не создаётся. |
| Стойте рядом с одним врагом | Первое изменение после задержки — 100 → 85. Далее HP убывает по 15 до нуля. |
| После поражения нажмите WASD, ЛКМ и затем R | До R движение и удары заблокированы. После R — 100 HP, панель скрыта, количество врагов соответствует Count. |
| В учебной копии поставьте Count 9 и переместите P0 в (0, 0) | Точка игрока пропущена. Будет 7 врагов и предупреждение о нехватке мест. Восстановите P0 и Count 4. |

![HUD после первого удара врага](GuideScreenshots/03-Damage.png)

![Экран поражения](GuideScreenshots/04-Defeat.png)

Кадры получены в Unity Play Mode при автоматической проверке. Для изоляции направленного удара тест временно остановил ИИ и поставил двух противников по разные стороны игрока. Перед проверкой поражения ИИ был включён снова. Камера записывала кадры через RenderTexture 1280 × 720 с временным переключением HUD в Screen Space - Camera. В сохранённой сцене используется Overlay.

### Если что-то не работает

- Красная ошибка NullReferenceException при старте — проверьте Health Text, Defeat Panel и Hit Area. Проверьте Tag камеры MainCamera.
- Персонажи падают — убедитесь, что у обоих Rigidbody 2D Gravity Scale равен 0. Персонажи проходят друг через друга — проверьте Is Trigger и наличие физических компонентов 2D.
- Нет управления — дайте фокус окну Game и проверьте Active Input Handling. Для удара кнопку нужно отпускать.
- Враг не появился — проверьте Enemy Prefab, Target, список Transform и свободное место в радиусе Clearance. Не добавляйте коллайдеры на маркеры.
- R не перезагружает сцену — проверьте нулевое здоровье, путь и галочку CombatDemo в Scene List активного профиля.

## 9. Windows x64

1. Сохраните сцену. В File → Build Profiles выберите Windows. Если требуется, нажмите Switch Platform. Выберите Architecture Intel 64-bit (x86_64), в Player Settings → Other Settings укажите Scripting Backend Mono.
2. Повторно проверьте, что в активном Scene List включена только CombatDemo с индексом 0.
3. В Player Settings задайте Company Name Colony13, Product Name CombatDemo. В Resolution and Presentation установите Fullscreen Mode Windowed, Default Screen Width 1280, Height 720, Resizable Window выключен.
4. Отключите Development Build, нажмите Build и выберите отдельную папку Builds/Windows. Имя программы CombatDemo.exe. Дождитесь сообщения об успешном завершении сборки.
5. Запустите CombatDemo.exe, повторите проверку движения, удара и поражения с перезапуском. Выход через Alt+F4. Для переноса копируйте всю папку Windows вместе с CombatDemo_Data, UnityPlayer.dll и остальными файлами.

## 10. Источники и упрощения

Скрипты адаптированы из Assets/Scripts проекта Colony13. Для этой сцены Unity создала самостоятельные файлы и ссылки. Арт и сериализованные объекты исходной игры не используются.

| Файл в Colony13 | Связь с демонстрацией |
|---|---|
| Player/PlayerMovement.cs | Сохранены нормализация, скорость 5 и MovePosition. Вместо осей старого Input Manager читаются WASD через Keyboard. Нет блокировки для строительства и привязки анимации. |
| Combat/PlayerCombat.cs | Сохранены одиночное нажатие ЛКМ, последнее направление, смещённая окружность, OverlapCircleAll и защита HashSet. Урон 10 взят из GameScene, в исходном классе по умолчанию 25. Вместо Animator круг показывает зону удара. Убраны проверка строительного режима и урон по наростам. |
| Player/PlayerHealth.cs | 100 HP, ограничение снизу, реакция на смерть. Вывод HP, панель и перезагрузка объединены здесь. Нет тестовой клавиши, лечения и зависимости от общего менеджера результата. |
| Combat/EnemyHealth.cs | HP 40 из Crawler.prefab. Сохранены получение урона и уничтожение. Убраны отбрасывание, полоска HP, эффекты, добыча и задержка под анимацию смерти. |
| Enemies/EnemyAI.cs | Сохранены преследование, остановка около цели, прямой урон и накопление времени в зоне атаки. Для единственного игрока достаточно ClosestPoint. Таймер работает в FixedUpdate. Скорость 1.45, урон 15 и пауза 1 с взяты из Crawler. Для геометрических фигур радиус уменьшен с 2.18 до 1, чтобы противник подходил на дистанцию ответного удара. Убраны охрана, выбор построек и дальний бой. |
| Enemies/EnemySpawner.cs | Сохранена цепочка Random.Range → Transform → Instantiate → назначение цели. В оригинале точка допускает повторный выбор. В демо выбор идёт без повторений с проверкой занятости, один раз из Start. Один префаб, четыре экземпляра, восемь маркеров. Нет ночных волн и выбора типа врага. |

Размер карты, число врагов и точек, клавиша R и подсветка — настройки учебного проекта. Здесь нет смены суток, базы, ресурсов, строительства, турелей и случайных событий.

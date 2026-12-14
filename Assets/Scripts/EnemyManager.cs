using UnityEngine;
using System.Collections;

public class EnemyManager : MonoBehaviour
{
<<<<<<< Updated upstream
    public enum EnemyTypeEnum { followPlayer, idleAndSprint, Thrower };
=======
    
    public enum EnemyTypeEnum {followPlayer, idleAndSprint, Thrower, NoBehavior};
>>>>>>> Stashed changes
    [Header("Enemy Type")]
    public EnemyTypeEnum enemyType;

    [Header("Stats (Prefab Defaults)")]
    [Min(1f)] public float maxHealth = 3f;

    public float moveSpeed = 3f;

    [Header("Rotation")]
    public float turnSpeed = 540f;      // degrees per second
    public bool faceMovement = true;    // turn toward where it's walking

    [Header("Gravity")]
    public float gravity = -25f;
    private float verticalVelocity;

    [Header("Attacking the Player")]
    [Min(0f)] public float contactDamage = 1f;
    [Min(0f)] public float attackCooldown = 1f;
    public bool dieOnContact = false;

    [Header("Taking Damage from Gear")]
    [Min(0f)] public float defaultGearDamage = 1f;
    [Min(0f)] public float hitCooldown = 0.4f;

    [Header("Critical Hits")]
    [Tooltip("Damage multiplier when a player weapon lands a critical hit.")]
    [Min(1f)]
    public float criticalDamageMultiplier = 2f;

    [Header("Knockback Behavior")]
    public bool takesKnockback = true;
    public float knockBackDistance = 1.0f;
    public float knockBackTime = 0.25f;
    private Vector3 knockBackDir;
    private bool beingKnockedBack;
    private Coroutine knockbackRoutine;

    [Header("Health bar")]
    public Vector3 barOffset = new Vector3(0f, 2.2f, 0f);
    public Vector2 barSize = new Vector2(1.2f, 0.15f);

    [Header("Floating Damage Numbers")]
    [SerializeField] private bool showDamageNumbers = true;
    [SerializeField] private Vector3 damageNumberOffset = new Vector3(0f, 2.75f, 0f);

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField] private float health;

    private Transform player;
    private PlayerController playerController;
    private HealthBar healthBar;
    private CharacterController controller;
    private float lastHitTime = -999f;
    private float lastAttackTime = -999f;
    private bool isDead = false;
    private bool lockedOnToPlayer = false;

    [Header("Idle&Run Specific Vars")]
    public float detectionDistance;
    public float sprintSpeed;
    private Vector3 idleTarget;
    private float nextIdleTargetTime;
    private bool hasIdleTarget;

    [Header("Thrower Specific Vars")]
    public GameObject projectile;
    public float throwerSpacingFromPlayer;
    private float projectileThrowTimer;

    public float CurrentHealth => health;

    private void Log(string message)
    {
        if (debugLogs)
        {
            Debug.Log("[Enemy] " + name + ": " + message, this);
        }
    }

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        health = maxHealth;

        controller = GetComponent<CharacterController>();
    }

    // ---------- Movement (blocked by walls by the CharacterController) ----------

    private void Move(Vector3 delta)
    {
        if (controller != null && controller.enabled)
            controller.Move(delta);
        else
            transform.position += delta;
    }

    private void MoveToward(Vector3 target, float speed, bool turnToward = true)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f) return;

        if (turnToward && faceMovement)
            FaceDirection(dir);

        Move(Vector3.ClampMagnitude(dir, speed * Time.deltaTime));
    }

    private void FaceDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRot,
            turnSpeed * Time.deltaTime
        );
    }

    // pulls the enemy down to the floor (a CharacterController has no gravity of its own)
    private void ApplyGravity()
    {
        if (controller == null || !controller.enabled) return;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;   // small push keeps it stuck to the floor
        else
            verticalVelocity += gravity * Time.deltaTime;

        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    // The solid capsule is what shoves things around, so make it ignore the player,
    // the player's weapon, and other enemies. The trigger collider is untouched,
    // so sword hits and contact damage still work.
    private void IgnoreSolidCollisions(GameObject playerObject)
    {
        if (controller == null) return;

        // the player and everything attached to him (including the sword)
        if (playerObject != null)
        {
            foreach (Collider c in playerObject.GetComponentsInChildren<Collider>(true))
            {
                if (c != null) Physics.IgnoreCollision(controller, c);
            }
        }

        // every other enemy already in the scene (later spawns do the same for this one)
        foreach (EnemyManager other in FindObjectsByType<EnemyManager>(FindObjectsSortMode.None))
        {
            if (other == this) continue;

            CharacterController otherController = other.GetComponent<CharacterController>();
            if (otherController != null)
                Physics.IgnoreCollision(controller, otherController);
        }
    }

    public void SetWaveStats(
        float waveMaxHealth,
        float waveContactDamage)
    {
        if (isDead)
            return;

        maxHealth = Mathf.Max(1f, waveMaxHealth);

        contactDamage = Mathf.Max(0f, waveContactDamage);

        health = maxHealth;
        UpdateHealthBar();

        Log(
            "Wave stats set: HP " +
            health + "/" + maxHealth +
            ", contact damage " + contactDamage
        );
    }

    private void Start()
    {
        projectileThrowTimer = Random.Range(1f, 3f);
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
            playerController = playerObject.GetComponent<PlayerController>();

            Log("Found player '" + playerObject.name + "'");
        }
        else
        {
            Debug.LogError(
                "[Enemy] " + name +
                ": no object tagged 'Player' found, so it won't move.",
                this
            );
        }

        IgnoreSolidCollisions(playerObject);

        // a CharacterController counts as a Collider, so look for a trigger among all of them
        Collider[] cols = GetComponents<Collider>();
        bool hasTrigger = false;

        foreach (Collider c in cols)
        {
            if (c.isTrigger) hasTrigger = true;
        }

        if (cols.Length == 0)
        {
            Debug.LogError(
                "[Enemy] " + name + ": no Collider. It can't detect hits.",
                this
            );
        }
        else if (!hasTrigger)
        {
            Debug.LogWarning(
                "[Enemy] " + name +
                ": no trigger collider, so OnTrigger events won't fire.",
                this
            );
        }

        healthBar = HealthBar.Create(transform, barOffset, barSize);

        if (healthBar == null)
        {
            Debug.LogError(
                "[Enemy] " + name + ": health bar was not created.",
                this
            );
        }

        UpdateHealthBar();

        Log(
            "Spawned. Health " + health + "/" + maxHealth +
            ", contact damage " + contactDamage
        );
    }

    private void Update()
    {
        if (isDead) return;

        ApplyGravity();

        if (beingKnockedBack)
        {
            // keeps its facing while being pushed back
            Move(knockBackDir * knockBackDistance / knockBackTime * Time.deltaTime);
            return;
        }

        if (enemyType == EnemyTypeEnum.followPlayer)
        {
            FollowPlayerBehavior();
        }
<<<<<<< Updated upstream
        else if (enemyType == EnemyTypeEnum.idleAndSprint)
=======
        else if(enemyType == EnemyTypeEnum.NoBehavior)
        {
            return;
        }
        else if(enemyType == EnemyTypeEnum.idleAndSprint)
>>>>>>> Stashed changes
        {
            IdleAndSprintBehavior();
        }
        else if (enemyType == EnemyTypeEnum.Thrower)
        {
            ThrowerBehavior();
        }
    }

    void FollowPlayerBehavior()
    {
        if (player == null || isDead) return;

        Vector3 target = new Vector3(
            player.position.x,
            transform.position.y,
            player.position.z
        );

        MoveToward(target, moveSpeed);
    }

    void IdleAndSprintBehavior()
    {
        if (player == null) return;

        Vector3 playerTarget = new Vector3(
            player.position.x,
            transform.position.y,
            player.position.z
        );

        if (Vector3.Distance(transform.position, playerTarget) < detectionDistance)
            lockedOnToPlayer = true;

        if (lockedOnToPlayer)
        {
            MoveToward(playerTarget, sprintSpeed);
            return;
        }

        if (!hasIdleTarget || Time.time >= nextIdleTargetTime)
        {
            Vector3 direction = (playerTarget - transform.position).normalized;
            idleTarget = transform.position + direction * Random.Range(2f, 6f);
            nextIdleTargetTime = Time.time + 3f;
            hasIdleTarget = true;
        }

        MoveToward(idleTarget, moveSpeed);
    }

    void ThrowerBehavior()
    {
        if (player == null) return;

        if (projectileThrowTimer <= 0)
        {
            projectileThrowTimer = Random.Range(1f, 3f);
            Instantiate(projectile, transform.position, transform.rotation);
        }

        projectileThrowTimer -= Time.deltaTime;

        float distanceBetweenPlayerThrower =
            (player.position - transform.position).magnitude;

        Vector3 target;
        if (distanceBetweenPlayerThrower < throwerSpacingFromPlayer)
        {
            target = player.position + (transform.position - player.position) * 2;
        }
        else
        {
            target = player.position;
        }

        target.y = transform.position.y;

        // throwers always face the player, even while backing away
        FaceDirection(player.position - transform.position);

        MoveToward(target, moveSpeed, false);
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleContact(other);
    }

    private void OnTriggerStay(Collider other)
    {
        HandleContact(other);
    }

    private void HandleContact(Collider other)
    {
        if (isDead)
            return;

        if (other.CompareTag("Gear"))
        {
            if (Time.time - lastHitTime < hitCooldown)
                return;

            lastHitTime = Time.time;

            GearDamage gear = other.GetComponentInParent<GearDamage>();

            float damage = gear != null ? gear.damage : defaultGearDamage;

            GearLoadout attackerLoadout = ResolvePlayerGearLoadout(gear);

            if (gear == null)
            {
                Log("Gear hit from '" + other.name +
                    "' without GearDamage; using fallback " +
                    defaultGearDamage);
            }

            bool wasCritical = false;

            if (damage > 0f && attackerLoadout != null)
            {
                float critChance = Mathf.Clamp(
                    attackerLoadout.GetEffectValue(GearSpecialEffect.CriticalChance),
                    0f,
                    100f
                );

                if (critChance >= 100f ||
                    (critChance > 0f && Random.value < critChance / 100f))
                {
                    damage *= criticalDamageMultiplier;

                    wasCritical = true;

                    Log("CRITICAL HIT! Damage multiplier " +
                        criticalDamageMultiplier + "x.");
                }
            }

            float actualDamageDealt = ApplyDamage(damage, wasCritical);


            if (takesKnockback && actualDamageDealt > 0f && !isDead && player != null)
            {
                StartKnockback();
            }

            if (actualDamageDealt > 0f && attackerLoadout != null)
            {
                float lifestealPercent = Mathf.Max(
                    0f,
                    attackerLoadout.GetEffectValue(GearSpecialEffect.Lifesteal)
                );

                if (lifestealPercent > 0f)
                {
                    PlayerHealth attackerHealth =
                        attackerLoadout.GetComponentInParent<PlayerHealth>();

                    if (attackerHealth == null)
                    {
                        attackerHealth =
                            attackerLoadout.GetComponentInChildren<PlayerHealth>(true);
                    }

                    if (attackerHealth != null)
                    {
                        float amountToHeal =
                            actualDamageDealt * lifestealPercent / 100f;

                        attackerHealth.Heal(amountToHeal, false);

                        Log("Lifesteal healed player for " + amountToHeal);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "[Enemy] Lifesteal found GearLoadout but no PlayerHealth.",
                            this
                        );
                    }
                }
            }

            return;
        }

        if (other.CompareTag("Player"))
        {
            if (dieOnContact)
            {
                Log("Touched player, dieOnContact enabled");

                Die();
                return;
            }

            if (Time.time - lastAttackTime < attackCooldown)
            {
                return;
            }

            if (playerController != null && playerController.GetInvulnerable())
            {
                return;
            }

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null)
            {
                Debug.LogWarning(
                    "[Enemy] " + name + ": touched '" + other.name +
                    "' but no PlayerHealth was found.",
                    this
                );

                return;
            }

            lastAttackTime = Time.time;

            Log("Player contact, dealing " + contactDamage);

            playerHealth.TakeDamage(contactDamage);
        }
    }

    public void TakeDamage(float amount)
    {
        ApplyDamage(amount);
    }

    private float ApplyDamage(float amount, bool critical = false)
    {
        if (isDead || amount <= 0f)
            return 0f;

        float before = health;

        health = Mathf.Max(0f, health - amount);

        float actualDamage = before - health;

        if (showDamageNumbers && actualDamage > 0f)
        {
            FloatingDamageNumber.ShowDamage(
                transform.position + damageNumberOffset,
                actualDamage,
                critical
            );
        }

        Log(
            "Took " + amount +
            " damage. Health " +
            before + " -> " + health
        );

        UpdateHealthBar();

        if (health <= 0f)
        {
            Die();
        }

        return actualDamage;
    }

    private void UpdateHealthBar()
    {
        if (healthBar != null)
        {
            healthBar.SetFill(health / Mathf.Max(1f, maxHealth));
        }
    }

    private GearLoadout ResolvePlayerGearLoadout(GearDamage gear)
    {
        GearLoadout loadout = gear != null
            ? gear.GetComponentInParent<GearLoadout>()
            : null;

        if (loadout == null && player != null)
        {
            loadout = player.GetComponent<GearLoadout>();

            if (loadout == null)
            {
                loadout = player.GetComponentInChildren<GearLoadout>(true);
            }

            if (loadout == null)
            {
                loadout = player.GetComponentInParent<GearLoadout>();
            }
        }

        return loadout;
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Log("Died");

        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.EnemyDefeated();
        }
        else
        {
            Debug.LogWarning(
                "[Enemy] " + name +
                ": WaveManager.Instance is null, so this kill won't count.",
                this
            );
        }

        Destroy(gameObject);
    }

    // ---------- Knockback ----------

    private void StartKnockback()
    {
        // restart if already being knocked back
        if (knockbackRoutine != null) StopCoroutine(knockbackRoutine);

        knockbackRoutine = StartCoroutine(KnockbackCoroutine());
    }

    private IEnumerator KnockbackCoroutine()
    {
        knockBackDir = transform.position - player.position;
        knockBackDir.y = 0f;
        knockBackDir.Normalize();

        beingKnockedBack = true;
        yield return new WaitForSeconds(knockBackTime);
        beingKnockedBack = false;
        knockbackRoutine = null;
    }
}
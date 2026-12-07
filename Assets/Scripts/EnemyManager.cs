using UnityEngine;
using System.Collections;
public class EnemyManager : MonoBehaviour
{
    
    public enum EnemyTypeEnum {followPlayer, idleAndSprint, Thrower};
    [Header("Enemy Type")]
    public EnemyTypeEnum enemyType;

    [Header("Stats (Prefab Defaults)")]
    [Min(1f)] public float maxHealth = 3f;

    public float moveSpeed = 3f;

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
    public float knockBackTime = 1.0f;
    private Vector3 knockBackDir;
    private bool beingKnockedBack;

    [Header("Health bar")]
    public Vector3 barOffset = new Vector3(0f, 2.2f, 0f);
    public Vector2 barSize = new Vector2(1.2f, 0.15f);

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField] private float health;

    private Transform player;
    private HealthBar healthBar;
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
            Debug.Log(
                "[Enemy] " + name + ": " + message,
                this
            );
        }
    }

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        health = maxHealth;
    }

    public void SetWaveStats(
        float waveMaxHealth,
        float waveContactDamage)
    {
        if (isDead)
            return;

        maxHealth = Mathf.Max(1f, waveMaxHealth);

        contactDamage = Mathf.Max(
            0f,
            waveContactDamage
        );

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
        GameObject playerObject =
            GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;

            Log(
                "Found player '" +
                playerObject.name + "'"
            );
        }
        else
        {
            Debug.LogError(
                "[Enemy] " + name +
                ": no object tagged 'Player' found, " +
                "so it won't move.",
                this
            );
        }

        Collider col = GetComponent<Collider>();

        if (col == null)
        {
            Debug.LogError(
                "[Enemy] " + name +
                ": no Collider. It can't detect hits.",
                this
            );
        }
        else if (!col.isTrigger)
        {
            Debug.LogWarning(
                "[Enemy] " + name +
                ": collider is not a trigger, " +
                "so OnTrigger events won't fire.",
                this
            );
        }

        healthBar = HealthBar.Create(
            transform,
            barOffset,
            barSize
        );

        if (healthBar == null)
        {
            Debug.LogError(
                "[Enemy] " + name +
                ": health bar was not created.",
                this
            );
        }

        UpdateHealthBar();

        Log(
            "Spawned. Health " +
            health + "/" + maxHealth +
            ", contact damage " + contactDamage
        );
    }

    private void Update()
    {
        if(beingKnockedBack)
        {
            transform.Translate(knockBackDir * knockBackDistance / knockBackTime * Time.deltaTime, Space.World);
            return;
        }
        if(enemyType == EnemyTypeEnum.followPlayer)
        {
            FollowPlayerBehavior();
        }
        else if(enemyType == EnemyTypeEnum.idleAndSprint)
        {
            IdleAndSprintBehavior();
        }
        else if(enemyType == EnemyTypeEnum.Thrower)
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

        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            moveSpeed * Time.deltaTime
        );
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
            transform.position = Vector3.MoveTowards(
                transform.position,
                playerTarget,
                sprintSpeed * Time.deltaTime
            );
            return;
        }

        if (!hasIdleTarget || Time.time >= nextIdleTargetTime)
        {
            Vector3 direction = (playerTarget - transform.position).normalized;
            idleTarget = transform.position + direction * Random.Range(2f, 6f);
            nextIdleTargetTime = Time.time + 3f;
            hasIdleTarget = true;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            idleTarget,
            moveSpeed * Time.deltaTime
        );
    }

    void ThrowerBehavior()
    {
        if (player == null) return;
        if(projectileThrowTimer <=0)
        {
            projectileThrowTimer = Random.Range(1f, 3f);
            Instantiate(projectile, transform.position, transform.rotation);
        }

        projectileThrowTimer -= Time.deltaTime;

        float distanceBetweenPlayerThrower = (player.transform.position-transform.position).magnitude;

        Vector3 target;
        if(distanceBetweenPlayerThrower < throwerSpacingFromPlayer)
        {
            target = player.transform.position + (transform.position - player.transform.position) * 2;
        }
        else
        {target = player.transform.position;}

        target.y = transform.position.y;
        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            moveSpeed * Time.deltaTime
        );    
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

            GearDamage gear =
                other.GetComponentInParent<GearDamage>();

            float damage = gear != null
                ? gear.damage
                : defaultGearDamage;

            GearLoadout attackerLoadout =
                ResolvePlayerGearLoadout(gear);

            if (gear == null)
            {
                Log("Gear hit from '" + other.name +
                    "' without GearDamage; using fallback " +
                    defaultGearDamage);
            }

            if (damage > 0f && attackerLoadout != null)
            {
                float critChance = Mathf.Clamp(
                    attackerLoadout.GetEffectValue(
                        GearSpecialEffect.CriticalChance
                    ),
                    0f,
                    100f
                );

                if (critChance >= 100f ||
                    (critChance > 0f &&
                     Random.value < critChance / 100f))
                {
                    damage *= criticalDamageMultiplier;

                    Log("CRITICAL HIT! Damage multiplier " +
                        criticalDamageMultiplier + "x.");
                }
            }

            float actualDamageDealt = ApplyDamage(damage);

            if (actualDamageDealt > 0f &&
                attackerLoadout != null)
            {
                float lifestealPercent = Mathf.Max(
                    0f,
                    attackerLoadout.GetEffectValue(
                        GearSpecialEffect.Lifesteal
                    )
                );

                if (lifestealPercent > 0f)
                {
                    PlayerHealth attackerHealth =
                        attackerLoadout
                            .GetComponentInParent<PlayerHealth>();

                    if (attackerHealth == null)
                    {
                        attackerHealth =
                            attackerLoadout
                                .GetComponentInChildren<PlayerHealth>(true);
                    }

                    if (attackerHealth != null)
                    {
                        float amountToHeal =
                            actualDamageDealt *
                            lifestealPercent / 100f;

                        attackerHealth.Heal(amountToHeal);

                        Log("Lifesteal healed player for " +
                            amountToHeal);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "[Enemy] Lifesteal found GearLoadout " +
                            "but no PlayerHealth.",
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
                Log(
                    "Touched player, dieOnContact enabled"
                );

                Die();
                return;
            }

            if (Time.time - lastAttackTime <
                attackCooldown)
            {
                return;
            }

            if(!player.GetComponent<PlayerController>().GetInvulnerable())
            {
            Log("Player contact, dealing " + contactDamage);
            PlayerHealth playerHealth =
                other.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null)
            {
                Debug.LogWarning(
                    "[Enemy] " + name +
                    ": touched '" +
                    other.name +
                    "' but no PlayerHealth was found.",
                    this
                );

                return;
            }

            lastAttackTime = Time.time;

            Log(
                "Player contact, dealing " +
                contactDamage
            );

            playerHealth.TakeDamage(contactDamage);
            }
        }
    }


    public void TakeDamage(float amount)
    {
        ApplyDamage(amount);
    }

    private float ApplyDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return 0f;

        float before = health;

        health = Mathf.Max(0f, health - amount);

        float actualDamage = before - health;

        Log("Took " + amount +
            " damage. Health " +
            before + " -> " + health);

        UpdateHealthBar();

        if (health <= 0f)
            Die();

        return actualDamage;
    }
    private void UpdateHealthBar()
    {
        if (healthBar != null)
        {
            healthBar.SetFill(
                health / Mathf.Max(1f, maxHealth)
            );
        }
    }

    private GearLoadout ResolvePlayerGearLoadout(
    GearDamage gear)
    {
        GearLoadout loadout = gear != null
            ? gear.GetComponentInParent<GearLoadout>()
            : null;

        if (loadout == null && player != null)
        {
            loadout = player.GetComponent<GearLoadout>();

            if (loadout == null)
            {
                loadout =
                    player.GetComponentInChildren<GearLoadout>(
                        true
                    );
            }

            if (loadout == null)
            {
                loadout =
                    player.GetComponentInParent<GearLoadout>();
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
                ": WaveManager.Instance is null, " +
                "so this kill won't count.",
                this
            );
        }

        Destroy(gameObject);
    }

    private IEnumerator KnockbackCoroutine()
    {
        knockBackDir = transform.position - player.transform.position;
        knockBackDir.y = 0f;
        if(beingKnockedBack)
        {
            while(beingKnockedBack)
            {
                yield return new WaitForSeconds(0.01f);
            }
        }
        beingKnockedBack = true;
        yield return new WaitForSeconds(knockBackTime);
        beingKnockedBack = false;
    }
}
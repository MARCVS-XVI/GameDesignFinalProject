using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour
{
    [Header("Stats")]
    public float maxHealth = 10f;
    public float invulnerableTime = 0.5f;

    [Header("Gear Defense")]
    [Tooltip("Each DEF point reduces incoming damage by this fraction. 0.05 = 5% per point.")]
    [Range(0f, 1f)]
    public float defenseReductionPerPoint = 0.05f;

    [Tooltip("Maximum fraction of incoming damage that defense can prevent.")]
    [Range(0f, 0.95f)]
    public float maxDefenseReduction = 0.8f;

    [Header("Health Bar")]
    public bool showWorldBar = true;
    public Vector3 barOffset =
        new Vector3(0f, 2.2f, 0f);

    public Vector2 barSize =
        new Vector2(1.6f, 0.2f);

    [Header("Effects")]
    public HitEffects effects;

    [Header("Floating Damage Text")]

    [SerializeField]
    private bool showCombatText = true;

    [SerializeField]
    private bool showHealingNumbers = true;

    [SerializeField]
    private Vector3 combatTextOffset =
        new Vector3(0f, 2.75f, 0f);

    [Header("Debug")]
    public bool debugLogs = true;

    public UnityEvent OnDamaged;
    public UnityEvent OnDied;

    private HealthBar worldBar;
    private GearLoadout gearLoadout;

    private float health;
    private float lastHitTime = -999f;
    private bool isDead = false;

    public float CurrentHealth
    {
        get { return health; }
    }

    private void Log(string message)
    {
        if (debugLogs)
        {
            Debug.Log(
                "[PlayerHealth] " + message,
                this
            );
        }
    }

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);

        health = maxHealth;

        gearLoadout = GetComponent<GearLoadout>();

        if (gearLoadout == null)
        {
            gearLoadout =
                GetComponentInParent<GearLoadout>();
        }

        if (gearLoadout == null)
        {
            gearLoadout =
                GetComponentInChildren<GearLoadout>(true);
        }

        if (effects == null)
        {
            effects = GetComponent<HitEffects>();
        }

        if (effects == null)
        {
            effects = GetComponentInChildren<HitEffects>(true);
        }

        Log(
            "Awake. Health initialized to " +
            health + "/" + maxHealth
        );
    }

    private void Start()
    {

        if (showWorldBar)
        {
            worldBar = HealthBar.Create(
                transform,
                barOffset,
                barSize
            );

            if (worldBar == null)
            {
                Debug.LogError(
                    "[PlayerHealth] Failed to create the floating health bar.",
                    this
                );
            }
            else
            {
                Log(
                    "Floating bar created at offset " +
                    barOffset +
                    " with size " + barSize
                );
            }
        }
        else
        {
            Log(
                "Floating bar is disabled " +
                "(showWorldBar is unticked)"
            );
        }

        UpdateUI();
    }

    public void TakeDamage(float amount)
    {
        if (isDead)
        {
            Log(
                "Ignored " + amount +
                " damage: player is already dead"
            );
            return;
        }

        float timeSinceHit = Time.time - lastHitTime;

        if (timeSinceHit < invulnerableTime)
        {
            Log(
                "Ignored " + amount +
                " damage: invulnerable for " +
                (invulnerableTime - timeSinceHit).ToString("F2") +
                "s more"
            );
            return;
        }

        if (amount <= 0f)
            return;

        lastHitTime = Time.time;

        if (gearLoadout != null)
        {
            float nullifyChance = Mathf.Clamp(
                gearLoadout.GetEffectValue(
                    GearSpecialEffect.DamageNullificationChance
                ),
                0f,
                100f
            );

            if (nullifyChance >= 100f ||
                (nullifyChance > 0f &&
                 Random.value < nullifyChance / 100f))
            {
                Log("Nullified incoming hit of " +
                    amount + " damage (chance " +
                    nullifyChance + "%).");

                if (showCombatText)
                {
                    FloatingDamageNumber.ShowBlocked(
                        transform.position + combatTextOffset
                    );
                }
                    return;
            }
        }

        float appliedDamage = amount;

        if (gearLoadout != null)
        {
            float reduction = Mathf.Clamp(
                gearLoadout.Defense *
                defenseReductionPerPoint,
                0f,
                maxDefenseReduction
            );

            appliedDamage =
                amount * (1f - reduction);
        }

        float before = health;

        health = Mathf.Max(
            0f,
            health - appliedDamage
        );

        float actualDamageTaken = before - health;

        if (showCombatText && actualDamageTaken > 0f)
        {
            FloatingDamageNumber.ShowPlayerDamage(
                transform.position + combatTextOffset,
                actualDamageTaken
            );
        }

        Log(
            "Incoming " + amount +
            ", after DEF " + appliedDamage +
            ". Health " + before +
            " -> " + health
        );

        UpdateUI();

        if (effects != null)
        {
            effects.PlayDamage();
        }

        OnDamaged?.Invoke();

        if (health <= 0f)
        {
            Log("Health reached 0");

            Die();
        }
    }

    // showEffect = false is for things that heal constantly, like lifesteal
    public void Heal(float amount, bool showEffect = true)
    {
        if (isDead)
        {
            Log(
                "Ignored heal of " + amount +
                ": player is dead"
            );
            return;
        }

        float before = health;

        health = Mathf.Clamp(
            health + amount,
            0f,
            maxHealth
        );

        float actualHealing = health - before;

        if (showCombatText &&
            showHealingNumbers &&
            actualHealing > 0f)
        {
            FloatingDamageNumber.ShowHealing(
                transform.position + combatTextOffset,
                actualHealing
            );
        }

        Log(
            "Healed " + amount +
            ". Health " + before +
            " -> " + health
        );

        UpdateUI();

        if (showEffect && effects != null && health > before)
        {
            effects.PlayHeal();
        }
    }

    public void SetMaxHealth(
        float newMax,
        bool healToFull = false)
    {
        Log(
            "Max health changed " +
            maxHealth + " -> " + newMax +
            " (healToFull: " + healToFull + ")"
        );

        float before = health;

        maxHealth = Mathf.Max(1f, newMax);

        health = healToFull
            ? maxHealth
            : Mathf.Clamp(
                health,
                0f,
                maxHealth
            );

        Log(
            "Current health is now " + health
        );

        UpdateUI();

        if (effects != null && health > before)
        {
            effects.PlayHeal();
        }
    }

    private void Die()
    {
        isDead = true;

        Log("Player died");

        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.SetTrigger("Die");
        }

        OnDied?.Invoke();

        PlayerController controller =
            GetComponent<PlayerController>();

        if (controller != null)
        {
            controller.enabled = false;

            Log("PlayerController disabled");
        }
        else
        {
            Debug.LogWarning(
                "[PlayerHealth] No PlayerController found to disable on death.",
                this
            );
        }

        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.PlayerDied();

            Log(
                "Notified WaveManager.PlayerDied()"
            );
        }
        else
        {
            Debug.LogWarning(
                "[PlayerHealth] WaveManager.Instance is null, so it was not told the player died.",
                this
            );
        }
    }

    private void UpdateUI()
    {
        if (worldBar != null)
        {
            worldBar.SetFill(
                health / maxHealth
            );
        }

        Log(
            "UI updated (" +
            health + "/" + maxHealth + ")"
        );
    }
}
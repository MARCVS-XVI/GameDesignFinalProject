using System.Collections;
using UnityEngine;

public sealed class BossController : MonoBehaviour
{
    [Header("Movement Vars")]
    public float walkSpeed;
    public float rotationalSpeed;
    private GameObject player;
    public float maxAttackCooldown;
    public float minAttackCooldown;

    [Header("Attack Vars")]
    public float delayBeforeSwing;
    public float delayBeforeBigSpin;
    public float normalSwingSpeed;
    public float spinAttackSpeed;
    public float sprintSpeed;
    public float delayBeforeDash;
    public float dashTime;
    public float dashDistance;
    public float farBuffer;
    [Min(3)] public int maxFireballs = 3;
    public float fireballSpread;
    public float timeBtwFireballs;
    public float farFireballDistance;
    public GameObject bossFireball;
    public GameObject bossSword;

    [Header("Movement Bounds")]
    public float xMin;
    public float xMax;
    public float zMin;
    public float zMax;

    [Header("Range Thresholds")]
    [SerializeField] private float midRangeThreshold;
    [SerializeField] private float farRangeThreshold;

    private bool isCloseRange;
    private bool isMidRange;
    private bool isFarRange;
    private int currentAttack = -1;
    private bool isCurrentlyAttacking;
    private bool isInCooldown;
    private Vector3 walkDirection;
    private float cooldownRemaining;

    private enum Phase { None, Windup, Active }
    private Phase attackPhase;

    private float attackDeadline;
    private float swordSweepDegrees;
    private float spinDegrees;
    private Vector3 dashDirection;
    private float dashTravelled;
    private Quaternion restingSwordRotation;
    private bool warnedInvalidConfiguration;

    private void Awake()
    {
        if (bossSword != null) restingSwordRotation = bossSword.transform.localRotation;
        player =  GameObject.FindWithTag("Player");
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (bossSword != null) bossSword.transform.localRotation = restingSwordRotation;
        isCurrentlyAttacking = false;
        isInCooldown = false;
        currentAttack = -1;
        attackPhase = Phase.None;
    }

    private void Update()
    {
        if (!Configured())
        {
            if (!warnedInvalidConfiguration)
            {
                Debug.LogError("BossController: assign the player, sword, and fireball prefab, and set positive speeds, valid ranges/bounds, and attack timings in the Inspector.", this);
                warnedInvalidConfiguration = true;
            }
            return;
        }

        UpdateRange();

        if (isCurrentlyAttacking)
        {
            // The coroutine selects the phase and waits until the current motion finishes.
            switch (currentAttack)
            {
                case 0: BigSpin(); break;
                case 1: FireballRing(); break;
                case 2: DoubleSwing(); break;
                case 3: RetreatToFarRange(); break;
                case 4: Dash(); break;
                case 5: RetreatPastFarRange(); break;
                case 6:
                case 7: FireballLineAndSwing(); break;
                case 8: SprintToCloseRange(); break;
                case 9: WalkToMidRange(); break;
            }
            return;
        }

        TurnTowardPlayer();
        if (isInCooldown)
        {
            float step = Mathf.Min(Time.deltaTime, cooldownRemaining);
            Move(walkDirection, walkSpeed * step);
            cooldownRemaining -= Time.deltaTime;
            if (cooldownRemaining > 0f) return;
            isInCooldown = false;
        }

        int selectedAttack = isCloseRange ? Random.Range(0, 4)
                           : isMidRange ? Random.Range(4, 6)
                           : isFarRange ? Random.Range(6, 10) : -1;
        if (selectedAttack < 0) return;
        bool attackDelay = selectedAttack != 3 && selectedAttack != 5 && selectedAttack != 8 && selectedAttack != 9;
        StartCoroutine(Attack(selectedAttack, attackDelay));
    }

    private IEnumerator Attack(int attackNumber, bool attackDelay)
    {
        isCurrentlyAttacking = true;
        currentAttack = attackNumber;
        attackPhase = Phase.None;

        switch (attackNumber)
        {
            case 0: yield return BigSpinRoutine(); break;
            case 1: yield return FireballRingRoutine(); break;
            case 2: yield return DoubleSwingRoutine(); break;
            case 3: yield return RetreatRoutine(farRangeThreshold, 2f); break;
            case 4: yield return DashRoutine(); break;
            case 5: yield return RetreatRoutine(farRangeThreshold + farBuffer, 1.25f); break;
            case 6:
            case 7: yield return FireballLineRoutine(); break;
            case 8: yield return SprintToCloseRoutine(); break;
            case 9: yield return WalkToMidRoutine(); break;
        }

        attackPhase = Phase.None;
        bossSword.transform.localRotation = restingSwordRotation;
        currentAttack = -1;
        isCurrentlyAttacking = false;

        if (attackDelay)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.001f) direction = Vector2.right;
            walkDirection = new Vector3(direction.x, 0f, direction.y);
            cooldownRemaining = Random.Range(minAttackCooldown, maxAttackCooldown);
            isInCooldown = cooldownRemaining > 0f;
        }
    }

    private bool Configured()
    {
        return player != null && bossSword != null && bossFireball != null
            && walkSpeed > 0f && rotationalSpeed > 0f && sprintSpeed > 0f
            && normalSwingSpeed > 0f && spinAttackSpeed > 0f
            && midRangeThreshold > 0f && farRangeThreshold > midRangeThreshold
            && xMin <= xMax && zMin <= zMax
            && minAttackCooldown >= 0f && maxAttackCooldown >= minAttackCooldown
            && delayBeforeSwing >= 0f && delayBeforeBigSpin >= 0f
            && delayBeforeDash >= 0f && dashTime > 0f && dashDistance > 0f
            && farBuffer >= 0f && farFireballDistance >= 0f && fireballSpread >= 0f
            && timeBtwFireballs >= 0f && maxFireballs >= 3;
    }

    private void UpdateRange()
    {
        float distance = PlanarDistanceToPlayer();
        isCloseRange = distance < midRangeThreshold;
        isMidRange = distance >= midRangeThreshold && distance < farRangeThreshold;
        isFarRange = distance >= farRangeThreshold;
    }

    private float PlanarDistanceToPlayer()
    {
        Vector3 delta = player.transform.position - transform.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    private Vector3 DirectionToPlayer()
    {
        Vector3 delta = player.transform.position - transform.position;
        delta.y = 0f;
        return delta.sqrMagnitude > 0.000001f ? delta.normalized : Vector3.zero;
    }

    private void TurnTowardPlayer()
    {
        Vector3 direction = DirectionToPlayer();
        if (direction.sqrMagnitude > 0f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), rotationalSpeed * Time.deltaTime);
    }

    private void Move(Vector3 direction, float distance)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0f && distance > 0f)
        {
            transform.Translate(direction.normalized * distance, Space.World);
            ClampToBounds();
        }
    }

    private void ClampToBounds()
    {
        Vector3 position = transform.position;
        position.x = Mathf.Clamp(position.x, xMin, xMax);
        position.z = Mathf.Clamp(position.z, zMin, zMax);
        transform.position = position;
    }

    private IEnumerator RetreatRoutine(float targetDistance, float maxDuration)
    {
        attackPhase = Phase.Active;
        attackDeadline = Time.time + maxDuration;
        yield return new WaitUntil(() => Time.time >= attackDeadline || PlanarDistanceToPlayer() >= targetDistance);
    }

    private void RetreatToFarRange()
    {
        if (attackPhase == Phase.Active) Move(-DirectionToPlayer(), sprintSpeed * Time.deltaTime);
    }

    private void RetreatPastFarRange()
    {
        if (attackPhase == Phase.Active) Move(-DirectionToPlayer(), sprintSpeed * Time.deltaTime);
    }

    private IEnumerator SprintToCloseRoutine()
    {
        attackPhase = Phase.Active;
        yield return new WaitUntil(() => PlanarDistanceToPlayer() < midRangeThreshold);
    }

    private void SprintToCloseRange()
    {
        if (attackPhase == Phase.Active) Move(DirectionToPlayer(), sprintSpeed * Time.deltaTime);
    }

    private IEnumerator WalkToMidRoutine()
    {
        attackPhase = Phase.Active;
        attackDeadline = Time.time + 0.5f;
        yield return new WaitUntil(() => Time.time >= attackDeadline || PlanarDistanceToPlayer() < farRangeThreshold);
    }

    private void WalkToMidRange()
    {
        if (attackPhase == Phase.Active) Move(DirectionToPlayer(), walkSpeed * Time.deltaTime);
    }

    private IEnumerator BigSpinRoutine()
    {
        attackPhase = Phase.Windup;
        bossSword.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        if (delayBeforeBigSpin > 0f) yield return new WaitForSeconds(delayBeforeBigSpin);
        spinDegrees = 0f;
        attackPhase = Phase.Active;
        yield return new WaitUntil(() => spinDegrees >= 360f);
    }

    private void BigSpin()
    {
        if (attackPhase != Phase.Active) return;
        float step = Mathf.Min(spinAttackSpeed * Time.deltaTime, 360f - spinDegrees);
        transform.Rotate(0f, step, 0f, Space.World);
        spinDegrees += step;
    }
    private IEnumerator FireballRingRoutine()
    {
        attackPhase = Phase.Active;
        int count = Random.Range(3, maxFireballs + 1);
        for (int i = 0; i < count; i++)
        {
            float angle = 2f * Mathf.PI * i / count;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Instantiate(bossFireball, transform.position + outward * farFireballDistance,
                bossFireball.transform.rotation);
            if (i + 1 < count && timeBtwFireballs > 0f)
                yield return new WaitForSeconds(timeBtwFireballs);
        }
    }
    private void FireballRing() { }
    private IEnumerator DoubleSwingRoutine()
    {
        attackPhase = Phase.Windup;
        bossSword.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        if (delayBeforeSwing > 0f) yield return new WaitForSeconds(delayBeforeSwing);
        // Fix the player's swing direction once. Do not track them during the arcs.
        Vector3 direction = DirectionToPlayer();
        if (direction.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(direction);
        swordSweepDegrees = 0f;
        attackPhase = Phase.Active;
        yield return new WaitUntil(() => swordSweepDegrees >= 360f);
    }

    private void DoubleSwing()
    {
        if (attackPhase == Phase.Active) AdvanceSwordSweep(360f, true);
    }

    private void AdvanceSwordSweep(float totalDegrees, bool returnToRight)
    {
        swordSweepDegrees = Mathf.Min(totalDegrees,
            swordSweepDegrees + normalSwingSpeed * Time.deltaTime);
        float yaw = returnToRight && swordSweepDegrees > 180f
            ? -90f + (swordSweepDegrees - 180f)
            : 90f - swordSweepDegrees;
        bossSword.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }
    private IEnumerator DashRoutine()
    {
        attackPhase = Phase.Windup;
        if (delayBeforeDash > 0f) yield return new WaitForSeconds(delayBeforeDash);
        dashDirection = DirectionToPlayer();
        if (dashDirection.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(dashDirection);
        bossSword.transform.localRotation = Quaternion.identity;
        dashTravelled = 0f;
        attackDeadline = Time.time + dashTime;
        attackPhase = Phase.Active;
        yield return new WaitUntil(() => Time.time >= attackDeadline);
    }

    private void Dash()
    {
        if (attackPhase == Phase.Windup)
        {
            Vector3 direction = DirectionToPlayer();
            if (direction.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(direction);
            bossSword.transform.localRotation = Quaternion.identity;
        }
        else if (attackPhase == Phase.Active)
        {
            float step = Mathf.Min(dashDistance / dashTime * Time.deltaTime,
                dashDistance - dashTravelled);
            Move(dashDirection, step);
            dashTravelled += step;
        }
    }
    private IEnumerator FireballLineRoutine()
    {
        int count = Random.Range(3, maxFireballs + 1);
        Vector3 center = transform.position;
        Vector3 towardPlayer = DirectionToPlayer();
        if (towardPlayer.sqrMagnitude == 0f) towardPlayer = transform.forward;
        Vector3 across = Vector3.Cross(Vector3.up, towardPlayer);

        // The sword and line use the target direction captured at attack start.
        transform.rotation = Quaternion.LookRotation(towardPlayer);
        bossSword.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        swordSweepDegrees = 0f;
        attackPhase = Phase.Active;

        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * fireballSpread;
            Instantiate(bossFireball, center + across * offset, bossFireball.transform.rotation);
            if (i + 1 < count && timeBtwFireballs > 0f)
                yield return new WaitForSeconds(timeBtwFireballs);
        }

        yield return new WaitUntil(() => swordSweepDegrees >= 180f);
    }

    private void FireballLineAndSwing()
    {
        if (attackPhase == Phase.Active) AdvanceSwordSweep(180f, false);
    }
}

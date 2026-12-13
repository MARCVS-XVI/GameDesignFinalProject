using UnityEngine;
using System.Collections;

public class EnemyProjectile : MonoBehaviour
{
    public float projectileDamage;
    public float projectileSpeed;

    private Transform player;
    private PlayerController playerController;
    private Vector3 projectileDir;

    void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject == null)
        {
            Destroy(gameObject);
            return;
        }

        player = playerObject.transform;
        playerController = playerObject.GetComponent<PlayerController>();

        projectileDir = (player.position - transform.position).normalized;

        StartCoroutine(DestroyOn10Seconds());
    }

    void Update()
    {
        transform.Translate(projectileDir * projectileSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other) { HandleContact(other); }
    void OnTriggerStay(Collider other)  { HandleContact(other); }

    private void HandleContact(Collider other)
    {
        // ignore the thrower and other enemies so it doesn't vanish on spawn
        if (other.GetComponentInParent<EnemyManager>() != null) return;

        // ignore other triggers (area borders, spawn zones, and so on)
        if (other.isTrigger && other.GetComponentInParent<PlayerHealth>() == null) return;

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            // dashing through a shot: pass through it instead of being hit
            if (playerController != null && playerController.GetInvulnerable()) return;

            playerHealth.TakeDamage(projectileDamage);
            Destroy(gameObject);
            return;
        }

        // hit a wall or other solid object
        Destroy(gameObject);
    }

    private IEnumerator DestroyOn10Seconds()
    {
        yield return new WaitForSeconds(10.0f);
        Destroy(gameObject);
    }
}
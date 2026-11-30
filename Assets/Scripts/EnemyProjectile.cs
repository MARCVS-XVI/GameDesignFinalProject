using UnityEngine;
using System.Collections;
public class EnemyProjectile : MonoBehaviour
{

    public float projectileDamage;
    public float projectileSpeed; 
    private Transform player;
    private Vector3 projectileDir;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        projectileDir = player.position - transform.position;
        projectileDir = projectileDir.normalized;
        StartCoroutine(DestroyOn10Seconds());
    }

    // Update is called once per frame
    void Update()
    {
        transform.Translate(projectileDir * projectileSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other) { HandleContact(other); }
    void OnTriggerStay(Collider other)  { HandleContact(other); }

    // handle contact with other objects
    private void HandleContact(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            // deal damage to the player
            if(!player.GetComponent<PlayerController>().GetInvulnerable())
            {
            playerHealth.TakeDamage(projectileDamage);
            Destroy(gameObject);
            }
    }

    private IEnumerator DestroyOn10Seconds()
    {
        yield return new WaitForSeconds(10.0f);
        Destroy(gameObject);
    }
}

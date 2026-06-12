using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Главный ИИ-агент для врага.
/// </summary>
public class ToysBrain : MonoBehaviour
{
    [Header("RL Settings")]
    [SerializeField] private bool isTraining = true;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float moveForce = 500f;
    [SerializeField] private float turnSpeed = 100f;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private GameObject attackVFX;

    [Header("Sensors")]
    [SerializeField] private Transform targetPlayer;
    [SerializeField] private float viewRange = 20f;
    [SerializeField] private LayerMask viewObstacles;

    private PPOAgent agent;
    private float currentHealth;
    private float lastDistanceToPlayer;
    private float lastHealth;
    private float lastAttackTime;
    private bool isDead = false;
    private Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        agent = new PPOAgent();
        currentHealth = maxHealth;
        lastHealth = currentHealth;
        if (targetPlayer == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) targetPlayer = player.transform;
            else Debug.LogError("ToysBrain: Игрок не найден!");
        }
        lastDistanceToPlayer = GetDistanceToPlayer();
    }

    private void Update()
    {
        if (isDead) return;
        if (targetPlayer == null) return;

        float[] state = GetStateVector();
        float logProb;
        int action = agent.GetAction(state, out logProb);
        ApplyAction(action);

        if (isTraining)
        {
            float reward = CalculateReward();
            bool done = currentHealth <= 0;
            agent.StoreTransition(state, action, reward, done, logProb);
            if (done) EndEpisode();
        }
    }

    private float[] GetStateVector()
    {
        List<float> obs = new List<float>();
        float healthNorm = currentHealth / maxHealth;
        obs.Add(healthNorm);
        Vector3 toPlayer = targetPlayer.position - transform.position;
        float distToPlayer = toPlayer.magnitude;
        obs.Add(Mathf.Clamp01(distToPlayer / viewRange));
        obs.Add(Mathf.Clamp(toPlayer.normalized.x, -1f, 1f));
        obs.Add(Mathf.Clamp(toPlayer.normalized.z, -1f, 1f));
        float angleToPlayer = Vector3.SignedAngle(transform.forward, toPlayer.normalized, Vector3.up);
        obs.Add(Mathf.Clamp(angleToPlayer / 180f, -1f, 1f));
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        obs.Add(Mathf.Clamp(forwardSpeed / 10f, -1f, 1f));
        float angularSpeed = rb.angularVelocity.y;
        obs.Add(Mathf.Clamp(angularSpeed / 5f, -1f, 1f));
        bool canSeePlayer = CanSeePlayer();
        obs.Add(canSeePlayer ? 1f : 0f);
        bool canAttack = distToPlayer <= attackRange && Time.time >= lastAttackTime + attackCooldown;
        obs.Add(canAttack ? 1f : 0f);
        while (obs.Count < 11) obs.Add(0f);
        return obs.ToArray();
    }

    private bool CanSeePlayer()
    {
        if (targetPlayer == null) return false;
        Vector3 direction = targetPlayer.position - transform.position;
        float distance = direction.magnitude;
        if (distance > viewRange) return false;
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit, distance, viewObstacles))
            return hit.transform == targetPlayer;
        return true;
    }

    private float GetDistanceToPlayer()
    {
        return targetPlayer != null ? Vector3.Distance(transform.position, targetPlayer.position) : 999f;
    }

    private float CalculateReward()
    {
        float reward = 0f;
        float currentDistance = GetDistanceToPlayer();
        reward += (lastDistanceToPlayer - currentDistance) * 0.1f;
        lastDistanceToPlayer = currentDistance;

        float healthDelta = lastHealth - currentHealth;
        if (healthDelta > 0) reward -= healthDelta * 0.5f;
        lastHealth = currentHealth;

        if (currentHealth <= 0) reward -= 10f;
        return Mathf.Clamp(reward, -5f, 5f);
    }

    private void ApplyAction(int action)
    {
        switch (action)
        {
            case 0: rb.AddForce(transform.forward * moveForce); break;
            case 1: rb.AddForce(-transform.forward * moveForce); break;
            case 2: rb.AddTorque(Vector3.up * -turnSpeed); break;
            case 3: rb.AddTorque(Vector3.up * turnSpeed); break;
            case 4: Attack(); break;
        }
    }

    private void Attack()
    {
        if (Time.time >= lastAttackTime + attackCooldown && GetDistanceToPlayer() <= attackRange)
        {
            lastAttackTime = Time.time;
            if (attackVFX != null) Instantiate(attackVFX, transform.position, Quaternion.identity);
            if (targetPlayer != null)
            {
                var health = targetPlayer.GetComponent<PlayerHealth>();
                if (health != null) health.TakeDamage(attackDamage);
            }
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;
        currentHealth -= amount;
        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        isDead = true;
        Debug.Log($"{gameObject.name} погиб.");
        if (isTraining)
        {
            StartCoroutine(RespawnAfterDelay(3f));
        }
        else
        {
            Destroy(gameObject, 2f);
        }
    }

    private IEnumerator RespawnAfterDelay(float delay)
    {
        gameObject.SetActive(false);
        yield return new WaitForSeconds(delay);
        currentHealth = maxHealth;
        lastHealth = currentHealth;
        isDead = false;
        gameObject.SetActive(true);
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = GetRandomSpawnPoint();
    }

    private Vector3 GetRandomSpawnPoint()
    {
        return new Vector3(Random.Range(-10f, 10f), 0.5f, Random.Range(-10f, 10f));
    }

    private void EndEpisode()
    {
        agent.Learn();
        if (currentHealth <= 0) Die();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, viewRange);
    }
}
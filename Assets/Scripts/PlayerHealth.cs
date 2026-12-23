using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;

    public float Health { get; private set; }
    public bool IsAlive { get { return Health > 0f; } }

    GameManager gm;
    float invuln;

    public void Init(GameManager manager)
    {
        gm = manager;
        ResetHealth(1.5f);
    }

    public void ResetHealth(float invulnerability)
    {
        Health = maxHealth;
        invuln = invulnerability;
    }

    void Update()
    {
        if (invuln > 0f) invuln -= Time.deltaTime;
    }

    public void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
    {
        if (!IsAlive || invuln > 0f) return;
        if (gm != null && gm.GameOver) return;
        Health = Mathf.Max(0f, Health - amount);
        if (Health <= 0f && gm != null) gm.OnPlayerKilled();
    }
}

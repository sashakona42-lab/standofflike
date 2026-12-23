using UnityEngine;

public interface IDamageable
{
    float Health { get; }
    bool IsAlive { get; }
    void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker);
}

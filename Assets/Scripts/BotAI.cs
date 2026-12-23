using System.Collections.Generic;
using UnityEngine;

// Simple bot: closes to preferred range, strafes, shoots the player when it has line of sight.
public class BotAI : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    public float moveSpeed = 3.6f;
    public float preferredRange = 11f;
    public float fireInterval = 0.75f;
    public float damage = 7f;
    public float spreadDegrees = 4.5f;
    public float viewRange = 42f;
    public float gravity = 18f;
    public float respawnDelay = 4f;

    public float Health { get; private set; }
    public bool IsAlive { get { return alive; } }

    GameManager gm;
    Transform player;
    CharacterController cc;
    Renderer[] renderers;
    bool alive = true;
    float verticalVel;
    float fireTimer;
    float respawnTimer;
    float strafeTimer;
    int strafeDir = 1;

    public static BotAI Create(Transform parent, Vector3 position, int index)
    {
        var go = new GameObject("Bot_" + index);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.skinWidth = 0.04f;

        Color bodyColor = (index % 2 == 0) ? new Color(0.78f, 0.32f, 0.18f) : new Color(0.24f, 0.46f, 0.74f);
        CreatePart(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), bodyColor);
        CreatePart(PrimitiveType.Sphere, "Head", go.transform, new Vector3(0f, 1.68f, 0f), new Vector3(0.42f, 0.42f, 0.42f), new Color(0.85f, 0.72f, 0.60f));
        CreatePart(PrimitiveType.Cube, "Gun", go.transform, new Vector3(0.28f, 1.22f, 0.42f), new Vector3(0.10f, 0.12f, 0.72f), new Color(0.14f, 0.14f, 0.16f));

        var bot = go.AddComponent<BotAI>();
        bot.cc = cc;
        bot.renderers = go.GetComponentsInChildren<Renderer>();
        bot.Health = bot.maxHealth;
        return bot;
    }

    static void CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; UnityEngine.Object.Destroy(col); }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = GameBootstrap.Mat(color);
    }

    public void Init(GameManager manager, Transform playerTransform)
    {
        gm = manager;
        player = playerTransform;
        fireTimer = Random.Range(0.3f, 1f);
        strafeDir = Random.value < 0.5f ? -1 : 1;
    }

    public void Respawn(Vector3 position)
    {
        Health = maxHealth;
        alive = true;
        respawnTimer = 0f;
        fireTimer = Random.Range(0.5f, 1.3f);
        strafeTimer = 0f;
        verticalVel = 0f;
        cc.enabled = false;
        transform.position = position;
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        cc.enabled = true;
        SetVisible(true);
    }

    void SetVisible(bool visible)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].enabled = visible;
    }

    public void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
    {
        if (!alive || gm == null || gm.GameOver) return;
        bool headshot = hitPoint.y - transform.position.y > 1.4f;
        Health -= amount * (headshot ? 2f : 1f);
        if (Health <= 0f)
        {
            Health = 0f;
            Die();
        }
    }

    void Die()
    {
        alive = false;
        SetVisible(false);
        cc.enabled = false;
        respawnTimer = respawnDelay + Random.Range(0f, 1.5f);
        if (gm != null) gm.OnBotKilled(this);
    }

    void Update()
    {
        if (gm == null) return;
        float dt = Time.deltaTime;

        if (!alive)
        {
            if (gm.GameOver) return;
            respawnTimer -= dt;
            if (respawnTimer <= 0f) Respawn(gm.PickBotSpawn());
            return;
        }

        if (gm.GameOver) return;

        if (player == null || !gm.PlayerAlive)
        {
            verticalVel = cc.isGrounded ? -2f : verticalVel - gravity * dt;
            cc.Move(Vector3.up * verticalVel * dt);
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;
        Vector3 dir = dist > 0.01f ? toPlayer / dist : transform.forward;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 9f * dt);

        strafeTimer -= dt;
        if (strafeTimer <= 0f)
        {
            strafeTimer = Random.Range(0.8f, 2f);
            strafeDir = Random.value < 0.5f ? -1 : 1;
        }

        Vector3 move = Vector3.zero;
        if (dist > preferredRange) move = dir;
        else if (dist < preferredRange * 0.45f) move = -dir;
        else move = Vector3.Cross(Vector3.up, dir) * strafeDir;

        Vector3 moveDir = move.sqrMagnitude > 0.0001f ? move.normalized : Vector3.zero;
        if (moveDir != Vector3.zero)
        {
            Vector3 rayStart = transform.position + Vector3.up * 0.9f + moveDir * 0.45f;
            if (Physics.Raycast(rayStart, moveDir, out RaycastHit block, 1.1f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (block.collider.transform.root != player.root && block.collider.transform.root != transform.root)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, moveDir) * strafeDir;
                    moveDir = (moveDir * 0.3f + side).normalized;
                }
            }
        }

        verticalVel = cc.isGrounded ? -2f : verticalVel - gravity * dt;
        cc.Move((moveDir * moveSpeed + Vector3.up * verticalVel) * dt);

        fireTimer -= dt;
        if (fireTimer <= 0f && dist <= viewRange)
        {
            Vector3 eye = transform.position + Vector3.up * 1.45f + transform.forward * 0.5f + transform.right * 0.28f;
            Vector3 target = player.position + Vector3.up * 1.1f;
            if (HasLineOfSight(eye, target))
            {
                fireTimer = fireInterval * Random.Range(0.85f, 1.25f);
                Fire(eye, target);
            }
            else
            {
                fireTimer = 0.15f;
            }
        }
    }

    bool HasLineOfSight(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float len = d.magnitude;
        if (len < 0.01f) return true;
        var hits = Physics.RaycastAll(from, d / len, len, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            var root = hits[i].collider.transform.root;
            if (root == transform.root) continue;
            return root == player.root;
        }
        return false;
    }

    void Fire(Vector3 eye, Vector3 target)
    {
        Vector3 aim = (target - eye).normalized;
        Vector3 dir = (aim + Random.insideUnitSphere * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad)).normalized;
        Vector3 end = eye + dir * viewRange;

        var hits = Physics.RaycastAll(eye, dir, viewRange, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i];
            if (h.collider.transform.root == transform.root) continue;
            end = h.point;
            if (h.collider.transform.root == player.root)
            {
                var hp = h.collider.GetComponentInParent<IDamageable>();
                if (hp != null) hp.TakeDamage(damage, h.point, gameObject);
            }
            break;
        }
        ShotFx.Spawn(eye + transform.forward * 0.1f, end);
    }
}

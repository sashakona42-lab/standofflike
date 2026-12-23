using System.Collections.Generic;
using UnityEngine;

// Match rules: kill bots until killsToWin, respawn on death, soft restart without reloading the scene.
public class GameManager : MonoBehaviour
{
    public int killsToWin = 15;
    public int maxBots = 5;
    public float respawnDelay = 3f;
    public float botSpawnMinDistance = 14f;

    public int Score { get; private set; }
    public int Deaths { get; private set; }
    public bool GameOver { get; private set; }
    public bool PlayerWon { get; private set; }
    public bool PlayerAlive { get; private set; } = true;
    public float PlayerRespawnTimer { get; private set; }

    GameObject playerGo;
    PlayerController pc;
    PlayerHealth playerHealth;
    Weapon weapon;
    Transform[] playerSpawns;
    Transform[] botSpawns;
    readonly List<BotAI> bots = new List<BotAI>();

    public void Init(GameObject player, PlayerController controller, PlayerHealth health, Weapon playerWeapon,
                     Transform[] pSpawns, Transform[] bSpawns)
    {
        playerGo = player;
        pc = controller;
        playerHealth = health;
        weapon = playerWeapon;
        playerSpawns = pSpawns;
        botSpawns = bSpawns;

        playerHealth.Init(this);

        var botsRoot = new GameObject("Bots").transform;
        for (int i = 0; i < maxBots; i++)
        {
            Vector3 p = botSpawns[i % botSpawns.Length].position;
            var bot = BotAI.Create(botsRoot, p, i);
            bot.Init(this, playerGo.transform);
            bots.Add(bot);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (GameOver)
        {
            bool restart = Input.GetKeyDown(KeyCode.R) || Input.GetMouseButtonDown(0) ||
                           (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
            if (restart) Restart();
            return;
        }

        // Safety net if the player somehow falls out of the arena.
        if (PlayerAlive && playerGo != null && playerGo.transform.position.y < -10f)
            pc.Teleport(PickPlayerSpawn());

        if (!PlayerAlive)
        {
            PlayerRespawnTimer -= dt;
            if (PlayerRespawnTimer <= 0f) RespawnPlayer();
        }
    }

    Vector3 PickPlayerSpawn()
    {
        Transform best = playerSpawns[0];
        float bestDist = -1f;
        for (int i = 0; i < playerSpawns.Length; i++)
        {
            Vector3 candidate = playerSpawns[i].position;
            float d = float.MaxValue;
            for (int b = 0; b < bots.Count; b++)
            {
                var bot = bots[b];
                if (bot != null && bot.IsAlive) d = Mathf.Min(d, Vector3.Distance(candidate, bot.transform.position));
            }
            if (d >= 20f) return candidate;
            if (d > bestDist) { bestDist = d; best = playerSpawns[i]; }
        }
        return best.position;
    }

    public Vector3 PickBotSpawn()
    {
        Vector3 avoid = playerGo != null ? playerGo.transform.position : Vector3.zero;
        Transform best = botSpawns[0];
        float bestDist = -1f;
        for (int t = 0; t < botSpawns.Length * 2; t++)
        {
            Transform cand = botSpawns[Random.Range(0, botSpawns.Length)];
            float d = Vector3.Distance(cand.position, avoid);
            if (d >= botSpawnMinDistance) return cand.position;
            if (d > bestDist) { bestDist = d; best = cand; }
        }
        return best.position;
    }

    public void OnBotKilled(BotAI bot)
    {
        if (GameOver) return;
        Score++;
        if (Score >= killsToWin)
        {
            GameOver = true;
            PlayerWon = true;
            if (pc != null) pc.SetControl(false);
        }
    }

    public void OnPlayerKilled()
    {
        if (GameOver || !PlayerAlive) return;
        PlayerAlive = false;
        Deaths++;
        PlayerRespawnTimer = respawnDelay;
        if (pc != null) pc.SetControl(false);
    }

    void RespawnPlayer()
    {
        if (GameOver) return;
        PlayerAlive = true;
        PlayerRespawnTimer = 0f;
        pc.Teleport(PickPlayerSpawn());
        playerHealth.ResetHealth(1.5f);
        weapon.Refill();
        pc.SetControl(true);
    }

    public void Restart()
    {
        if (!GameOver) return;
        Score = 0;
        Deaths = 0;
        GameOver = false;
        PlayerWon = false;
        PlayerAlive = true;
        PlayerRespawnTimer = 0f;

        for (int i = 0; i < bots.Count; i++)
            if (bots[i] != null) bots[i].Respawn(PickBotSpawn());

        pc.Teleport(PickPlayerSpawn());
        playerHealth.ResetHealth(1.5f);
        weapon.Refill();
        pc.SetControl(true);
    }
}

using UnityEngine;

// Hitscan rifle: full-auto, magazine + reserve ammo, reload, spread, recoil, tracers.
public class Weapon : MonoBehaviour
{
    public Camera cam;
    public PlayerController controller;
    public TouchControls touch;

    public float damage = 26f;
    public float range = 120f;
    public float fireInterval = 0.11f;
    public float reloadTime = 1.7f;
    public float recoilPitch = 0.9f;
    public float spreadDegrees = 0.45f;
    public int magSize = 30;
    public int reserveMax = 150;

    public int AmmoInMag { get; private set; }
    public int Reserve { get; private set; }
    public bool IsReloading { get { return reloadTimer > 0f; } }
    public float ReloadProgress { get { return reloadTimer > 0f ? 1f - reloadTimer / reloadTime : 0f; } }
    public bool HitMarker { get { return hitMarkerTimer > 0f; } }

    float cooldown;
    float reloadTimer;
    float flashTimer;
    float hitMarkerTimer;
    Light muzzleLight;
    Transform muzzle;
    bool setupDone;

    public void Setup()
    {
        if (setupDone) return;
        setupDone = true;

        // Simple viewmodel built from primitives, parented to the camera.
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "RifleBody";
        var col = body.GetComponent<Collider>();
        if (col != null) { col.enabled = false; Destroy(col); }
        body.transform.SetParent(cam.transform, false);
        body.transform.localPosition = new Vector3(0.26f, -0.22f, 0.55f);
        body.transform.localScale = new Vector3(0.09f, 0.11f, 0.55f);
        body.GetComponent<Renderer>().sharedMaterial = GameBootstrap.Mat(new Color(0.15f, 0.15f, 0.17f));

        var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrel.name = "RifleBarrel";
        var bcol = barrel.GetComponent<Collider>();
        if (bcol != null) { bcol.enabled = false; Destroy(bcol); }
        barrel.transform.SetParent(cam.transform, false);
        barrel.transform.localPosition = new Vector3(0.26f, -0.185f, 0.90f);
        barrel.transform.localScale = new Vector3(0.035f, 0.035f, 0.3f);
        barrel.GetComponent<Renderer>().sharedMaterial = GameBootstrap.Mat(new Color(0.10f, 0.10f, 0.12f));

        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(cam.transform, false);
        muzzle.localPosition = new Vector3(0.26f, -0.185f, 1.06f);

        var lgo = new GameObject("MuzzleFlash");
        lgo.transform.SetParent(muzzle, false);
        muzzleLight = lgo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.range = 7f;
        muzzleLight.intensity = 2.4f;
        muzzleLight.color = new Color(1f, 0.85f, 0.5f);
        muzzleLight.enabled = false;

        Refill();
    }

    public void Refill()
    {
        AmmoInMag = magSize;
        Reserve = reserveMax;
        reloadTimer = 0f;
        cooldown = 0f;
    }

    void Update()
    {
        if (!setupDone) return;
        if (controller == null || !controller.controlEnabled) return;

        float dt = Time.deltaTime;
        if (cooldown > 0f) cooldown -= dt;
        if (hitMarkerTimer > 0f) hitMarkerTimer -= dt;
        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (muzzleLight != null) muzzleLight.enabled = flashTimer > 0f;
        }

        bool reloadPressed = Input.GetKeyDown(KeyCode.R) || (touch != null && touch.ReloadPressed);

        if (reloadTimer > 0f)
        {
            reloadTimer -= dt;
            if (reloadTimer <= 0f) FinishReload();
            return;
        }

        if (reloadPressed && AmmoInMag < magSize && Reserve > 0)
        {
            reloadTimer = reloadTime;
            return;
        }

        bool fire = Input.GetMouseButton(0) || (touch != null && touch.FireHeld);
        if (!fire || cooldown > 0f) return;

        if (AmmoInMag <= 0)
        {
            if (Reserve > 0) reloadTimer = reloadTime;
            return;
        }
        Fire();
    }

    void FinishReload()
    {
        int need = magSize - AmmoInMag;
        int take = Mathf.Min(need, Reserve);
        AmmoInMag += take;
        Reserve -= take;
        reloadTimer = 0f;
    }

    void Fire()
    {
        AmmoInMag--;
        cooldown = fireInterval;
        if (controller != null) controller.AddRecoil(recoilPitch);
        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            flashTimer = 0.05f;
        }

        Vector3 origin = cam.transform.position;
        Vector3 dir = (cam.transform.forward + Random.insideUnitSphere * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad)).normalized;
        Vector3 end = origin + dir * range;

        var hits = Physics.RaycastAll(origin, dir, range, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i];
            if (h.collider.transform.root == transform.root) continue;
            end = h.point;
            var target = h.collider.GetComponentInParent<IDamageable>();
            if (target != null && target.IsAlive)
            {
                target.TakeDamage(damage, h.point, gameObject);
                hitMarkerTimer = 0.12f;
            }
            break;
        }

        Vector3 from = muzzle != null ? muzzle.position : origin + cam.transform.forward * 0.8f;
        ShotFx.Spawn(from, end);
    }
}

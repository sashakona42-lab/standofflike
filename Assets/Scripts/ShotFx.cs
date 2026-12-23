using UnityEngine;
using UnityEngine.Rendering;

// Short-lived tracer line; self-destructs after a few frames.
public class ShotFx : MonoBehaviour
{
    static Material lineMat;
    LineRenderer lr;
    float life;

    public static void Spawn(Vector3 from, Vector3 to)
    {
        var go = new GameObject("Tracer");
        var l = go.AddComponent<LineRenderer>();
        l.positionCount = 2;
        l.SetPosition(0, from);
        l.SetPosition(1, to);
        l.startWidth = 0.035f;
        l.endWidth = 0.008f;
        var sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Standard");
        if (lineMat == null) lineMat = new Material(sh);
        l.material = lineMat;
        l.startColor = new Color(1f, 0.9f, 0.45f, 0.9f);
        l.endColor = new Color(1f, 0.9f, 0.45f, 0.05f);
        l.shadowCastingMode = ShadowCastingMode.Off;
        l.receiveShadows = false;
        var fx = go.AddComponent<ShotFx>();
        fx.lr = l;
        fx.life = 0.07f;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}

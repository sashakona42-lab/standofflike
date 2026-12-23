using UnityEngine;

// Mobile layout: left side = virtual joystick, right side = look drag, buttons for fire/reload/jump.
// All rects are in screen pixels with a bottom-left origin (same as Touch.position).
public class TouchControls : MonoBehaviour
{
    public bool ShowControls;

    public Vector2 Move { get; private set; }
    public Vector2 LookDelta { get; private set; }
    public bool FireHeld { get; private set; }
    public bool ReloadPressed { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool JoyActive { get; private set; }
    public Vector2 JoyKnob { get; private set; }

    int joyId = -1;
    int lookId = -1;
    int fireId = -1;
    Vector2 lastLookPos;

    public float S { get { return Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 720f); } }
    public float JoyRadius { get { return 78f * S; } }
    public Vector2 JoyCenter { get { return new Vector2(30f * S + JoyRadius, 30f * S + JoyRadius); } }

    public Rect FireRect
    {
        get { float d = 120f * S; return new Rect(Screen.width - 40f * S - d, 45f * S, d, d); }
    }

    public Rect ReloadRect
    {
        get { float w = 96f * S, h = 54f * S; return new Rect(Screen.width - 50f * S - w, 185f * S, w, h); }
    }

    public Rect JumpRect
    {
        get { float w = 96f * S, h = 54f * S; return new Rect(Screen.width - 165f * S - w, 185f * S, w, h); }
    }

    void Update()
    {
        if (!ShowControls) return;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            Vector2 p = t.position;

            switch (t.phase)
            {
                case TouchPhase.Began:
                    if (FireRect.Contains(p))
                    {
                        fireId = t.fingerId;
                        FireHeld = true;
                    }
                    else if (ReloadRect.Contains(p))
                    {
                        ReloadPressed = true;
                    }
                    else if (JumpRect.Contains(p))
                    {
                        JumpPressed = true;
                    }
                    else if (joyId == -1 && p.x < Screen.width * 0.45f)
                    {
                        joyId = t.fingerId;
                        JoyActive = true;
                        JoyKnob = Vector2.zero;
                        Move = Vector2.zero;
                    }
                    else if (lookId == -1)
                    {
                        lookId = t.fingerId;
                        lastLookPos = p;
                    }
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (t.fingerId == joyId)
                    {
                        Vector2 v = (p - JoyCenter) / JoyRadius;
                        if (v.magnitude > 1f) v = v.normalized;
                        JoyKnob = v;
                        Move = v;
                    }
                    else if (t.fingerId == lookId)
                    {
                        LookDelta += p - lastLookPos;
                        lastLookPos = p;
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (t.fingerId == fireId)
                    {
                        fireId = -1;
                        FireHeld = false;
                    }
                    else if (t.fingerId == joyId)
                    {
                        joyId = -1;
                        JoyActive = false;
                        JoyKnob = Vector2.zero;
                        Move = Vector2.zero;
                    }
                    else if (t.fingerId == lookId)
                    {
                        lookId = -1;
                    }
                    break;
            }
        }

        // A tracked touch can vanish on focus loss without an Ended phase; release it.
        if (fireId != -1 && !IsTouchAlive(fireId))
        {
            fireId = -1;
            FireHeld = false;
        }
        if (joyId != -1 && !IsTouchAlive(joyId))
        {
            joyId = -1;
            JoyActive = false;
            JoyKnob = Vector2.zero;
            Move = Vector2.zero;
        }
        if (lookId != -1 && !IsTouchAlive(lookId)) lookId = -1;
    }

    static bool IsTouchAlive(int fingerId)
    {
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).fingerId == fingerId) return true;
        return false;
    }

    void LateUpdate()
    {
        LookDelta = Vector2.zero;
        ReloadPressed = false;
        JumpPressed = false;
    }
}

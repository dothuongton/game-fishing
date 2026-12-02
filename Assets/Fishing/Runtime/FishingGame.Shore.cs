using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame
    {
        private const int NoJoystick = -2;
        private static readonly Vector2 JoystickCenter = new Vector2(215, 735);
        private static readonly Rect MainFishingAction = new Rect(1400, 680, 145, 145);
        private static readonly Vector2[] SkillPositions =
        {
            new Vector2(1124, 708), new Vector2(1226, 591), new Vector2(1361, 550)
        };
        private static readonly Color[] SkillColors = { ColorHex(0xFFCE75), ColorHex(0x9BCFD8), ColorHex(0x84DDC8) };
        private Vector2 shorePosition = new Vector2(.95f, 1);
        private Vector2 shoreMotion;
        private Vector2 joystick;
        private int joystickFinger = NoJoystick;
        private bool aimingCast;

        private static Vector2 ToHud(Vector2 point)
        {
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
            return new Vector2((point.x - safe.center.x) / scale + Width / 2,
                (safe.center.y - point.y) / scale + Height / 2);
        }

        private void UpdateShoreMovement()
        {
            shoreMotion = Vector2.zero;
            if (view != View.Fishing || round != null || aimingCast || lakePanel || InModal)
            {
                joystickFinger = NoJoystick;
                joystick = Vector2.zero;
                return;
            }

            joystick = Vector2.zero;
            if (Input.touchCount > 0)
            {
                bool tracking = false;
                foreach (Touch touch in Input.touches)
                {
                    Vector2 offset = ToHud(touch.position) - JoystickCenter;
                    if (joystickFinger == NoJoystick && touch.phase == TouchPhase.Began && offset.magnitude <= 100)
                        joystickFinger = touch.fingerId;
                    if (touch.fingerId != joystickFinger) continue;
                    tracking = touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
                    if (tracking) joystick = Vector2.ClampMagnitude(offset / 79, 1);
                }
                if (!tracking) joystickFinger = NoJoystick;
            }
            else
            {
                Vector2 offset = ToHud(Input.mousePosition) - JoystickCenter;
                if (Input.GetMouseButtonDown(0) && offset.magnitude <= 100) joystickFinger = -1;
                if (joystickFinger == -1 && Input.GetMouseButton(0))
                    joystick = Vector2.ClampMagnitude(offset / 79, 1);
                else joystickFinger = NoJoystick;
            }

            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            float z = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            Vector2 previous = shorePosition;
            Vector2 next = previous + Vector2.ClampMagnitude(new Vector2(-x, z) - joystick, 1) *
                (2.25f * Mathf.Min(Time.unscaledDeltaTime, .08f));
            next.x = Mathf.Clamp(next.x, .66f, 1.95f);
            next.y = Mathf.Clamp(next.y, -4.5f, 10);
            shorePosition = next;
            shoreMotion = next - previous;
        }

        private void DrawShoreJoystick()
        {
            Vector2 knob = JoystickCenter + joystick * 62;
            Circle(JoystickCenter, 184, new Color(.09f, .20f, .24f, .64f));
            Circle(JoystickCenter, 174, new Color(.06f, .14f, .18f, .72f));
            Circle(knob, 88, PanelLight);
            Circle(knob, 72, Panel);
            Text(new Rect(136, 824, 158, 37), "Di chuyển", center);
        }

        private static void Circle(Vector2 position, float size, Color color)
        {
            Ellipse(position.x, position.y, size, size, color);
        }

        private void RoundFace(Rect rect, string caption, Color tint, bool enabled)
        {
            Circle(rect.center, rect.width, enabled ? tint : Border);
            Circle(rect.center, rect.width - 8, Ink);
            Circle(rect.center, rect.width - 20, Color.Lerp(Panel, tint, enabled ? .20f : .04f));
            Text(rect, caption, rect.width >= 125 ? buttonText : center, enabled ? White : Muted);
        }

        private bool RoundAction(Rect rect, string caption, Color tint, bool enabled = true)
        {
            RoundFace(rect, caption, tint, enabled);
            if (InModal || !enabled || !GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            Play(tap);
            return true;
        }

        private void HoldRoundAction(Rect rect, string caption)
        {
            Event evt = Event.current;
            if (!InModal && evt.type == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition))
            {
                holding = true;
                evt.Use();
            }
            RoundFace(rect, caption, holding || keyboardHolding ? Gold : Accent, !InModal);
        }
    }
}

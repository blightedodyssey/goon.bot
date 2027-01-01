using UnityEngine;
using UnityEngine.InputSystem;

namespace Gutrot
{
    /// <summary>What the player wants this frame. A person or the bot can fill it in.</summary>
    public struct Intent
    {
        public Vector2 Move, Look;
        public bool Swallow, Spit, Peek, Restart, Pause;
    }

    public static class Hands
    {
        /// <summary>True when the last thing touched was a gamepad, so hints can name its buttons.</summary>
        public static bool Pad { get; private set; }

        public static Intent Read()
        {
            var i = new Intent();
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            Gamepad g = Gamepad.current;
            if (k != null)
            {
                i.Move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                i.Move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
                i.Swallow = k.spaceKey.isPressed;
                i.Spit = k.eKey.wasPressedThisFrame;
                i.Peek = k.tabKey.isPressed || k.qKey.isPressed;
                i.Restart = k.rKey.wasPressedThisFrame;
                i.Pause = k.escapeKey.wasPressedThisFrame;
            }
            if (m != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked) i.Look = m.delta.ReadValue() * 0.11f;
                i.Swallow |= m.leftButton.isPressed;
                i.Spit |= m.rightButton.wasPressedThisFrame;
            }
            if (g != null)
            {
                i.Move += g.leftStick.ReadValue();
                i.Look += g.rightStick.ReadValue() * (170f * Time.unscaledDeltaTime);
                i.Swallow |= g.rightTrigger.isPressed || g.buttonSouth.isPressed;
                i.Spit |= g.leftTrigger.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame;
                i.Peek |= g.leftShoulder.isPressed;
                i.Restart |= g.selectButton.wasPressedThisFrame;
                i.Pause |= g.startButton.wasPressedThisFrame;
            }
            if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.1f || g.rightStick.ReadValue().sqrMagnitude > 0.1f || g.rightTrigger.isPressed || g.startButton.isPressed)) Pad = true;
            else if (k != null && k.anyKey.isPressed || m != null && (m.leftButton.isPressed || m.delta.ReadValue().sqrMagnitude > 4f)) Pad = false;
            i.Move = Vector2.ClampMagnitude(i.Move, 1f);
            return i;
        }
    }
}

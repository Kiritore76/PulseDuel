using UnityEngine;
using UnityEngine.InputSystem;

namespace PulseDuel
{
    // 直接读取设备，无需生成 Input Actions C# 包装类。
    public static class FpsInput
    {
        public static Vector2 Move
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                return Vector2.ClampMagnitude(new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                    (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)), 1);
            }
        }
        public static Vector2 Look => Mouse.current?.delta.ReadValue() ?? Vector2.zero;
        public static bool Sprint => Keyboard.current?.leftShiftKey.isPressed ?? false;
        public static bool Jump => Keyboard.current?.spaceKey.wasPressedThisFrame ?? false;
        public static bool Reload => Keyboard.current?.rKey.wasPressedThisFrame ?? false;
        public static bool Pause => Keyboard.current?.escapeKey.wasPressedThisFrame ?? false;
        public static bool SwitchWeapon => Mathf.Abs(Mouse.current?.scroll.ReadValue().y ?? 0) > .01f;
        public static bool Fullscreen => Keyboard.current?.f11Key.wasPressedThisFrame ?? false;
        public static bool Fire => Mouse.current?.leftButton.isPressed ?? false;
        public static bool FirePressed => Mouse.current?.leftButton.wasPressedThisFrame ?? false;
        public static bool Aim => Mouse.current?.rightButton.isPressed ?? false;
        public static bool Crouch => Keyboard.current?.leftCtrlKey.isPressed ?? false;
        public static bool Confirm => Keyboard.current?.enterKey.wasPressedThisFrame ?? false;
        public static bool Ability => Keyboard.current?.qKey.wasPressedThisFrame ?? false;
        public static bool AbilityHeld => Keyboard.current?.qKey.isPressed ?? false;
        public static bool AbilityReleased => Keyboard.current?.qKey.wasReleasedThisFrame ?? false;
        public static bool Interact => Keyboard.current?.eKey.wasPressedThisFrame ?? false;
        public static bool CancelAbility => Mouse.current?.rightButton.wasPressedThisFrame ?? false;
        public static int WeaponChoice
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return -1;
                if (k.digit1Key.wasPressedThisFrame) return 0;
                if (k.digit2Key.wasPressedThisFrame) return 1;
                if (k.digit3Key.wasPressedThisFrame) return 2;
                if (k.digit4Key.wasPressedThisFrame) return 3;
                if (k.digit5Key.wasPressedThisFrame) return 4;
                return -1;
            }
        }
    }
}

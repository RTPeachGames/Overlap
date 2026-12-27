using System;
using System.Collections.Generic;
using Overlap.Simulation;
using UnityEngine.InputSystem;

namespace Overlap.Controls
{
    // Physical seats stay fixed. Only the meaning of their four buttons changes.
    public sealed class LocalControls : IDisposable
    {
        private readonly ControlBuffer buffer = new ControlBuffer();
        private readonly InputActionMap wasd = new InputActionMap("WASD");
        private readonly InputActionMap arrows = new InputActionMap("Arrows");
        private Gamepad first, second;
        public bool Swapped { get; private set; }

        public LocalControls()
        {
            Bind(wasd, "w", "up", Buttons.Up, Buttons.ShooterUp);
            Bind(wasd, "s", "down", Buttons.Down, Buttons.ShooterDown);
            Bind(wasd, "a", "left", Buttons.Left, Buttons.FireLeft);
            Bind(wasd, "d", "right", Buttons.Right, Buttons.FireRight);
            Bind(arrows, "upArrow", "up", Buttons.Up, Buttons.ShooterUp);
            Bind(arrows, "downArrow", "down", Buttons.Down, Buttons.ShooterDown);
            Bind(arrows, "leftArrow", "left", Buttons.Left, Buttons.FireLeft);
            Bind(arrows, "rightArrow", "right", Buttons.Right, Buttons.FireRight);
            BindFocus(wasd, "q");
            BindFocus(arrows, "rightShift");
            AssignDevices();
            wasd.Enable();
            arrows.Enable();
            InputSystem.onDeviceChange += DeviceChanged;
        }

        private void Bind(InputActionMap map, string key, string direction, Buttons runner, Buttons shooter)
        {
            var action = map.AddAction(direction, InputActionType.Button, "<Keyboard>/" + key);
            action.AddBinding("<Gamepad>/dpad/" + direction);
            action.AddBinding("<Gamepad>/leftStick/" + direction);
            Buttons RoleButton() => map == (Swapped ? wasd : arrows) ? runner : shooter;
            action.performed += context => buffer.Press(RoleButton(), context.time);
            action.canceled += _ => buffer.Release(RoleButton());
        }

        private void BindFocus(InputActionMap map, string key)
        {
            var action = map.AddAction("Focus", InputActionType.Button, "<Keyboard>/" + key);
            action.AddBinding("<Gamepad>/buttonSouth");
            action.performed += context => buffer.Press(Buttons.Focus, context.time);
        }

        private void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Keyboard || device is Gamepad)) return;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed ||
                change == InputDeviceChange.Disconnected || change == InputDeviceChange.Reconnected)
            {
                Clear();
                AssignDevices();
            }
        }

        private void AssignDevices()
        {
            if (first != null && !first.added) first = null;
            if (second != null && !second.added) second = null;
            foreach (var pad in Gamepad.all)
            {
                if (pad == first || pad == second) continue;
                if (first == null) first = pad;
                else if (second == null) second = pad;
            }

            var keyboards = new List<InputDevice>();
            foreach (var device in InputSystem.devices)
                if (device is Keyboard) keyboards.Add(device);
            SetDevices(wasd, keyboards, first);
            SetDevices(arrows, keyboards, second);
        }

        private static void SetDevices(InputActionMap map, List<InputDevice> keyboards, Gamepad pad)
        {
            var devices = new List<InputDevice>(keyboards);
            if (pad != null) devices.Add(pad);
            map.devices = devices.ToArray();
        }

        public Buttons ReadNext(GridSimulation game, double now) => buffer.ReadNext(game, now);

        // Leave actions enabled. A button already down must be released and pressed again.
        public void Clear() => buffer.Clear();

        public void SetRoles(bool swapped)
        {
            if (Swapped == swapped) return;
            Clear();
            Swapped = swapped;
        }

        public void Dispose()
        {
            InputSystem.onDeviceChange -= DeviceChanged;
            wasd.Disable();
            arrows.Disable();
            wasd.Dispose();
            arrows.Dispose();
        }
    }
}

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace R1KeyboardEmulator.Services
{
    public static class KeyboardEmulator
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public static void TestSendA()
        {
            Debug.WriteLine("OK");

            PressKey(0x41); // A
            PressKey(0x42); // B
            PressKey(0x43); // C
        }

        private static void PressKey(ushort vk)
        {
            INPUT[] inputs = new INPUT[2];

            // KEY DOWN
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = vk;
            inputs[0].u.ki.dwFlags = 0;

            // KEY UP
            inputs[1].type = INPUT_KEYBOARD;
            inputs[1].u.ki.wVk = vk;
            inputs[1].u.ki.dwFlags = KEYEVENTF_KEYUP;

            uint size = (uint)Marshal.SizeOf(typeof(INPUT));

            SendInput(2, inputs, (int)size);
        }
    }
}

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace R1KeyboardEmulator.SDK
{
    public class HF14443API
    {
        private const int SUCCESS = 0;

        // ---- USB --------------------------------------------------
        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int UsbOpen();

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void UsbClose();

        // ---- HF BASIC ---------------------------------------------
        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFResetModule();

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFGetVer(byte[] ver, byte[] len);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFTurnOnRF();

        [DllImport("UHFAPI.dll", EntryPoint = "HF_BeepMs", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFBeepMs(ushort milliseconds);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFBuzzerWork(int milliseconds);

        private static bool _hfBuzzerWorkUnavailable;
        private static bool _hfBeepMsUnavailable;

        // ---- HF TYPE A --------------------------------------------
        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFRequestTypeA(int mode, byte[] cardType);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFAnticollTypeA(byte[] snr, byte[] snrLen);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFSelectTypeA(byte[] sak);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HFActivateTypeA(int mode, byte[] atqa);

        // ---- PUBLIC API --------------------------------------------

        public bool OpenUsb() => UsbOpen() == SUCCESS;

        public void CloseUsb() => UsbClose();

        public bool ResetModule() => HFResetModule() == SUCCESS;

        public bool TurnOn() => HFTurnOnRF() == SUCCESS;

        public bool Beep(int durationMs)
        {
            int milliseconds = Math.Clamp(durationMs, 10, 500);

            if (!_hfBuzzerWorkUnavailable)
            {
                try
                {
                    if (HFBuzzerWork(milliseconds) == SUCCESS)
                        return true;
                }
                catch (EntryPointNotFoundException)
                {
                    _hfBuzzerWorkUnavailable = true;
                }
                catch (SEHException ex)
                {
                    Debug.WriteLine("HFBuzzerWork native error: " + ex.Message);
                    _hfBuzzerWorkUnavailable = true;
                }
            }

            if (_hfBeepMsUnavailable)
                return false;

            try
            {
                return HFBeepMs((ushort)milliseconds) == SUCCESS;
            }
            catch (EntryPointNotFoundException)
            {
                _hfBeepMsUnavailable = true;
            }
            catch (SEHException ex)
            {
                Debug.WriteLine("HF_BeepMs native error: " + ex.Message);
                _hfBeepMsUnavailable = true;
            }

            return false;
        }

        public void TurnOff()
        {
            // Alcuni firmware R1 diventano instabili alternando RF off/on.
            // La chiusura reale avviene con UsbClose().
        }

        public bool ActivateTypeA()
        {
            byte[] atqa = new byte[16];
            return HFActivateTypeA(0x26, atqa) == SUCCESS;
        }

        public bool RequestTypeA(int mode = 0x26)
        {
            byte[] t = new byte[2];
            return HFRequestTypeA(mode, t) == SUCCESS;
        }

        public string? GetUID()
        {
            byte[] sn = new byte[16];
            byte[] len = new byte[1];

            // ---- LEVEL 1 ----
            if (HFAnticollTypeA(sn, len) != SUCCESS || len[0] == 0 || len[0] > sn.Length)
                return null;

            if (!IsValidUidLength(len[0]) && sn[0] != 0x88)
                return null;

            // Copy level 1 bytes
            byte[] lvl1 = new byte[len[0]];
            Array.Copy(sn, lvl1, len[0]);

            // UID corto (4 bytes)
            if (lvl1[0] != 0x88)
                return FormatUid(lvl1);

            // ---- CASCADE 1 ----
            byte[] part1 = new byte[lvl1.Length - 1];
            Array.Copy(lvl1, 1, part1, 0, part1.Length);

            // Select level 1
            byte[] sak = new byte[1];
            HFSelectTypeA(sak);

            // Request again
            byte[] ct = new byte[2];
            HFRequestTypeA(0x52, ct);

            // ---- LEVEL 2 ----
            sn = new byte[16];
            len = new byte[1];

            if (HFAnticollTypeA(sn, len) != SUCCESS || len[0] == 0 || len[0] > sn.Length)
            {
                return FormatUid(part1);
            }

            // Remove possible cascade on level 2
            int start = (sn[0] == 0x88) ? 1 : 0;
            int len2 = len[0] - start;

            if (len2 <= 0 || len2 > sn.Length)
                return FormatUid(part1);

            byte[] part2 = new byte[len2];
            Array.Copy(sn, start, part2, 0, len2);

            // Full UID
            byte[] uid = new byte[part1.Length + part2.Length];
            Array.Copy(part1, uid, part1.Length);
            Array.Copy(part2, 0, uid, part1.Length, part2.Length);

            return FormatUid(uid);
        }

        public byte[]? ActivateTypeAFull(int mode = 0x52)
        {
            byte[] buffer = new byte[64]; // buffer grande per ATQA + UID + type2
            int result = HFActivateTypeA(mode, buffer);

            if (result != 0)
                return null;

            return buffer;
        }


        public string? GetUID_Activate()
        {
            byte[]? data = ActivateTypeAFull(0x52); // request ALL

            if (data == null)
                return null;

            int uidLen = data[2];
            if (!IsValidUidLength(uidLen) || data.Length < uidLen + 3)
                return null;

            byte[] uid = new byte[uidLen];
            Array.Copy(data, 3, uid, 0, uidLen);

            return FormatUid(uid);
        }


        public string? GetBestUID()
        {
            return GetUID_Activate();
        }


        public bool SelectTypeA()
        {
            byte[] sak = new byte[1];
            return HFSelectTypeA(sak) == SUCCESS;
        }

        private static bool IsValidUidLength(int length)
        {
            return length == 4 || length == 7 || length == 10;
        }

        private static string? FormatUid(byte[] uid)
        {
            if (!IsValidUidLength(uid.Length))
                return null;

            bool allZero = true;
            bool allFF = true;

            foreach (byte value in uid)
            {
                allZero &= value == 0x00;
                allFF &= value == 0xFF;
            }

            if (allZero || allFF)
                return null;

            return BitConverter.ToString(uid).Replace("-", "");
        }
    }
}

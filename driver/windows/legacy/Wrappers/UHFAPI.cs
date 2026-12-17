using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace UHFAPP
{
    public class UHFAPI
    {
        // =====================
        // DLL IMPORT
        // =====================

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UsbOpen();

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static void UsbClose();

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHFInventory();

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHFSetPower(byte save, byte uPower);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHFGetPower(ref byte uPower);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHFSetBeep(byte mode);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHFGetBeep(byte[] mode);

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHFStopGet();

        [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
        private extern static int UHF_GetReceived_EX(ref int uLenUii, byte[] uUii);

        // =====================
        // API MINIMALI
        // =====================

        public bool OpenUsb()
        {
            return UsbOpen() == 0;
        }

        public void CloseUsb()
        {
            UsbClose();
        }

        public bool StartInventory()
        {
            return UHFInventory() == 0;
        }

        public bool SetPower(byte powerDbm, bool save = false)
        {
            byte clampedPower = Math.Clamp(powerDbm, (byte)5, (byte)30);
            return UHFSetPower(save ? (byte)1 : (byte)0, clampedPower) == 0;
        }

        public bool TryGetPower(out byte powerDbm)
        {
            powerDbm = 0;
            return UHFGetPower(ref powerDbm) == 0;
        }

        public bool SetBuzzer(bool enabled)
        {
            return UHFSetBeep(enabled ? (byte)1 : (byte)0) == 0;
        }

        public bool TryGetBuzzer(out bool enabled)
        {
            byte[] mode = new byte[10];
            bool ok = UHFGetBeep(mode) == 0;
            enabled = ok && mode[0] == 1;
            return ok;
        }

        public bool StopInventory()
        {
            return UHFStopGet() == 0;
        }

        /// <summary>
        /// Ottiene il prossimo tag letto dalla memoria interna del lettore.
        /// Torna TRUE se un TAG è disponibile.
        /// EPC/TID/RSSI/ANT vengono estratti da bufData.
        /// </summary>
        public bool uhfGetReceived(ref string epc, ref string tid, ref string rssi, ref string ant)
        {
            int len = 0;
            // La DLL può restituire EPC, TID e dati utente: l'SDK usa 256 byte.
            byte[] buffer = new byte[256];

            if (UHF_GetReceived_EX(ref len, buffer) != 0)
                return false;

            if (len <= 0 || len > buffer.Length)
                return false;

            // Decodifica identica al tuo file originale
            int uii_len = buffer[0];
            if (uii_len < 2 || uii_len + 2 >= len)
                return false;

            int tid_len = buffer[uii_len + 1];
            int tid_index = uii_len + 2;
            int rssi_index = 1 + uii_len + 1 + tid_len;
            int ant_index = rssi_index + 2;

            if (rssi_index + 1 >= len || ant_index >= len)
                return false;

            string hex = Convert.ToHexString(buffer, 0, len);

            int epcStart = 6;
            int epcLength = uii_len * 2 - 4;
            int tidStart = tid_index * 2;
            int tidLength = tid_len * 2;

            if (epcLength <= 0 ||
                epcStart + epcLength > hex.Length ||
                tidStart + tidLength > hex.Length)
            {
                return false;
            }

            epc = hex.Substring(epcStart, epcLength);
            tid = hex.Substring(tidStart, tidLength);

            string rssi_hex = hex.Substring(rssi_index * 2, 4);
            int rssi_val = Convert.ToInt32(rssi_hex, 16) - 65535;
            rssi = ((float)rssi_val / 10f).ToString(CultureInfo.InvariantCulture);

            ant = Convert.ToInt32(hex.Substring(ant_index * 2, 2), 16).ToString();

            return true;
        }

        public bool GetReceived_EX(ref int len, ref byte[] buffer)
        {
            return UHF_GetReceived_EX(ref len, buffer) == 0;
        }
    }
}

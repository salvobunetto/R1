namespace ReaderChecks
{
    internal static class Radio
    {
        internal static volatile bool Running;
        internal static volatile string? Epc;
        internal static volatile string? Uid;
        internal static volatile bool BlockReads;
        internal static readonly ManualResetEventSlim ReadEntered = new(false);
        internal static readonly ManualResetEventSlim ReleaseRead = new(false);
        internal static int Starts, Stops, HfScans, Beeps, Conflicts;

        internal static void Reset()
        {
            Running = BlockReads = false;
            Epc = Uid = null;
            Starts = Stops = HfScans = Beeps = Conflicts = 0;
            ReadEntered.Reset();
            ReleaseRead.Reset();
        }

        internal static bool HfAllowed()
        {
            if (!Running) return true;
            Interlocked.Increment(ref Conflicts);
            return false;
        }
    }
}

namespace R1KeyboardEmulator.SDK
{
    using ReaderChecks;

    internal sealed class HF14443API
    {
        public bool OpenUsb() => true;
        public void CloseUsb() => Radio.Running = false;
        public bool TurnOn() => Radio.HfAllowed();
        public bool Beep(int duration)
        {
            if (!Radio.HfAllowed()) return false;
            Interlocked.Increment(ref Radio.Beeps);
            return true;
        }

        public string? GetBestUID()
        {
            if (!Radio.HfAllowed()) return null;
            Interlocked.Increment(ref Radio.HfScans);
            return Radio.Uid;
        }
    }
}

namespace UHFAPP
{
    using ReaderChecks;

    internal sealed class UHFAPI
    {
        public bool SetBuzzer(bool enabled) => !enabled;
        public bool SetPower(byte power, bool save) => !save;
        public bool StartInventory()
        {
            if (Radio.Running) Interlocked.Increment(ref Radio.Conflicts);
            Radio.Running = true;
            Interlocked.Increment(ref Radio.Starts);
            return true;
        }

        public bool StopInventory()
        {
            Radio.Running = false;
            Interlocked.Increment(ref Radio.Stops);
            return true;
        }

        public bool uhfGetReceived(ref string epc, ref string tid, ref string rssi, ref string ant)
        {
            if (Radio.BlockReads)
            {
                Radio.ReadEntered.Set();
                Radio.ReleaseRead.Wait(TimeSpan.FromSeconds(8));
            }
            epc = Radio.Epc ?? string.Empty;
            return Radio.Running && epc.Length != 0;
        }
    }
}

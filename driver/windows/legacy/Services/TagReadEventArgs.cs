using System;

namespace R1KeyboardEmulator.Services
{
    public class TagReadEventArgs : EventArgs
    {
        public string EPC { get; }
        public DateTime Timestamp { get; }

        public TagReadEventArgs(string epc)
        {
            EPC = epc;
            Timestamp = DateTime.Now;
        }
    }
}

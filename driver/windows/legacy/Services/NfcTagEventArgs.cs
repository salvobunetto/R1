using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace R1KeyboardEmulator.Services
{
    public class NfcTagEventArgs : EventArgs
    {
        public string UID { get; }
        public DateTime Timestamp { get; }

        public NfcTagEventArgs(string uid)
        {
            UID = uid;
            Timestamp = DateTime.Now;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Black_Magic_Keyboard_To_Vmix_Replay
{
    public class HidEvents
    {
        public sealed class KeyPressedEventArgs : EventArgs
        {
            public byte[] Report { get; }

            public KeyPressedEventArgs(byte[] report)
            {
                Report = report;
            }
        }

        public sealed class JogMovedEventArgs : EventArgs
        {
            public int Position { get; }
            public int Delta { get; }
            public double Speed { get; }

            public JogMovedEventArgs(
                int position,
                int delta,
                double speed)
            {
                Position = position;
                Delta = delta;
                Speed = speed;
            }
        }
    }
}

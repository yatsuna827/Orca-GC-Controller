using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GCController
{
    static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        public static bool IsKeyPress(System.Windows.Forms.Keys keyCode)
        {
            return GetKeyState((int)keyCode) < 0;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern bool WaitNamedPipe(string name, int timeout);

        private const int ERROR_FILE_NOT_FOUND = 2;

        public static bool NamedPipeExists(string pipeName)
        {
            return WaitNamedPipe($@"\\.\pipe\{pipeName}", 1)
                || System.Runtime.InteropServices.Marshal.GetLastWin32Error() != ERROR_FILE_NOT_FOUND;
        }
    }
}

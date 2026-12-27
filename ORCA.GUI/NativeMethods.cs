using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GCController
{
    static partial class NativeMethods
    {
        [LibraryImport("user32.dll")]
        private static partial short GetKeyState(int nVirtKey);

        public static bool IsKeyPress(Keys keyCode)
        {
            return GetKeyState((int)keyCode) < 0;
        }

        [LibraryImport("kernel32.dll", EntryPoint = "WaitNamedPipeW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool WaitNamedPipe(string name, int timeout);

        private const int ERROR_FILE_NOT_FOUND = 2;

        public static bool NamedPipeExists(string pipeName)
        {
            return WaitNamedPipe($@"\\.\pipe\{pipeName}", 1)
                || Marshal.GetLastPInvokeError() != ERROR_FILE_NOT_FOUND;
        }
    }
}

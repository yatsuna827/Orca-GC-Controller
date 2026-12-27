using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GCController
{
    sealed record DaemonRequest(string Command, string[] Args);

    sealed record DaemonResponse(bool Ok, string[] Lines);

    static class DaemonClient
    {
        private const string PipeName = "ORCA.GCController";

        public static bool IsRunning() => NativeMethods.NamedPipeExists(PipeName);

        public static Task<bool> QueryStatusAsync(int timeout)
            => Task.Run(async () =>
            {
                var startInfo = new ProcessStartInfo("orca", ["status"]) { UseShellExecute = false, CreateNoWindow = true };
                using var process = Process.Start(startInfo);
                using var cts = new CancellationTokenSource(timeout);
                try
                {
                    await process.WaitForExitAsync(cts.Token);
                }
                catch (OperationCanceledException)
                {
                    process.Kill();
                    throw new TimeoutException();
                }

                // orca statusは、デーモンに接続できなければ0以外で終了する
                return process.ExitCode == 0;
            });

        public static async Task<DaemonResponse> SendAsync(int connectTimeout, string command, params string[] args)
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(connectTimeout);

            byte[] request = [.. JsonSerializer.SerializeToUtf8Bytes(new DaemonRequest(command, args), JsonSerializerOptions.Web), (byte)'\n'];
            await pipe.WriteAsync(request);

            using var reader = new StreamReader(pipe);
            var line = await reader.ReadLineAsync() ?? throw new IOException("デーモンから応答がありませんでした");

            return JsonSerializer.Deserialize<DaemonResponse>(line, JsonSerializerOptions.Web);
        }
    }
}

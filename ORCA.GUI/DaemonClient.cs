using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace GCController
{
    [DataContract]
    class DaemonRequest
    {
        [DataMember(Name = "command")]
        public string Command { get; set; }

        [DataMember(Name = "args")]
        public string[] Args { get; set; }
    }

    [DataContract]
    class DaemonResponse
    {
        [DataMember(Name = "ok")]
        public bool Ok { get; set; }

        [DataMember(Name = "lines")]
        public string[] Lines { get; set; }
    }

    static class DaemonClient
    {
        private const string PipeName = "ORCA.GCController";

        public static bool IsRunning() => NativeMethods.NamedPipeExists(PipeName);

        public static Task<bool> QueryStatusAsync(int timeout)
            => Task.Run(() =>
            {
                var startInfo = new ProcessStartInfo("orca", "status") { UseShellExecute = false, CreateNoWindow = true };
                using (var process = Process.Start(startInfo))
                {
                    if (!process.WaitForExit(timeout))
                    {
                        process.Kill();
                        throw new TimeoutException();
                    }

                    // orca statusは、デーモンに接続できなければ0以外で終了する
                    return process.ExitCode == 0;
                }
            });

        public static Task<DaemonResponse> SendAsync(int connectTimeout, string command, params string[] args)
            => Task.Run(() =>
            {
                using (var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut))
                {
                    pipe.Connect(connectTimeout);

                    var request = Serialize(new DaemonRequest { Command = command, Args = args });
                    pipe.Write(request, 0, request.Length);

                    using (var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, leaveOpen: true))
                    {
                        var line = reader.ReadLine();
                        if (line is null) throw new IOException("デーモンから応答がありませんでした");

                        return Deserialize(line);
                    }
                }
            });

        private static byte[] Serialize(DaemonRequest request)
        {
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(DaemonRequest)).WriteObject(stream, request);
                stream.WriteByte((byte)'\n');
                return stream.ToArray();
            }
        }

        private static DaemonResponse Deserialize(string line)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(line)))
                return (DaemonResponse)new DataContractJsonSerializer(typeof(DaemonResponse)).ReadObject(stream);
        }
    }
}

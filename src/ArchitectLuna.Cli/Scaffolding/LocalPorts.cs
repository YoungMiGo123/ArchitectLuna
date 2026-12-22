using System.Security.Cryptography;
using System.Text;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// The localhost ports a solution uses in development. They come from its name, so they are the same
/// every time and two solutions can run side by side (names share a port about once in 1000). Every
/// file that has one is written once, when the solution is created, so existing solutions keep theirs.
/// </summary>
/// <param name="ApiContainer">The API when it runs in docker compose.</param>
public sealed record LocalPorts(int ApiHttp, int ApiHttps, int Database, int ApiContainer)
{
    public static LocalPorts For(string solutionName)
    {
        var offset = Offset(solutionName);
        return new LocalPorts(23000 + offset, 24000 + offset, 25000 + offset, 26000 + offset);
    }

    /// <summary>0 to 999. The Aspire dashboard's ports use it too (<see cref="AspireFiles.DashboardPorts"/>).</summary>
    public static int Offset(string solutionName) =>
        (int)(BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(solutionName)), 0) % 1000);
}

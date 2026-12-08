// Runs the game's own ModScanner against a built BabelFish.dll, so the verdict we
// tune against is the one the game will reach.
//
//   mono ScannerCheck.exe <mod dll> [<game Managed folder>]
//
// The Managed folder is passed as the allowed-reference set because at runtime the
// loader's CollectGameAssemblyNames() has already run inside Unity; outside it that
// list is empty, which would raise a pile of bogus unlisted-reference hard flags.
using System;
using System.IO;
using System.Linq;
using System.Reflection;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2)
        {
            Console.Error.WriteLine("usage: ScannerCheck <path to mod dll> [<game Managed folder>]");
            return 2;
        }

        string dll = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(dll);

        string[] allowed = null;
        if (args.Length == 2)
        {
            allowed = System.IO.Directory.GetFiles(args[1], "*.dll")
                .Select(Path.GetFileNameWithoutExtension)
                .ToArray();
        }

        ModScanResult result = ModScanner.Scan(new[] { dll }, allowed, folder, localFolder: true);

        Console.WriteLine("error     : " + (result.Error ?? "(none)"));
        Console.WriteLine("refused   : " + result.Refused);
        Console.WriteLine("methods   : " + result.MethodsScanned);
        Console.WriteLine("caps      : " + string.Join(", ", result.Capabilities.OrderBy(c => c)));
        Console.WriteLine("deprecated: " + string.Join(", ", result.DeprecatedCapabilities));

        foreach (ModScanFinding f in result.HardFlags) Console.WriteLine("HARD    " + f);
        foreach (ModScanFinding f in result.Findings) Console.WriteLine("flag    " + f);
        foreach (ModScanFinding f in result.Pending) Console.WriteLine("pending " + f);

        return result.Refused ? 1 : 0;
    }
}

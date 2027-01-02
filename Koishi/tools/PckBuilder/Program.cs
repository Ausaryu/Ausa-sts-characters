using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PckBuilder;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("usage: PckBuilder <source dir> <output .pck>");
            return 2;
        }

        try
        {
            IReadOnlyList<PckEntry> entries = PckWriter.Collect(args[0]);
            if (entries.Count == 0)
            {
                Console.Error.WriteLine($"No file in {args[0]}.");
                return 1;
            }

            PckWriter.Write(args[1], entries);
            int images = entries.Count(e => e.Path.EndsWith(".png.import", StringComparison.Ordinal));
            Console.WriteLine($"Packed {Path.GetFileName(args[1])}: {entries.Count - 2 * images} files, {images} images, {new FileInfo(args[1]).Length} bytes.");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}

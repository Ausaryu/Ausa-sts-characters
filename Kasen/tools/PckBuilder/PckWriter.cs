using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace PckBuilder;

/// <summary>One file of a pack, at its path below <c>res://</c> (forward slashes, no "res://" prefix).</summary>
public sealed record PckEntry(string Path, byte[] Data);

/// <summary>
/// Writes Godot 4.5 resource packs (format 3, as the game's own SlayTheSpire2.pck) without the Godot editor.
/// </summary>
public static class PckWriter
{
    // Pack header: "GDPC", format 3, engine version, flags. The game runs Godot 4.5: a pack must not claim a newer one.
    private const uint PackMagic = 0x43504447;
    private const uint PackFormatVersion = 3;
    private const uint GodotMajor = 4;
    private const uint GodotMinor = 5;
    private const uint GodotPatch = 0;
    private const uint PackRelativeFileBase = 2;
    private const int Alignment = 16;

    // CompressedTexture2D ("GST2", version 1) holding a PNG or a WebP, as Godot writes for non-VRAM textures.
    private const uint CtexMagic = 0x32545347;
    private const uint CtexDataFormatPng = 1;
    private const uint CtexDataFormatWebp = 2;
    private const uint ImageFormatRgb8 = 4;
    private const uint ImageFormatRgba8 = 5;

    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    // Godot's lossless PNG unpacker only reads data that starts with its own 4-byte "PNG " marker.
    private static readonly byte[] GodotPngMarker = Encoding.ASCII.GetBytes("PNG ");

    /// <summary>
    /// Every file of <paramref name="sourceDir"/>, ready to pack. A PNG <c>a/b.png</c> becomes
    /// <c>a/b.png.import</c> plus <c>.godot/imported/b.png-&lt;hash&gt;.ctex</c>, which is how the game finds images.
    /// A WebP <c>a/b.webp</c> is packed the same way and also answers to <c>a/b.png</c>, the only name the game asks for.
    /// </summary>
    public static IReadOnlyList<PckEntry> Collect(string sourceDir)
    {
        string root = System.IO.Path.GetFullPath(sourceDir);
        List<PckEntry> entries = new List<PckEntry>();
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            string relative = System.IO.Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Split('/').Any(part => part.StartsWith('.')))
            {
                continue;
            }

            byte[] data = File.ReadAllBytes(file);
            bool webp = relative.EndsWith(".webp", StringComparison.OrdinalIgnoreCase);
            if (webp || relative.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                relative = System.IO.Path.ChangeExtension(relative, ".png");
                string ctexPath = $".godot/imported/{System.IO.Path.GetFileName(relative)}-{Md5Hex(Encoding.UTF8.GetBytes(relative))}.ctex";
                entries.Add(new PckEntry(ctexPath, webp ? WebpToCtex(data, relative) : PngToCtex(data, relative)));
                entries.Add(new PckEntry(relative + ".import", ImportFile(ctexPath)));
            }
            else
            {
                entries.Add(new PckEntry(relative, data));
            }
        }

        return entries;
    }

    /// <summary>Writes the pack. Entries are sorted by path, so the same input gives the same bytes.</summary>
    public static void Write(string outputPath, IEnumerable<PckEntry> entries)
    {
        List<PckEntry> sorted = entries.OrderBy(e => e.Path, StringComparer.Ordinal).ToList();
        List<string> duplicates = sorted.GroupBy(e => e.Path).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException("Duplicate pack paths: " + string.Join(", ", duplicates));
        }

        using MemoryStream stream = new MemoryStream();
        using BinaryWriter writer = new BinaryWriter(stream);
        writer.Write(PackMagic);
        writer.Write(PackFormatVersion);
        writer.Write(GodotMajor);
        writer.Write(GodotMinor);
        writer.Write(GodotPatch);
        writer.Write(PackRelativeFileBase);
        long fileBasePosition = stream.Position;
        writer.Write(0UL);
        long directoryPosition = stream.Position;
        writer.Write(0UL);
        for (int i = 0; i < 16; i++)
        {
            writer.Write(0U);
        }

        Pad(writer);
        long fileBase = stream.Position;
        List<long> offsets = new List<long>();
        foreach (PckEntry entry in sorted)
        {
            offsets.Add(stream.Position - fileBase);
            writer.Write(entry.Data);
            Pad(writer);
        }

        long directory = stream.Position;
        writer.Write((uint)sorted.Count);
        for (int i = 0; i < sorted.Count; i++)
        {
            byte[] name = Encoding.UTF8.GetBytes(sorted[i].Path);
            int padded = (name.Length + 3) / 4 * 4;
            writer.Write((uint)padded);
            writer.Write(name);
            writer.Write(new byte[padded - name.Length]);
            writer.Write((ulong)offsets[i]);
            writer.Write((ulong)sorted[i].Data.Length);
            writer.Write(MD5.HashData(sorted[i].Data));
            writer.Write(0U);
        }

        stream.Position = fileBasePosition;
        writer.Write((ulong)fileBase);
        stream.Position = directoryPosition;
        writer.Write((ulong)directory);

        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(outputPath))!);
        File.WriteAllBytes(outputPath, stream.ToArray());
    }

    /// <summary>Reads back the directory of a pack: path and content of every file. Used by the smoke test.</summary>
    public static IReadOnlyList<PckEntry> Read(string pckPath)
    {
        byte[] bytes = File.ReadAllBytes(pckPath);
        using BinaryReader reader = new BinaryReader(new MemoryStream(bytes));
        if (reader.ReadUInt32() != PackMagic || reader.ReadUInt32() != PackFormatVersion)
        {
            throw new InvalidDataException("Not a Godot pack of format 3.");
        }

        reader.ReadBytes(12);
        uint flags = reader.ReadUInt32();
        long fileBase = (long)reader.ReadUInt64();
        long directory = (long)reader.ReadUInt64();
        if ((flags & PackRelativeFileBase) == 0)
        {
            throw new InvalidDataException("Pack without a relative file base.");
        }

        reader.BaseStream.Position = directory;
        uint count = reader.ReadUInt32();
        List<PckEntry> entries = new List<PckEntry>();
        for (int i = 0; i < count; i++)
        {
            int length = (int)reader.ReadUInt32();
            string path = Encoding.UTF8.GetString(reader.ReadBytes(length)).TrimEnd('\0');
            long offset = (long)reader.ReadUInt64();
            int size = (int)reader.ReadUInt64();
            byte[] md5 = reader.ReadBytes(16);
            reader.ReadUInt32();
            byte[] data = bytes.AsSpan((int)(fileBase + offset), size).ToArray();
            if (!MD5.HashData(data).AsSpan().SequenceEqual(md5))
            {
                throw new InvalidDataException($"Bad checksum for {path}.");
            }

            entries.Add(new PckEntry(path, data));
        }

        return entries;
    }

    /// <summary>Wraps a PNG file in a Godot CompressedTexture2D (lossless, no mipmaps).</summary>
    public static byte[] PngToCtex(byte[] png, string nameForErrors = "image")
    {
        if (png.Length < 33 || !png.AsSpan(0, 8).SequenceEqual(PngSignature) || Encoding.ASCII.GetString(png, 12, 4) != "IHDR")
        {
            throw new InvalidDataException($"{nameForErrors} is not a PNG file.");
        }

        uint width = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16));
        uint height = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20));
        byte bitDepth = png[24];
        byte colorType = png[25];
        uint format = (bitDepth, colorType) switch
        {
            (8, 2) => ImageFormatRgb8,
            (8, 6) => ImageFormatRgba8,
            _ => throw new InvalidDataException($"{nameForErrors}: only 8-bit RGB or RGBA PNG files are supported (bit depth {bitDepth}, color type {colorType})."),
        };
        return Ctex(CtexDataFormatPng, width, height, format, GodotPngMarker, png, nameForErrors);
    }

    /// <summary>Wraps a WebP file in a Godot CompressedTexture2D (no mipmaps).</summary>
    public static byte[] WebpToCtex(byte[] webp, string nameForErrors = "image")
    {
        if (webp.Length < 30 || Encoding.ASCII.GetString(webp, 0, 4) != "RIFF" || Encoding.ASCII.GetString(webp, 8, 4) != "WEBP")
        {
            throw new InvalidDataException($"{nameForErrors} is not a WebP file.");
        }

        uint At(int position) => BinaryPrimitives.ReadUInt32LittleEndian(webp.AsSpan(position));
        (uint width, uint height, bool alpha) = Encoding.ASCII.GetString(webp, 12, 4) switch
        {
            "VP8 " => (At(26) & 0x3FFF, At(26) >> 16 & 0x3FFF, false),
            "VP8L" => ((At(21) & 0x3FFF) + 1, (At(21) >> 14 & 0x3FFF) + 1, (At(21) >> 28 & 1) != 0),
            "VP8X" => ((At(24) & 0xFFFFFF) + 1, (At(26) >> 8) + 1, (webp[20] & 0x10) != 0),
            string chunk => throw new InvalidDataException($"{nameForErrors}: unknown WebP chunk {chunk}."),
        };
        return Ctex(CtexDataFormatWebp, width, height, alpha ? ImageFormatRgba8 : ImageFormatRgb8, Array.Empty<byte>(), webp, nameForErrors);
    }

    private static byte[] Ctex(uint dataFormat, uint width, uint height, uint format, byte[] marker, byte[] image, string nameForErrors)
    {
        if (width > ushort.MaxValue || height > ushort.MaxValue)
        {
            throw new InvalidDataException($"{nameForErrors} is too large ({width}x{height}).");
        }

        using MemoryStream stream = new MemoryStream();
        using BinaryWriter writer = new BinaryWriter(stream);
        writer.Write(CtexMagic);
        writer.Write(1U);
        writer.Write(width);
        writer.Write(height);
        writer.Write(0U);
        writer.Write(-1);
        writer.Write(0U);
        writer.Write(0U);
        writer.Write(0U);
        writer.Write(dataFormat);
        writer.Write((ushort)width);
        writer.Write((ushort)height);
        writer.Write(0U);
        writer.Write(format);
        writer.Write((uint)(marker.Length + image.Length));
        writer.Write(marker);
        writer.Write(image);
        return stream.ToArray();
    }

    private static byte[] ImportFile(string ctexPath)
    {
        string text = "[remap]\n\nimporter=\"texture\"\ntype=\"CompressedTexture2D\"\n" +
                      $"path=\"res://{ctexPath}\"\nmetadata={{\n\"vram_texture\": false\n}}\n";
        return Encoding.UTF8.GetBytes(text);
    }

    private static void Pad(BinaryWriter writer)
    {
        long remainder = writer.BaseStream.Position % Alignment;
        if (remainder != 0)
        {
            writer.Write(new byte[Alignment - remainder]);
        }
    }

    private static string Md5Hex(byte[] data) => Convert.ToHexString(MD5.HashData(data)).ToLowerInvariant();
}

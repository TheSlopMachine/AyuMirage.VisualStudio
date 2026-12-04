using System.Buffers.Binary;
using System.Text;

namespace AyuMirage.ThemeGenerator;

/// <summary>
/// Reads and writes the binary "Data" value Visual Studio stores for each theme category key.
/// Layout (little endian):
///   uint32 totalLength, uint32 version (11), uint32 categoryCount,
///   per category: GUID (16 bytes, .NET layout), uint32 colorCount,
///     per color: uint32 nameLength, name bytes (ASCII),
///       byte backgroundType [+ 4 bytes when type != 0],
///       byte foregroundType [+ 4 bytes when type != 0].
/// Raw colors are stored as R, G, B, A.
/// </summary>
internal static class ThemeBlob
{
    public const uint Version = 11;

    private static readonly Encoding NameEncoding = Encoding.ASCII;

    public static List<ColorCategory> Read(ReadOnlySpan<byte> data)
    {
        var total = BinaryPrimitives.ReadUInt32LittleEndian(data);
        var version = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
        var categoryCount = BinaryPrimitives.ReadUInt32LittleEndian(data[8..]);
        if (total != data.Length)
        {
            throw new InvalidDataException($"Blob length mismatch: header says {total}, actual {data.Length}.");
        }

        if (version != Version)
        {
            throw new InvalidDataException($"Unsupported theme blob version {version}.");
        }

        var offset = 12;
        var categories = new List<ColorCategory>((int)categoryCount);
        for (var c = 0; c < categoryCount; c++)
        {
            var id = new Guid(data.Slice(offset, 16));
            offset += 16;
            var colorCount = BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);
            offset += 4;
            var colors = new List<ColorEntry>((int)colorCount);
            for (var i = 0; i < colorCount; i++)
            {
                var nameLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);
                offset += 4;
                var name = NameEncoding.GetString(data.Slice(offset, nameLength));
                offset += nameLength;
                var background = ReadValue(data, ref offset);
                var foreground = ReadValue(data, ref offset);
                colors.Add(new ColorEntry(name, background, foreground));
            }

            categories.Add(new ColorCategory(id, colors));
        }

        if (offset != data.Length)
        {
            throw new InvalidDataException($"Trailing bytes in theme blob ({data.Length - offset}).");
        }

        return categories;
    }

    public static byte[] Write(IReadOnlyList<ColorCategory> categories)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(0u); // patched below
        w.Write(Version);
        w.Write((uint)categories.Count);
        foreach (var category in categories)
        {
            w.Write(category.Id.ToByteArray());
            w.Write((uint)category.Colors.Count);
            foreach (var color in category.Colors)
            {
                var name = NameEncoding.GetBytes(color.Name);
                if (NameEncoding.GetString(name) != color.Name)
                {
                    throw new InvalidDataException($"Color name '{color.Name}' is not ASCII.");
                }

                w.Write((uint)name.Length);
                w.Write(name);
                WriteValue(w, color.Background);
                WriteValue(w, color.Foreground);
            }
        }

        w.Flush();
        var bytes = ms.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, (uint)bytes.Length);
        return bytes;
    }

    private static ColorValue? ReadValue(ReadOnlySpan<byte> data, ref int offset)
    {
        var type = (ColorType)data[offset++];
        if (type == ColorType.Invalid)
        {
            return null;
        }

        var value = new ColorValue(type, data[offset], data[offset + 1], data[offset + 2], data[offset + 3]);
        offset += 4;
        return value;
    }

    private static void WriteValue(BinaryWriter w, ColorValue? value)
    {
        if (value is not { } v)
        {
            w.Write((byte)ColorType.Invalid);
            return;
        }

        w.Write((byte)v.Type);
        w.Write(v.B0);
        w.Write(v.B1);
        w.Write(v.B2);
        w.Write(v.B3);
    }
}

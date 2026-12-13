namespace AddisEats.Api.Validation;

public static class FileSignature
{
    private static readonly IReadOnlyDictionary<string, byte[]> Signatures =
        new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = [0xFF, 0xD8, 0xFF],
            [".jpeg"] = [0xFF, 0xD8, 0xFF],
            [".png"] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]
        };

    public static int RequiredLength(string extension)
        => extension.Equals(".webp", StringComparison.OrdinalIgnoreCase)
            ? 12
            : Signatures.TryGetValue(extension, out var signature)
                ? signature.Length
                : 0;

    public static bool Matches(ReadOnlySpan<byte> header, string extension)
    {
        if (extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
        {
            return header.Length >= 12
                && header[..4].SequenceEqual("RIFF"u8)
                && header[8..12].SequenceEqual("WEBP"u8);
        }

        return Signatures.TryGetValue(extension, out var signature)
            && header.Length >= signature.Length
            && header[..signature.Length].SequenceEqual(signature);
    }
}

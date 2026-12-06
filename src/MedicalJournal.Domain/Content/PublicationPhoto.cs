namespace MedicalJournal.Domain.Content;

public sealed record PublicationPhoto(byte[] Bytes, string ContentType, string Alt)
{
    public const int MaximumSize = 3 * 1024 * 1024;
    public const int MaximumAltLength = 180;

    public static string? DetectContentType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length is < 12 or > MaximumSize)
            return null;

        if (bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) && bytes.EndsWith(new byte[] { 0xff, 0xd9 }))
            return "image/jpeg";

        if (bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a })
            && bytes.EndsWith(new byte[] { 0x49, 0x45, 0x4e, 0x44, 0xae, 0x42, 0x60, 0x82 }))
            return "image/png";

        return null;
    }
}

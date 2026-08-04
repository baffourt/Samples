namespace LetterGenerator.Core.DTOs
{
    public sealed record AcroFieldInfo
    {
        public string Name { get; init; } = null!;
        public string FieldType { get; init; } = null!;
        public string? Value { get; init; }
    }
}

namespace LetterGenerator.Api.DTOs
{
    public class AcroFieldInfo
    {
        public string Name { get; set; } = null!;
        public string FieldType { get; set; } = null!;
        public bool IsReadOnly { get; set; }
        public bool IsRequired { get; set; }
    }
}

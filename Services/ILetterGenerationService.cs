using System.Collections.Generic;
using System.Threading.Tasks;

namespace LetterGeneratorApp.Services
{
    public interface ILetterGenerationService
    {
        Task<byte[]> GenerateLetterAsync(int templateId, Dictionary<string, string> fieldValues);
    }
}

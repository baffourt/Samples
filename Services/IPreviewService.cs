using System.Collections.Generic;
using System.Threading.Tasks;

namespace LetterGeneratorApp.Services
{
    public interface IPreviewService
    {
        Task<byte[]> GeneratePreviewAsync(int templateId, Dictionary<string, string> fieldValues);
    }
}

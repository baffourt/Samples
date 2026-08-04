using System.Collections.Generic;
using System.Threading.Tasks;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public interface IAcroFieldService
    {
        Task SaveFieldsAsync(int templateId, List<AcroField> fields);
    }
}

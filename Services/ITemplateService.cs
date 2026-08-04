using System.Collections.Generic;
using System.Threading.Tasks;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public interface ITemplateService
    {
        Task<List<Template>> GetAllTemplatesAsync();
        Task<Template?> GetTemplateByIdAsync(int id);
        Task<Template> CreateTemplateAsync(Template template);
        Task<Template?> RenameTemplateAsync(int id, string newName);
        Task DeleteTemplateAsync(int id);
    }
}

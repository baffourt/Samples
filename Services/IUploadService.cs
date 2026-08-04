using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public interface IUploadService
    {
        Task<Template> UploadTemplateAsync(IFormFile file, string name);
    }
}

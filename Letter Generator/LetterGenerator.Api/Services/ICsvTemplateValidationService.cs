using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using LetterGenerator.Api.DTOs;

namespace LetterGenerator.Api.Services
{
    public interface ICsvTemplateValidationService
    {
        Task<CsvValidationReportDto> ValidateTemplateCsvAsync(int templateId, IFormFile csvFile);
    }
}

using System.Threading.Tasks;

namespace LetterGenerator.Api.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toAddress, string subject, string body, byte[] attachmentBytes, string attachmentFileName);
    }
}

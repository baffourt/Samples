using System.Threading.Tasks;

namespace LetterGenerator.Core.Interfaces
{
    public interface IPdfGeneratorService
    {
        /// <summary>
        /// Compiles a Handlebars template with the provided dynamic data context.
        /// </summary>
        Task<string> CompileHtmlAsync(string templateHtml, object templateData);

        /// <summary>
        /// Renders raw HTML/CSS into a high-fidelity A4 PDF byte array.
        /// </summary>
        Task<byte[]> GeneratePdfFromHtmlAsync(string compiledHtml);
    }
}

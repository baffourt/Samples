using System.IO;
using System.Threading.Tasks;

namespace LetterGenerator.Api.Services
{
    public interface IFileScanService
    {
        /// <summary>
        /// Scans a stream and returns true when the stream is considered clean.
        /// Implementations may call an external AV engine such as ClamAV.
        /// </summary>
        Task<FileScanResult> ScanAsync(Stream stream);
    }

    public class FileScanResult
    {
        public bool IsClean { get; set; }
        public string? RawResult { get; set; }
    }
}

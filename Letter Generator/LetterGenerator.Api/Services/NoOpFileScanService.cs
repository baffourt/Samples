using System.IO;
using System.Threading.Tasks;

namespace LetterGenerator.Api.Services
{
    public class NoOpFileScanService : IFileScanService
    {
        public Task<FileScanResult> ScanAsync(Stream stream)
        {
            return Task.FromResult(new FileScanResult { IsClean = true, RawResult = "NoOp: bypassed scan" });
        }
    }
}

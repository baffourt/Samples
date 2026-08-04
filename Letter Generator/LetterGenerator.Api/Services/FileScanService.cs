using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using nClam;

namespace LetterGenerator.Api.Services
{
    public class FileScanService : IFileScanService
    {
        private readonly ILogger<FileScanService> _logger;
        private readonly IConfiguration _config;

        public FileScanService(ILogger<FileScanService> logger, IConfiguration config)
        {
            _logger = logger;
            _config = config;
        }

        public async Task<FileScanResult> ScanAsync(Stream stream)
        {
            try
            {
                using var mem = new MemoryStream();
                await stream.CopyToAsync(mem).ConfigureAwait(false);
                mem.Position = 0;

                var host = _config.GetValue<string>("ClamD:Host") ?? "127.0.0.1";
                var port = _config.GetValue<int?>("ClamD:Port") ?? 3310;

                var clam = new ClamClient(host, port);
                mem.Position = 0;
                var scanResult = await clam.SendAndScanFileAsync(mem).ConfigureAwait(false);

                if (scanResult == null)
                {
                    _logger.LogWarning("nClam returned null scan result; treating as infected.");
                    return new FileScanResult { IsClean = false, RawResult = "No result from nClam" };
                }

                var isClean = scanResult.Result == ClamScanResults.Clean;
                return new FileScanResult { IsClean = isClean, RawResult = scanResult.RawResult };
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "File scan failed; rejecting to be safe.");
                return new FileScanResult { IsClean = false, RawResult = ex.Message };
            }
        }
    }
}

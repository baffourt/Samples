using System;
using System.IO;
using System.Threading.Tasks;
using HandlebarsDotNet;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using Microsoft.Extensions.Logging;
using LetterGenerator.Core.Interfaces;

namespace LetterGenerator.Infrastructure.Services
{
    public class PdfGeneratorService : IPdfGeneratorService
    {
        private readonly string? _chromeExecutablePath;
        private readonly ILogger<PdfGeneratorService> _logger;

        public PdfGeneratorService(ILogger<PdfGeneratorService> logger, string? chromeExecutablePath = null)
        {
            _logger = logger;
            _chromeExecutablePath = chromeExecutablePath;
        }

        public Task<string> CompileHtmlAsync(string templateHtml, object templateData)
        {
            if (string.IsNullOrEmpty(templateHtml))
            {
                _logger.LogWarning("Template compilation failed: Received empty template HTML.");
                throw new ArgumentNullException(nameof(templateHtml));
            }

            _logger.LogDebug("Compiling HTML template with context data.");
            var compiledTemplate = Handlebars.Compile(templateHtml);
            var result = compiledTemplate(templateData);
            return Task.FromResult(result);
        }

        public async Task<byte[]> GeneratePdfFromHtmlAsync(string compiledHtml)
        {
            if (string.IsNullOrEmpty(compiledHtml))
            {
                _logger.LogWarning("PDF rendering failed: Received empty compiled HTML.");
                throw new ArgumentNullException(nameof(compiledHtml));
            }

            var launchOptions = new LaunchOptions
            {
                Headless = true,
                Args = new[] 
                { 
                    "--no-sandbox", 
                    "--disable-setuid-sandbox", 
                    "--disable-dev-shm-usage",
                    "--font-render-hinting=none"
                }
            };

            if (!string.IsNullOrEmpty(_chromeExecutablePath))
            {
                _logger.LogInformation("Using configured Chrome executable path: '{Path}'", _chromeExecutablePath);
                launchOptions.ExecutablePath = _chromeExecutablePath;
            }
            else
            {
                _logger.LogInformation("No Chrome path configured in settings. Retrieving local Chromium bundle via BrowserFetcher...");
                var browserFetcher = new BrowserFetcher();
                await browserFetcher.DownloadAsync();
            }

            try
            {
                _logger.LogDebug("Launching Puppeteer browser instance.");
                await using var browser = await Puppeteer.LaunchAsync(launchOptions);
                
                _logger.LogDebug("Creating new browser page for PDF rendering.");
                await using var page = await browser.NewPageAsync();

                _logger.LogDebug("Injecting compiled HTML content into the headless page.");
                await page.SetContentAsync(compiledHtml, new SetContentOptions
                {
                    WaitUntil = new[] { WaitUntilNavigation.Networkidle0 }
                });

                var pdfOptions = new PdfOptions
                {
                    Format = PaperFormat.A4,
                    PrintBackground = true,
                    MarginOptions = new MarginOptions
                    {
                        Top = "25mm",
                        Bottom = "25mm",
                        Left = "15mm",
                        Right = "15mm"
                    },
                    DisplayHeaderFooter = true,
                    HeaderTemplate = @"
                        <div style='font-size: 8px; font-family: ""Inter"", -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, Arial, sans-serif; width: 100%; display: flex; justify-content: space-between; border-bottom: 1px solid #E2E8F0; padding: 0 15mm 2px 15mm; color: #718096;'>
                            <span class='title'></span>
                            <span class='date'></span>
                        </div>",
                    FooterTemplate = @"
                        <div style='font-size: 8px; font-family: ""Inter"", -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, Arial, sans-serif; width: 100%; display: flex; justify-content: space-between; border-top: 1px solid #E2E8F0; padding: 2px 15mm 0 15mm; color: #718096;'>
                            <span>Official Institutional Communication</span>
                            <span>Page <span class='pageNumber'></span> of <span class='totalPages'></span></span>
                        </div>",
                    PreferCSSPageSize = true
                };

                _logger.LogInformation("Rendering target viewport to PDF byte data...");
                var bytes = await page.PdfDataAsync(pdfOptions);
                _logger.LogInformation("Successfully generated PDF document. Output size: {Size} bytes", bytes.Length);
                return bytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate PDF document via Puppeteer pipeline.");
                throw;
            }
        }
    }
}

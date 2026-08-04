using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using LetterGenerator.Core.Entities;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PdfSharpCore.Drawing;

namespace LetterGenerator.Infrastructure.Services
{
    public class CoordinatePdfGeneratorService
    {
        private readonly ILogger<CoordinatePdfGeneratorService> _logger;

        public CoordinatePdfGeneratorService(ILogger<CoordinatePdfGeneratorService> logger)
        {
            _logger = logger;
        }

        public async Task<byte[]> GeneratePdfFromCoordinatesAsync(
            Stream templatePdfStream,
            IEnumerable<CustomFieldDefinition> fieldDefinitions,
            Dictionary<string, string> fieldData)
        {
            _logger.LogInformation("Starting coordinate-based PDF generation with {FieldCount} fields", fieldDefinitions.Count());

            try
            {
                templatePdfStream.Position = 0;
                
                // Load the PDF template
                using var document = PdfReader.Open(templatePdfStream, PdfDocumentOpenMode.Modify);
                
                // Process each field definition
                foreach (var field in fieldDefinitions)
                {
                    var fieldValue = GetFieldValue(field.FieldName, fieldData);
                    
                    if (string.IsNullOrWhiteSpace(fieldValue))
                    {
                        _logger.LogDebug("Skipping field {FieldName} - no value provided", field.FieldName);
                        continue;
                    }

                    // Ensure page exists
                    if (field.PageNumber < 1 || field.PageNumber > document.Pages.Count)
                    {
                        _logger.LogWarning("Invalid page number {PageNumber} for field {FieldName}. Document has {PageCount} pages.",
                            field.PageNumber, field.FieldName, document.Pages.Count);
                        continue;
                    }

                    var page = document.Pages[field.PageNumber - 1];
                    
                    // Create graphics object for drawing on the page
                    using var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
                    
                    // Set up font
                    var fontFamily = string.IsNullOrEmpty(field.FontFamily) ? "Helvetica" : field.FontFamily;
                    var font = new XFont(fontFamily, field.FontSize, XFontStyle.Regular);
                    
                    // Set up brush (text color)
                    var brush = new XSolidBrush(ParseColor(field.TextColor ?? "#000000"));
                    
                    // Calculate position (convert from PDF coordinates to XGraphics coordinates)
                    // PDF coordinates: bottom-left origin, XGraphics: top-left origin
                    var x = field.X;
                    var y = page.Height - field.Y - field.Height; // Flip Y coordinate
                    
                    // Set up text alignment
                    var format = new XStringFormat();
                    switch (field.TextAlignment.ToLower())
                    {
                        case "center":
                            format.Alignment = XStringAlignment.Center;
                            break;
                        case "right":
                            format.Alignment = XStringAlignment.Far;
                            break;
                        default:
                            format.Alignment = XStringAlignment.Near;
                            break;
                    }
                    
                    format.LineAlignment = XLineAlignment.Near;
                    
                    // Draw the text at the specified coordinates
                    var position = new XPoint(x, y);
                    gfx.DrawString(fieldValue, font, brush, position, format);
                    
                    _logger.LogDebug("Drew field {FieldName} at position ({X}, {Y}) on page {PageNumber}", 
                        field.FieldName, field.X, field.Y, field.PageNumber);
                }
                
                // Save the modified PDF to memory stream
                using var outputStream = new MemoryStream();
                document.Save(outputStream);
                document.Close();
                
                var result = outputStream.ToArray();
                _logger.LogInformation("Successfully generated PDF with coordinates. Output size: {Size} bytes", result.Length);
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate PDF from coordinates");
                throw;
            }
        }

        private string GetFieldValue(string fieldName, Dictionary<string, string> fieldData)
        {
            if (fieldData.TryGetValue(fieldName, out var value))
            {
                return value;
            }
            
            // Try case-insensitive match
            var caseInsensitiveMatch = fieldData.FirstOrDefault(
                kvp => kvp.Key.Equals(fieldName, StringComparison.OrdinalIgnoreCase));
            
            return caseInsensitiveMatch.Value ?? string.Empty;
        }

        private XColor ParseColor(string colorString)
        {
            try
            {
                if (colorString.StartsWith("#"))
                {
                    // Parse hex color
                    var hex = colorString.TrimStart('#');
                    if (hex.Length == 6)
                    {
                        var r = Convert.ToByte(hex.Substring(0, 2), 16);
                        var g = Convert.ToByte(hex.Substring(2, 2), 16);
                        var b = Convert.ToByte(hex.Substring(4, 2), 16);
                        return XColor.FromArgb(r, g, b);
                    }
                }
                
                // Default to black if parsing fails
                return XColors.Black;
            }
            catch
            {
                return XColors.Black;
            }
        }
    }
}
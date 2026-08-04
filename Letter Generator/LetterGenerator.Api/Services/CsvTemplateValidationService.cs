using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LetterGenerator.Api.DTOs;
using LetterGenerator.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LetterGenerator.Core.Entities;

namespace LetterGenerator.Api.Services
{
    public class CsvTemplateValidationService : ICsvTemplateValidationService
    {
        private readonly LetterGeneratorDbContext _context;
        private readonly ILogger<CsvTemplateValidationService> _logger;

        public CsvTemplateValidationService(LetterGeneratorDbContext context, ILogger<CsvTemplateValidationService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<CsvValidationReportDto> ValidateTemplateCsvAsync(int templateId, IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                throw new ArgumentException("A CSV file is required for validation.");
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) &&
                !csvFile.ContentType.Contains("csv", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The upload must be a valid CSV file.");
            }

            var template = await _context.LetterTemplates
                .Include(t => t.TemplateFields)
                .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive);

            if (template == null)
            {
                _logger.LogWarning("CSV validation requested for missing template ID {TemplateId}.", templateId);
                throw new KeyNotFoundException("Template not found.");
            }

            var requiredFields = template.TemplateFields
                .Where(f => f.IsRequired)
                .Select(f => new
                {
                    CsvHeader = string.IsNullOrWhiteSpace(f.CsvColumnName) ? f.FieldName : f.CsvColumnName!, 
                    FieldName = f.FieldName,
                    FieldType = f.FieldType,
                    Label = f.Label,
                })
                .DistinctBy(f => f.CsvHeader.Trim().ToLowerInvariant())
                .ToArray();

            if (!requiredFields.Any())
            {
                _logger.LogWarning("Template ID {TemplateId} contains no required field mappings.", templateId);
                var csvTextNoRequired = await ReadStreamAsTextAsync(csvFile.OpenReadStream());
                var documentNoRequired = ParseCsv(csvTextNoRequired);
                return new CsvValidationReportDto
                {
                    TotalRecords = documentNoRequired.Rows.Count,
                    ValidCount = documentNoRequired.Rows.Count,
                    FlaggedCount = 0,
                    ValidRecords = documentNoRequired.Rows,
                    FlaggedRecords = new List<CsvFlaggedRecordDto>()
                };
            }

            var csvText = await ReadStreamAsTextAsync(csvFile.OpenReadStream());
            var document = ParseCsv(csvText);
            if (document.Headers.Count == 0)
            {
                throw new ArgumentException("The uploaded CSV does not contain a valid header row.");
            }

            var headerMap = document.Headers
                .Select((header, index) => new { header, normalized = NormalizeHeader(header), index })
                .GroupBy(x => x.normalized)
                .ToDictionary(g => g.Key, g => g.First().header, StringComparer.OrdinalIgnoreCase);

            var validRecords = new List<Dictionary<string, string>>();
            var flaggedRecords = new List<CsvFlaggedRecordDto>();

            for (var rowIndex = 0; rowIndex < document.Rows.Count; rowIndex++)
            {
                var row = document.Rows[rowIndex];
                var missingFields = new List<string>();

                foreach (var requiredField in requiredFields)
                {
                    var normalizedHeader = NormalizeHeader(requiredField.CsvHeader);
                    if (!headerMap.TryGetValue(normalizedHeader, out var actualHeader))
                    {
                        missingFields.Add(requiredField.CsvHeader);
                        continue;
                    }

                    var rawValue = row.TryGetValue(actualHeader, out var value) ? value : string.Empty;
                    if (!IsValidValue(rawValue, requiredField.FieldType))
                    {
                        missingFields.Add(requiredField.CsvHeader);
                    }
                }

                if (missingFields.Count == 0)
                {
                    validRecords.Add(new Dictionary<string, string>(row, StringComparer.OrdinalIgnoreCase));
                }
                else
                {
                    flaggedRecords.Add(new CsvFlaggedRecordDto
                    {
                        RowIndex = rowIndex,
                        Data = new Dictionary<string, string>(row, StringComparer.OrdinalIgnoreCase),
                        MissingFields = missingFields
                    });
                }
            }

            return new CsvValidationReportDto
            {
                TotalRecords = document.Rows.Count,
                ValidCount = validRecords.Count,
                FlaggedCount = flaggedRecords.Count,
                ValidRecords = validRecords,
                FlaggedRecords = flaggedRecords
            };
        }

        private static async Task<string> ReadStreamAsTextAsync(Stream stream)
        {
            stream.Position = 0;
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var text = await reader.ReadToEndAsync();
            stream.Position = 0;
            return text;
        }

        private static CsvDocument ParseCsv(string csvText)
        {
            var lines = csvText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToArray();

            if (lines.Length == 0)
            {
                return new CsvDocument(new List<string>(), new List<Dictionary<string, string>>());
            }

            var headers = SplitCsvLine(lines[0]);
            var rows = new List<Dictionary<string, string>>();

            for (var i = 1; i < lines.Length; i++)
            {
                var values = SplitCsvLine(lines[i]);
                var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var columnIndex = 0; columnIndex < headers.Count; columnIndex++)
                {
                    var header = headers[columnIndex];
                    row[header] = columnIndex < values.Count ? values[columnIndex] : string.Empty;
                }

                rows.Add(row);
            }

            return new CsvDocument(headers, rows);
        }

        private static IReadOnlyList<string> SplitCsvLine(string line)
        {
            var columns = new List<string>();
            var current = new StringBuilder();
            var inQuotes = false;

            for (var index = 0; index < line.Length; index++)
            {
                var character = line[index];

                if (character == '"')
                {
                    if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                    {
                        current.Append('"');
                        index++;
                        continue;
                    }

                    inQuotes = !inQuotes;
                    continue;
                }

                if (character == ',' && !inQuotes)
                {
                    columns.Add(current.ToString().Trim());
                    current.Clear();
                    continue;
                }

                current.Append(character);
            }

            columns.Add(current.ToString().Trim());
            return columns;
        }

        private static string NormalizeHeader(string header)
        {
            return header?.Trim().ToLowerInvariant() ?? string.Empty;
        }

        private static bool IsValidValue(string value, string fieldType)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            switch (fieldType?.Trim().ToLowerInvariant())
            {
                case "date":
                    return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
                case "number":
                case "numeric":
                case "amount":
                    return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
                default:
                    return true;
            }
        }

        private sealed record CsvDocument(IReadOnlyList<string> Headers, IReadOnlyList<Dictionary<string, string>> Rows);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using LetterGeneratorApp.Data;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public class TemplateService : ITemplateService
    {
        private readonly ApplicationDbContext _context;
        private readonly Microsoft.AspNetCore.Hosting.IWebHostEnvironment _env;

        public TemplateService(ApplicationDbContext context, Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<List<Template>> GetAllTemplatesAsync()
        {
            return await _context.Templates.Include(t => t.AcroFields).ToListAsync();
        }

        public async Task<Template?> GetTemplateByIdAsync(int id)
        {
            return await _context.Templates
                .Include(t => t.AcroFields)
                .FirstOrDefaultAsync(t => t.TemplateId == id);
        }

        public async Task<Template> CreateTemplateAsync(Template template)
        {
            _context.Templates.Add(template);
            await _context.SaveChangesAsync();
            return template;
        }

        public async Task<Template?> RenameTemplateAsync(int id, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("Template name cannot be empty.");

            var template = await _context.Templates.FindAsync(id);
            if (template == null) return null;

            template.Name = newName.Trim();
            template.LastModified = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return template;
        }

        public async Task DeleteTemplateAsync(int id)
        {
            var template = await _context.Templates.FindAsync(id);
            if (template != null)
            {
                var filePath = ResolvePath(template.FilePath);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                _context.Templates.Remove(template);
                await _context.SaveChangesAsync();
            }
        }

        private string ResolvePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            if (Path.IsPathRooted(path)) return path;
            var trimmed = path.Replace("\\", "/");
            if (trimmed.StartsWith("wwwroot/", System.StringComparison.OrdinalIgnoreCase) || trimmed.Equals("wwwroot", System.StringComparison.OrdinalIgnoreCase))
            {
                var rel = trimmed.Substring("wwwroot".Length).TrimStart('/','\\');
                return Path.Combine(_env.WebRootPath, rel);
            }
            return Path.Combine(_env.WebRootPath, path);
        }
    }
}

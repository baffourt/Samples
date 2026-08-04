using Microsoft.EntityFrameworkCore;
using LetterGenerator.Core.Entities;

namespace LetterGenerator.Infrastructure.Data
{
    public class LetterGeneratorDbContext : DbContext
    {
        public LetterGeneratorDbContext(DbContextOptions<LetterGeneratorDbContext> options)
            : base(options)
        {
        }

        public DbSet<LetterTemplate> LetterTemplates { get; set; } = null!;
        public DbSet<TemplateAsset> TemplateAssets { get; set; } = null!;
        public DbSet<TemplateField> TemplateFields { get; set; } = null!;
        public DbSet<CustomFieldDefinition> CustomFieldDefinitions { get; set; } = null!;
        public DbSet<GeneratedLetterLog> GeneratedLetterLogs { get; set; } = null!;
        public DbSet<BatchJob> BatchJobs { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<LetterTemplate>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.ProgramType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.BodyHtml).IsRequired();
                entity.Property(e => e.BaseCss).IsRequired(false);
                entity.Property(e => e.DefaultHeaderLogoUrl).HasMaxLength(2048);
                entity.Property(e => e.DefaultSignatureImageUrl).HasMaxLength(2048);
                entity.Property(e => e.DefaultSignatoryName).HasMaxLength(150);
                entity.Property(e => e.DefaultSignatoryTitle).HasMaxLength(150);
            });

            modelBuilder.Entity<TemplateAsset>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
                entity.Property(e => e.AssetType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Url).IsRequired().HasMaxLength(2048);
                entity.Property(e => e.FileKey).HasMaxLength(500);
                entity.Property(e => e.ProgramType).HasMaxLength(50);

                entity.HasOne(e => e.LetterTemplate)
                    .WithMany(t => t.AssociatedAssets)
                    .HasForeignKey(e => e.LetterTemplateId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.LetterTemplateId);
            });

            modelBuilder.Entity<TemplateField>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FieldName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Label).IsRequired().HasMaxLength(200);
                entity.Property(e => e.FieldType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.IsRequired).IsRequired();
                entity.Property(e => e.CsvColumnName).HasMaxLength(200).IsRequired(false);
                entity.Property(e => e.DisplayOrder).IsRequired();

                entity.HasOne(e => e.LetterTemplate)
                    .WithMany(t => t.TemplateFields)
                    .HasForeignKey(e => e.LetterTemplateId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.LetterTemplateId);
            });

            modelBuilder.Entity<CustomFieldDefinition>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FieldName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Label).IsRequired().HasMaxLength(200);
                entity.Property(e => e.FieldType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.PageNumber).IsRequired();
                entity.Property(e => e.X).IsRequired();
                entity.Property(e => e.Y).IsRequired();
                entity.Property(e => e.Width).IsRequired();
                entity.Property(e => e.Height).IsRequired();
                entity.Property(e => e.FontSize).IsRequired();
                entity.Property(e => e.FontFamily).HasMaxLength(100).IsRequired(false);
                entity.Property(e => e.TextAlignment).IsRequired().HasMaxLength(20);
                entity.Property(e => e.TextColor).HasMaxLength(20).IsRequired(false);
                entity.Property(e => e.IsRequired).IsRequired();
                entity.Property(e => e.CsvColumnName).HasMaxLength(200).IsRequired(false);
                entity.Property(e => e.DisplayOrder).IsRequired();

                entity.HasOne(e => e.LetterTemplate)
                    .WithMany(t => t.CustomFieldDefinitions)
                    .HasForeignKey(e => e.LetterTemplateId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.LetterTemplateId);
            });

            modelBuilder.Entity<BatchJob>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.LetterTemplateId).IsRequired();
                entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(150);
                entity.Property(e => e.OutputMode).IsRequired().HasMaxLength(50);
                entity.Property(e => e.TotalRecords).IsRequired();
                entity.Property(e => e.CompletedRecords).IsRequired();
                entity.Property(e => e.FailedRecords).IsRequired();
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
                entity.Property(e => e.ResultLocation).HasMaxLength(2048);
                entity.Property(e => e.ErrorDetails).HasMaxLength(2000);

                entity.HasOne(e => e.LetterTemplate)
                    .WithMany(t => t.BatchJobs)
                    .HasForeignKey(e => e.LetterTemplateId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.LetterTemplateId);
                entity.HasIndex(e => e.CreatedBy);
            });

            modelBuilder.Entity<GeneratedLetterLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RecipientId).IsRequired().HasMaxLength(100);
                entity.Property(e => e.RecipientName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.RecipientEmail).IsRequired().HasMaxLength(256);
                entity.Property(e => e.CompiledHtml).IsRequired();
                entity.Property(e => e.PdfStorageUrl).HasMaxLength(2048);
                entity.Property(e => e.GeneratedBy).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);

                entity.HasOne(e => e.LetterTemplate)
                    .WithMany(t => t.GeneratedLogs)
                    .HasForeignKey(e => e.LetterTemplateId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.LetterTemplateId);
                entity.HasIndex(e => e.RecipientId);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(150);
                entity.Property(e => e.ActivityType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Subject).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Details).IsRequired();
                entity.Property(e => e.Timestamp).IsRequired();
            });
        }
    }
}

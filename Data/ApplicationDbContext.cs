using Microsoft.EntityFrameworkCore;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Template> Templates { get; set; }
        public DbSet<AcroField> AcroFields { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Template>(entity =>
            {
                entity.HasKey(t => t.TemplateId);
                entity.Property(t => t.Name).IsRequired().HasMaxLength(200);
                entity.Property(t => t.FilePath).IsRequired().HasMaxLength(500);
            });

            modelBuilder.Entity<AcroField>(entity =>
            {
                entity.HasKey(f => f.FieldId);
                entity.Property(f => f.FieldName).IsRequired().HasMaxLength(200);
                entity.Property(f => f.DisplayName).IsRequired().HasMaxLength(200);
                entity.Property(f => f.FieldType).IsRequired().HasMaxLength(50);
                
                entity.HasOne(f => f.Template)
                      .WithMany(t => t.AcroFields)
                      .HasForeignKey(f => f.TemplateId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}

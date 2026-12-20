using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Infrastructure.Persistence.Context
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public required DbSet<Url> Urls { get; set; }
        public required DbSet<User> Users { get; set; }
        public required DbSet<Analytic> Analytics { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasKey(u => u.Id);
            modelBuilder.Entity<User>().HasIndex(u => u.EmailId).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.EmailId).HasMaxLength(320);

            modelBuilder.Entity<Url>().HasKey(u => u.Id);
            modelBuilder.Entity<Url>().HasIndex(u => u.ShortCode).IsUnique();
            modelBuilder.Entity<Url>().Property(u => u.Id).ValueGeneratedNever();
            modelBuilder.Entity<Url>().Property(u => u.ShortCode).HasMaxLength(32);
            modelBuilder.Entity<Url>().Property(u => u.LongUrl).HasMaxLength(2048);

            modelBuilder.Entity<Analytic>().HasKey(a => a.Id);
            modelBuilder.Entity<Analytic>().HasIndex(a => new { a.UrlId, a.ClickedAt });

            modelBuilder.Entity<User>()
                .HasMany(u => u.Urls)
                .WithOne(u => u.CreatedBy)
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Url>()
                .HasMany(u => u.Analytics)
                .WithOne(a => a.Url)
                .HasForeignKey(a => a.UrlId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

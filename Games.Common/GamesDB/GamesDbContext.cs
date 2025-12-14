using Games.Common.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Games.Common.GamesDB
{

    public class GamesDbContext : DbContext
    {
        public DbSet<Fetch> Fetches { get; set; }
        public DbSet<GameWithGlobalId> Games { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                var runDir = AppDomain.CurrentDomain.BaseDirectory; //e.g. Games.Parsing/bin/Debug/net8.0
                var solutionDir = Path.GetFullPath(Path.Combine(runDir, "..", "..", "..", ".."));
                
                var dbPath = Path.Combine(solutionDir, "Games.Common", "GamesDb", "games.db");
                //Console.WriteLine($"Database Path: {dbPath}");

                optionsBuilder.UseSqlite($"Data Source={dbPath};Command Timeout=60");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Fetch>()
                .Property(f => f.Scraper)
                .HasColumnName("ScraperId"); // Maps the property as int to a column with "Id" suffix

            modelBuilder.Entity<GameWithGlobalId>()
                .ToTable("Games");
            
            modelBuilder.Entity<GameWithGlobalId>()
                .Property(g => g.Sport)
                .HasColumnName("SportId");
        }
    }
}

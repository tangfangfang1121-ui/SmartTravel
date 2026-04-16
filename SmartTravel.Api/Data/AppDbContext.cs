using Microsoft.EntityFrameworkCore;
using SmartTravel.Shared.Entities; // Reference the entities we defined earlier

namespace SmartTravel.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Define tables in database
        public DbSet<User> Users { get; set; }
        public DbSet<Itinerary> Itineraries { get; set; }
        public DbSet<RoutePoint> RoutePoints { get; set; }

        // [New] Favorite locations table
        public DbSet<FavoriteLocation> FavoriteLocations { get; set; }

        public DbSet<FavoriteFolder> FavoriteFolders { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 映射到全小写的数据库表名，解决 PostgreSQL 大小写敏感问题
            modelBuilder.Entity<FavoriteFolder>().ToTable("favoritefolders");
            modelBuilder.Entity<FavoriteLocation>().ToTable("favoritelocations");

            // 配置 FavoriteFolder 与 FavoriteLocation 的一对多关系
            modelBuilder.Entity<FavoriteFolder>()
                .HasMany(f => f.Locations)
                .WithOne(l => l.Folder)
                .HasForeignKey(l => l.FavoriteFolderId)
                .OnDelete(DeleteBehavior.Cascade);

            // 设置索引防止重复收藏
            modelBuilder.Entity<FavoriteLocation>()
                .HasIndex(f => new { f.UserId, f.PlaceId, f.FolderName })
                .IsUnique();

            modelBuilder.Entity<FavoriteFolder>(entity =>
            {
                entity.ToTable("favoritefolders");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.UserId).HasColumnName("userid");
                entity.Property(e => e.Name).HasColumnName("name"); // 强制匹配小写
            });

            // 现有的 Itinerary 配置
            modelBuilder.Entity<Itinerary>()
                .HasMany(i => i.Points)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
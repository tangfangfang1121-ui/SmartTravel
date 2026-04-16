using System.ComponentModel.DataAnnotations;

namespace SmartTravel.Shared.Entities
{
    public class Itinerary
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = "My New Trip";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Associated User ID
        public Guid UserId { get; set; }

        // Navigation property: An itinerary contains multiple points
        // Points here corresponds to the configuration in AppDbContext
        public List<RoutePoint> Points { get; set; } = new();
    }
}
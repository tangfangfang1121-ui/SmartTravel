using System.ComponentModel.DataAnnotations;

namespace SmartTravel.Shared.Entities
{
    public class RoutePoint
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        public string PlaceName { get; set; } = string.Empty;

        // Geographic coordinates
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        // Visit order (determined by your route optimization algorithm)
        public int SequenceOrder { get; set; }

        // ID of the itinerary it belongs to
        public Guid ItineraryId { get; set; }
    }
}
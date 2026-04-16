using System.ComponentModel.DataAnnotations;

namespace SmartTravel.Shared.Entities
{
    public class User
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        // Default preference: 1-Fastest, 2-Best Scenery, 3-Least Walking
        public int DefaultPreference { get; set; } = 1;
    }
}
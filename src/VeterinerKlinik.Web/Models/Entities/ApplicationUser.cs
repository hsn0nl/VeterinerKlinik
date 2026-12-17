using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Sistemdeki kullanıcıları (Admin, Veteriner, Üye/Hayvan Sahibi) temsil eder.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public Veterinarian? VeterinarianProfile { get; set; }
    public ICollection<McpApiToken> McpApiTokens { get; set; } = new List<McpApiToken>();
}

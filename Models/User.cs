using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class User
{
    public int Id { get; set; }
    
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    public string Password { get; set; } = string.Empty; // Storing plain text for MVP/Demo purposes only
    
    public string FullName { get; set; } = string.Empty;

    public bool IsAdmin { get; set; } = false;
}

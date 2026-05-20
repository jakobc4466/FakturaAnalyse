using System.ComponentModel.DataAnnotations;

namespace FakturaAutomation.Web.Models
{
    /// <summary>
    /// Represents UserLoginModel.
    /// </summary>
    public class UserLoginModel
    {
        [Required(ErrorMessage = "Brugernavn skal udfyldes")]
        [MinLength(3, ErrorMessage = "Brugernavn skal være mindst 3 tegn")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adgangskode skal udfyldes")]
        [MinLength(3, ErrorMessage = "Adgangskoden skal være mindst 3 tegn")]
        public string Password { get; set; } = string.Empty;
    }
}

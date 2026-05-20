using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
// Umut
namespace FakturaAutomation.Infrastructure.Persistence.Entities
{
    /// <summary>
    /// Represents UserEntity.
    /// </summary>
    public class UserEntity
    {
        [Key]
        public int Id { get; set; }


        [Required(ErrorMessage = "Brugernavn skal udfyldes")]
        [MinLength(3, ErrorMessage = "Brugernavn skal være mindst 3 tegn")]
        public string Username { get; set; } = string.Empty;



        [Required(ErrorMessage = "Adgangskode skal udfyldes")]
        [MinLength(3, ErrorMessage = "Adgangskoden skal være mindst 3 tegn")]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Gentag adgangskode skal udfyldes")]
        [Compare("Password", ErrorMessage = "Adgangskoderne stemmer ikke overens")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

using System.ComponentModel.DataAnnotations;

namespace AnimalRegistry.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address format.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }

        // --- Nowe pola dla profilu hodowcy ---

        [Required(ErrorMessage = "The name is required.")]
        [Display(Name = "Name")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "The last name is required.")]
        [Display(Name = "Surname")]
        public string LastName { get; set; }

        //[Required(ErrorMessage = "Address is required.")]
        //[Display(Name = "Adres zamieszkania / Siedziby")]
        //public string Address { get; set; }
    }
}

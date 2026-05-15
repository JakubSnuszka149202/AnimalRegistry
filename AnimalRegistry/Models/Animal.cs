using System.ComponentModel.DataAnnotations;

namespace AnimalRegistry.Models
{
    public enum AnimalStatus
    {
        [Display(Name = "Waiting")]
        Waiting = 0,
        [Display(Name = "Approved")]
        Approved = 1,
        [Display(Name = "Archived")]
        Archived = 2
    }

    public class Animal
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Genre is required")]
        [Display(Name = "Animal species")]
        public string Species { get; set; }

        [Required(ErrorMessage = "Date of birth is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of birth")]
        public DateTime DateOfBirth { get; set; } = DateTime.Now;

        [Display(Name = "Date of death")]
        [DataType(DataType.Date)]
        public DateTime? DateOfDeath { get; set; }

        [Required(ErrorMessage = "The identification number is required")]
        [Display(Name = "Identification number (Chip/Earring)")]
        public string IdentificationNumber { get; set; }

        //[Required(ErrorMessage = "Kraj pochodzenia jest wymagany")]
        //[Display(Name = "Kraj pochodzenia")]
        //public string CountryOfOrigin { get; set; }

        //[Display(Name = "Źródło pochodzenia")]
        //public string? Source { get; set; }

        //[Display(Name = "Cel przetrzymywania")]
        //public string? Purpose { get; set; }

        [Display(Name = "PDF documentation")]
        public string? VeterinaryCertificateUrl { get; set; }

        [Display(Name = "Status")]
        public AnimalStatus Status { get; set; } = AnimalStatus.Waiting;

        public string? OwnerId { get; set; }
        public ApplicationUser? Owner { get; set; }

        public ICollection<AnimalHistory>? History { get; set; } = new List<AnimalHistory>();
    }
}
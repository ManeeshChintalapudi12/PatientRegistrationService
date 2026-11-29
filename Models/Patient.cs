using System.ComponentModel.DataAnnotations;

namespace PatientRegistrationService.Models
{
    public class Patient : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100, ErrorMessage = "First name must be at most 100 characters.")]
        public string? FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100, ErrorMessage = "Last name must be at most 100 characters.")]
        public string? LastName { get; set; }

        public DateTime DateOfBirth { get; set; }
        public string? Insurance { get; set; }

        public long Phone { get; set; }

        public string? StreetAddress { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? ZipCode { get; set; }
        public string? Country { get; set; }

        public string? SelectGender { get; set; }

        public List<string>? MedicalHistory { get; set; }

        public string? MaritalStatus { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // A missing date of birth binds as DateTime.MinValue; reject it
            // along with future dates so incomplete registrations are caught
            // before they reach the database.
            if (DateOfBirth < new DateTime(1900, 1, 1) || DateOfBirth > DateTime.Today)
            {
                yield return new ValidationResult(
                    "Date of birth must be between 1900-01-01 and today.",
                    new[] { nameof(DateOfBirth) });
            }
        }
    }
}

using System.ComponentModel.DataAnnotations;

namespace AdamsScienceHub.Models;

public class AcademicProfileInput
{
    [Required]
    public string? AcademicLevel { get; set; }

    [Required]
    public string? IntendedCourse { get; set; }

    [Required]
    public string? InstitutionName { get; set; }

    [Required]
    public string? InstitutionType { get; set; }
}

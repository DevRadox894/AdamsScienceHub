namespace AdamsScienceHub.Models;

public static class AcademicCatalog
{
    public static readonly string[] Levels = { "SS1", "SS2", "SS3", "UTME candidate", "100 level" };

    // Science-focused starting catalog. The Other option keeps the profile open to every Nigerian programme.
    public static readonly string[] Courses =
    {
        "Medicine and Surgery", "Nursing Science", "Pharmacy", "Dentistry", "Medical Laboratory Science",
        "Physiotherapy", "Radiography", "Optometry", "Anatomy", "Physiology", "Public Health",
        "Engineering", "Computer Science", "Information Technology", "Software Engineering",
        "Biochemistry", "Microbiology", "Biotechnology", "Chemistry", "Physics", "Mathematics",
        "Statistics", "Geology", "Environmental Science", "Agriculture", "Food Science and Technology",
        "Science Education", "Other science course"
    };

    public static readonly string[] InstitutionTypes = { "University", "Polytechnic", "College of Education", "Other tertiary institution" };

    // Searchable starter list covering federal, state, private, polytechnic and college options.
    public static readonly string[] Institutions =
    {
        "University of Lagos", "University of Ibadan", "University of Nigeria, Nsukka", "Ahmadu Bello University",
        "Obafemi Awolowo University", "University of Benin", "University of Ilorin", "University of Port Harcourt",
        "Federal University of Technology, Akure", "Federal University of Technology, Minna",
        "Federal University of Technology, Owerri", "Federal University of Agriculture, Abeokuta",
        "Federal University of Agriculture, Makurdi", "Nnamdi Azikiwe University", "University of Abuja",
        "Lagos State University", "Olabisi Onabanjo University", "Rivers State University", "University of Uyo",
        "Covenant University", "Babcock University", "Afe Babalola University", "Redeemer's University",
        "Bells University of Technology", "Yaba College of Technology", "Federal Polytechnic, Ilaro",
        "Federal Polytechnic, Ado-Ekiti", "Federal Polytechnic, Ede", "Auchi Polytechnic", "The Polytechnic, Ibadan",
        "Kaduna Polytechnic", "Kwara State Polytechnic", "Lagos State Polytechnic", "Other institution"
    };

    public static string[] RecommendedSubjects(string? course)
    {
        var name = course?.ToLowerInvariant() ?? string.Empty;
        if (name.Contains("medicine") || name.Contains("nursing") || name.Contains("pharmacy") || name.Contains("dentistry") || name.Contains("physiotherapy") || name.Contains("radiography") || name.Contains("optometry") || name.Contains("medical"))
            return new[] { "Biology", "Chemistry", "Physics" };
        if (name.Contains("engineering") || name.Contains("computer") || name.Contains("software") || name.Contains("information technology") || name.Contains("physics") || name.Contains("mathematics") || name.Contains("statistics"))
            return new[] { "Mathematics", "Physics", "Chemistry" };
        if (name.Contains("agriculture") || name.Contains("food") || name.Contains("environment") || name.Contains("geology") || name.Contains("biochemistry") || name.Contains("microbiology") || name.Contains("biotechnology"))
            return new[] { "Biology", "Chemistry", "Agricultural Science" };
        return new[] { "Mathematics", "Physics", "Chemistry" };
    }
}

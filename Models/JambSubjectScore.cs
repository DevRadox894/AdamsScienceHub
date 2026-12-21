namespace AdamsScienceHub.Models;

public class JambSubjectScore
{
    public string SubjectName { get; set; } = string.Empty;
    public int Correct { get; set; }
    public int Total { get; set; }
    public double Score { get; set; }
}

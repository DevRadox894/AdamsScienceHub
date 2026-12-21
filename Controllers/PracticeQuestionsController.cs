using AdamsScienceHub.Data;
using AdamsScienceHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace AdamsScienceHub.Controllers
{
    public class PracticeQuestionsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public PracticeQuestionsController(ApplicationDbContext db)
        {
            _db = db;
        }

        // SHOW SUBJECTS THAT HAVE QUESTIONS
        public async Task<IActionResult> Subjects()
        {
            var subjects = await _db.Subjects
                .Where(s => _db.Questions.Any(q => q.SubjectId == s.SubjectId))
                .ToListAsync();

            ViewBag.JambSubjects = subjects;

            return View(subjects);
        }

        [HttpGet]
        public async Task<IActionResult> JambMock()
        {
            var available = await _db.Subjects.Where(s => _db.Questions.Any(q => q.SubjectId == s.SubjectId)).OrderBy(s => s.SubjectName).ToListAsync();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = int.TryParse(userId, out var id) ? await _db.Users.FindAsync(id) : null;
            var recommendedNames = AcademicCatalog.RecommendedSubjects(user?.IntendedCourse);
            ViewBag.RecommendedNames = recommendedNames;
            ViewBag.Course = user?.IntendedCourse;
            return View(available);
        }

        [HttpPost]
        public async Task<IActionResult> StartJambMock(List<int>? subjectIds)
        {
            var selectedScience = subjectIds?.Distinct().ToList() ?? new List<int>();
            if (selectedScience.Count != 3)
            {
                TempData["Error"] = "Choose exactly three science subjects for the mock.";
                return RedirectToAction(nameof(JambMock));
            }

            var english = await _db.Subjects.FirstOrDefaultAsync(s => s.SubjectName.ToLower().Contains("english"));
            if (english == null)
            {
                TempData["Error"] = "English Language is not available yet. Please contact the administrator.";
                return RedirectToAction(nameof(JambMock));
            }

            var subjectPlan = new List<(Subject Subject, int Required)>
            {
                (english, 60)
            };

            var scienceSubjects = await _db.Subjects
                .Where(s => selectedScience.Contains(s.SubjectId) && s.SubjectId != english.SubjectId)
                .ToListAsync();

            foreach (var subjectId in selectedScience.Where(id => id != english.SubjectId))
            {
                var subject = scienceSubjects.FirstOrDefault(s => s.SubjectId == subjectId);
                if (subject != null)
                    subjectPlan.Add((subject, 40));
            }

            if (subjectPlan.Count != 4)
            {
                TempData["Error"] = "One of the selected subjects could not be found. Please choose the subjects again.";
                return RedirectToAction(nameof(JambMock));
            }

            var random = new Random();
            var examQuestions = new List<Question>();
            var missing = new List<string>();
            foreach (var (subject, required) in subjectPlan)
            {
                var subjectQuestions = await _db.Questions
                    .Where(q => q.SubjectId == subject.SubjectId)
                    .ToListAsync();

                if (subjectQuestions.Count < required)
                {
                    missing.Add($"{subject.SubjectName}: {subjectQuestions.Count}/{required}");
                    continue;
                }

                var selectedQuestions = subjectQuestions.OrderBy(_ => random.Next()).Take(required).ToList();
                foreach (var question in selectedQuestions)
                    question.Subject = subject;
                examQuestions.AddRange(selectedQuestions);
            }

            if (missing.Any())
            {
                TempData["Error"] = "This full JAMB mock needs 60 English questions and 40 questions per other subject. Missing: " + string.Join(", ", missing);
                return RedirectToAction(nameof(JambMock));
            }

            ViewBag.SubjectLabel = "JAMB Mock · 4 Subjects";
            ViewBag.TimeLimit = 120;
            ViewBag.Subject = null;
            ViewBag.ExamMode = "JAMB";
            return View("JambExam", examQuestions);
        }

        // QUIZ SETTINGS PAGE
        public IActionResult Configure(int subjectId)
        {
            var subject = _db.Subjects.Find(subjectId);
            if (subject == null) return NotFound();

            ViewBag.Subject = subject;
            return View();
        }

        // START QUIZ
        [HttpPost]
        public IActionResult StartQuiz(int subjectId, int limit = 15, int count = 15)
        {
            var random = new Random();
            var questions = _db.Questions
                .Where(q => q.SubjectId == subjectId)
                .AsEnumerable()
                .OrderBy(q => random.Next())
                .Take(count)
                .ToList();

            if (!questions.Any())
            {
                TempData["Error"] = "No questions available for this subject.";
                return RedirectToAction("Subjects");
            }

            var subject = _db.Subjects.Find(subjectId);
            if (subject == null)
            {
                return NotFound(); // or redirect to subjects page
            }

            ViewBag.Subject = subject;
            ViewBag.TimeLimit = limit;
           


            return View(questions);
        }


        // SUBMIT
        [HttpPost]
        public IActionResult SubmitQuiz(List<int> QuestionIds, List<string>? UserAnswers, int timeUsedSeconds)
        {
            if (QuestionIds == null || !QuestionIds.Any())
                return RedirectToAction("Subjects");

            UserAnswers ??= new List<string>();

            int score = 0;
            int total = QuestionIds.Count;

            // Calculate score
            for (int i = 0; i < total; i++)
            {
                string? answer = (i < UserAnswers.Count) ? UserAnswers[i] : null;
                var question = _db.Questions.Find(QuestionIds[i]);
                if (question != null && answer == question.CorrectAnswer)
                    score++;
            }

            var submittedQuestions = _db.Questions
                .Include(q => q.Subject)
                .Where(q => QuestionIds.Contains(q.QuestionId))
                .ToList();
            var isJamb = Request.Form["ExamMode"] == "JAMB";
            double percentage = total == 0 ? 0 : (score * 100.0 / total);

            if (isJamb)
            {
                ViewBag.IsJamb = true;
                ViewBag.JambTotalScore = submittedQuestions
                    .GroupBy(q => q.SubjectId)
                    .Sum(group =>
                    {
                        var correct = group.Count(q =>
                        {
                            var index = QuestionIds.IndexOf(q.QuestionId);
                            return index >= 0 && index < UserAnswers.Count && UserAnswers[index] == q.CorrectAnswer;
                        });
                        return correct * 100.0 / group.Count();
                    });
                ViewBag.JambSubjectScores = submittedQuestions
                    .GroupBy(q => q.SubjectId)
                    .Select(group =>
                    {
                        var correct = group.Count(q =>
                        {
                            var index = QuestionIds.IndexOf(q.QuestionId);
                            return index >= 0 && index < UserAnswers.Count && UserAnswers[index] == q.CorrectAnswer;
                        });
                        return new JambSubjectScore
                        {
                            SubjectName = group.First().Subject?.SubjectName ?? "Subject",
                            Correct = correct,
                            Total = group.Count(),
                            Score = correct * 100.0 / group.Count()
                        };
                    })
                    .ToList();
            }

            ViewBag.Score = score;
            ViewBag.Total = total;
            ViewBag.CorrectCount = score;
            ViewBag.WrongCount = total - score;
            ViewBag.PerformanceMessage =
                percentage == 100 ? "Perfect Score! Absolute mastery!" :
                percentage >= 75 ? "Great job! Strong performance!" :
                percentage >= 50 ? "Good effort! Keep improving!" :
                "Keep practicing! You’ll improve!";

            // --- Save quiz result to database ---
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdString))
            {
                // Log production issue
                Console.WriteLine("SubmitQuiz failed: UserIdString is null. User may not be logged in.");
                TempData["Error"] = "You must be logged in to save your quiz.";
                return View("Result");
            }

            if (!int.TryParse(userIdString, out int userId))
            {
                Console.WriteLine($"SubmitQuiz failed: UserIdString is not a valid integer ({userIdString}).");
                TempData["Error"] = "User ID invalid. Contact support.";
                return View("Result");
            }

            var user = _db.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                Console.WriteLine($"SubmitQuiz failed: No user found with ID {userId}.");
                TempData["Error"] = "User not found in the database.";
                return View("Result");
            }

            if (QuestionIds.Any())
            {
                var firstQuestion = _db.Questions
                    .Include(q => q.Subject)
                    .FirstOrDefault(q => q.QuestionId == QuestionIds.First());

                string subjectName = firstQuestion?.Subject?.SubjectName ?? "Unknown";

                var result = new QuizResult
                {
                    UserId = user.Id,
                    SubjectName = subjectName,
                    Score = percentage,
                    TotalQuestions = total,
                    CorrectAnswers = score,
                    WrongAnswers = total - score,
                    TimeSpent = TimeSpan.FromSeconds(timeUsedSeconds).ToString(@"hh\:mm\:ss"),
                    DateTaken = DateTime.UtcNow // Use UTC for production
                };

                try
                {
                    _db.QuizResults.Add(result);
                    _db.SaveChanges();
                }
                catch (DbUpdateException dbEx)
                {
                    Console.WriteLine("Error saving QuizResult: " + (dbEx.InnerException?.Message ?? dbEx.Message));
                    TempData["Error"] = "An error occurred while saving your quiz. Please try again later.";
                }
            }

            // Save for Review
            HttpContext.Session.SetString("QuestionIds", JsonSerializer.Serialize(QuestionIds));
            HttpContext.Session.SetString("UserAnswers", JsonSerializer.Serialize(UserAnswers));

            return View("Result");
        }


        // REVIEW QUIZ
        public IActionResult Review()
        {
            var questionIdsJson = HttpContext.Session.GetString("QuestionIds");
            var userAnswersJson = HttpContext.Session.GetString("UserAnswers");

            if (string.IsNullOrEmpty(questionIdsJson) || string.IsNullOrEmpty(userAnswersJson))
                return RedirectToAction("Subjects");

            var questionIds = JsonSerializer.Deserialize<List<int>>(questionIdsJson) ?? new List<int>();
            var userAnswers = JsonSerializer.Deserialize<List<string>>(userAnswersJson) ?? new List<string>();

            // Fetch questions in the original order
            var questions = _db.Questions
                .Where(q => questionIds.Contains(q.QuestionId))
                .ToList()
                .OrderBy(q => questionIds.IndexOf(q.QuestionId))
                .ToList();

            ViewBag.UserAnswers = userAnswers; // pass answers separately

            return View(questions); // still List<Question>
        }



    }
}

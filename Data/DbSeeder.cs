using AdamsScienceHub.Models;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace AdamsScienceHub.Data
{
    public static class DbSeeder
    {
        public static void EnsureEnglishLanguage(ApplicationDbContext context)
        {
            var subject = context.Subjects.FirstOrDefault(s =>
                s.SubjectName.ToLower() == "english language" ||
                s.SubjectName.ToLower() == "use of english");

            if (subject == null)
            {
                subject = new Subject { SubjectName = "English Language" };
                context.Subjects.Add(subject);
                context.SaveChanges();
            }

            // These are original starter practice questions, not claimed past-exam questions.
            var starterQuestions = new[]
            {
                new Question { QuestionText = "Choose the word nearest in meaning to 'brief'.", OptionA = "Short", OptionB = "Loud", OptionC = "Bright", OptionD = "Heavy", CorrectAnswer = "A" },
                new Question { QuestionText = "Select the correctly punctuated sentence.", OptionA = "After school, Ada went home.", OptionB = "After school Ada, went home.", OptionC = "After, school Ada went home.", OptionD = "After school Ada went, home.", CorrectAnswer = "A" },
                new Question { QuestionText = "What is the opposite of 'ancient'?", OptionA = "Old", OptionB = "Modern", OptionC = "Historic", OptionD = "Former", CorrectAnswer = "B" },
                new Question { QuestionText = "Choose the correct option: The students ___ preparing for the examination.", OptionA = "is", OptionB = "was", OptionC = "are", OptionD = "be", CorrectAnswer = "C" },
                new Question { QuestionText = "Identify the noun in this sentence: The teacher explained the lesson.", OptionA = "explained", OptionB = "the", OptionC = "teacher", OptionD = "lesson", CorrectAnswer = "C" },
                new Question { QuestionText = "Choose the correct spelling.", OptionA = "Accomodation", OptionB = "Accommodation", OptionC = "Acommodation", OptionD = "Accommmodation", CorrectAnswer = "B" },
                new Question { QuestionText = "Complete the sentence: If I had known, I ___ have told you.", OptionA = "will", OptionB = "would", OptionC = "shall", OptionD = "can", CorrectAnswer = "B" },
                new Question { QuestionText = "Which word is an adjective in this sentence: The careful student checked the answer.", OptionA = "student", OptionB = "checked", OptionC = "careful", OptionD = "answer", CorrectAnswer = "C" },
                new Question { QuestionText = "Choose the word that rhymes with 'light'.", OptionA = "late", OptionB = "let", OptionC = "lute", OptionD = "might", CorrectAnswer = "D" },
                new Question { QuestionText = "Select the correct plural form of 'analysis'.", OptionA = "analysises", OptionB = "analysis", OptionC = "analyses", OptionD = "analysies", CorrectAnswer = "C" }
            };

            var existing = context.Questions
                .Where(q => q.SubjectId == subject.SubjectId)
                .Select(q => q.QuestionText)
                .ToHashSet();

            foreach (var question in starterQuestions.Where(q => !existing.Contains(q.QuestionText)))
            {
                question.SubjectId = subject.SubjectId;
                context.Questions.Add(question);
            }

            context.SaveChanges();
        }

        public static void SeedAdmin(ApplicationDbContext context)
        {
            // If admin already exists, do nothing
            if (context.Users.Any(u => u.Role == "Admin"))
                return;

            var admin = new User
            {
                FullName = "Adams Rasheed O",
                Email = "adamsrasheed44@gmail.com",
                PasswordHash = HashPassword("AdamsIsAdmin123"),
                Role = "Admin"
            };

            context.Users.Add(admin);
            context.SaveChanges();
        }

        // SAME hashing logic as AccountController
        private static string HashPassword(string password)
        {
            byte[] salt = new byte[128 / 8];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            var hash = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 10000,
                numBytesRequested: 256 / 8));

            return $"{Convert.ToBase64String(salt)}:{hash}";
        }
    }
}

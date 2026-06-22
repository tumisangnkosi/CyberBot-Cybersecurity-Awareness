using CyberBotWPF.Engine;
using CyberBotWPF.Models;
using Microsoft.Data.SqlClient; // ← CHANGED from MySql.Data.MySqlClient
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace CyberBotWPF
{
    public partial class MainWindow : Window
    {
        private ResponseEngine _engine;
        private MemoryStore _memory = new();

        private bool _nameSet = false;

        private List<CyberTask> tasks = new();
        private List<ActivityLogEntry> activityLog = new();

        private List<QuizQuestion> quizQuestions = new();
        private int currentQuestionIndex = 0;
        private int score = 0;

        // ─────────────────────────────────────────────
        // DB CONNECTION STRING (SQL SERVER)
        // ─────────────────────────────────────────────
        private string connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=cyberbot;Trusted_Connection=True;";

        public MainWindow()
        {
            InitializeComponent();
            LoadTasksFromDatabase();

            _memory = new MemoryStore();
            _engine = new ResponseEngine(_memory);

            VoiceGreeting.OnMessage = DisplayMessage;
            VoiceGreeting.PlayGreeting("Assets/greeting.wav");

            ShowAsciiLogo();

            _ = AskUserName();

            DisplayMessage("CyberBot: Type 'topics' to begin exploring cybersecurity.");

            LoadQuizQuestions();
            DisplayQuestion();
        }

        // ─────────────────────────────────────────────
        // UI OUTPUT
        // ─────────────────────────────────────────────
        private void DisplayMessage(string message)
        {
            ChatbotDisplay.Text += message + Environment.NewLine + Environment.NewLine;
            ChatbotDisplay.ScrollToEnd();
        }

        // ─────────────────────────────────────────────
        // NAME FLOW
        // ─────────────────────────────────────────────
        private async Task AskUserName()
        {
            await Task.Delay(600);
            await TypeBotMessage("Before we start — what is your name?");
        }

        // ─────────────────────────────────────────────
        // SEND BUTTON
        // ─────────────────────────────────────────────
        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            string input = UserInput.Text.Trim();
            UserInput.Clear();

            if (string.IsNullOrWhiteSpace(input))
                return;

            DisplayMessage("You: " + input);

            if (!_nameSet)
            {
                _memory.UserName = input;
                _nameSet = true;
                await TypeBotMessage($"Nice to meet you, {_memory.UserName}! 👋 I'm CyberBot.");
                return;
            }

            HandleNLP(input);
            string processed = PreprocessInput(input);
            string response = _engine.GetResponse(processed);

            if (response == "EXIT")
            {
                await TypeBotMessage("Goodbye! Stay safe online 🛡");
                Application.Current.Shutdown();
                return;
            }

            await TypeBotMessage("CyberBot: " + response);
        }

        // ─────────────────────────────────────────────
        // TYPING EFFECT
        // ─────────────────────────────────────────────
        private async Task TypeBotMessage(string message)
        {
            ChatbotDisplay.Text += "\nCyberBot: ";

            foreach (char c in message)
            {
                ChatbotDisplay.Text += c;
                await Task.Delay(10);
            }

            ChatbotDisplay.Text += "\n\n";
            ChatbotDisplay.ScrollToEnd();
        }

        // ─────────────────────────────────────────────
        // ASCII LOGO
        // ─────────────────────────────────────────────
        private void ShowAsciiLogo()
        {
            string logo =
@"
 ██████╗██╗   ██╗██████╗ ███████╗██████╗ ██████╗  ██████╗ ████████╗
██╔════╝╚██╗ ██╔╝██╔══██╗██╔════╝██╔══██╗██╔══██╗██╔═══██╗╚══██╔══╝
██║      ╚████╔╝ ██████╔╝█████╗  ██████╔╝██████╔╝██║   ██║   ██║   
██║       ╚██╔╝  ██╔══██╗██╔══╝  ██╔══██╗██╔══██╗██║   ██║   ██║   
╚██████╗   ██║   ██████╔╝███████╗██║  ██║██║  ██║╚██████╔╝   ██║   
 ╚═════╝   ╚═╝   ╚═════╝ ╚══════╝╚═╝  ╚═╝╚═╝  ╚═╝ ╚═════╝    ╚═╝   
";
            DisplayMessage("══════════════════════════════════════");
            DisplayMessage("CYBERBOT INITIALISING...");
            DisplayMessage("══════════════════════════════════════");
            DisplayMessage(logo);
            DisplayMessage("🛡 Cybersecurity Awareness Assistant (South Africa)");
            DisplayMessage("💗 Dark Mode • Magenta Theme Active");
            DisplayMessage("══════════════════════════════════════");
        }

        // ─────────────────────────────────────────────
        // KEYWORD SHORTCUTS
        // ─────────────────────────────────────────────
        private string PreprocessInput(string input)
        {
            string lower = input.ToLower().Trim();

            if (lower == "phishing") return "tell me about phishing";
            if (lower == "password") return "tell me about password";
            if (lower == "malware") return "tell me about malware";
            if (lower == "privacy") return "tell me about privacy";
            if (lower == "wifi") return "tell me about wifi";
            if (lower == "ransomware") return "tell me about ransomware";
            if (lower == "scam") return "tell me about phishing";
            if (lower == "tell me phishing") return "tell me about phishing";
            if (lower == "password tips") return "password safety";
            if (lower == "wifi safety") return "public wifi";

            return input;
        }

        // ─────────────────────────────────────────────
        // ACTIVITY LOG
        // ─────────────────────────────────────────────
        private void LogActivity(string description)
        {
            activityLog.Add(new ActivityLogEntry
            {
                Timestamp = DateTime.Now,
                Description = description
            });

            RefreshActivityLog();
        }

        private void RefreshActivityLog()
        {
            ActivityLogListBox.Items.Clear();

            int start = Math.Max(0, activityLog.Count - 10);

            for (int i = start; i < activityLog.Count; i++)
            {
                ActivityLogListBox.Items.Add(activityLog[i]);
            }
        }

        // ─────────────────────────────────────────────
        // TASK: ADD
        // ─────────────────────────────────────────────
        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TaskTitleBox.Text))
            {
                MessageBox.Show("Please enter a task title.");
                return;
            }

            CyberTask task = new CyberTask
            {
                Title = TaskTitleBox.Text,
                Description = TaskDescriptionBox.Text,
                ReminderDate = ReminderDatePicker.SelectedDate,
                IsCompleted = false
            };

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString)) // ← SqlConnection
                {
                    conn.Open();

                    string query = @"INSERT INTO tasks 
                                    (Title, Description, ReminderDate, IsCompleted)
                                    VALUES (@title, @desc, @date, @done)";

                    SqlCommand cmd = new SqlCommand(query, conn); // ← SqlCommand
                    cmd.Parameters.AddWithValue("@title", task.Title);
                    cmd.Parameters.AddWithValue("@desc", task.Description ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@date", task.ReminderDate.HasValue
                        ? (object)task.ReminderDate.Value
                        : DBNull.Value); // ← handles NULL correctly
                    cmd.Parameters.AddWithValue("@done", task.IsCompleted ? 1 : 0); // ← BIT uses 0/1

                    cmd.ExecuteNonQuery();
                }

                LogActivity($"Task saved to DB: {task.Title}");
                LoadTasksFromDatabase();

                // Clear inputs after adding
                TaskTitleBox.Clear();
                TaskDescriptionBox.Clear();
                ReminderDatePicker.SelectedDate = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding task: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────
        // TASK: REFRESH LIST
        // ─────────────────────────────────────────────
        private void RefreshTaskList()
        {
            TaskListBox.Items.Clear();

            foreach (CyberTask task in tasks)
            {
                string status = task.IsCompleted ? "✓ Completed" : "⏳ Pending";
                string reminder = task.ReminderDate.HasValue
                    ? $" | Reminder: {task.ReminderDate.Value:yyyy-MM-dd}"
                    : "";

                TaskListBox.Items.Add($"{task.Title} | {status}{reminder}");
            }
        }

        // ─────────────────────────────────────────────
        // TASK: MARK COMPLETE
        // ─────────────────────────────────────────────
        private void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (TaskListBox.SelectedIndex < 0) return;

            CyberTask task = tasks[TaskListBox.SelectedIndex];

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = "UPDATE tasks SET IsCompleted = 1 WHERE Id = @id";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@id", task.Id);
                    cmd.ExecuteNonQuery();
                }

                LogActivity($"Task marked complete in DB: {task.Title}");
                LoadTasksFromDatabase();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error completing task: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────
        // TASK: DELETE
        // ─────────────────────────────────────────────
        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (TaskListBox.SelectedIndex < 0) return;

            CyberTask task = tasks[TaskListBox.SelectedIndex];

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = "DELETE FROM tasks WHERE Id = @id";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@id", task.Id);
                    cmd.ExecuteNonQuery();
                }

                LogActivity($"Task deleted from DB: {task.Title}");
                LoadTasksFromDatabase();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting task: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────
        // TASK: LOAD FROM DB
        // ─────────────────────────────────────────────
        private void LoadTasksFromDatabase()
        {
            tasks.Clear();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = "SELECT Id, Title, Description, ReminderDate, IsCompleted FROM tasks";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader(); // ← SqlDataReader

                    while (reader.Read())
                    {
                        tasks.Add(new CyberTask
                        {
                            Id = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Description = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            ReminderDate = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                            IsCompleted = reader.GetBoolean(4) // ← BIT reads as bool in SQL Server
                        });
                    }
                }

                RefreshTaskList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading tasks: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────
        // QUIZ BUTTONS
        // ─────────────────────────────────────────────
        private void OptionA_Click(object sender, RoutedEventArgs e) => CheckAnswer(0);
        private void OptionB_Click(object sender, RoutedEventArgs e) => CheckAnswer(1);
        private void OptionC_Click(object sender, RoutedEventArgs e) => CheckAnswer(2);
        private void OptionD_Click(object sender, RoutedEventArgs e) => CheckAnswer(3);

        // ─────────────────────────────────────────────
        // QUIZ QUESTIONS
        // ─────────────────────────────────────────────
        private void LoadQuizQuestions()
        {
            quizQuestions = new List<QuizQuestion>
            {
                new QuizQuestion
                {
                    Question = "What should you do if you receive an email asking for your password?",
                    Options = new[] {"Reply with your password", "Delete the email", "Report it as phishing", "Ignore it"},
                    CorrectAnswer = 2,
                    Explanation = "Reporting phishing emails helps prevent scams and protects other users."
                },
                new QuizQuestion
                {
                    Question = "True or False: Using the same password for all accounts is safe.",
                    Options = new[] {"True", "False", "", ""},
                    CorrectAnswer = 1,
                    Explanation = "If one account is compromised, attackers can access all accounts using the same password."
                },
                new QuizQuestion
                {
                    Question = "What is Two-Factor Authentication (2FA)?",
                    Options = new[] {"A second password", "An extra verification step", "A firewall", "Antivirus software"},
                    CorrectAnswer = 1,
                    Explanation = "2FA adds an additional security layer beyond just a password."
                },
                new QuizQuestion
                {
                    Question = "Which password is strongest?",
                    Options = new[] {"Password123", "John2005", "Qwerty123", "T!g3r#9Xp$L2"},
                    CorrectAnswer = 3,
                    Explanation = "Strong passwords use a combination of letters, numbers, and symbols."
                },
                new QuizQuestion
                {
                    Question = "What is phishing?",
                    Options = new[] {"A fishing hobby", "A cyberattack using fake messages", "A virus", "A firewall"},
                    CorrectAnswer = 1,
                    Explanation = "Phishing tricks users into revealing personal information."
                },
                new QuizQuestion
                {
                    Question = "True or False: Public Wi-Fi is always secure.",
                    Options = new[] {"True", "False", "", ""},
                    CorrectAnswer = 1,
                    Explanation = "Public Wi-Fi can expose your information to attackers."
                },
                new QuizQuestion
                {
                    Question = "What should you do before clicking a link in an email?",
                    Options = new[] {"Click immediately", "Verify the sender", "Forward it", "Ignore all emails"},
                    CorrectAnswer = 1,
                    Explanation = "Always verify the sender and inspect links before clicking."
                },
                new QuizQuestion
                {
                    Question = "What is ransomware?",
                    Options = new[] {"A backup tool", "A type of malware", "A browser", "A VPN"},
                    CorrectAnswer = 1,
                    Explanation = "Ransomware locks or encrypts data until a ransom is paid."
                },
                new QuizQuestion
                {
                    Question = "Which is a sign of a phishing website?",
                    Options = new[] {"HTTPS", "Misspelled URLs", "Company logo", "Fast loading speed"},
                    CorrectAnswer = 1,
                    Explanation = "Many phishing websites use URLs that closely resemble legitimate websites."
                },
                new QuizQuestion
                {
                    Question = "True or False: Software updates improve security.",
                    Options = new[] {"True", "False", "", ""},
                    CorrectAnswer = 0,
                    Explanation = "Updates often fix vulnerabilities discovered by developers."
                },
                new QuizQuestion
                {
                    Question = "What is malware?",
                    Options = new[] {"Security software", "A cybercriminal", "Malicious software", "Cloud storage"},
                    CorrectAnswer = 2,
                    Explanation = "Malware is software designed to harm devices or steal information."
                },
                new QuizQuestion
                {
                    Question = "What should you do if a website asks for unnecessary personal information?",
                    Options = new[] {"Provide everything", "Share fake information", "Be cautious and verify legitimacy", "Ignore security concerns"},
                    CorrectAnswer = 2,
                    Explanation = "Only provide personal information when necessary and on trusted websites."
                },
                new QuizQuestion
                {
                    Question = "Which of the following is safest?",
                    Options = new[] {"Sharing passwords", "Using 2FA", "Writing passwords publicly", "Using one password everywhere"},
                    CorrectAnswer = 1,
                    Explanation = "2FA significantly reduces the risk of unauthorized access."
                },
                new QuizQuestion
                {
                    Question = "What is social engineering?",
                    Options = new[] {"Building websites", "Manipulating people to reveal information", "Programming", "Installing antivirus"},
                    CorrectAnswer = 1,
                    Explanation = "Social engineering targets human behaviour rather than technology."
                },
                new QuizQuestion
                {
                    Question = "What should you do after finishing a cybersecurity quiz?",
                    Options = new[] {"Forget everything", "Apply what you've learned", "Share passwords", "Disable security features"},
                    CorrectAnswer = 1,
                    Explanation = "Cybersecurity knowledge is most valuable when applied in real situations."
                }
            };

            LogActivity("Quiz initialized");
        }

        private void DisplayQuestion()
        {
            if (currentQuestionIndex == 0)
                LogActivity("Quiz started");

            if (currentQuestionIndex >= quizQuestions.Count)
            {
                ShowFinalScore();
                return;
            }

            QuizQuestion q = quizQuestions[currentQuestionIndex];

            QuizQuestionText.Text = q.Question;
            OptionAButton.Content = q.Options[0];
            OptionBButton.Content = q.Options[1];
            OptionCButton.Content = q.Options[2];
            OptionDButton.Content = q.Options[3];
        }

        private void CheckAnswer(int selectedAnswer)
        {
            QuizQuestion q = quizQuestions[currentQuestionIndex];

            if (selectedAnswer == q.CorrectAnswer)
            {
                score++;
                QuizFeedbackText.Text = $"✅ Correct!\n\n{q.Explanation}";
            }
            else
            {
                QuizFeedbackText.Text = $"❌ Incorrect.\n\n{q.Explanation}";
            }

            currentQuestionIndex++;

            Task.Delay(2500).ContinueWith(_ =>
            {
                Dispatcher.Invoke(DisplayQuestion);
            });
        }

        private void ShowFinalScore()
        {
            string message;

            if (score >= 13)
                message = "🏆 Excellent! You're a cybersecurity expert!";
            else if (score >= 9)
                message = "👍 Great job! You have strong cybersecurity awareness.";
            else if (score >= 5)
                message = "📚 Good effort. Keep improving your cybersecurity knowledge.";
            else
                message = "⚠️ Consider learning more cybersecurity basics to stay safe online.";

            QuizQuestionText.Text = $"Quiz Complete!\n\nScore: {score}/{quizQuestions.Count}";
            QuizFeedbackText.Text = message;

            OptionAButton.IsEnabled = false;
            OptionBButton.IsEnabled = false;
            OptionCButton.IsEnabled = false;
            OptionDButton.IsEnabled = false;

            LogActivity($"Quiz completed with score {score}/{quizQuestions.Count}");
        }

        private void RestartQuiz_Click(object sender, RoutedEventArgs e)
        {
            currentQuestionIndex = 0;
            score = 0;
            QuizFeedbackText.Text = "";

            OptionAButton.IsEnabled = true;
            OptionBButton.IsEnabled = true;
            OptionCButton.IsEnabled = true;
            OptionDButton.IsEnabled = true;

            LogActivity("Quiz restarted");
            DisplayQuestion();
        }

        // ─────────────────────────────────────────────
        // NLP
        // ─────────────────────────────────────────────
        private void HandleNLP(string input)
        {
            string text = input.ToLower();

            if (text.Contains("task") ||
                text.Contains("add task") ||
                text.Contains("create task") ||
                text.Contains("i need to remember") ||
                text.Contains("remind me to"))
            {
                TaskTitleBox.Text = ExtractTask(text);
                TaskDescriptionBox.Text = "Created via NLP command";
                LogActivity("NLP detected task creation request");
                MessageBox.Show("Task detected via NLP. Please confirm and click Add Task.");
                return;
            }

            if (text.Contains("quiz") || text.Contains("start quiz"))
            {
                LogActivity("NLP triggered quiz tab");
                QuizQuestionText.Text = "Starting Quiz...";
                return;
            }

            if (text.Contains("show tasks") || text.Contains("my tasks"))
            {
                LogActivity("NLP requested task list");
                MessageBox.Show("Check Tasks tab to view your tasks.");
                return;
            }

            if (text.Contains("show activity log") || text.Contains("what have you done"))
            {
                LogActivity("NLP triggered activity log view");
                RefreshActivityLog();
                return;
            }

            LogActivity("NLP could not match intent");
        }

        private string ExtractTask(string input)
        {
            string[] removeWords =
            {
                "add task", "create task",
                "i need to remember",
                "remind me to", "task"
            };

            foreach (string word in removeWords)
                input = input.Replace(word, "");

            return input.Trim();
        }
    }
}
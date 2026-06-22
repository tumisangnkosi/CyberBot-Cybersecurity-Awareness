using CyberBotWPF.Engine;
using CyberBotWPF.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;

namespace CyberBotWPF
{
    public partial class MainWindow : Window
    {
        private ResponseEngine _engine;
        private MemoryStore _memory = new();

        private bool _nameSet = false;

        // ── Reminder follow-up state ───────────────────────────────────
        private bool _awaitingReminder = false;
        private string _pendingTaskTitle = "";
        private string _pendingTaskDescription = "";

        private List<CyberTask> tasks = new();
        private List<ActivityLogEntry> activityLog = new();

        private List<QuizQuestion> quizQuestions = new();
        private int currentQuestionIndex = 0;
        private int score = 0;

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
        // SEND BUTTON — CENTRAL ROUTER
        // ─────────────────────────────────────────────
        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            string input = UserInput.Text.Trim();
            UserInput.Clear();

            if (string.IsNullOrWhiteSpace(input))
                return;

            DisplayMessage("You: " + input);

            // ── STEP 1: Capture name first ──────────────────────────────
            if (!_nameSet)
            {
                _memory.UserName = input;
                _nameSet = true;
                await TypeBotMessage($"Nice to meet you, {_memory.UserName}! 👋 I'm CyberBot. Type 'topics' to get started.");
                return;
            }

            // ── STEP 2: Handle reminder follow-up ──────────────────────
            if (_awaitingReminder)
            {
                await HandleReminderFollowUp(input);
                return;
            }

            // ── STEP 3: Try NLP first — if handled, stop here ──────────
            string nlpResponse = HandleNLP(input);
            if (nlpResponse != null)
            {
                await TypeBotMessage(nlpResponse);
                return;
            }

            // ── STEP 4: Preprocess shortcuts then engine ────────────────
            string processed = PreprocessInput(input);
            string response = _engine.GetResponse(processed);

            if (response == "EXIT")
            {
                await TypeBotMessage("Goodbye! Stay safe online 🛡");
                Application.Current.Shutdown();
                return;
            }

            await TypeBotMessage(response);
        }

        // ─────────────────────────────────────────────
        // REMINDER FOLLOW-UP CONVERSATION
        // ─────────────────────────────────────────────
        private async Task HandleReminderFollowUp(string input)
        {
            string lower = input.ToLower().Trim();
            _awaitingReminder = false;

            // User said yes to reminder
            if (lower.Contains("yes") || lower.Contains("sure") ||
                lower.Contains("yeah") || lower.Contains("yep") ||
                lower.Contains("remind"))
            {
                // Try to extract number of days from input e.g. "yes, 3 days"
                int days = ExtractDays(lower);
                DateTime? reminderDate = days > 0
                    ? DateTime.Now.AddDays(days)
                    : DateTime.Now.AddDays(7); // default 7 days

                SaveTaskToDatabase(_pendingTaskTitle, _pendingTaskDescription, reminderDate);

                string dateStr = reminderDate.Value.ToString("yyyy-MM-dd");
                LogActivity($"Reminder set for task '{_pendingTaskTitle}' on {dateStr}");

                await TypeBotMessage(
                    $"Got it! I'll remind you on {dateStr} to: '{_pendingTaskTitle}'. " +
                    $"Stay on top of your cybersecurity! 🛡");
            }
            else
            {
                // No reminder — save without date
                SaveTaskToDatabase(_pendingTaskTitle, _pendingTaskDescription, null);

                LogActivity($"Task added without reminder: '{_pendingTaskTitle}'");

                await TypeBotMessage(
                    $"No problem! Task '{_pendingTaskTitle}' has been saved without a reminder.");
            }

            _pendingTaskTitle = "";
            _pendingTaskDescription = "";
            LoadTasksFromDatabase();
        }

        // ─────────────────────────────────────────────
        // NLP — RETURNS STRING OR NULL
        // Returns a response string if NLP handled it.
        // Returns null if NLP didn't match — engine takes over.
        // ─────────────────────────────────────────────
        private string? HandleNLP(string input)
        {
            string text = input.ToLower().Trim();

            // ── Activity log request ────────────────────────────────────
            if (text.Contains("show activity log") ||
                text.Contains("what have you done") ||
                text.Contains("activity log") ||
                text.Contains("recent actions") ||
                text.Contains("what did you do"))
            {
                LogActivity("NLP: User requested activity log");
                return BuildActivityLogResponse();
            }

            // ── Show tasks request ──────────────────────────────────────
            if (text.Contains("show tasks") ||
                text.Contains("my tasks") ||
                text.Contains("list tasks") ||
                text.Contains("view tasks"))
            {
                LogActivity("NLP: User requested task list");
                return BuildTaskListResponse();
            }

            // ── Quiz trigger ────────────────────────────────────────────
            if (text.Contains("start quiz") ||
                text.Contains("begin quiz") ||
                text.Contains("play quiz") ||
                text.Contains("i want to do the quiz"))
            {
                LogActivity("NLP: Quiz triggered via chat");
                return "Head over to the Quiz tab to start! 🎮 Test your cybersecurity knowledge there.";
            }

            // ── Add task / reminder request ─────────────────────────────
            if (text.Contains("add task") ||
                text.Contains("create task") ||
                text.Contains("new task") ||
                text.Contains("i need to remember") ||
                text.Contains("remind me to") ||
                text.Contains("set a reminder") ||
                text.Contains("add a reminder") ||
                text.Contains("remind me about") ||
                text.Contains("don't let me forget") ||
                text.Contains("set reminder"))
            {
                string title = ExtractTaskTitle(text);

                if (string.IsNullOrWhiteSpace(title))
                    title = "Cybersecurity task";

                string description = BuildAutoDescription(title);

                // Store pending task — wait for reminder confirmation
                _pendingTaskTitle = title;
                _pendingTaskDescription = description;
                _awaitingReminder = true;

                LogActivity($"NLP: Task creation detected — '{title}'");

                return $"Task added: '{title}'.\n\n" +
                       $"Description: {description}\n\n" +
                       $"Would you like to set a reminder for this task? " +
                       $"If yes, say something like 'Yes, remind me in 3 days'.";
            }

            // ── Check if user is answering about a specific topic ───────
            if (text.Contains("remind me in") || text.Contains("remind me tomorrow"))
            {
                // They typed a reminder without a prior task context
                int days = ExtractDays(text);
                string dateStr = DateTime.Now.AddDays(days > 0 ? days : 1).ToString("yyyy-MM-dd");
                LogActivity($"NLP: Standalone reminder set for {dateStr}");
                return $"Reminder set for {dateStr}. " +
                       $"Make sure to stay on top of your cybersecurity tasks! 🛡";
            }

            // ── No NLP match — return null so engine handles it ─────────
            return null;
        }

        // ─────────────────────────────────────────────
        // BUILD ACTIVITY LOG RESPONSE FOR CHAT
        // ─────────────────────────────────────────────
        private string BuildActivityLogResponse()
        {
            if (activityLog.Count == 0)
                return "No actions have been recorded yet. Start by adding a task or taking the quiz!";

            int start = Math.Max(0, activityLog.Count - 10);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Here's a summary of recent actions:\n");

            int counter = 1;
            for (int i = start; i < activityLog.Count; i++)
            {
                sb.AppendLine($"{counter}. {activityLog[i].Description}");
                counter++;
            }

            if (activityLog.Count > 10)
                sb.AppendLine($"\n(Showing last 10 of {activityLog.Count} total actions. Check the Activity Log tab for full history.)");

            return sb.ToString().Trim();
        }

        // ─────────────────────────────────────────────
        // BUILD TASK LIST RESPONSE FOR CHAT
        // ─────────────────────────────────────────────
        private string BuildTaskListResponse()
        {
            if (tasks.Count == 0)
                return "You have no tasks yet. Try saying 'Add task - Enable two-factor authentication' to get started!";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Here are your current tasks:\n");

            int counter = 1;
            foreach (CyberTask task in tasks)
            {
                string status = task.IsCompleted ? "✓ Completed" : "⏳ Pending";
                string reminder = task.ReminderDate.HasValue
                    ? $" | Reminder: {task.ReminderDate.Value:yyyy-MM-dd}"
                    : "";
                sb.AppendLine($"{counter}. {task.Title} — {status}{reminder}");
                counter++;
            }

            return sb.ToString().Trim();
        }

        // ─────────────────────────────────────────────
        // EXTRACT TASK TITLE FROM NLP INPUT
        // ─────────────────────────────────────────────
        private string ExtractTaskTitle(string input)
        {
            string[] removeWords =
            {
                "add task", "create task", "new task",
                "i need to remember", "remind me to",
                "set a reminder", "add a reminder",
                "remind me about", "don't let me forget",
                "set reminder", "remind me", "task", "-"
            };

            foreach (string word in removeWords)
                input = input.Replace(word, "", StringComparison.OrdinalIgnoreCase);

            return input.Trim();
        }

        // ─────────────────────────────────────────────
        // AUTO-GENERATE DESCRIPTION FROM TITLE
        // ─────────────────────────────────────────────
        private string BuildAutoDescription(string title)
        {
            string lower = title.ToLower();

            if (lower.Contains("2fa") || lower.Contains("two-factor") || lower.Contains("two factor"))
                return "Enable two-factor authentication to add an extra security layer to your accounts.";

            if (lower.Contains("password"))
                return "Update your passwords to strong, unique passphrases for each account.";

            if (lower.Contains("privacy") || lower.Contains("settings"))
                return "Review your account privacy settings to ensure your data is protected.";

            if (lower.Contains("update") || lower.Contains("patch"))
                return "Keep your software and operating system updated to close security vulnerabilities.";

            if (lower.Contains("backup"))
                return "Back up your important files to a secure offline or cloud location.";

            if (lower.Contains("antivirus") || lower.Contains("scan"))
                return "Run a full antivirus scan to detect and remove any threats.";

            return $"Complete the cybersecurity task: {title}.";
        }

        // ─────────────────────────────────────────────
        // EXTRACT NUMBER OF DAYS FROM INPUT
        // ─────────────────────────────────────────────
        private int ExtractDays(string input)
        {
            // Match patterns like "3 days", "in 7 days", "tomorrow"
            if (input.Contains("tomorrow"))
                return 1;

            if (input.Contains("next week") || input.Contains("a week"))
                return 7;

            // Extract digits
            var match = System.Text.RegularExpressions.Regex.Match(input, @"\d+");
            if (match.Success)
                return int.Parse(match.Value);

            return 0;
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
                ActivityLogListBox.Items.Add(activityLog[i].ToString());
            }
        }

        // ─────────────────────────────────────────────
        // TASK: ADD (BUTTON)
        // ─────────────────────────────────────────────
        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TaskTitleBox.Text))
            {
                MessageBox.Show("Please enter a task title.");
                return;
            }

            SaveTaskToDatabase(
                TaskTitleBox.Text,
                TaskDescriptionBox.Text,
                ReminderDatePicker.SelectedDate
            );

            LogActivity($"Task added via form: '{TaskTitleBox.Text}'");

            TaskTitleBox.Clear();
            TaskDescriptionBox.Clear();
            ReminderDatePicker.SelectedDate = null;

            LoadTasksFromDatabase();
        }

        // ─────────────────────────────────────────────
        // TASK: SAVE TO DB (SHARED METHOD)
        // Used by both the button AND NLP chat flow
        // ─────────────────────────────────────────────
        private void SaveTaskToDatabase(string title, string description, DateTime? reminderDate)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = @"INSERT INTO tasks 
                                    (Title, Description, ReminderDate, IsCompleted)
                                    VALUES (@title, @desc, @date, @done)";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@title", title);
                    cmd.Parameters.AddWithValue("@desc",
                        string.IsNullOrWhiteSpace(description)
                        ? (object)DBNull.Value
                        : description);
                    cmd.Parameters.AddWithValue("@date",
                        reminderDate.HasValue
                        ? (object)reminderDate.Value
                        : DBNull.Value);
                    cmd.Parameters.AddWithValue("@done", 0);

                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving task: {ex.Message}");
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

                LogActivity($"Task marked complete: '{task.Title}'");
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

                LogActivity($"Task deleted: '{task.Title}'");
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
                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        tasks.Add(new CyberTask
                        {
                            Id = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Description = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            ReminderDate = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                            IsCompleted = reader.GetBoolean(4)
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
        // QUIZ: LOAD QUESTIONS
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

            LogActivity("Quiz loaded and ready");
        }

        // ─────────────────────────────────────────────
        // QUIZ: DISPLAY QUESTION
        // ─────────────────────────────────────────────
        private void DisplayQuestion()
        {
            if (currentQuestionIndex >= quizQuestions.Count)
            {
                ShowFinalScore();
                return;
            }

            QuizQuestion q = quizQuestions[currentQuestionIndex];

            QuizQuestionText.Text =
                $"Question {currentQuestionIndex + 1} of {quizQuestions.Count}:\n\n{q.Question}";

            OptionAButton.Content = string.IsNullOrEmpty(q.Options[0]) ? "" : $"A) {q.Options[0]}";
            OptionBButton.Content = string.IsNullOrEmpty(q.Options[1]) ? "" : $"B) {q.Options[1]}";
            OptionCButton.Content = string.IsNullOrEmpty(q.Options[2]) ? "" : $"C) {q.Options[2]}";
            OptionDButton.Content = string.IsNullOrEmpty(q.Options[3]) ? "" : $"D) {q.Options[3]}";

            // Hide empty option buttons for true/false questions
            OptionCButton.Visibility = string.IsNullOrEmpty(q.Options[2])
                ? Visibility.Collapsed : Visibility.Visible;
            OptionDButton.Visibility = string.IsNullOrEmpty(q.Options[3])
                ? Visibility.Collapsed : Visibility.Visible;

            QuizFeedbackText.Text = "";
        }

        // ─────────────────────────────────────────────
        // QUIZ: CHECK ANSWER
        // ─────────────────────────────────────────────
        private void CheckAnswer(int selectedAnswer)
        {
            QuizQuestion q = quizQuestions[currentQuestionIndex];

            if (selectedAnswer == q.CorrectAnswer)
            {
                score++;
                QuizFeedbackText.Text = $"✅ Correct!\n\n{q.Explanation}";
                LogActivity($"Quiz Q{currentQuestionIndex + 1}: Correct answer");
            }
            else
            {
                QuizFeedbackText.Text = $"❌ Incorrect. The correct answer was: {q.Options[q.CorrectAnswer]}\n\n{q.Explanation}";
                LogActivity($"Quiz Q{currentQuestionIndex + 1}: Incorrect answer");
            }

            currentQuestionIndex++;

            Task.Delay(2500).ContinueWith(_ =>
            {
                Dispatcher.Invoke(DisplayQuestion);
            });
        }

        // ─────────────────────────────────────────────
        // QUIZ: FINAL SCORE
        // ─────────────────────────────────────────────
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

            QuizQuestionText.Text = $"🎉 Quiz Complete!\n\nYour Score: {score}/{quizQuestions.Count}";
            QuizFeedbackText.Text = message;

            OptionAButton.IsEnabled = false;
            OptionBButton.IsEnabled = false;
            OptionCButton.IsEnabled = false;
            OptionDButton.IsEnabled = false;

            LogActivity($"Quiz completed — Score: {score}/{quizQuestions.Count}");
        }

        // ─────────────────────────────────────────────
        // QUIZ: RESTART
        // ─────────────────────────────────────────────
        private void RestartQuiz_Click(object sender, RoutedEventArgs e)
        {
            currentQuestionIndex = 0;
            score = 0;
            QuizFeedbackText.Text = "";

            OptionAButton.IsEnabled = true;
            OptionBButton.IsEnabled = true;
            OptionCButton.IsEnabled = true;
            OptionDButton.IsEnabled = true;

            OptionCButton.Visibility = Visibility.Visible;
            OptionDButton.Visibility = Visibility.Visible;

            LogActivity("Quiz restarted");
            DisplayQuestion();
        }
    }
}
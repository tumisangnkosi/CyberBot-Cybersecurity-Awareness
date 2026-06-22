using System;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using CyberBotWPF.Engine;
using CyberBotWPF.Models;
using System.Collections.Generic;

namespace CyberBotWPF
{
    public partial class MainWindow : Window
    {
        private ResponseEngine _engine;
        private MemoryStore _memory = new();

        private bool _nameSet = false;

        private List<CyberTask> tasks = new();
        private List<ActivityLogEntry> activityLog = new();

        public MainWindow()
        {
            InitializeComponent();

            _memory = new MemoryStore();
            _engine = new ResponseEngine(_memory);

            VoiceGreeting.OnMessage = DisplayMessage;

            VoiceGreeting.PlayGreeting("Assets/greeting.wav");

            ShowAsciiLogo();

            // Start chat flow
            _ = AskUserName();

            DisplayMessage("CyberBot: Type 'topics' to begin exploring cybersecurity.");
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
        // NAME FLOW (CHAT BASED)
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

            // ── STEP 1: CAPTURE NAME FIRST ──
            if (!_nameSet)
            {
                _memory.UserName = input;
                _nameSet = true;

                await TypeBotMessage($"Nice to meet you, {_memory.UserName}! 👋 I'm CyberBot.");
                return;
            }

            // ── STEP 2: PREPROCESS SHORTCUT KEYWORDS ──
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
        // TYPING EFFECT (FIXED + CLEAN)
        // ─────────────────────────────────────────────
        private async Task TypeBotMessage(string message)
        {
            ChatbotDisplay.Text += "\nCyberBot: ";

            foreach (char c in message)
            {
                ChatbotDisplay.Text += c;
                await Task.Delay(10); // typing speed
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
        // KEYWORD SHORTCUTS (EXPANDED + FIXED)
        // ─────────────────────────────────────────────
        private string PreprocessInput(string input)
        {
            string lower = input.ToLower().Trim();

            // single-word shortcuts
            if (lower == "phishing") return "tell me about phishing";
            if (lower == "password") return "tell me about password";
            if (lower == "malware") return "tell me about malware";
            if (lower == "privacy") return "tell me about privacy";
            if (lower == "wifi") return "tell me about wifi";
            if (lower == "ransomware") return "tell me about ransomware";
            if (lower == "scam") return "tell me about phishing"; // FIXED mapping

            // quick phrases
            if (lower == "tell me phishing") return "tell me about phishing";
            if (lower == "password tips") return "password safety";
            if (lower == "wifi safety") return "public wifi";

            return input;
        }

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

            tasks.Add(task);

            RefreshTaskList();

            LogActivity($"Task added: {task.Title}");

            TaskTitleBox.Clear();
            TaskDescriptionBox.Clear();
            ReminderDatePicker.SelectedDate = null;
        }

        private void RefreshTaskList()
        {
            TaskListBox.Items.Clear();

            foreach (CyberTask task in tasks)
            {
                string status = task.IsCompleted
                    ? "✓ Completed"
                    : "Pending";

                TaskListBox.Items.Add(
                    $"{task.Title} | {status}"
                );
            }
        }

        private void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            int index = TaskListBox.SelectedIndex;

            if (index < 0)
                return;

            tasks[index].IsCompleted = true;

            RefreshTaskList();

            LogActivity($"Task completed: {tasks[index].Title}");
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            int index = TaskListBox.SelectedIndex;

            if (index < 0)
                return;

            string title = tasks[index].Title;

            tasks.RemoveAt(index);

            RefreshTaskList();

            LogActivity($"Task deleted: {title}");
        }

        private void OptionA_Click(object sender, RoutedEventArgs e)
        {

        }

        private void OptionB_Click(object sender, RoutedEventArgs e)
        {

        }

        private void OptionC_Click(object sender, RoutedEventArgs e)
        {

        }

        private void OptionD_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}
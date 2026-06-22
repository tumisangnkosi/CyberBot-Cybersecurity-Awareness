# 🛡 CyberBot — Cybersecurity Awareness Chatbot

## 👨‍💻 Author
Mmasebotsana Nkosi|ST10452632|Group 2|Programming 2B (PROG6221) POE Final

A WPF-based Cybersecurity Awareness Chatbot built in C# (.NET 8) as part of a Programming 2B Portfolio of Evidence (POE). 
CyberBot educates users on cybersecurity topics, manages tasks, runs a quiz, and simulates Natural Language Processing (NLP).

Youtube video link: https://youtu.be/Ku5lEeEpx3s 


## 📋 Table of Contents
- [Features](#features)
- [Requirements](#requirements)
- [Database Setup](#database-setup)
- [How to Run](#how-to-run)
- [How to Use](#how-to-use)
- [Project Structure](#project-structure)
- [Version History](#version-history)


## ✨ Features

### 💬 Chatbot (Part 1 & 2)
- 15 cybersecurity topics with keyword detection
- Sentiment detection (worried, curious, frustrated, happy) with empathetic responses
- Memory store — remembers your name, favourite topic, and last discussed topic
- Typing animation effect
- ASCII logo on startup
- Voice greeting on launch
- Random cybersecurity tips per topic

### ✅ Task Assistant (Part 3 — Task 1)
- Add cybersecurity tasks with a title, description, and optional reminder date
- View all tasks with status (Pending / Completed) and reminder date
- Mark tasks as complete
- Delete tasks
- All tasks stored and synced with a SQL Server database
- Tasks can also be added via chat using natural language

### 🎮 Cybersecurity Quiz (Part 3 — Task 2)
- 15 questions covering phishing, passwords, malware, ransomware, social engineering, and more
- Mix of multiple choice and true/false questions
- One question displayed at a time
- Immediate feedback with explanation after each answer
- Correct answer revealed on wrong selection
- Final score with motivational message
- Restart quiz at any time

### 🧠 NLP Simulation (Part 3 — Task 3)
- Detects task creation from natural phrases:
  - "Remind me to update my password"
  - "Add a task to enable two-factor authentication"
  - "I need to remember to review my privacy settings"
- Reminder follow-up conversation in chatbot:
  - Bot asks if you want a reminder
  - You reply "Yes, remind me in 3 days"
  - Bot confirms and saves with date
- Detects and responds to:
  - "Show my tasks"
  - "Show activity log"
  - "What have you done?"
  - "Start quiz"

### 📋 Activity Log (Part 3 — Task 4)
- Logs all key actions with timestamps
- Displays last 10 actions in the Activity Log tab
- Type "show activity log" or "what have you done?" in the chatbot to view the log in chat
- Logs: task added, task completed, task deleted, quiz started, quiz completed, NLP interactions


## 🖥 Requirements

| Requirement         | Details                        |
|---------------------|--------------------------------|
| OS                  | Windows 10 / 11                |
| .NET Version        | .NET 8.0                       |
| IDE                 | Visual Studio 2022             |
| Database            | SQL Server LocalDB (included with Visual Studio) |
| NuGet Packages      | Microsoft.Data.SqlClient       |


## 🗄 Database Setup

1. Open **SQL Server Management Studio (SSMS)**
2. Connect to `(localdb)\MSSQLLocalDB`
3. Open a **New Query** and run the following:

```sql
CREATE DATABASE cyberbot;
GO

USE cyberbot;
GO

CREATE TABLE tasks (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Title       NVARCHAR(255) NOT NULL,
    Description NVARCHAR(500),
    ReminderDate DATETIME NULL,
    IsCompleted  BIT DEFAULT 0
);
GO
```

4. The application will connect automatically using: Server=(localdb)\MSSQLLocalDB;Database=cyberbot;Trusted_Connection=True;


## ▶ How to Run

1. Clone or download this repository
2. Open `CyberBotWPF.sln` in **Visual Studio 2022**
3. Complete the [Database Setup](#database-setup) steps above
4. In Visual Studio, go to **Tools → NuGet Package Manager → Manage NuGet Packages**
5. Install `Microsoft.Data.SqlClient` if not already installed
6. Press **F5** or click **Run** to launch the application


## 💡 How to Use

### Chatbot Tab
| You type                                        | CyberBot responds                                          |
|-------------------------------------------------|------------------------------------------------------------|
| Your name (first message)                       | Greets you personally                                      |
| `topics`                                        | Lists all 15 cybersecurity topics                          |
| `tell me about phishing`                        | Full phishing explanation + random tip                     |
| `tell me more`                                  | Expands on the last topic discussed                        |
| `another tip`                                   | Gives another random tip on the last topic                 |
| `remind me to update my password`               | Creates task + asks if you want a reminder                 |
| `add task to enable two-factor authentication`  | Creates task + asks if you want a reminder                 |
| `yes, remind me in 3 days`                      | Saves task with reminder date                              |
| `show my tasks`                                 | Lists all your tasks in chat                               |
| `show activity log`                             | Prints last 10 actions in chat                             |
| `what have you done?`                           | Same as show activity log                                  |
| `what do you remember?`                         | Recalls your name, favourite topic, messages count         |
| `bye` / `exit`                                  | Ends the session                                           |

### Tasks Tab
- Fill in **Task Title** and **Task Description**
- Optionally pick a **Reminder Date**
- Click **➕ Add Task** to save to the database
- Select a task and click **✔ Mark Complete** or **🗑 Delete Task**

### Quiz Tab
- Questions appear one at a time
- Click the correct answer button
- Feedback and explanation appear after each answer
- Final score and message shown at the end
- Click **🔁 Restart Quiz** to play again

### Activity Log Tab
- Automatically updated after every key action
- Shows last 10 actions with timestamps
- Also accessible via chatbot command


## 📁 Project Structure
CyberBotWPF/

│

├── Assets/

│   └── greeting.wav              # Voice greeting audio

│

├── Engine/

│   ├── ResponseEngine.cs         # Core chatbot logic and topic matching

│   ├── MemoryStore.cs            # Session memory for personalised responses

│   ├── RandomResponses.cs        # Random tip pools per topic

│   └── SentimentDetector.cs      # Emotional tone detection

│
├── Models/

│   ├── CyberTask.cs              # Task data model

│   ├── ActivityLogEntry.cs       # Activity log entry model

│   └── QuizQuestion.cs           # Quiz question model

│

├── MainWindow.xaml               # WPF GUI layout

├── MainWindow.xaml.cs            # Main application logic

└── CyberBotWPF.sln               # Solution file


## 🔖 Version History

| Version | Description                                                                 |
|---------|-----------------------------------------------------------------------------|
| v1.0    | Core chatbot engine, sentiment detection, memory store, ASCII logo          |
| v2.0    | Quiz system and Task Assistant with SQL Server database integration          |
| v3.0    | NLP simulation, Activity Log, reminder conversation flow, full integration  |


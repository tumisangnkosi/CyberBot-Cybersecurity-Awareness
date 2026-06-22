using System;
using System.Collections.Generic;
using CyberBotWPF.Engine;

namespace CyberBotWPF.Engine
{
    /// <summary>
    /// Core intelligence layer of CyberBot.
    /// Handles keyword recognition, random tip selection, conversation flow
    /// (tell me more / another tip), memory recall, and sentiment-adjusted responses.
    /// Expanded from Part 1 to support the WPF GUI requirements.
    /// </summary>
    public class ResponseEngine
    {
        // ── Dependencies ───────────────────────────────────────────────
        private readonly MemoryStore _memory;

        // ── Topic knowledge base ───────────────────────────────────────
        private readonly List<(string[] Keywords, string TopicKey, string Response)> _topics;

        // ── Constructor ────────────────────────────────────────────────

        /// <summary>
        /// Initialises the engine with a shared MemoryStore so that
        /// memory persists across the entire conversation session.
        /// </summary>
        public ResponseEngine(MemoryStore memory)
        {
            _memory = memory;
            _topics = BuildTopics();
        }

        // ── Main response method ───────────────────────────────────────

        /// <summary>
        /// Processes user input and returns the bot's response string.
        /// Applies sentiment detection, memory recall, conversation flow,
        /// keyword matching, and input validation in sequence.
        /// Returns "EXIT" when the user wants to end the session.
        /// </summary>
        public string GetResponse(string input)
        {
            // ── Validation ─────────────────────────────────────────────
            if (string.IsNullOrWhiteSpace(input))
                return "It looks like your message was empty. Please type a question or choose a topic!";

            if (input.Trim().Length < 2)
                return $"That's a very short message, {_memory.UserName}! Could you give me a bit more to work with?";

            string lower = input.ToLower().Trim();
            _memory.MessageCount++;

            // ── Exit ───────────────────────────────────────────────────
            if (ContainsAny(lower, "bye", "goodbye", "exit", "quit", "see you", "totsiens"))
                return "EXIT";

            // ── Sentiment detection ────────────────────────────────────
            var sentiment = SentimentDetector.Detect(lower);
            string empathy = SentimentDetector.GetEmpathyPrefix(sentiment, _memory.UserName);

            // ── Conversation flow — "tell me more" / "another tip" ─────
            if (ContainsAny(lower, "tell me more", "more info", "explain more",
                                   "give me more", "elaborate", "go on", "continue"))
            {
                if (!string.IsNullOrEmpty(_memory.LastTopic))
                    return empathy + GetMoreOnTopic(_memory.LastTopic);

                return "I'd love to tell you more! Could you let me know which topic you'd like to explore further? Type 'topics' to see the list.";
            }

            if (ContainsAny(lower, "another tip", "give me a tip", "one more tip",
                                   "next tip", "more tips", "tip please"))
            {
                string tipTopic = !string.IsNullOrEmpty(_memory.LastTopic)
                    ? _memory.LastTopic : "phishing";

                string tip = RandomResponses.GetTip(tipTopic);
                if (!string.IsNullOrEmpty(tip))
                    return empathy + $"Here's another tip on {tipTopic}, {_memory.UserName}:\n\n{tip}";
            }

            // ── Favourite topic memory ─────────────────────────────────
            if (ContainsAny(lower, "i'm interested in", "i am interested in",
                                   "i care about", "my favourite topic", "i like"))
            {
                foreach (string topicKey in GetAllTopicKeys())
                {
                    if (lower.Contains(topicKey.Replace("_", " ")))
                    {
                        _memory.FavouriteTopic = topicKey;
                        return empathy +
                            $"Great! I'll remember that you're interested in {topicKey.Replace("_", " ")}, {_memory.UserName}. " +
                            $"It's a crucial part of staying safe online.\n\n" +
                            GetTopicResponse(topicKey);
                    }
                }
            }

            // ── General conversation ───────────────────────────────────
            if (ContainsAny(lower, "hello", "hi", "hey", "howdy", "good morning", "good afternoon"))
                return empathy + $"Hey {_memory.UserName}! 👋 Great to see you. Type 'topics' to browse what I can help with, or just ask me anything about cybersecurity!";

            if (ContainsAny(lower, "how are you", "how are u", "you ok", "you good"))
                return empathy + $"Running at full security protocols, {_memory.UserName}! ⚡ Always ready to help you stay safe online. What would you like to learn about?";

            if (ContainsAny(lower, "what can you do", "purpose", "who are you", "about you", "help"))
                return empathy +
                    $"I'm your Cybersecurity Awareness Assistant, {_memory.UserName}! 🛡\n\n" +
                    "I can educate you on 15 cybersecurity topics, give you random safety tips, " +
                    "detect how you're feeling about online threats, and remember your interests.\n\n" +
                    "Type 'topics' to see everything I cover!";

            if (ContainsAny(lower, "topics", "list", "menu", "options", "what can i ask"))
                return GetTopicsList();

            if (ContainsAny(lower, "remember me", "what do you know about me", "what do you remember"))
                return BuildMemoryRecap();

            if (ContainsAny(lower, "thank", "thanks", "dankie", "cheers", "appreciate"))
                return empathy + $"You're very welcome, {_memory.UserName}! 😊 Staying informed is your strongest cyber defence. Ask me anything else!";

            // ── Favourite topic recall nudge ───────────────────────────
            if (!string.IsNullOrEmpty(_memory.FavouriteTopic) &&
                ContainsAny(lower, "tip", "advice", "suggest", "recommend"))
            {
                return empathy +
                    $"As someone interested in {_memory.FavouriteTopic.Replace("_", " ")}, {_memory.UserName}, " +
                    $"here's a tip tailored for you:\n\n" +
                    RandomResponses.GetTip(_memory.FavouriteTopic);
            }

            // ── Topic keyword matching ─────────────────────────────────
            foreach (var (keywords, topicKey, response) in _topics)
            {
                foreach (string keyword in keywords)
                {
                    if (lower.Contains(keyword))
                    {
                        _memory.LastTopic = topicKey;
                        _memory.LastResponse = response;

                        // Attach a random tip if available
                        string tip = RandomResponses.GetTip(topicKey);
                        string tipLine = !string.IsNullOrEmpty(tip)
                            ? $"\n\n💡 Quick tip:\n{tip}"
                            : string.Empty;

                        // Attach favourite topic recall if relevant
                        string recall = !string.IsNullOrEmpty(_memory.FavouriteTopic) &&
                                        _memory.FavouriteTopic == topicKey
                            ? $"\n\n🔖 (You marked this as your favourite topic!)"
                            : string.Empty;

                        return empathy + response + tipLine + recall;
                    }
                }
            }

            // ── Default ────────────────────────────────────────────────
            return empathy +
                $"I didn't quite understand that, {_memory.UserName}. Could you rephrase?\n\n" +
                "Try asking something like:\n" +
                "• 'Tell me about phishing'\n" +
                "• 'Give me a password tip'\n" +
                "• 'What is ransomware?'\n\n" +
                "Or type 'topics' to browse the full list.";
        }

        // ── "Tell me more" expansion ───────────────────────────────────

        /// <summary>
        /// Returns extended detail for the last discussed topic,
        /// or a fresh random tip if detailed expansion is not defined.
        /// </summary>
        private string GetMoreOnTopic(string topicKey)
        {
            string tip = RandomResponses.GetTip(topicKey);

            return string.IsNullOrEmpty(tip)
                ? $"Here's a bit more on {topicKey.Replace("_", " ")}, {_memory.UserName}:\n\n{_memory.LastResponse}"
                : $"Here's more detail on {topicKey.Replace("_", " ")}, {_memory.UserName}:\n\n{tip}\n\n" +
                  "Want yet another tip? Just say 'another tip'!";
        }

        // ── Memory recap ───────────────────────────────────────────────

        /// <summary>
        /// Builds a personalised recap of everything the bot remembers
        /// about the user from the current session.
        /// </summary>
        private string BuildMemoryRecap()
        {
            string name = _memory.UserName != "there" ? _memory.UserName : "not stored yet";
            string fav = !string.IsNullOrEmpty(_memory.FavouriteTopic)
                            ? _memory.FavouriteTopic.Replace("_", " ")
                            : "not specified yet";
            string last = !string.IsNullOrEmpty(_memory.LastTopic)
                            ? _memory.LastTopic.Replace("_", " ")
                            : "none yet";

            return $"🧠 Here's what I remember about you, {_memory.UserName}:\n\n" +
                   $"• Name: {name}\n" +
                   $"• Favourite topic: {fav}\n" +
                   $"• Last topic discussed: {last}\n" +
                   $"• Messages this session: {_memory.MessageCount}\n\n" +
                   "I use this to personalise your experience throughout our chat!";
        }

        // ── Topics list ────────────────────────────────────────────────

        /// <summary>Returns a formatted string of all available topics.</summary>
        public string GetTopicsList()
        {
            return
                $"Here are the cybersecurity topics I can help with, {_memory.UserName}:\n\n" +
                "  1.  Phishing                9.  Software Updates\n" +
                "  2.  Password Safety        10.  Identity Theft\n" +
                "  3.  Malware                11.  Suspicious Links\n" +
                "  4.  Ransomware             12.  Data Privacy (POPIA)\n" +
                "  5.  Social Engineering     13.  Fake Antivirus\n" +
                "  6.  Public Wi-Fi           14.  USB & Physical Security\n" +
                "  7.  Two-Factor Auth (2FA)  15.  Online Shopping Safety\n" +
                "  8.  Safe Browsing\n\n" +
                "Just type any topic name to get started!";
        }

        // ── Helper: all topic keys ─────────────────────────────────────

        private List<string> GetAllTopicKeys()
        {
            var keys = new List<string>();
            foreach (var (_, key, _) in _topics)
                keys.Add(key);
            return keys;
        }

        // ── Helper: look up response by topic key ──────────────────────

        private string GetTopicResponse(string topicKey)
        {
            foreach (var (_, key, response) in _topics)
                if (key == topicKey) return response;
            return string.Empty;
        }

        // ── ContainsAny helper ─────────────────────────────────────────

        private static bool ContainsAny(string input, params string[] keywords)
        {
            foreach (string kw in keywords)
                if (input.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        // ── Topic knowledge base ───────────────────────────────────────

        /// <summary>Builds the full list of cybersecurity topics with keywords and responses.</summary>
        private static List<(string[], string, string)> BuildTopics()
        {
            return new List<(string[], string, string)>
            {
                (new[] { "phishing", "fake email", "scam email", "phish" }, "phishing",
                    "🎣 PHISHING — Deceptive emails impersonating trusted sources\n\n" +
                    "Attackers craft emails that look like they come from your bank, SARS, or " +
                    "a popular service to steal your credentials or install malware.\n\n" +
                    "How to protect yourself:\n" +
                    "• Check the actual sender address, not just the display name\n" +
                    "• Look for spelling mistakes, urgency, or unusual requests\n" +
                    "• Never click a link in an unexpected email — go directly to the official site\n" +
                    "• Report suspicious emails to your IT department or email provider"),

                (new[] { "password", "passphrase", "credentials" }, "password",
                    "🔑 PASSWORD SAFETY — Your first line of defence\n\n" +
                    "Weak or reused passwords are behind a huge proportion of breaches.\n\n" +
                    "Best practices:\n" +
                    "• Use at least 12 characters mixing letters, numbers, and symbols\n" +
                    "• Never reuse a password across different sites\n" +
                    "• Use a free password manager like Bitwarden\n" +
                    "• A passphrase like 'Coffee!Sunset#River9' is strong AND memorable"),

                (new[] { "malware", "virus", "trojan", "spyware", "worm" }, "malware",
                    "🦠 MALWARE — Malicious software designed to harm or spy\n\n" +
                    "Includes viruses, trojans, spyware, worms, and keyloggers.\n\n" +
                    "Protection tips:\n" +
                    "• Keep a reputable updated antivirus running at all times\n" +
                    "• Only download software from official, trusted sources\n" +
                    "• Avoid pirated software — it is a primary malware delivery method\n" +
                    "• Scan any new file before opening it"),

                (new[] { "ransomware", "ransom", "locked files", "encrypted files" }, "ransomware",
                    "💰 RANSOMWARE — Cyber extortion that encrypts your files\n\n" +
                    "Ransomware locks all your files and demands payment to restore them.\n\n" +
                    "Your best defences:\n" +
                    "• Maintain regular OFFLINE backups\n" +
                    "• Apply software patches promptly\n" +
                    "• Never open attachments from unknown senders\n" +
                    "• If infected: disconnect from the network immediately"),

                (new[] { "social engineering", "manipulation", "pretexting", "impersonation" }, "social_engineering",
                    "🎭 SOCIAL ENGINEERING — Hacking the human, not the machine\n\n" +
                    "Attackers manipulate people into revealing confidential info.\n\n" +
                    "Key rules:\n" +
                    "• No legitimate organisation will EVER ask for your password\n" +
                    "• Verify callers by hanging up and dialling the official number\n" +
                    "• Be sceptical of urgent or fear-inducing requests"),

                (new[] { "wifi", "wi-fi", "public network", "hotspot" }, "wifi",
                    "📶 PUBLIC WI-FI — A hunting ground for cyber criminals\n\n" +
                    "Unsecured Wi-Fi lets attackers intercept your traffic.\n\n" +
                    "Stay safe:\n" +
                    "• Use a VPN to encrypt all your traffic\n" +
                    "• Avoid banking or email on public networks\n" +
                    "• Only visit HTTPS sites on public Wi-Fi\n" +
                    "• Forget the network after use"),

                (new[] { "two factor", "2fa", "mfa", "authenticator", "otp" }, "two_fa",
                    "🔐 TWO-FACTOR AUTHENTICATION (2FA)\n\n" +
                    "2FA requires a second verification step after your password.\n\n" +
                    "Why it matters:\n" +
                    "• Even if your password is stolen, 2FA blocks the attacker\n" +
                    "• Enable it on email, banking, and social media accounts\n" +
                    "• Use an authenticator app rather than SMS where possible"),

                (new[] { "safe browsing", "browsing", "https", "padlock" }, "safe_browsing",
                    "🌐 SAFE BROWSING\n\n" +
                    "Tips for navigating the web safely:\n" +
                    "• Always check for HTTPS before entering any data\n" +
                    "• Use uBlock Origin to block malicious ads\n" +
                    "• Keep your browser fully updated\n" +
                    "• Avoid downloading files triggered by pop-ups"),

                (new[] { "update", "patch", "outdated", "vulnerability" }, "updates",
                    "🔄 SOFTWARE UPDATES — Close the doors attackers walk through\n\n" +
                    "Unpatched software is one of the most common entry points.\n\n" +
                    "Action steps:\n" +
                    "• Enable automatic updates for OS, browser, and all apps\n" +
                    "• Update your router and smart devices too\n" +
                    "• Retire software that no longer receives security patches"),

                (new[] { "identity theft", "identity", "id number", "id fraud" }, "identity_theft",
                    "🪪 IDENTITY THEFT — When your details are weaponised\n\n" +
                    "Criminals use stolen ID numbers and personal details to commit fraud.\n\n" +
                    "Protection:\n" +
                    "• Shred documents with personal details before discarding\n" +
                    "• Monitor your credit report (free via TransUnion SA)\n" +
                    "• Report suspected theft to SAPS and SAFPS immediately"),

                (new[] { "suspicious link", "link", "url", "shortened url" }, "links",
                    "🔗 SUSPICIOUS LINKS\n\n" +
                    "Tips:\n" +
                    "• Hover over links to preview the real URL before clicking\n" +
                    "• Use VirusTotal.com to scan suspicious URLs\n" +
                    "• Beware of lookalike URLs (paypa1.com vs paypal.com)\n" +
                    "• Expand shortened links before clicking"),

                (new[] { "privacy", "data", "personal data", "popia", "popi" }, "privacy",
                    "🔒 DATA PRIVACY — Know your rights under POPIA\n\n" +
                    "POPIA gives you the right to know what data is held about you.\n\n" +
                    "Steps to take:\n" +
                    "• Review app permissions and revoke unnecessary access\n" +
                    "• Limit personal info shared on social media\n" +
                    "• Use private/incognito browsing to reduce tracking"),

                (new[] { "scareware", "fake antivirus", "popup", "pop up", "fake warning" }, "scareware",
                    "⚠ SCAREWARE — Fake alerts designed to panic you\n\n" +
                    "Pop-ups claiming 'Your device has viruses!' are almost always scams.\n\n" +
                    "What to do:\n" +
                    "• Close the browser tab — do NOT click anything inside the pop-up\n" +
                    "• Legitimate antivirus never communicates through browser pop-ups\n" +
                    "• Never call numbers shown in these pop-ups"),

                (new[] { "usb", "flash drive", "thumb drive", "physical security" }, "usb",
                    "💾 USB & PHYSICAL SECURITY\n\n" +
                    "USB baiting: attackers leave infected drives hoping you'll plug them in.\n\n" +
                    "Stay safe:\n" +
                    "• Never plug in a USB drive you found or received unexpectedly\n" +
                    "• Lock your screen when stepping away (Win + L)\n" +
                    "• Disable AutoPlay/AutoRun on Windows"),

                (new[] { "online shopping", "shop online", "e-commerce", "credit card online" }, "shopping",
                    "🛒 ONLINE SHOPPING SAFETY\n\n" +
                    "Tips:\n" +
                    "• Only shop on HTTPS sites with a clear returns policy\n" +
                    "• Use a virtual card or PayPal as a payment buffer\n" +
                    "• Research sellers carefully before buying\n" +
                    "• Never pay via EFT to a personal account on marketplaces"),
            };
        }
    }
}
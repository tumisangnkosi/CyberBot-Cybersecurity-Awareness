using System.Collections.Generic;

namespace CyberBotWPF.Engine
{
    /// <summary>
    /// Stores information the user shares during the conversation so the
    /// chatbot can recall and reference it later for personalised responses.
    /// Uses a generic Dictionary for flexible key-value memory storage.
    /// </summary>
    public class MemoryStore
    {
        // ── Generic dictionary for flexible memory storage ─────────────
        private readonly Dictionary<string, string> _memory = new();

        /// <summary>Tracks the last cybersecurity topic that was discussed.</summary>
        public string LastTopic { get; set; } = string.Empty;

        /// <summary>Tracks the last full response given, for "tell me more" flow.</summary>
        public string LastResponse { get; set; } = string.Empty;

        /// <summary>Number of messages exchanged in this session.</summary>
        public int MessageCount { get; set; } = 0;

        // ── Store and retrieve memory entries ──────────────────────────

        /// <summary>Saves a key-value pair to memory (e.g. "name" → "Thabo").</summary>
        public void Remember(string key, string value)
            => _memory[key.ToLower()] = value;

        /// <summary>
        /// Retrieves a stored value by key.
        /// Returns an empty string if the key has not been stored.
        /// </summary>
        public string Recall(string key)
            => _memory.TryGetValue(key.ToLower(), out string? val) ? val : string.Empty;

        /// <summary>Returns true if the given key exists in memory.</summary>
        public bool Has(string key)
            => _memory.ContainsKey(key.ToLower());

        /// <summary>Returns the user's stored name, or "there" as a friendly fallback.</summary>
        public string UserName
        {
            get => Has("name") ? Recall("name") : "there";
            set => Remember("name", value);
        }

        /// <summary>Returns the user's stored favourite topic, or empty string.</summary>
        public string FavouriteTopic
        {
            get => Recall("favourite_topic");
            set => Remember("favourite_topic", value);
        }
    }
}
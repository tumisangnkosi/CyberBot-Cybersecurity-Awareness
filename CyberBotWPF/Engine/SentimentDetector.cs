using System;
using System.Collections.Generic;

namespace CyberBotWPF.Engine
{
    /// <summary>
    /// Detects user emotional tone and returns adaptive empathetic responses.
    /// Improved for robustness, natural language matching, and GUI chatbot flow.
    /// </summary>
    public class SentimentDetector
    {
        // ── Sentiment keyword lists ────────────────────────────────────

        private static readonly List<string> WorriedKeywords = new()
        {
            "worried", "scared", "afraid", "nervous", "anxious", "fear",
            "unsafe", "danger", "terrified", "panic", "stress", "stressed",
            "concerned", "uneasy", "help me", "what do i do", "i'm scared",
            "im scared", "frightened"
        };

        private static readonly List<string> FrustratedKeywords = new()
        {
            "frustrated", "annoyed", "angry", "hate", "useless", "terrible",
            "this is stupid", "doesn't work", "not working", "confusing",
            "confused", "lost", "don't understand", "makes no sense",
            "complicated", "difficult", "hard", "tired of", "annoying"
        };

        private static readonly List<string> CuriousKeywords = new()
        {
            "curious", "interesting", "tell me more", "how does", "why does",
            "what is", "explain", "i want to know", "i wonder", "really",
            "how do i", "can you explain", "what happens", "show me",
            "elaborate", "learn more"
        };

        private static readonly List<string> HappyKeywords = new()
        {
            "great", "awesome", "thanks", "thank you", "helpful", "love this",
            "amazing", "perfect", "nice", "good", "cool", "excellent",
            "fantastic", "brilliant", "dankie", "lekker", "happy"
        };

        // ── Sentiment enum ─────────────────────────────────────────────

        public enum Sentiment
        {
            Neutral,
            Worried,
            Frustrated,
            Curious,
            Happy
        }

        // ── Main detection method ──────────────────────────────────────

        /// <summary>
        /// Analyses input text and returns detected sentiment.
        /// Uses flexible matching for natural chatbot interaction.
        /// </summary>
        public static Sentiment Detect(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return Sentiment.Neutral;

            string lower = input.ToLowerInvariant();

            // Priority order matters (worried overrides curious etc.)
            if (ContainsAny(lower, WorriedKeywords))
                return Sentiment.Worried;

            if (ContainsAny(lower, FrustratedKeywords))
                return Sentiment.Frustrated;

            if (ContainsAny(lower, HappyKeywords))
                return Sentiment.Happy;

            if (ContainsAny(lower, CuriousKeywords))
                return Sentiment.Curious;

            return Sentiment.Neutral;
        }

        // ── Empathy builder ───────────────────────────────────────────

        /// <summary>
        /// Returns emotionally adaptive chatbot opening lines.
        /// Improves conversational realism and engagement.
        /// </summary>
        public static string GetEmpathyPrefix(Sentiment sentiment, string userName)
        {
            return sentiment switch
            {
                Sentiment.Worried =>
                    $"I understand why you’d feel that way, {userName}. Cybersecurity can feel overwhelming, but I’ve got you covered.\n\n",

                Sentiment.Frustrated =>
                    $"I hear you, {userName}. Let’s slow this down and make it simple so it’s easier to follow.\n\n",

                Sentiment.Curious =>
                    $"Great curiosity, {userName}! That’s exactly how you build strong cyber awareness. Let’s break it down.\n\n",

                Sentiment.Happy =>
                    $"Love that positive energy, {userName}! 😊 Let’s keep going.\n\n",

                _ => string.Empty
            };
        }

        // ── Helper method (cleaner + reusable) ────────────────────────

        private static bool ContainsAny(string input, List<string> keywords)
        {
            foreach (string keyword in keywords)
            {
                if (input.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
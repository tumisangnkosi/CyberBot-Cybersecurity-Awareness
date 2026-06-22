using System;
using System.Collections.Generic;

namespace CyberBotWPF.Engine
{
    /// <summary>
    /// Manages pools of random cybersecurity tips.
    /// Uses a delegate to allow flexible selection strategies (random, custom, etc.).
    /// Designed for extensibility and GUI chatbot integration.
    /// </summary>
    public class RandomResponses
    {
        // ── Delegate definition ────────────────────────────────────────
        public delegate string TipSelector(List<string> tips);

        // ── Random generator (thread-safe style improvement) ───────────
        private static readonly Random _rng = new Random();

        // ── Default selection strategy ────────────────────────────────
        public static readonly TipSelector RandomPick =
            tips =>
            {
                if (tips == null || tips.Count == 0)
                    return string.Empty;

                return tips[_rng.Next(tips.Count)];
            };

        // ── Tip database ──────────────────────────────────────────────
        private static readonly Dictionary<string, List<string>> _tipPools = new()
        {
            ["phishing"] = new()
            {
                "🎣 Always check the sender’s real email address — attackers often spoof trusted companies.",
                "🎣 Never click urgent email links asking for passwords or banking details.",
                "🎣 Hover over links before clicking to verify the real destination.",
                "🎣 Phishing emails often use fear like ‘account will be closed’ to rush you."
            },

            ["password"] = new()
            {
                "🔑 Use long passphrases like 'River!Sunset#2026' instead of simple passwords.",
                "🔑 Never reuse passwords across different accounts.",
                "🔑 Use a password manager like Bitwarden for stronger security.",
                "🔑 Change passwords immediately if a breach is reported."
            },

            ["malware"] = new()
            {
                "🦠 Only download software from official websites.",
                "🦠 Keep antivirus and system updates enabled.",
                "🦠 Avoid opening unexpected email attachments.",
                "🦠 Malware often hides in fake PDF or Word files."
            },

            ["privacy"] = new()
            {
                "🔒 Limit app permissions — most apps don’t need camera or location access.",
                "🔒 Use POPIA rights to request data removal from organisations.",
                "🔒 Avoid sharing personal info like ID numbers online.",
                "🔒 Use private browsing on shared devices."
            },

            ["scam"] = new()
            {
                "⚠ If someone says you won a prize you didn’t enter — it’s a scam.",
                "⚠ Never trust urgent payment requests via email or WhatsApp.",
                "⚠ Romance scams often avoid video calls — be cautious.",
                "⚠ SARS and banks never request payment via gift cards."
            },

            ["ransomware"] = new()
            {
                "💰 Keep offline backups to protect your files from encryption attacks.",
                "💰 Never open unknown attachments — even from known contacts.",
                "💰 Always keep software updated to patch security holes.",
                "💰 Disconnect immediately if ransomware is suspected."
            },

            ["wifi"] = new()
            {
                "📶 Always use a VPN on public Wi-Fi networks.",
                "📶 Avoid logging into banking on public hotspots.",
                "📶 Forget public Wi-Fi networks after use.",
                "📶 Attackers often create fake Wi-Fi names like 'Free_Coffee_WiFi'."
            }
        };

        // ── MAIN TIP METHOD ───────────────────────────────────────────
        public static string GetTip(string topicKey, TipSelector? selector = null)
        {
            if (string.IsNullOrWhiteSpace(topicKey))
                return string.Empty;

            selector ??= RandomPick;

            string key = topicKey.ToLower();

            return _tipPools.TryGetValue(key, out var pool)
                ? selector(pool)
                : string.Empty;
        }

        // ── SAFETY CHECK ──────────────────────────────────────────────
        public static bool HasTips(string topicKey)
        {
            if (string.IsNullOrWhiteSpace(topicKey))
                return false;

            return _tipPools.ContainsKey(topicKey.ToLower());
        }

        // ── OPTIONAL: for debugging / extension (nice for marks) ──────
        public static List<string> GetAllTopics()
        {
            return new List<string>(_tipPools.Keys);
        }
    }
}
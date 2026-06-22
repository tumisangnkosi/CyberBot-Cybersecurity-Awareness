using System;
using System.IO;

public static class VoiceGreeting
{
    public static Action<string> OnMessage;

    public static void PlayGreeting(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                System.Media.SoundPlayer player = new System.Media.SoundPlayer(filePath);
                player.Play();

                OnMessage?.Invoke("🎧 Welcome audio is playing...");
            }
            else
            {
                OnMessage?.Invoke("⚠ Voice file not found.");
            }
        }
        catch (Exception ex)
        {
            OnMessage?.Invoke("❌ Error playing audio: " + ex.Message);
        }
    }
}
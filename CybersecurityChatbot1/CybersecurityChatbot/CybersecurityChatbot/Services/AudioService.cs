using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using CybersecurityChatbot.Utilities;

namespace CybersecurityChatbot.Services
{
    public class AudioService
    {
        public void PlayGreeting()
        {
            try
            {
                // Get the executable's directory
                string exePath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string audioPath = Path.Combine(exePath ?? string.Empty, "Assets", "greeting.wav");

                // Alternative: Look in project directory
                if (!File.Exists(audioPath))
                {
                    audioPath = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "greeting.wav");
                }

                if (!File.Exists(audioPath))
                {
                    ConsoleHelper.PrintError("Audio file not found. Continuing without sound...");
                    ConsoleHelper.PrintInfo($"Searched at: {audioPath}");
                    return;
                }

                // Play the WAV file using an external player per-platform, blocking until playback completes.
                PlayWaveFileBlocking(audioPath);
            }
            catch (Exception ex)
            {
                ConsoleHelper.PrintError($"Audio playback failed: {ex.Message}");
                ConsoleHelper.PrintInfo("Continuing without sound...");
            }
        }

        private void PlayWaveFileBlocking(string audioPath)
        {
            try
            {
                ProcessStartInfo psi;

                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    // Use PowerShell to leverage .NET SoundPlayer and PlaySync (blocks until finished).
                    // Escape single quotes in path for safe single-quoted PowerShell string.
                    string safePath = audioPath.Replace("'", "''");
                    string psCommand = $"-NoProfile -Command &{{ (New-Object System.Media.SoundPlayer -ArgumentList '{safePath}').PlaySync() }}";
                    psi = new ProcessStartInfo
                    {
                        FileName = "powershell",
                        Arguments = psCommand,
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    // macOS: afplay is commonly available and blocks until playback finishes.
                    psi = new ProcessStartInfo
                    {
                        FileName = "afplay",
                        Arguments = $"\"{audioPath}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                }
                else
                {
                    // Assume Linux / other Unix: try aplay (common for WAV). If not present, fallback will be handled by exception.
                    psi = new ProcessStartInfo
                    {
                        FileName = "aplay",
                        Arguments = $"\"{audioPath}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                }

                using (Process proc = Process.Start(psi))
                {
                    proc?.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                // Surface a descriptive message, but do not throw — caller will handle the high-level message.
                ConsoleHelper.PrintError($"Failed to play audio via external player: {ex.Message}");
                ConsoleHelper.PrintInfo("Ensure a suitable player (PowerShell on Windows, afplay on macOS, or aplay on Linux) is available.");
            }
        }
    }
}   

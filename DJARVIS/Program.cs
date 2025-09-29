using DJARVIS;
using NAudio.Wave;
using Newtonsoft.Json.Linq;
using Vosk;
using System.Configuration;
using ConfigurationManager = System.Configuration.ConfigurationManager;

class Program
{
    private static bool isAwake = false;
    private const string wakeWord = "джарвис";
    private static SpotifyClient spotifyClient;
    private static SpotfyController spotifyController;

    static void Main(string[] args)
    {
        // Инициализация Spotify клиента
        spotifyClient = new SpotifyClient(
            ConfigurationManager.AppSettings["clientId"],
            ConfigurationManager.AppSettings["clientSecret"], 
            ConfigurationManager.AppSettings["refreshToken"]
        );
        
        spotifyController = new SpotfyController(spotifyClient);

        Vosk.Vosk.SetLogLevel(0); 
        const string modelPath = @"models\vosk-model-ru-0.42";
        var model = new Model(modelPath);

        using var waveIn = new WaveInEvent
        {
            DeviceNumber = 0, 
            WaveFormat = new WaveFormat(16000, 1)
        };

        var rec = new VoskRecognizer(model, 16000.0f);

        waveIn.DataAvailable += async (s, a) =>
        {
            if (rec.AcceptWaveform(a.Buffer, a.BytesRecorded))
            {
                var result = JObject.Parse(rec.Result());
                var text = result["text"]?.ToString().ToLower();
                
                if (!string.IsNullOrEmpty(text))
                {
                    Console.WriteLine($"Распознано: {text}");

                    if (!isAwake)
                    {
                        if (text.Contains(wakeWord))
                        {
                            isAwake = true;
                            Console.WriteLine("👂 Слушаю команду...");
                            var speaker = new Speaker();
                            speaker.Say("Слушаю вас");
                        }
                    }
                    else
                    {
                        // Обработка команд
                        await HandleCommand(text);
                    }
                }
            }
        };

        Console.WriteLine($"Ожидаю ключевое слово: '{wakeWord}'...");
        waveIn.StartRecording();

        Console.CancelKeyPress += (s, e) => waveIn.StopRecording();
        while (true) { }
    }

    private static async Task HandleCommand(string text)
    {
        try
        {
            if (text.Contains("включи музыку"))
            {
                await spotifyController.PlayPlaylist();
            }
            else if (text.Contains("выключи музыку"))
            {
                await spotifyController.Pause();
            }
            else if (text.Contains("продолжи музыку"))
            {
                await spotifyController.Resume();
            }
            else if (text.Contains("следующая"))
            {
                await spotifyController.Next();
            }
            else if (text.Contains("предыдущая"))
            {
                await spotifyController.Previous();
            }
            else if (text.Contains("громкость"))
            {
                var volume = VolumeController.ParseVolume(text);
                await spotifyController.SetVolume(volume);
            }
            else if (text.Contains("какая песня"))
            {
                var speaker = new Speaker();
                var track = await spotifyController.GetCurrentTrack();
                speaker.Say("Сейчас играет: " + track);
            }
            else if (text.Contains("включи трек"))
            {
                // Извлекаем название трека после команды
                var trackName = ExtractTrackName(text, "включи трек");
                if (!string.IsNullOrEmpty(trackName))
                {
                    await spotifyController.PlayTrack(trackName);
                }
            }
            else if (text.Contains("включи плейлист"))
            {
                // Извлекаем название плейлиста после команды
                var playlistName = ExtractTrackName(text, "включи плейлист");
                if (!string.IsNullOrEmpty(playlistName))
                {
                    await spotifyController.PlayPlaylistByName(playlistName);
                }
            }
            else if (text.Contains("поиск") && text.Contains("трек"))
            {
                var trackName = ExtractTrackName(text, "поиск трек");
                if (!string.IsNullOrEmpty(trackName))
                {
                    await spotifyController.PlayTrack(trackName);
                }
            }
            else if (text.Contains("спасибо") || text.Contains("отстань"))
            {
                Console.WriteLine("😴 Возвращаюсь в режим ожидания...");
                var speaker = new Speaker();
                speaker.Say("Всегда к вашим услугам");
                isAwake = false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка: {ex.Message}");
        }
    }

    // Метод для извлечения названия трека/плейлиста из команды
    private static string ExtractTrackName(string text, string command)
    {
        var startIndex = text.IndexOf(command) + command.Length;
        if (startIndex >= text.Length) return null;
        
        var trackName = text.Substring(startIndex).Trim();
        return string.IsNullOrWhiteSpace(trackName) ? null : trackName;
    }
}
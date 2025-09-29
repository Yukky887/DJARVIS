using System.Speech.Synthesis;

namespace DJARVIS;

public class Speaker
{
    private readonly SpeechSynthesizer synth = new SpeechSynthesizer();

    public Speaker()
    {
        synth.SetOutputToDefaultAudioDevice();
        synth.Rate = 0;   // скорость речи
        synth.Volume = 100; // громкость речи
    }

    public void Say(string text)
    {
        synth.SpeakAsync(text);
    }
}
using NAudio.Wave;

namespace MorseCodeExtractor;

/// <summary>
/// Generates test audio files with Morse code.
/// </summary>
public static class TestAudioGenerator
{
    private static readonly Dictionary<char, string> CharToMorse = new()
    {
        { 'A', ".-" },
        { 'B', "-..." },
        { 'C', "-.-." },
        { 'D', "-.." },
        { 'E', "." },
        { 'F', "..-." },
        { 'G', "--." },
        { 'H', "...." },
        { 'I', ".." },
        { 'J', ".---" },
        { 'K', "-.-" },
        { 'L', ".-.." },
        { 'M', "--" },
        { 'N', "-." },
        { 'O', "---" },
        { 'P', ".--." },
        { 'Q', "--.-" },
        { 'R', ".-." },
        { 'S', "..." },
        { 'T', "-" },
        { 'U', "..-" },
        { 'V', "...-" },
        { 'W', ".--" },
        { 'X', "-..-" },
        { 'Y', "-.--" },
        { 'Z', "--.." },
        { '0', "-----" },
        { '1', ".----" },
        { '2', "..---" },
        { '3', "...--" },
        { '4', "....-" },
        { '5', "....." },
        { '6', "-...." },
        { '7', "--..." },
        { '8', "---.." },
        { '9', "----." },
        { ' ', "/" },
    };

    /// <summary>
    /// Generates a WAV file containing Morse code for the given text.
    /// </summary>
    public static void GenerateMorseWav(string text, string outputPath, int frequency = 700, int wpm = 20)
    {
        const int sampleRate = 44100;

        // Calculate timing (in samples)
        double dotDurationMs = 1200.0 / wpm;
        int dotSamples = (int)(dotDurationMs * sampleRate / 1000);
        int dashSamples = dotSamples * 3;
        int elementGapSamples = dotSamples;
        int charGapSamples = dotSamples * 3;
        int wordGapSamples = dotSamples * 7;

        var samples = new List<float>();

        // Add initial silence
        AddSilence(samples, sampleRate / 2);

        foreach (char c in text.ToUpper())
        {
            if (CharToMorse.TryGetValue(c, out var morse))
            {
                if (morse == "/")
                {
                    // Word gap
                    AddSilence(samples, wordGapSamples);
                }
                else
                {
                    for (int i = 0; i < morse.Length; i++)
                    {
                        if (i > 0)
                        {
                            // Element gap
                            AddSilence(samples, elementGapSamples);
                        }

                        if (morse[i] == '.')
                        {
                            AddTone(samples, frequency, dotSamples, sampleRate);
                        }
                        else if (morse[i] == '-')
                        {
                            AddTone(samples, frequency, dashSamples, sampleRate);
                        }
                    }

                    // Character gap
                    AddSilence(samples, charGapSamples);
                }
            }
        }

        // Add final silence
        AddSilence(samples, sampleRate / 2);

        // Write WAV file
        using var writer = new WaveFileWriter(outputPath, new WaveFormat(sampleRate, 16, 1));
        foreach (var sample in samples)
        {
            writer.WriteSample(sample);
        }
    }

    private static void AddTone(List<float> samples, int frequency, int count, int sampleRate)
    {
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / sampleRate;
            float sample = (float)(0.8 * Math.Sin(2 * Math.PI * frequency * t));

            // Apply envelope to avoid clicks
            if (i < 100)
                sample *= i / 100f;
            else if (i > count - 100)
                sample *= (count - i) / 100f;

            samples.Add(sample);
        }
    }

    private static void AddSilence(List<float> samples, int count)
    {
        for (int i = 0; i < count; i++)
        {
            samples.Add(0);
        }
    }
}

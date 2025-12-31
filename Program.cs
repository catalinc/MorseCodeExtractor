using MorseCodeExtractor;

// Parse command line arguments
var options = ParseArguments(args);

if (options.ShowHelp)
{
    ShowHelp();
    return 0;
}

if (!string.IsNullOrEmpty(options.GenerateTest))
{
    Console.Error.WriteLine($"Generating test Morse code audio: \"{options.GenerateTestText}\"");
    TestAudioGenerator.GenerateMorseWav(options.GenerateTestText, options.GenerateTest, options.Frequency, options.Wpm);
    Console.Error.WriteLine($"Saved to: {options.GenerateTest}");
    return 0;
}

if (options.ListDevices)
{
    Console.WriteLine("Available audio capture devices:");
    foreach (var deviceInfo in AudioReader.ListDevices())
    {
        Console.WriteLine($"  {deviceInfo}");
    }
    return 0;
}

if (string.IsNullOrEmpty(options.File) && options.Device == null)
{
    Console.Error.WriteLine("Error: Either --file or --device must be specified.");
    Console.Error.WriteLine("Use --help for usage information.");
    return 1;
}

if (!string.IsNullOrEmpty(options.File) && options.Device != null)
{
    Console.Error.WriteLine("Error: Cannot specify both --file and --device.");
    return 1;
}

// Determine sample rate based on input
int sampleRate = !string.IsNullOrEmpty(options.File) ? GetFileSampleRate(options.File) : 16000;

// Create detector
var detector = new MorseSignalDetector(sampleRate, options.Frequency, options.Wpm, options.Threshold);

// Set up event handlers for verbose mode
if (options.Verbose)
{
    detector.OnMorseSequence += seq => Console.Error.Write(seq);
    detector.OnCharacterDecoded += ch =>
    {
        Console.Error.Write($" [{ch}] ");
    };
    detector.OnWordComplete += _ => Console.Error.WriteLine();
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    if (!string.IsNullOrEmpty(options.File))
    {
        // Process file
        if (!File.Exists(options.File))
        {
            Console.Error.WriteLine($"Error: File not found: {options.File}");
            return 1;
        }

        Console.Error.WriteLine($"Processing: {Path.GetFileName(options.File)}");
        Console.Error.WriteLine($"Frequency: {options.Frequency} Hz, WPM: {options.Wpm}, Threshold: {options.Threshold}");

        var progress = new Progress<double>(p =>
        {
            Console.Error.Write($"\rProgress: {p:P0}   ");
        });

        AudioReader.ProcessFile(options.File, detector, progress, cts.Token);
        Console.Error.WriteLine("\rProgress: 100%   ");
    }
    else if (options.Device != null)
    {
        // Process device
        Console.Error.WriteLine($"Capturing from device {options.Device.Value}...");
        Console.Error.WriteLine($"Frequency: {options.Frequency} Hz, WPM: {options.Wpm}, Threshold: {options.Threshold}");
        Console.Error.WriteLine("Press Ctrl+C to stop.");

        AudioReader.ProcessDeviceAsync(options.Device.Value, detector, cts.Token).Wait();
    }
}
catch (AggregateException ex) when (ex.InnerException is OperationCanceledException)
{
    Console.Error.WriteLine("\nStopped.");
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("\nStopped.");
}
catch (PlatformNotSupportedException ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

// Output results
string result = options.Raw ? detector.GetMorseOutput() : detector.GetDecodedText();

if (!string.IsNullOrEmpty(options.Output))
{
    File.WriteAllText(options.Output, result);
    Console.Error.WriteLine($"Output written to: {options.Output}");
}
else
{
    Console.WriteLine();
    Console.WriteLine(result);
}

return 0;

static int GetFileSampleRate(string filePath)
{
    try
    {
        using var reader = new NAudio.Wave.AudioFileReader(filePath);
        return reader.WaveFormat.SampleRate;
    }
    catch
    {
        return 44100;
    }
}

static void ShowHelp()
{
    Console.WriteLine("""
        Morse Code Extractor - Extract and decode Morse code from audio

        Usage: MorseCodeExtractor [options]

        Options:
          -f, --file <path>       Audio file to process (WAV, MP3, AIFF, AAC, M4A)
          -d, --device <index>    Audio capture device index (Windows only)
          -l, --list-devices      List available audio capture devices
          -o, --output <path>     Output file for decoded text (default: stdout)
          -hz, --frequency <hz>   Target tone frequency in Hz (default: 700)
          -w, --wpm <wpm>         Expected words per minute (default: 20)
          -t, --threshold <0-1>   Signal detection threshold (default: 0.1)
          -v, --verbose           Show Morse code sequences as they are detected
          -r, --raw               Output raw Morse code instead of decoded text
          -h, --help              Show this help message

        Examples:
          MorseCodeExtractor -f morse.wav
          MorseCodeExtractor -f morse.mp3 -hz 800 -w 15
          MorseCodeExtractor -d 0 -v
          MorseCodeExtractor -f morse.wav -o output.txt -r
        """);
}

static CommandOptions ParseArguments(string[] args)
{
    var options = new CommandOptions();

    for (int i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-f":
            case "--file":
                if (i + 1 < args.Length)
                    options.File = args[++i];
                break;

            case "-d":
            case "--device":
                if (i + 1 < args.Length && int.TryParse(args[++i], out int device))
                    options.Device = device;
                break;

            case "-l":
            case "--list-devices":
                options.ListDevices = true;
                break;

            case "-o":
            case "--output":
                if (i + 1 < args.Length)
                    options.Output = args[++i];
                break;

            case "-hz":
            case "--frequency":
                if (i + 1 < args.Length && int.TryParse(args[++i], out int freq))
                    options.Frequency = freq;
                break;

            case "-w":
            case "--wpm":
                if (i + 1 < args.Length && int.TryParse(args[++i], out int wpm))
                    options.Wpm = wpm;
                break;

            case "-t":
            case "--threshold":
                if (i + 1 < args.Length && double.TryParse(args[++i], out double threshold))
                    options.Threshold = threshold;
                break;

            case "-v":
            case "--verbose":
                options.Verbose = true;
                break;

            case "-r":
            case "--raw":
                options.Raw = true;
                break;

            case "-h":
            case "--help":
                options.ShowHelp = true;
                break;

            case "--generate-test":
                if (i + 1 < args.Length)
                    options.GenerateTest = args[++i];
                break;

            case "--test-text":
                if (i + 1 < args.Length)
                    options.GenerateTestText = args[++i];
                break;
        }
    }

    return options;
}

class CommandOptions
{
    public string? File { get; set; }
    public int? Device { get; set; }
    public bool ListDevices { get; set; }
    public string? Output { get; set; }
    public int Frequency { get; set; } = 700;
    public int Wpm { get; set; } = 20;
    public double Threshold { get; set; } = 0.1;
    public bool Verbose { get; set; }
    public bool Raw { get; set; }
    public bool ShowHelp { get; set; }
    public string? GenerateTest { get; set; }
    public string GenerateTestText { get; set; } = "SOS";
}

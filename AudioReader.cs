using NAudio.Wave;

namespace MorseCodeExtractor;

/// <summary>
/// Reads audio from files or capture devices.
/// </summary>
public static class AudioReader
{
    /// <summary>
    /// Process audio from a file.
    /// </summary>
    public static void ProcessFile(
        string filePath,
        MorseSignalDetector detector,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Audio file not found: {filePath}");

        using var reader = CreateReader(filePath);

        // Ensure mono for processing
        var monoReader = reader.WaveFormat.Channels > 1
            ? new StereoToMonoProvider(reader)
            : (ISampleProvider)reader;

        // Resample if needed (target 16kHz for efficiency)
        var sampleProvider = monoReader;

        var format = sampleProvider.WaveFormat;
        int bufferSize = format.SampleRate / 10; // 100ms buffer
        var buffer = new float[bufferSize];

        long totalSamples = reader.Length / (reader.WaveFormat.BitsPerSample / 8) / reader.WaveFormat.Channels;
        long processedSamples = 0;

        int samplesRead;
        while ((samplesRead = sampleProvider.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (samplesRead < buffer.Length)
            {
                var trimmed = new float[samplesRead];
                Array.Copy(buffer, trimmed, samplesRead);
                detector.ProcessSamples(trimmed);
            }
            else
            {
                detector.ProcessSamples(buffer);
            }

            processedSamples += samplesRead;
            progress?.Report((double)processedSamples / totalSamples);
        }

        detector.Flush();
    }

    /// <summary>
    /// Process audio from a capture device (platform-specific).
    /// </summary>
    public static async Task ProcessDeviceAsync(
        int deviceIndex,
        MorseSignalDetector detector,
        CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "Live device capture is only supported on Windows. " +
                "For other platforms, please record audio to a file first and use the --file option.");
        }

        await ProcessDeviceWindowsAsync(deviceIndex, detector, cancellationToken);
    }

    /// <summary>
    /// List available capture devices (Windows only).
    /// </summary>
    public static IEnumerable<string> ListDevices()
    {
        if (!OperatingSystem.IsWindows())
        {
            yield return "Device listing is only available on Windows.";
            yield break;
        }

        for (int i = 0; i < WaveInEvent.DeviceCount; i++)
        {
            var caps = WaveInEvent.GetCapabilities(i);
            yield return $"{i}: {caps.ProductName}";
        }
    }

    private static AudioFileReader CreateReader(string filePath)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        return extension switch
        {
            ".wav" or ".mp3" or ".aiff" or ".aac" or ".m4a" => new AudioFileReader(filePath),
            _ => throw new NotSupportedException($"Unsupported audio format: {extension}")
        };
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static async Task ProcessDeviceWindowsAsync(
        int deviceIndex,
        MorseSignalDetector detector,
        CancellationToken cancellationToken)
    {
        using var waveIn = new WaveInEvent
        {
            DeviceNumber = deviceIndex,
            WaveFormat = new WaveFormat(16000, 16, 1) // 16kHz, 16-bit, mono
        };

        var tcs = new TaskCompletionSource<bool>();

        waveIn.DataAvailable += (sender, e) =>
        {
            // Convert bytes to shorts
            var samples = new short[e.BytesRecorded / 2];
            Buffer.BlockCopy(e.Buffer, 0, samples, 0, e.BytesRecorded);
            detector.ProcessSamples(samples);
        };

        waveIn.RecordingStopped += (sender, e) =>
        {
            detector.Flush();
            tcs.TrySetResult(true);
        };

        waveIn.StartRecording();

        try
        {
            // Wait for cancellation
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when user stops recording
        }
        finally
        {
            waveIn.StopRecording();
            await tcs.Task;
        }
    }
}

/// <summary>
/// Converts stereo to mono by averaging channels.
/// </summary>
internal class StereoToMonoProvider : ISampleProvider
{
    private readonly ISampleProvider _source;
    private float[]? _stereoBuffer;

    public WaveFormat WaveFormat { get; }

    public StereoToMonoProvider(ISampleProvider source)
    {
        if (source.WaveFormat.Channels != 2)
            throw new ArgumentException("Source must be stereo");

        _source = source;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(
            source.WaveFormat.SampleRate, 1);
    }

    public int Read(float[] buffer, int offset, int count)
    {
        int stereoSamples = count * 2;
        _stereoBuffer ??= new float[stereoSamples];

        if (_stereoBuffer.Length < stereoSamples)
            _stereoBuffer = new float[stereoSamples];

        int samplesRead = _source.Read(_stereoBuffer, 0, stereoSamples);
        int monoSamples = samplesRead / 2;

        for (int i = 0; i < monoSamples; i++)
        {
            // Average left and right channels
            buffer[offset + i] = (_stereoBuffer[i * 2] + _stereoBuffer[i * 2 + 1]) / 2f;
        }

        return monoSamples;
    }
}

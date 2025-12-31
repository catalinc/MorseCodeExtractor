namespace MorseCodeExtractor;

/// <summary>
/// Detects Morse code signals from audio samples using the Goertzel algorithm.
/// </summary>
public class MorseSignalDetector
{
    private readonly int _sampleRate;
    private readonly int _targetFrequency;
    private readonly int _blockSize;
    private readonly double _threshold;

    // Goertzel coefficients
    private readonly double _coefficient;

    // Timing parameters (in samples)
    private readonly int _dotDuration;
    private readonly int _dashDuration;
    private readonly int _elementGap;
    private readonly int _charGap;
    private readonly int _wordGap;

    // State tracking
    private bool _signalOn;
    private int _signalDuration;
    private int _silenceDuration;
    private readonly List<MorseElement> _elements = [];
    private readonly System.Text.StringBuilder _currentChar = new();
    private readonly System.Text.StringBuilder _morseOutput = new();

    public event Action<string>? OnCharacterDecoded;
    public event Action<string>? OnWordComplete;
    public event Action<string>? OnMorseSequence;

    /// <summary>
    /// Creates a new Morse signal detector.
    /// </summary>
    /// <param name="sampleRate">Audio sample rate in Hz</param>
    /// <param name="targetFrequency">Target tone frequency in Hz (default 700Hz)</param>
    /// <param name="wordsPerMinute">Expected WPM for timing calculation (default 20)</param>
    /// <param name="threshold">Signal detection threshold (0-1, default 0.1)</param>
    public MorseSignalDetector(
        int sampleRate,
        int targetFrequency = 700,
        int wordsPerMinute = 20,
        double threshold = 0.1)
    {
        _sampleRate = sampleRate;
        _targetFrequency = targetFrequency;
        _threshold = threshold;

        // Block size for Goertzel (about 10ms of audio)
        _blockSize = sampleRate / 100;

        // Calculate Goertzel coefficient
        double normalizedFreq = (double)targetFrequency / sampleRate;
        _coefficient = 2.0 * Math.Cos(2.0 * Math.PI * normalizedFreq);

        // Calculate timing based on WPM
        // Standard: PARIS = 50 dot units, so 1 WPM = 50 dots per minute
        // Dot duration in milliseconds = 1200 / WPM
        double dotMs = 1200.0 / wordsPerMinute;

        // Convert to samples
        _dotDuration = (int)(dotMs * sampleRate / 1000);
        _dashDuration = _dotDuration * 3;
        _elementGap = _dotDuration;      // Gap between dots/dashes
        _charGap = _dotDuration * 3;     // Gap between characters
        _wordGap = _dotDuration * 7;     // Gap between words
    }

    /// <summary>
    /// Process a block of audio samples.
    /// </summary>
    public void ProcessSamples(float[] samples)
    {
        for (int i = 0; i < samples.Length; i += _blockSize)
        {
            int count = Math.Min(_blockSize, samples.Length - i);
            if (count < _blockSize / 2) break; // Skip if block is too small

            var block = new ArraySegment<float>(samples, i, count);
            double magnitude = ComputeGoertzelMagnitude(block);

            bool isSignalPresent = magnitude > _threshold;
            ProcessSignalState(isSignalPresent, count);
        }
    }

    /// <summary>
    /// Process a block of audio samples (short format).
    /// </summary>
    public void ProcessSamples(short[] samples)
    {
        // Convert to float
        var floatSamples = new float[samples.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            floatSamples[i] = samples[i] / 32768f;
        }
        ProcessSamples(floatSamples);
    }

    /// <summary>
    /// Signal end of audio stream to flush any remaining data.
    /// </summary>
    public void Flush()
    {
        if (_signalOn && _signalDuration > 0)
        {
            // Process final signal
            ProcessSignalEnd();
        }

        // Process any remaining character
        if (_currentChar.Length > 0)
        {
            FinalizeCharacter();
        }
    }

    /// <summary>
    /// Get the complete Morse code output.
    /// </summary>
    public string GetMorseOutput() => _morseOutput.ToString();

    /// <summary>
    /// Get the decoded text.
    /// </summary>
    public string GetDecodedText() => MorseCodeDecoder.Decode(_morseOutput.ToString());

    /// <summary>
    /// Reset the detector state.
    /// </summary>
    public void Reset()
    {
        _signalOn = false;
        _signalDuration = 0;
        _silenceDuration = 0;
        _elements.Clear();
        _currentChar.Clear();
        _morseOutput.Clear();
    }

    private double ComputeGoertzelMagnitude(ArraySegment<float> samples)
    {
        double s0 = 0, s1 = 0, s2 = 0;

        foreach (var sample in samples)
        {
            s0 = sample + _coefficient * s1 - s2;
            s2 = s1;
            s1 = s0;
        }

        // Compute magnitude squared
        double real = s1 - s2 * Math.Cos(2.0 * Math.PI * _targetFrequency / _sampleRate);
        double imag = s2 * Math.Sin(2.0 * Math.PI * _targetFrequency / _sampleRate);
        double magnitudeSquared = real * real + imag * imag;

        // Normalize by block size
        return Math.Sqrt(magnitudeSquared) / samples.Count;
    }

    private void ProcessSignalState(bool isSignalPresent, int sampleCount)
    {
        if (isSignalPresent)
        {
            if (!_signalOn)
            {
                // Signal just started
                if (_silenceDuration > 0)
                {
                    ProcessSilenceEnd();
                }
                _signalOn = true;
                _signalDuration = sampleCount;
            }
            else
            {
                // Signal continues
                _signalDuration += sampleCount;
            }
            _silenceDuration = 0;
        }
        else
        {
            if (_signalOn)
            {
                // Signal just ended
                ProcessSignalEnd();
                _signalOn = false;
                _silenceDuration = sampleCount;
            }
            else
            {
                // Silence continues
                _silenceDuration += sampleCount;

                // Check for character or word boundaries
                CheckSilenceDuration();
            }
            _signalDuration = 0;
        }
    }

    private void ProcessSignalEnd()
    {
        // Classify signal as dot or dash based on duration
        // Use threshold between dot and dash (2x dot duration)
        int threshold = (_dotDuration + _dashDuration) / 2;

        if (_signalDuration < threshold)
        {
            _currentChar.Append('.');
            _elements.Add(MorseElement.Dot);
            OnMorseSequence?.Invoke(".");
        }
        else
        {
            _currentChar.Append('-');
            _elements.Add(MorseElement.Dash);
            OnMorseSequence?.Invoke("-");
        }
    }

    private void ProcessSilenceEnd()
    {
        // Check if silence was long enough for character or word boundary
        if (_silenceDuration >= _wordGap / 2)
        {
            // Word gap - finalize character and add word separator
            FinalizeCharacter();
            if (_morseOutput.Length > 0 && !_morseOutput.ToString().EndsWith(" / "))
            {
                _morseOutput.Append(" / ");
                OnWordComplete?.Invoke(" ");
            }
        }
        else if (_silenceDuration >= _charGap / 2)
        {
            // Character gap
            FinalizeCharacter();
        }
        // Element gap (between dots/dashes) - no action needed
    }

    private void CheckSilenceDuration()
    {
        // Called during ongoing silence to check for timeouts
        if (_currentChar.Length > 0)
        {
            if (_silenceDuration >= _wordGap)
            {
                FinalizeCharacter();
                if (_morseOutput.Length > 0 && !_morseOutput.ToString().EndsWith(" / "))
                {
                    _morseOutput.Append(" / ");
                    OnWordComplete?.Invoke(" ");
                }
            }
            else if (_silenceDuration >= _charGap)
            {
                FinalizeCharacter();
            }
        }
    }

    private void FinalizeCharacter()
    {
        if (_currentChar.Length > 0)
        {
            string morse = _currentChar.ToString();

            if (_morseOutput.Length > 0 &&
                !_morseOutput.ToString().EndsWith(" ") &&
                !_morseOutput.ToString().EndsWith("/"))
            {
                _morseOutput.Append(' ');
            }

            _morseOutput.Append(morse);

            var decoded = MorseCodeDecoder.DecodeChar(morse);
            OnCharacterDecoded?.Invoke(decoded?.ToString() ?? "?");

            _currentChar.Clear();
            _elements.Clear();
        }
    }

    private enum MorseElement
    {
        Dot,
        Dash
    }
}

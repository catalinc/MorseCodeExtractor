# Morse Code Extractor

A cross-platform CLI application that detects and decodes Morse code from audio files or live audio input.

## Features

- **Audio file support** - WAV, MP3, AIFF, AAC, M4A
- **Live capture** - Real-time decoding from audio devices (Windows only)
- **Configurable detection** - Adjustable frequency, WPM, and threshold settings
- **Multiple output formats** - Decoded text or raw Morse code
- **Verbose mode** - Watch dots and dashes as they're detected
- **Test audio generation** - Create Morse code audio files for testing

## Requirements

- .NET 10.0 SDK (for building)
- Or use the self-contained single-file executable (no dependencies)

## Installation

### From Source

```bash
git clone https://github.com/yourusername/MorseCodeExtractor.git
cd MorseCodeExtractor
dotnet build
```

### Publish Single-File Executable

```bash
# macOS ARM64 (Apple Silicon)
dotnet publish -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true -o ./publish

# macOS x64 (Intel)
dotnet publish -c Release -r osx-x64 --self-contained -p:PublishSingleFile=true -o ./publish

# Windows x64
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o ./publish

# Linux x64
dotnet publish -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true -o ./publish
```

## Usage

```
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

Test Audio Generation:
  --generate-test <path>  Generate a test Morse code WAV file
  --test-text <text>      Text to encode (default: "SOS")
```

## Examples

### Decode an audio file

```bash
./MorseCodeExtractor -f morse.wav
```

### Decode with custom frequency and WPM

```bash
./MorseCodeExtractor -f morse.mp3 -hz 800 -w 15
```

### Output raw Morse code

```bash
./MorseCodeExtractor -f morse.wav -r
# Output: .... . .-.. .-.. --- / .-- --- .-. .-.. -..
```

### Save decoded text to file

```bash
./MorseCodeExtractor -f morse.wav -o decoded.txt
```

### Verbose mode (see detection in real-time)

```bash
./MorseCodeExtractor -f morse.wav -v
```

### Generate a test audio file

```bash
./MorseCodeExtractor --generate-test test.wav --test-text "HELLO WORLD"
```

### Live capture from microphone (Windows only)

```bash
# List available devices
./MorseCodeExtractor -l

# Capture from device 0
./MorseCodeExtractor -d 0 -v
```

## How It Works

1. **Audio Input** - Reads audio samples from file (using NAudio) or capture device
2. **Signal Detection** - Uses the Goertzel algorithm to efficiently detect the target tone frequency
3. **Pattern Recognition** - Classifies signals as dots or dashes based on duration, with timing derived from the configured WPM
4. **Decoding** - Converts Morse code sequences to text using standard International Morse Code

### Timing (based on WPM)

| Element | Duration |
|---------|----------|
| Dot | 1 unit |
| Dash | 3 units |
| Intra-character gap | 1 unit |
| Inter-character gap | 3 units |
| Word gap | 7 units |

At 20 WPM, 1 unit = 60ms.

## Tuning Detection Parameters

If decoding isn't working well, try adjusting these parameters:

- **Frequency (-hz)**: Match the tone frequency in your audio. Common values: 400-1000 Hz
- **WPM (-w)**: Match the speed of the Morse code. Standard range: 5-40 WPM
- **Threshold (-t)**: Lower values detect quieter signals but may pick up noise. Range: 0.01-0.5

## Supported Morse Code

- Letters: A-Z
- Numbers: 0-9
- Punctuation: . , ? ' ! / ( ) & : ; = + - _ " $ @

## Dependencies

- [NAudio](https://github.com/naudio/NAudio) - Audio processing library for .NET

## License

MIT License

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

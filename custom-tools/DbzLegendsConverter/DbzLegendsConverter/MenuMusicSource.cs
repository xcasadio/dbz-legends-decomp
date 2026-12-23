using CasaEngine.Framework.Audio.Streaming;

namespace DbzLegendsConverter;

/// <summary>
/// A track of the disc. The menus play track 3, which LoadUSAGI_B starts with FUN_800258F0(10, 3) and which loops
/// (docs/OPTIONS_AND_SAVE_STUDY.md, 1.6). The result screen plays track 5 once (docs/VS_SELECT_STUDY.md, 7).
/// </summary>
public sealed class MenuMusicSource
{
    private MenuMusicSource(string path)
    {
        Path = path;
    }

    public string Path { get; }

    /// <summary>Checks that the file is CD audio, which the engine can stream.</summary>
    /// <exception cref="InvalidDataException">The file is not a 44.1 kHz, 16 bit, stereo wav with audio in it.</exception>
    public static MenuMusicSource Read(string path)
    {
        WavFormatInfo format;
        // The reader leaves the stream open when it refuses the header, so the stream is closed here.
        using FileStream stream = File.OpenRead(path);
        try
        {
            using var reader = new WavStreamReader(stream, ownsStream: false);
            format = reader.Format;
        }
        catch (Exception exception) when (exception is InvalidDataException or NotSupportedException or EndOfStreamException)
        {
            throw new InvalidDataException($"'{path}' is not a wav file the engine can stream: {exception.Message}", exception);
        }

        if (format.SampleRate != 44100 || format.ChannelCount != 2 || format.DataLength == 0)
        {
            throw new InvalidDataException(
                $"'{path}' is not CD audio: {format.SampleRate} Hz, {format.ChannelCount} channels, {format.DataLength} bytes.");
        }

        return new MenuMusicSource(path);
    }
}

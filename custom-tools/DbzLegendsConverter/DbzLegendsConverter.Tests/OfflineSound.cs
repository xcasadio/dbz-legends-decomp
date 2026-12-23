using System.Reflection;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Backends;

namespace DbzLegendsConverter.Tests;

/// <summary>The real mixer of the engine on an output with no device: a test asks for each block and reads it.</summary>
/// <remarks>The output is an internal interface of the engine, so a proxy implements it: a member renamed there fails here
/// with its name.</remarks>
public class OfflineSound : DispatchProxy
{
    private delegate void RenderBlock(Span<float> interleavedStereo, int frames);

    private const int BlockFrames = 480;
    private const int SampleRate = 48000;

    private RenderBlock? _render;

    /// <returns>The sound service of a game, and the output it plays on.</returns>
    public static (AudioService Audio, OfflineSound Output) Start()
    {
        Type outputType = typeof(AudioService).Assembly.GetType("CasaEngine.Framework.Audio.Output.IAudioOutput", throwOnError: true)!;
        object output = Create(outputType, typeof(OfflineSound));
        var backend = (IAudioBackend)Activator.CreateInstance(
            typeof(SoftwareAudioBackend), BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { output, 8 }, null)!;
        return (new AudioService(backend), (OfflineSound)output);
    }

    /// <summary>Plays 40 ms and gives the last 10, left and right in turn. A change of mode fades in 10 ms.</summary>
    public float[] Render(AudioService audio)
    {
        var block = new float[BlockFrames * 2];
        for (int i = 0; i < 4; i++)
        {
            audio.Update((float)BlockFrames / SampleRate);
            _render!(block, BlockFrames);
        }

        return block;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? arguments)
    {
        switch (method!.Name)
        {
            case "TryOpen":
            case "get_IsAvailable":
                return true;
            case "get_SampleRate":
                return SampleRate;
            case "get_BufferFrames":
                return BlockFrames;
            case "get_BufferCount":
                return 4;
            case "get_UnderrunCount":
                return 0;
            case "Start":
                var callback = (Delegate)arguments![0]!;
                _render = callback.Method.CreateDelegate<RenderBlock>(callback.Target);
                return null;
            case "Dispose":
                return null;
            default:
                throw new NotSupportedException(method.Name);
        }
    }
}

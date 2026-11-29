using NAudio.Wave;

namespace AI_Arduino_Robot;

public static class AudioPlayer
{
    private static WaveOut? _outputDevice;
    private static AudioFileReader? _audioFile;

    public static void PlaySound(string filePath)
    {
        StopSound();

        _audioFile = new AudioFileReader(filePath);
        _outputDevice = new WaveOut();

        _outputDevice.PlaybackStopped += (sender, args) =>
        {
            _outputDevice?.Dispose();
            _outputDevice = null;
            _audioFile?.Dispose();
            _audioFile = null;
        };

        _outputDevice.Init(_audioFile);
        _outputDevice.Play();
    }

    public static void StopSound()
    {
        _outputDevice?.Stop();
    }
}

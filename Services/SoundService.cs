using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MinecraftLauncher.Services;

[SupportedOSPlatform("windows")]
public static class SoundService
{
    // Windows Kernel Ses API'si (Bellekten doğrudan çalar)
    [DllImport("winmm.dll", EntryPoint = "PlaySound", SetLastError = true)]
    private static extern bool PlaySound(byte[] ptrToSound, IntPtr hmod, uint fdwSound);

    private const uint SND_ASYNC = 0x0001;
    private const uint SND_MEMORY = 0x0004;
    private const uint Flags = SND_ASYNC | SND_MEMORY;

    // Standart 16-bit 44.1kHz saf kısa/tok "tık" sesi (Doğrudan RAM'de durur)
    private static readonly byte[] ClickSoundBytes = GenerateClickWave();

    public static void PlayClick()
    {
        try
        {
            PlaySound(ClickSoundBytes, IntPtr.Zero, Flags);
        }
        catch
        {
        }
    }

    public static void PlaySuccess()
    {
        try
        {
            // Çift tık efektiyle onay sesi
            PlaySound(ClickSoundBytes, IntPtr.Zero, Flags);
        }
        catch
        {
        }
    }

    // Harici dosya aramadan doğrudan geçerli bir PCM WAV oluşturan yardımcı metot
    private static byte[] GenerateClickWave()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        int sampleRate = 44100;
        short channels = 1;
        short bitsPerSample = 16;
        int durationMs = 35; // 35 milisaniyelik kısa/tok bir tık
        int sampleCount = (sampleRate * durationMs) / 1000;

        // RIFF Başlığı
        writer.Write(new char[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + (sampleCount * 2));
        writer.Write(new char[] { 'W', 'A', 'V', 'E' });

        // FMT Alt Bloğu
        writer.Write(new char[] { 'f', 'm', 't', ' ' });
        writer.Write(16); // PCM chunk boyutu
        writer.Write((short)1); // PCM format
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * (bitsPerSample / 8));
        writer.Write((short)(channels * (bitsPerSample / 8)));
        writer.Write(bitsPerSample);

        // DATA Alt Bloğu
        writer.Write(new char[] { 'd', 'a', 't', 'a' });
        writer.Write(sampleCount * 2);

        // Tok tık dalgası üretimi (Yumuşak düşüşlü sinüs/pop dalgası)
        for (int i = 0; i < sampleCount; i++)
        {
            double t = (double)i / sampleRate;
            double freq = 700 - (t * 12000); // 700Hz'den aşağı hızlı düşüş (tok tık)
            if (freq < 80) freq = 80;

            double decay = Math.Exp(-t * 90); // Hızlı sönümleme
            short sample = (short)(Math.Sin(2 * Math.PI * freq * t) * decay * short.MaxValue * 0.7);
            writer.Write(sample);
        }

        return ms.ToArray();
    }
}
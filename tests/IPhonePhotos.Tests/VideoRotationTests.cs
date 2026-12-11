using System.Buffers.Binary;
using IPhonePhotos.Core.Organize;
using Xunit;

namespace IPhonePhotos.Tests;

public class VideoRotationTests
{
    private static byte[] Atom(string type, params byte[][] body)
    {
        var content = body.SelectMany(b => b).ToArray();
        var a = new byte[8 + content.Length];
        BinaryPrimitives.WriteUInt32BigEndian(a, (uint)a.Length);
        System.Text.Encoding.ASCII.GetBytes(type).CopyTo(a, 4);
        content.CopyTo(a, 8);
        return a;
    }

    // tkhd versión 0: la matriz empieza en el byte 40 y el ancho va 36 bytes después.
    private static byte[] Tkhd(int a, int b, uint width)
    {
        var d = new byte[84];
        BinaryPrimitives.WriteInt32BigEndian(d.AsSpan(40), a);
        BinaryPrimitives.WriteInt32BigEndian(d.AsSpan(44), b);
        BinaryPrimitives.WriteUInt32BigEndian(d.AsSpan(76), width);
        return Atom("tkhd", d);
    }

    [Theory]
    [InlineData(0x10000, 0, 0)]
    [InlineData(0, 0x10000, 90)]
    [InlineData(-0x10000, 0, 180)]
    [InlineData(0, -0x10000, 270)]
    public void Reads_the_rotation_of_the_video_track_and_skips_the_sound_track(int a, int b, int expected)
    {
        using var sb = new Sandbox();
        var path = Path.Combine(sb.Dest, "v.mp4");
        var sound = Atom("trak", Tkhd(0, 0x10000, 0));            // pista de sonido (ancho 0): no cuenta
        var video = Atom("trak", Tkhd(a, b, 1920u << 16));
        File.WriteAllBytes(path, Atom("ftyp", new byte[8]).Concat(Atom("moov", sound, video)).ToArray());
        Assert.Equal(expected, CaptureDate.ReadRotation(path));
    }

    [Fact]
    public void A_file_that_is_not_a_video_has_no_rotation()
    {
        using var sb = new Sandbox();
        var path = Path.Combine(sb.Dest, "x.mov");
        File.WriteAllText(path, "no es un vídeo");
        Assert.Equal(0, CaptureDate.ReadRotation(path));
    }
}

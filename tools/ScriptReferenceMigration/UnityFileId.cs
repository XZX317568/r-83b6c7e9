using System.Buffers.Binary;
using System.Text;

// Unity's DLL MonoScript identity: signed first 32 bits of MD4("s\0\0\0" + namespace + name).
// This hash is a serialized object identifier, not a file integrity checksum.
internal static class UnityFileId
{
    public static int Compute(string ns, string name) =>
        BinaryPrimitives.ReadInt32LittleEndian(Md4(Encoding.UTF8.GetBytes("s\0\0\0" + ns + name)));

    public static void SelfTest()
    {
        foreach (var (text, expected) in new[] {
            ("", "31d6cfe0d16ae931b73c59d7e0c089c0"),
            ("a", "bde52cb31de33e46245e05fbdbd6fb24"),
            ("abc", "a448017aaf21d8525fc10ae87aa6729d"),
            ("abcdefghijklmnopqrstuvwxyz", "d79e1c308aa5bbcdeea8ed63df412da9") })
            if (Convert.ToHexString(Md4(Encoding.ASCII.GetBytes(text))).ToLowerInvariant() != expected)
                throw new Exception("MD4 identifier algorithm self-test failed");
    }

    private static byte[] Md4(byte[] input)
    {
        var padded = new byte[((input.Length + 8) / 64 + 1) * 64];
        input.CopyTo(padded, 0);
        padded[input.Length] = 0x80;
        BinaryPrimitives.WriteUInt64LittleEndian(padded.AsSpan(padded.Length - 8), (ulong)input.Length * 8);
        uint a = 0x67452301, b = 0xefcdab89, c = 0x98badcfe, d = 0x10325476;
        uint Rotate(uint v, int n) => (v << n) | (v >> (32 - n));
        for (int offset = 0; offset < padded.Length; offset += 64)
        {
            var x = new uint[16];
            for (int i = 0; i < 16; i++) x[i] = BinaryPrimitives.ReadUInt32LittleEndian(padded.AsSpan(offset + i * 4));
            uint aa = a, bb = b, cc = c, dd = d;
            void Step(int round, ref uint v, uint w, uint y, uint z, int k, int s)
            {
                uint f = round == 0 ? ((w & y) | (~w & z)) : round == 1 ? ((w & y) | (w & z) | (y & z)) : w ^ y ^ z;
                v = Rotate(unchecked(v + f + x[k] + (round == 0 ? 0 : round == 1 ? 0x5a827999u : 0x6ed9eba1u)), s);
            }
            int[][] order = { Enumerable.Range(0, 16).ToArray(), new[] {0,4,8,12,1,5,9,13,2,6,10,14,3,7,11,15}, new[] {0,8,4,12,2,10,6,14,1,9,5,13,3,11,7,15} };
            int[][] shifts = { new[] {3,7,11,19}, new[] {3,5,9,13}, new[] {3,9,11,15} };
            for (int r = 0; r < 3; r++) for (int i = 0; i < 16; i += 4)
            {
                Step(r, ref a,b,c,d,order[r][i],shifts[r][0]);
                Step(r, ref d,a,b,c,order[r][i+1],shifts[r][1]);
                Step(r, ref c,d,a,b,order[r][i+2],shifts[r][2]);
                Step(r, ref b,c,d,a,order[r][i+3],shifts[r][3]);
            }
            a = unchecked(a+aa); b = unchecked(b+bb); c = unchecked(c+cc); d = unchecked(d+dd);
        }
        var output = new byte[16];
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(0), a);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(4), b);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(8), c);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(12), d);
        return output;
    }
}

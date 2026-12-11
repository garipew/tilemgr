using System.Buffers.Binary;

namespace Tilemgr.Infra;

internal static class PngDimensions
{
	private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
	private static readonly byte[] Ihdr = [0x49, 0x48, 0x44, 0x52];

	public static bool TryRead(Stream image, out int width, out int height)
	{
		width = 0;
		height = 0;

		Span<byte> header = stackalloc byte[24];

		if (!TryReadExactly(image, header))
		{
			return false;
		}

		if (!header[..8].SequenceEqual(Signature) || !header[12..16].SequenceEqual(Ihdr))
		{
			return false;
		}

		width = BinaryPrimitives.ReadInt32BigEndian(header[16..20]);
		height = BinaryPrimitives.ReadInt32BigEndian(header[20..24]);

		return width > 0 && height > 0;
	}

	private static bool TryReadExactly(Stream stream, Span<byte> buffer)
	{
		var read = 0;

		while (read < buffer.Length)
		{
			var current = stream.Read(buffer[read..]);

			if (current == 0)
			{
				return false;
			}

			read += current;
		}

		return true;
	}
}

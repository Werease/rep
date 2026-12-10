using Anybyte.Exceptions;
namespace Anybyte.Servises;

public sealed class LimitedReadStream(Stream inner, long limit) : Stream
{
    private long read;
    private void Count(int length)
    {
        read += length;
        if (read > limit) throw new ApiException(502, "Response size exceeded");
    }
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
    { var length = await inner.ReadAsync(buffer, ct); Count(length); return length; }
    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
    { var length = await inner.ReadAsync(buffer.AsMemory(offset, count), ct); Count(length); return length; }
    public override int Read(byte[] buffer, int offset, int count)
    { var length = inner.Read(buffer, offset, count); Count(length); return length; }
    protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
    public override bool CanRead => inner.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

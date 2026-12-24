using Microsoft.AspNetCore.Http;

namespace Huzstudio.AspNetCore;

internal sealed class LimitedRequestBodyStream(Stream inner, long limit) : Stream
{
    private long consumed;
    public override bool CanRead => inner.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => Account(inner.Read(buffer, offset, Bound(count)));
    public override int Read(Span<byte> buffer) => Account(inner.Read(buffer[..Bound(buffer.Length)]));
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        Account(await inner.ReadAsync(buffer[..Bound(buffer.Length)], cancellationToken));
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    private int Bound(int count) => (int)Math.Min(count, Math.Max(1, limit - consumed + 1));
    private int Account(int count)
    {
        consumed += count;
        if (consumed > limit)
        {
            throw new BadHttpRequestException("The request body limit was exceeded.", StatusCodes.Status413PayloadTooLarge);
        }
        return count;
    }
    public override void Flush() => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    // Request owns the underlying stream. Disposing this wrapper must not close it.
    protected override void Dispose(bool disposing) { }
}

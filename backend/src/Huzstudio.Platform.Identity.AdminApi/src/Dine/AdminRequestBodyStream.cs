namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminRequestBodyStream(Stream source, long limit) : Stream
{
    private long count;
    public override bool CanRead => source.CanRead;
    public override bool CanWrite => false;
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int length) => Account(source.Read(buffer, offset, Bound(length)));
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => Account(await source.ReadAsync(buffer[..Bound(buffer.Length)], ct));
    public override Task<int> ReadAsync(byte[] buffer, int offset, int length, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, length), ct).AsTask();
    private int Bound(int length) => (int)Math.Min(length, Math.Max(1, limit - count + 1));
    private int Account(int length) { count += length; if (count > limit) { throw new BadHttpRequestException("Body limit exceeded.", 413); } return length; }
    public override void Flush() => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long length) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int length) => throw new NotSupportedException();
}

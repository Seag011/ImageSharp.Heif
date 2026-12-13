namespace ImageSharp.Heif.Tests;

internal sealed class NonSeekableStream : Stream
{
    private readonly Stream inner;
    public NonSeekableStream(Stream inner) => this.inner = inner;
    public override bool CanRead => inner.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => inner.CanWrite;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush() => inner.Flush();
    public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
    public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}

internal sealed class FailingWriteStream : MemoryStream
{
    public IOException Failure { get; } = new("Intentional write failure");
    public override void Write(ReadOnlySpan<byte> buffer) => throw Failure;
    public override void Write(byte[] buffer, int offset, int count) => throw Failure;
}

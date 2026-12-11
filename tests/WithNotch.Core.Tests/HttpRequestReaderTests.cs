using System.Text;
using WithNotch.Core.Net;

namespace WithNotch.Core.Tests;

public class HttpRequestReaderTests
{
    [Fact]
    public async Task Get_ParsesMethodPathAndHeaders()
    {
        var stream = Raw("GET /health HTTP/1.1\r\nHost: 127.0.0.1\r\nAccept: */*\r\n\r\n");

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.NotNull(request);
        Assert.Equal("GET", request!.Method);
        Assert.Equal("/health", request.Path);
        Assert.Equal("127.0.0.1", request.Header("host"));
        Assert.Equal(string.Empty, request.Body);
    }

    [Fact]
    public async Task Post_ReadsBodyAccordingToContentLength()
    {
        const string body = "{\"title\":\"Hola\"}";
        var stream = Raw(
            $"POST /notify HTTP/1.1\r\nContent-Type: application/json\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\n\r\n{body}");

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.NotNull(request);
        Assert.Equal("POST", request!.Method);
        Assert.Equal(body, request.Body);
    }

    [Fact]
    public async Task Headers_AreCaseInsensitive()
    {
        var stream = Raw("POST /notify HTTP/1.1\r\nX-WithNotch-Token: secreto\r\n\r\n");

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.Equal("secreto", request!.Header("x-withnotch-token"));
        Assert.Null(request.Header("x-otra"));
    }

    [Fact]
    public async Task QueryString_IsStrippedFromPath()
    {
        var stream = Raw("GET /state?expanded=1 HTTP/1.1\r\n\r\n");

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.Equal("/state", request!.Path);
    }

    [Fact]
    public async Task LowercaseMethod_IsUpperInvariant()
    {
        var stream = Raw("post /timer HTTP/1.1\r\n\r\n");

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.Equal("POST", request!.Method);
    }

    [Fact]
    public async Task EmptyStream_ReturnsNull()
    {
        Assert.Null(await HttpRequestReader.ReadAsync(new MemoryStream()));
    }

    [Fact]
    public async Task IncompleteHeaders_ReturnNull()
    {
        var stream = Raw("GET /health HTTP/1.1\r\nHost: 127.0.0.1\r\n");

        Assert.Null(await HttpRequestReader.ReadAsync(stream));
    }

    [Fact]
    public async Task MalformedRequestLine_ReturnsNull()
    {
        var stream = Raw("GET\r\n\r\n");

        Assert.Null(await HttpRequestReader.ReadAsync(stream));
    }

    [Fact]
    public async Task BodySplitAcrossReads_IsReassembled()
    {
        const string body = "{\"label\":\"Te\",\"seconds\":60}";
        var payload = Encoding.UTF8.GetBytes($"POST /timer HTTP/1.1\r\nContent-Length: {body.Length}\r\n\r\n{body}");
        var stream = new DripStream(payload);

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.NotNull(request);
        Assert.Equal(body, request!.Body);
    }

    [Fact]
    public async Task OversizedBody_IsClampedToTheLimit()
    {
        var payload = new byte[HttpRequestReader.MaxBodyBytes + 4096];
        payload[0] = (byte)'x';
        var header = Encoding.ASCII.GetBytes($"POST /notify HTTP/1.1\r\nContent-Length: {payload.Length}\r\n\r\n");

        var stream = new MemoryStream();
        stream.Write(header);
        stream.Write(payload);
        stream.Position = 0;

        var request = await HttpRequestReader.ReadAsync(stream);

        Assert.NotNull(request);
        Assert.Equal(HttpRequestReader.MaxBodyBytes, request!.Body.Length);
    }

    private static MemoryStream Raw(string text) => new(Encoding.UTF8.GetBytes(text));

    /// <summary>Simula un socket que entrega la petición en trozos pequeños.</summary>
    private sealed class DripStream : MemoryStream
    {
        public DripStream(byte[] data) : base(data)
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
            => base.Read(buffer, offset, Math.Min(count, 3));

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => base.ReadAsync(buffer[..Math.Min(buffer.Length, 3)], cancellationToken);
    }
}

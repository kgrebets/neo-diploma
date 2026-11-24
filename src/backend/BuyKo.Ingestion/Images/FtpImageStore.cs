using FluentFTP;
using Microsoft.Extensions.Options;

namespace BuyKo.Ingestion.Images;

/// <summary>Where product photos are put: the site's <c>wwwroot/images</c>. Abstracted so the photo step is testable.</summary>
public interface IImageStore
{
    /// <param name="path">Relative to the images folder, e.g. "1/123.webp"; folders are created as needed.</param>
    Task UploadAsync(string path, byte[] content, CancellationToken ct);
}

/// <summary>
/// Uploads to the hosting over FTP with explicit TLS (FTPS). One connection for the whole run, opened on first use.
/// </summary>
internal sealed class FtpImageStore(IOptions<ProductImageOptions> options) : IImageStore, IAsyncDisposable
{
    private AsyncFtpClient? _client;

    public async Task UploadAsync(string path, byte[] content, CancellationToken ct)
    {
        var client = await ConnectAsync(ct);
        var remote = $"{options.Value.FtpDirectory.TrimEnd('/')}/{path}".TrimStart('/');
        var status = await client.UploadBytes(content, remote, FtpRemoteExists.Overwrite, createRemoteDir: true, token: ct);
        if (status != FtpStatus.Success)
        {
            throw new IOException($"FTP upload of {remote} failed ({status}).");
        }
    }

    private async Task<AsyncFtpClient> ConnectAsync(CancellationToken ct)
    {
        if (_client is { IsConnected: true })
        {
            return _client;
        }

        var o = options.Value;
        _client ??= new AsyncFtpClient(o.FtpHost, o.FtpUsername, o.FtpPassword, o.FtpPort, new FtpConfig
        {
            EncryptionMode = FtpEncryptionMode.Explicit,
            ValidateAnyCertificate = false,
            ConnectTimeout = 30_000,
            DataConnectionType = FtpDataConnectionType.AutoPassive,
        });
        await _client.Connect(ct);
        return _client;
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is not null)
        {
            if (_client.IsConnected)
            {
                await _client.Disconnect();
            }

            _client.Dispose();
        }
    }
}

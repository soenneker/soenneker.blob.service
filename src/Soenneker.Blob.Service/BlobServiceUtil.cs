using System.Net.Http;
using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Soenneker.Blob.Service.Abstract;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.ValueTask;
using Soenneker.Utils.AsyncSingleton;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Blob.Service;

/// <inheritdoc cref="IBlobServiceUtil"/>
public sealed class BlobServiceUtil : IBlobServiceUtil
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly AsyncSingleton<BlobServiceClient> _client;
    private readonly string _httpClientCacheKey = $"{nameof(BlobServiceUtil)}:{Guid.NewGuid():N}";

    public BlobServiceUtil(IConfiguration config, IHttpClientCache httpClientCache)
    {
        _config = config;
        _httpClientCache = httpClientCache;
        _client = new AsyncSingleton<BlobServiceClient>(this,
            static (state, token) => ((BlobServiceUtil)state).CreateClient(token));
    }

    private async ValueTask<BlobServiceClient> CreateClient(CancellationToken token)
    {
        HttpClient client = await _httpClientCache.Get(_httpClientCacheKey, cancellationToken: token).NoSync();

        var clientOptions = new BlobClientOptions
        {
            Transport = new HttpClientTransport(client)
        };

        var connectionString = _config.GetStringStrict("Azure:Storage:Blob:ConnectionString");
        return new BlobServiceClient(connectionString, clientOptions);
    }

    public ValueTask<BlobServiceClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    /// <summary>
    /// Asynchronously releases resources used by the current instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync().NoSync();
        await _httpClientCache.Remove(_httpClientCacheKey).NoSync();
    }

    /// <summary>
    /// Releases resources used by the current instance.
    /// </summary>
    public void Dispose()
    {
        _client.Dispose();
        _httpClientCache.RemoveSync(_httpClientCacheKey);
    }
}

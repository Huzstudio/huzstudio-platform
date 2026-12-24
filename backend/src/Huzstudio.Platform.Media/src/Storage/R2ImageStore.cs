using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using System.Net;

namespace Huzstudio.Platform.Media;

public sealed class R2ImageStore : IImageStore, IDisposable
{
    private readonly IAmazonS3 client;
    private readonly string bucket;
    public bool Available => true;
    public R2ImageStore(R2StorageOptions options)
    {
        bucket = options.Bucket;
        client = new AmazonS3Client(new BasicAWSCredentials(options.AccessKeyId, options.SecretAccessKey), new AmazonS3Config
        {
            ServiceURL = "https://" + options.AccountId + ".r2.cloudflarestorage.com",
            AuthenticationRegion = "auto",
            ForcePathStyle = true,
            DisableLogging = true,
            LogResponse = false,
            LogMetrics = false,
            MaxErrorRetry = 0,
            Timeout = TimeSpan.FromSeconds(3),
            HttpClientFactory = new R2HttpClientFactory(),
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        });
    }
    public async Task PutAsync(string key, byte[] webp, CancellationToken cancellationToken)
    {
        ValidateKey(key); WebpStoragePayload.Validate(webp);
        using var body = new MemoryStream(webp, writable: false);
        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = body,
            ContentType = "image/webp",
            UseChunkEncoding = false,
            DisablePayloadSigning = true,
            AutoCloseStream = false,
            Headers = { CacheControl = "private, no-store" }
        }, cancellationToken);
    }
    public async Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken)
    {
        ValidateKey(key);
        try
        {
            using var result = await client.GetObjectAsync(bucket, key, cancellationToken);
            if (result.ContentLength > 4194304) { throw new InvalidOperationException("Image object exceeded its storage profile."); }
            using var output = new MemoryStream(); byte[] buffer = new byte[8192]; int count;
            while ((count = await result.ResponseStream.ReadAsync(buffer, cancellationToken)) != 0)
            {
                if (output.Length + count > 4194304) { throw new InvalidOperationException("Image object exceeded its storage profile."); }
                await output.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
            }
            return output.ToArray();
        }
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound || error.ErrorCode is "NoSuchKey" or "NotFound") { return null; }
    }
    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        ValidateKey(key); await client.DeleteObjectAsync(bucket, key, cancellationToken);
    }
    private static void ValidateKey(string key)
    {
        if (!key.StartsWith("images/", StringComparison.Ordinal) && !key.StartsWith("verification/", StringComparison.Ordinal)
            || key.Length > 200 || key.Contains("..", StringComparison.Ordinal) || !key.EndsWith(".webp", StringComparison.Ordinal)
            || key.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '/' and not '-' and not '.'))
        { throw new InvalidOperationException("Image object key is outside its owned prefix."); }
    }
    public void Dispose() => client.Dispose();
}

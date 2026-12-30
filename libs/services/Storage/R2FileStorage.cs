using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;

namespace Aisaka.Services.Storage;

public sealed class R2FileStorage : IFileStorage
{
    private readonly IAmazonS3 _client;
    private readonly TransferUtility _transferUtility;
    private readonly string _assetsBucket;
    private readonly string _thumbnailsBucket;

    public R2FileStorage(string serviceUrl, string accessKeyId, string secretAccessKey,
        string assetsBucket, string thumbnailsBucket)
    {
        _assetsBucket = assetsBucket;
        _thumbnailsBucket = thumbnailsBucket;
        _client = new AmazonS3Client(accessKeyId, secretAccessKey, new AmazonS3Config
        {
            ServiceURL = serviceUrl,
            AuthenticationRegion = "auto",
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            Timeout = TimeSpan.FromSeconds(90),
        });
        _transferUtility = new TransferUtility(_client);
    }

    private (string bucket, string key) Resolve(StorageArea area, string fileName) => area switch
    {
        StorageArea.Asset => (_assetsBucket, fileName),
        StorageArea.Thumbnail => (_thumbnailsBucket, fileName),
        StorageArea.GroupIcon => (_thumbnailsBucket, fileName),
        _ => throw new ArgumentOutOfRangeException(nameof(area), area, null),
    };

    public async Task PutIfAbsentAsync(StorageArea area, string fileName, Stream content)
    {
        var (bucket, key) = Resolve(area, fileName);
        if (await ObjectExistsAsync(bucket, key))
            return;

        await PutAsync(area, fileName, content);
    }

    public async Task PutAsync(StorageArea area, string fileName, Stream content)
    {
        var (bucket, key) = Resolve(area, fileName);
        if (content.CanSeek)
            content.Seek(0, SeekOrigin.Begin);

        await _transferUtility.UploadAsync(new TransferUtilityUploadRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = content,
            AutoCloseStream = false,
            DisablePayloadSigning = true,
        });
    }

    public async Task<Stream> GetAsync(StorageArea area, string fileName)
    {
        var (bucket, key) = Resolve(area, fileName);
        var response = await _client.GetObjectAsync(new GetObjectRequest
        {
            BucketName = bucket,
            Key = key,
        });
        return response.ResponseStream;
    }

    public async Task DeleteAsync(StorageArea area, string fileName)
    {
        var (bucket, key) = Resolve(area, fileName);
        await _client.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = bucket,
            Key = key,
        });
    }

    public async Task<bool> ExistsAsync(StorageArea area, string fileName)
    {
        var (bucket, key) = Resolve(area, fileName);
        return await ObjectExistsAsync(bucket, key);
    }

    private async Task<bool> ObjectExistsAsync(string bucket, string key)
    {
        try
        {
            await _client.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = bucket,
                Key = key,
            });
            return true;
        }
        catch (AmazonS3Exception e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }
}

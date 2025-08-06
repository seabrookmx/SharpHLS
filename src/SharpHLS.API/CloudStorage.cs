using Google.Cloud.Storage.V1;
using System.Net.Http.Headers;

namespace SharpHLS.API;

public class CloudStorage
{
    // TODO: config
    private static int BuffSizeBytes = 84000;
    private static string BucketName = "tstest-track-mp4-aac-128k";
    private static StorageClient _client = StorageClient.Create();

    public async Task<MemoryStream> ReadFileAsync(string path)
    {
        var stream = new MemoryStream(BuffSizeBytes);
        await _client.DownloadObjectAsync(BucketName, path, stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<MemoryStream> ReadFileRangeAsync(string path, long from, long to)
    {
        var stream = new MemoryStream(BuffSizeBytes);
        await _client.DownloadObjectAsync(BucketName, path, stream, new DownloadObjectOptions
        {
            Range = new RangeHeaderValue(from, to)
        });
        stream.Position = 0;
        return stream;
    }
}

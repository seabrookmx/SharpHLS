
using System.Text;
using System.Text.Json;
using SharpJaad;

namespace SharpHLS.API;

public static class HlsDatReader
{
    // TODO: config
    public static int BufferSizeBytes = 84000;

    public static readonly CloudStorage _cloudStorage = new();

    public static MemoryStream InsertADTSHeaders(MemoryStream stream, HLSSegment segment)
    {
        var outStream = new MemoryStream(BufferSizeBytes);

        var buffer = new byte[segment.Frames.Max(f => f.Size)];
        foreach (var frame in segment.Frames)
        {
            var header = AdtsHeader.FromLength(frame.Size);
            outStream.Write(header);

            stream.ReadExactly(buffer, 0, (int)frame.Size);
            outStream.Write(buffer, 0, (int)frame.Size);
        }

        outStream.Position = 0;
        return outStream;
    }


    public async static Task<List<HLSSegment>> GetHLSSegments(string path)
    {
        var stream = await _cloudStorage.ReadFileAsync($"{path[0]}/{path[1]}/{path[2]}/{path}.hlsdat.json");
        return await JsonSerializer.DeserializeAsync<List<HLSSegment>>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }

    public async static Task<MemoryStream> GetHLSManifest(string path)
    {
        var header = "#EXTM3U\n#EXT-X-VERSION:3\n#EXT-X-PLAYLIST-TYPE:VOD\n#EXT-X-MEDIA-SEQUENCE:0\n#EXT-X-TARGETDURATION:6\n";
        var elementTemplate = "#EXTINF:{0}\n{1}.aac-{2}.aac\n";
        var trailer = "#EXT-X-ENDLIST";

        var segments = await GetHLSSegments(path);

        var index = 0;
        string body = "";
        foreach (var segment in segments)
        {
            body += string.Format(elementTemplate, segment.Length, path, ++index);
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(header + body + trailer));
    }

    public async static Task<MemoryStream> GetAACSegment(string path, int segment)
    {
        var segments = await GetHLSSegments(path);
        var segmentData = segments[segment];

        var rawFrames = await _cloudStorage.ReadFileRangeAsync(
            $"{path[0]}/{path[1]}/{path[2]}/{path}.aac.mp4",
            segmentData.Offset,
            segmentData.Offset + segmentData.Size
        );

        return InsertADTSHeaders(rawFrames, segmentData);
    }
}

using SharpJaad.MP4;
using SharpJaad.MP4.API;
using System.Text;
using System.Text.Json;

namespace SharpJaad
{
    public record HLSSegment(long Offset, long Size, double Length, List<AACFrame> Frames);
    public record AACFrame(long Offset, long Size);

    public class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                if (!(args.Length == 2 || args.Length == 3))
                {
                    Console.WriteLine("usage:SharpHLS.CLI <infile> <outfile> [outaudiofile]");
                    return;
                }
                DecodeHls(args[0], args[1], args.Length == 3 ? args[2] : "");
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("error while decoding: " + e.ToString());
            }
        }

        private static void DecodeHls(string input, string output, string fileOutput)
        {
            using var inputFileStream = File.OpenRead(input);
            var cont = new MP4Container(inputFileStream);
            var movie = cont.GetMovie();
            var tracks = movie.GetTracks(AudioTrack.AudioCodec.AAC);
            if (tracks.Count == 0) throw new Exception("movie does not contain any AAC track");
            var track = (AudioTrack)tracks[0];

            FileStream? audioFileStream = null;
            if (!string.IsNullOrEmpty(fileOutput))
            {
                audioFileStream = new FileStream(fileOutput, FileMode.Create);
            }

            double targetDuration = 5.0;
            var segments = new List<HLSSegment>();

            double segmentStartTime = 0.0;
            long segmentStartOffset = -1;
            long currentSize = 0;
            double currentDuration = 0.0;
            var currentFrames = new List<AACFrame>();

            // TODO: test hax
            //

            int frameCount = 0;
            while (track.HasMoreFrames())
            {
                frameCount++;
                // This loop iterates through the audio frames, which are very
                // short pieces of audio (fractions of a second).
                // We iterate through these frames to model an HLSSegment, which
                // is effectively a batch of these frames that represents ~5s of audio. These
                // segments are what the downstream applications (browser, mobile app etc) will fetch when
                // buffering.
                // We record the metadata needed to produce the m3u8 manifest, as well as the
                // byte offsets for our API to range-read the right portion of the file for the given
                // segment.
                var frame = track.ReadNextFrame();
                if (segmentStartOffset == -1)
                {
                    segmentStartOffset = frame.GetOffset();
                }

                var frameTime = frame.GetTime();
                var frameSize = frame.GetSize();
                var frameOffset = frame.GetOffset();

                currentSize += frameSize;
                currentDuration = frameTime - segmentStartTime;
                currentFrames.Add(new(frameOffset, frameSize));

                if (currentDuration > targetDuration)
                {
                    segments.Add(new(
                        segmentStartOffset,
                        currentSize,
                        currentDuration,
                        currentFrames
                    ));

                    segmentStartTime += currentDuration;
                    segmentStartOffset += currentSize;
                    currentSize = 0;
                    currentFrames = new();
                }

                if (audioFileStream != null)
                {
                    // When an outputfile is configured, this code exports an AAC file with ADTS headers that
                    // can be played in VLC etc. This is the same logic the API uses with building it's AAC segments.
                    var buffer = frame.GetData();
                    audioFileStream.Write(AdtsHeader.FromLength(frame.GetSize()));
                    audioFileStream.Write(buffer);
                }
            }
            audioFileStream?.Dispose();

            if (currentSize > 0)
            {
                // write the last segment
                segments.Add(new(
                    segmentStartOffset,
                    currentSize,
                    currentDuration,
                    currentFrames
                ));
            }

            var serialized = JsonSerializer.Serialize(segments, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            using var hlsdatWriter = new FileStream(output, FileMode.Create);
            hlsdatWriter.Write(Encoding.UTF8.GetBytes(serialized));

            Console.WriteLine($"Frames: {frameCount}");
            Console.WriteLine($"Segments: {segments.Count}");

            var totalLength = segments.Select(s => s.Length).Sum();
            Console.WriteLine($"Length: {totalLength}s");

            var totalSize = segments.Select(s => s.Size).Sum();
            Console.WriteLine($"Size: {totalSize}bytes");
        }
    }
}

using Microsoft.AspNetCore.Mvc;

using System.Net;

namespace SharpHLS.API.Controllers;

[ApiController]
[Route("/v1")]
public class ApiController : ControllerBase
{
    private readonly ILogger<ApiController> _logger;

    public ApiController(ILogger<ApiController> logger/*, IConfiguration configuration*/)
    {
        _logger = logger;
    }

    public record CustomHttpResult(
        string ContentType,
        Stream ResponseData
    ) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context)
        {
            var response = context.HttpContext.Response;
            response.StatusCode = (int)HttpStatusCode.OK;
            response.ContentType = ContentType;
            response.ContentLength = ResponseData.Length;
            // TODO: is it possible to avoid this final copy?
            return ResponseData.CopyToAsync(response.Body);
        }
    }

    [HttpGet("{requestPath}")]
    public async Task<IActionResult> GetResponse(string requestPath)
    {
        var parts = requestPath.Split('.');
        if (parts.Length < 3)
        {
            // TODO: better error message
            return BadRequest();
        }

        // Playlist:
        //  f4091e1e-acdd-49c8-9d3e-cfe29b542196.128k.aac.m3u8
        // Key:
        //  f4091e1e-acdd-49c8-9d3e-cfe29b542196.128k.aac.key
        // Segment:
        //  f4091e1e-acdd-49c8-9d3e-cfe29b542196.128k.aac-1.aac
        var extension = parts[parts.Length - 1];
        var segment = parts[parts.Length - 2];
        var path = string.Join('.', parts[0..(parts.Length - 2)]);

        if (extension == "m3u8")
        {
            var data = await HlsDatReader.GetHLSManifest(path);
            return new CustomHttpResult("application/x-mpegurl", data);
        }
        else if (extension == "key")
        {
            // TODO: if/when we add encryption
            //return new CustomHttpResult("application/octet-stream ", data);
            return NotFound();
        }
        else if (extension == "aac")
        {
            var segmentIndex = int.Parse(segment.Split("-")[1]) - 1; // aac-1, aac-2, ...
            var data = await HlsDatReader.GetAACSegment(path, segmentIndex);
            return new CustomHttpResult("audio/aac", data);
        }

        // TODO: better error message
        return BadRequest();
    }
}

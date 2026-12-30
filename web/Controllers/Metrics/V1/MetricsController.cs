using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Metrics
{
    [ApiController]
    [Route("/v1")]
    [Host("metrics.caelus.lol")]
    public class MetricsControllerV1 : ControllerBase
    {
        //TODO: remove? I want to minimize as much as possible

        [HttpPost("performance/measurements")]
        [HttpPost("performance/send-measurement")]
        public void ReportMeasurements()
        {
            return;
        }

        [HttpGet("thumbnails/metadata")]
        public dynamic GetThumbnailsMetadata()
        {
            return new
            {
                logRatio = 0,
            };
        }

        [HttpPost("thumbnails/load")]
        public void ReportThumbnailsLoad()
        {
            return;
        }
    }
}
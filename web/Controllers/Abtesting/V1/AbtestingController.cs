using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Abtesting
{

    [ApiController]
    [Route("/v1")]
    [Host("abtesting.caelus.lol")]
    public class AbtestingControllerV1 : ControllerBase
    {
        [HttpGet("enrollments")]
        [HttpPost("enrollments")]
        public dynamic Enrollments()
        {
            return new
            {
                data = new[]
                {
                    new
                    {
                        SubjectType = "BrowserTracker",
                        SubjectTargetId = 1234567890,
                        ExperimentName = "AllUsers.DevelopSplashScreen.GreenStartCreatingButton",
                        Status = "Inactive",
                        Variation = (string?)null
                    }
                }
            };
        }

        [HttpGet("get-enrollments")]
        [HttpPost("get-enrollments")]
        public dynamic GetEnrollments()
        {
            return Array.Empty<object>();
        }
    }
}
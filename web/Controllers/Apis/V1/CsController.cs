using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Staff;
using Aisaka.WebCore.Attributes;

namespace Aisaka.Web.Controllers.Apis.V1.CustomerService;

[ApiController, Host("apis.caelus.lol"), Route("/v1/cs")]
public class CustomerServiceControllerV1 : ControllerBase
{
    // pkz: I don't really like having to gate by individual
    // permissions but it works for now, until we implement
    // rolesets.
    [HttpGet("machine/stats"), StaffFilterAttribute(Access.GetStats)]
    public async Task<dynamic> GetMachineStats()
    {
        return await services.administration.GetMachineStats();
    }


}

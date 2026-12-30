using Microsoft.AspNetCore.Mvc;

// unneeded?

namespace Aisaka.Web.Controllers.Contacts
{
    [ApiController]
    [Route("/v1")]
    [Host("contacts.caelus.lol")]
    public class ContactsControllerV1 : ControllerBase
    {
        [HttpGet("contacts/metadata")]
        public dynamic GetMetadata()
        {
            return new
            {
                multiGetContactsMaxSize = 200,
            };
        }

        [HttpGet("user/get-tags")]
        [HttpPost("user/get-tags")]
        public dynamic GetTags()
        {
            return new List<string>();
        }
    }
}
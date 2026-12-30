using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Locale
{
    [ApiController]
    [Route("/v1/locales")]
    [Host("locale.caelus.lol")]
    public class LocaleControllerV1 : ControllerBase
    {
        [HttpGet]
        public dynamic GetLocales()
        {
            // Aisaka.Libraries.Json.Local.json
            return new
            {
                data = new List<dynamic>()
                {
                    new
                    {
                        locale = new
                        {
                            id = 1,
                            locale = "en_us",
                            name = "English(US)",
                            nativeName = "English",
                            language = new
                            {
                                id = 41,
                                name = "English",
                                nativeName = "English",
                                languageCode = "en"
                            }
                        },
                        isEnabledForFullExperience = true,
                        isEnabledForSignupAndLogin = true,
                        isEnabledForInGameUgc = true,
                    }
                },
            };
        }

        [HttpGet("user-localization-locus-supported-locales")]
        public dynamic GetLocusSupportedLocales()
        {
            return new Dictionary<string, dynamic>()
            {
                {
                    "signupAndLogin", new
                    {
                        id = 1,
                        locale = "en_us",
                        name = "English(US)",
                        nativeName = "English",
                        language = new
                        {
                            id = 41,
                            name = "English",
                            nativeName = "English",
                            languageCode = "en",
                        }
                    }
                },
                {
                    "generalExperience", new
                    {
                        id = 1,
                        locale = "en_us",
                        name = "English(US)",
                        nativeName = "English",
                        language = new
                        {
                            id = 41,
                            name = "English",
                            nativeName = "English",
                            languageCode = "en",
                        }
                    }
                },
                {
                    "ugc", new
                    {
                        id = 1,
                        locale = "en_us",
                        name = "English(US)",
                        nativeName = "English",
                        language = new
                        {
                            id = 41,
                            name = "English",
                            nativeName = "English",
                            languageCode = "en",
                        }
                    }
                }
            };
        }
    }
}
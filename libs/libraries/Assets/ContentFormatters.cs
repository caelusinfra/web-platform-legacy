using System.Collections.Concurrent;
using System.Xml;

namespace Aisaka.Libraries.Assets
{
    public static class ContentFormatters
    {
        private static readonly ConcurrentDictionary<string, string> templateCache = new();
        private static string GetTemplate(string templateName)
        {
            if (templateCache.TryGetValue(templateName, out var cached))
                return cached;

            // get from disk
            var templatesLocation = Path.Join(Configuration.XmlTemplatesDirectory, "./" + templateName + ".xml");
            var templateFile = File.ReadAllText(templatesLocation);
            templateCache[templateName] = templateFile;
            return templateFile;
        }

        private static string AddTemplateParameter(string templateXml, string paramName, string value)
        {
            templateXml = templateXml.Replace("{" + paramName + "}", value);
            return templateXml;
        }

        private static string GetTemplateOneParam(string templateName, string paramName, string paramValue)
        {
            return AddTemplateParameter(GetTemplate(templateName), paramName, paramValue);
        }

        public static string GetTeeShirt(long contentId)
        {
            return GetTemplateOneParam("teeshirt", "assetId", contentId.ToString());
        }

        public static string GetShirt(long contentId)
        {
            return GetTemplateOneParam("shirt", "assetId", contentId.ToString());
        }

        public static string GetPants(long contentId)
        {
            return GetTemplateOneParam("pants", "assetId", contentId.ToString());
        }
    }
}

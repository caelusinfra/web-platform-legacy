#nullable disable
using System.Xml;

namespace Aisaka.FileFormats.Instances.XmlFormat
{
    public interface IXmlPropertyToken
    {
        string Token { get; }

        bool ReadProperty(Property prop, XmlNode token);
        void WriteProperty(Property prop, XmlDocument doc, XmlNode node);
    }
}

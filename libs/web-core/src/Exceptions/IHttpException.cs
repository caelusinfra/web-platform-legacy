using System.Net;

namespace Aisaka.WebCore.Exceptions
{
    public interface IHttpException
    {
        public HttpStatusCode statusCode { get; }
        public IEnumerable<ExceptionEntry> errors { get; }
    }
}


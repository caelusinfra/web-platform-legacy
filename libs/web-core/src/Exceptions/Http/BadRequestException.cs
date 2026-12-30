using System.Net;

namespace Aisaka.WebCore.Exceptions
{
    public class BadRequestException : HttpBaseException, IHttpException
    {
        public BadRequestException() : base()
        {
            statusCode = HttpStatusCode.BadRequest;
        }
        
        public BadRequestException(int errorCode, string errorMessage = "") : base(errorCode, errorMessage)
        {
            statusCode = HttpStatusCode.BadRequest;
        }
    }
}
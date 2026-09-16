using System.Net;

namespace IdentityService.Exceptions;

public class ValidationException : BaseException
{
    public ValidationException(string message) : base(message, HttpStatusCode.BadRequest)
    {
    }
}

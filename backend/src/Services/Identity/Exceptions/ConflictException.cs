using System.Net;

namespace IdentityService.Exceptions;

public class ConflictException : BaseException
{
    public ConflictException(string message) : base(message, HttpStatusCode.Conflict)
    {
    }
}

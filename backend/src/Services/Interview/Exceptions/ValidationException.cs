using System.Net;

namespace InterviewService.Exceptions;

public class ValidationException : BaseException
{
    public ValidationException(string message) : base(message, HttpStatusCode.BadRequest)
    {
    }
}

using System.Net;

namespace InterviewService.Exceptions;

public class ConflictException : BaseException
{
    public ConflictException(string message) : base(message, HttpStatusCode.Conflict)
    {
    }
}

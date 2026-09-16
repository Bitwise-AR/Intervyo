using System.Net;

namespace InterviewService.Exceptions;

public class ServiceException : BaseException
{
    public ServiceException(string message, HttpStatusCode statusCode) : base(message, statusCode)
    {
    }
}

namespace LoggingDemo.Business.Exceptions;

public class AppValidationException : Exception
{
    public AppValidationException(string message) : base(message) { }
}

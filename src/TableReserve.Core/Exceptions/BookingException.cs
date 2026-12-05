namespace TableReserve.Core.Exceptions;

/// <summary>A business-rule failure that is safe to show to the user.</summary>
public class BookingException : Exception
{
    public BookingException(string message) : base(message) { }
}

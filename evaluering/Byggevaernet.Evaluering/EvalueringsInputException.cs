namespace Byggevaernet.Evaluering;

public sealed class EvalueringsInputException : Exception
{
    public EvalueringsInputException(string message)
        : base(message)
    {
    }

    public EvalueringsInputException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

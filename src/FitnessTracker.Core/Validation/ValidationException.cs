namespace FitnessTracker.Core.Validation;

public sealed class ValidationException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public ValidationException(IEnumerable<string> errors)
        : this(errors.ToList())
    {
    }

    private ValidationException(List<string> errors)
        : base(string.Join(" ", errors))
    {
        Errors = errors;
    }

    public ValidationException(string error)
        : this(new List<string> { error })
    {
    }
}

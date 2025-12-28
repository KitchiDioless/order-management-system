using System.Collections.ObjectModel;

namespace HttpGateway.Domain.Errors;

public class ValidationErrorDetails : ErrorDetails
{
    public Collection<string> FieldErrors { get; }

    public ValidationErrorDetails(IEnumerable<string> errors)
    {
        FieldErrors = new Collection<string>(errors.ToList());
    }
}
namespace Mu.Modelling;

using System.ComponentModel.DataAnnotations;

internal static partial class ValidationContextExtensions
{
    public static Task<bool> TryValidateAsync(this ValidationContext context, ICollection<ValidationResult> results)
    {
#if NET11_0_OR_GREATER
        return Validator.TryValidateObjectAsync(context.ObjectInstance, context, results, validateAllProperties: true);
#else
        return Task.FromResult(Validator.TryValidateObject(context.ObjectInstance, context, results, validateAllProperties: true));
#endif
    }
}
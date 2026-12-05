using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace TableReserve.Web.Models;

/// <summary>
/// Custom validation attribute: the date must be today or later.
/// Server side via IsValid; client side via data-val-futureortoday + wwwroot/js/validation-extensions.js.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class FutureOrTodayAttribute : ValidationAttribute, IClientModelValidator
{
    public FutureOrTodayAttribute() : base("The date cannot be in the past.") { }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null) return ValidationResult.Success; // [Required] handles empties
        var date = value is DateTime dt ? DateOnly.FromDateTime(dt) : (DateOnly)value;
        return date >= DateOnly.FromDateTime(DateTime.Today)
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage);
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        MergeAttribute(context.Attributes, "data-val", "true");
        MergeAttribute(context.Attributes, "data-val-futureortoday", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }

    private static void MergeAttribute(IDictionary<string, string> attributes, string key, string value) =>
        attributes.TryAdd(key, value);
}

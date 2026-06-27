using System.ComponentModel.DataAnnotations;

namespace Projet.Models.CustomValidationAttributes
{
    public class DateApresAttribute : ValidationAttribute
    {
        private readonly string _comparisonProperty;

        public DateApresAttribute(string comparisonProperty)
        {
            _comparisonProperty = comparisonProperty;
        }

        protected override ValidationResult IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null)
            {
                return ValidationResult.Success!;
            }

            ErrorMessage = ErrorMessageString;

            // Get the comparison property
            var property = validationContext.ObjectType.GetProperty(_comparisonProperty);
            if (property == null)
            {
                throw new ArgumentException($"La propriété '{_comparisonProperty}' est invalide");
            }

            var comparisonValue = property.GetValue(validationContext.ObjectInstance);
            if (comparisonValue == null)
            {
                return ValidationResult.Success!;
            }

            if (value is DateOnly valueDate && comparisonValue is DateOnly comparisonDate)
            {
                if (valueDate > comparisonDate)
                {
                    return ValidationResult.Success!;
                }
                else
                {
                    return new ValidationResult(ErrorMessage ?? $"{validationContext.DisplayName} doit être après {_comparisonProperty}.");
                }
            }

            // Handle DateTime type
            if (value is DateTime valueDateTime && comparisonValue is DateTime comparisonDateTime)
            {
                if (valueDateTime > comparisonDateTime)
                {
                    return ValidationResult.Success!;
                }
                else
                {
                    return new ValidationResult(ErrorMessage ?? $"{validationContext.DisplayName} doit être après {_comparisonProperty}.");
                }
            }

            try
            {
                var valueComparable = value as IComparable;
                var comparisonComparable = comparisonValue as IComparable;

                if (valueComparable != null && comparisonComparable != null)
                {
                    if (valueComparable.CompareTo(comparisonComparable) > 0)
                    {
                        return ValidationResult.Success!;
                    }
                }
            }
            catch
            {
            }

            return new ValidationResult(ErrorMessage ?? $"{validationContext.DisplayName} doit être après {_comparisonProperty}.");
        }
    }
}

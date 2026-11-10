using System.ComponentModel.DataAnnotations;
using BuyKo.Services.Optimization;

namespace BuyKo.Api.Contracts;

/// <summary>POST /api/v1/optimize body: the cart as the client keeps it.</summary>
public sealed class OptimizeRequest : IValidatableObject
{
    [Required(ErrorMessage = "Передайте товари кошика")]
    [Length(1, IOptimizationService.MaxLines, ErrorMessage = "У кошику має бути від 1 до 50 товарів")]
    public List<OptimizeRequestLine> Items { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Items.Select(i => i.ProductId).Distinct().Count() != Items.Count)
        {
            yield return new ValidationResult("Кожен товар має бути в кошику лише один раз", [nameof(Items)]);
        }
    }
}

public sealed class OptimizeRequestLine
{
    [Range(1, int.MaxValue, ErrorMessage = "Некоректний ідентифікатор товару")]
    public int ProductId { get; init; }

    [Range(1, IOptimizationService.MaxQuantity, ErrorMessage = "Кількість має бути від 1 до 99")]
    public int Quantity { get; init; }
}

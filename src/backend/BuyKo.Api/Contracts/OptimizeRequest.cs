using System.ComponentModel.DataAnnotations;
using BuyKo.Services.Optimization;

namespace BuyKo.Api.Contracts;

/// <summary>A cart as the client keeps it: 1–50 different products, quantity 1–99.</summary>
public abstract class CartItemsRequest : IValidatableObject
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

    public List<CartLine> ToLines() => Items.Select(i => new CartLine(i.ProductId, i.Quantity)).ToList();
}

/// <summary>POST /api/v1/optimize body.</summary>
public sealed class OptimizeRequest : CartItemsRequest;

/// <summary>POST /api/v1/saved-carts body.</summary>
public sealed class SaveCartRequest : CartItemsRequest;

public sealed class OptimizeRequestLine
{
    [Range(1, int.MaxValue, ErrorMessage = "Некоректний ідентифікатор товару")]
    public int ProductId { get; init; }

    [Range(1, IOptimizationService.MaxQuantity, ErrorMessage = "Кількість має бути від 1 до 99")]
    public int Quantity { get; init; }
}

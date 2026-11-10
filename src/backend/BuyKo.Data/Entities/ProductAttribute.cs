namespace BuyKo.Data.Entities;

/// <summary>Product characteristic shown on the product page, e.g. ("Тип корму", "Сухий").</summary>
public sealed record ProductAttribute(string Name, string Value);

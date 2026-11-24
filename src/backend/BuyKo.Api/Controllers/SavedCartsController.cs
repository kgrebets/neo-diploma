using System.Globalization;
using System.Security.Claims;
using BuyKo.Api.Contracts;
using BuyKo.Services.SavedCarts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>Snapshots of the signed-in user's cart, kept on the server. Prices come from POST /optimize.</summary>
[ApiController]
[Authorize]
[Route("api/v1/saved-carts")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class SavedCartsController(ISavedCartService savedCartService) : ControllerBase
{
    /// <summary>The user's saved carts, newest first.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SavedCartDto>>> List(CancellationToken ct) =>
        Ok(await savedCartService.ListAsync(UserId, ct));

    /// <summary>Saves the cart as it is now; products missing from the catalog are skipped.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(SavedCartDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<SavedCartDto>> Save(SaveCartRequest request, CancellationToken ct)
    {
        var result = await savedCartService.SaveAsync(UserId, request.ToLines(), ct);
        return result.Error switch
        {
            SaveCartError.NoKnownProducts => Problem(
                statusCode: StatusCodes.Status400BadRequest, title: "Жодного з цих товарів більше немає в каталозі"),
            SaveCartError.LimitReached => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"Можна зберегти до {ISavedCartService.MaxSavedCarts} кошиків. Видаліть старі, щоб зберегти новий"),
            _ => CreatedAtAction(nameof(List), result.Cart),
        };
    }

    /// <summary>Deletes one of the user's saved carts.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await savedCartService.DeleteAsync(UserId, id, ct) ? NoContent() : NotFound();

    /// <summary>[Authorize] guarantees the cookie; AuthController puts the user id into it.</summary>
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);
}

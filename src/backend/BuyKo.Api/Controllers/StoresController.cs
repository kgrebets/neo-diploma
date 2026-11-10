using BuyKo.Services.Stores;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>Connected online stores (data sources).</summary>
[ApiController]
[Route("api/v1/stores")]
public sealed class StoresController(IStoreService storeService) : ControllerBase
{
    /// <summary>All connected stores.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StoreDto>>> GetAll(CancellationToken ct) =>
        Ok(await storeService.GetAllAsync(ct));
}

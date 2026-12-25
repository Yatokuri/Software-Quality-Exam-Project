using Checkout.Api.Models;
using Checkout.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Checkout.Api.Controllers;

[ApiController]
[Route("api/checkout")]
public class CheckoutController : ControllerBase
{
    private readonly CheckoutService _checkoutService;

    public CheckoutController(CheckoutService checkoutService)
    {
        _checkoutService = checkoutService;
    }

    [HttpPost]
    public async Task<ActionResult<CheckoutResponse>> Checkout(
        [FromBody] CheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _checkoutService.CheckoutAsync(request, cancellationToken);

        if (response.Success)
        {
            return Ok(response);
        }

        return response.ErrorCode switch
        {
            "INVALID_QUANTITY" => BadRequest(response),

            "PRODUCT_NOT_FOUND" => NotFound(response),

            "INSUFFICIENT_STOCK" => Conflict(response),

            "PAYMENT_DECLINED" => UnprocessableEntity(response),

            "API_TIMEOUT" => StatusCode(StatusCodes.Status504GatewayTimeout, response),

            "API_UNAVAILABLE" => StatusCode(StatusCodes.Status502BadGateway, response),

            "INVALID_API_RESPONSE" => StatusCode(StatusCodes.Status502BadGateway, response),

            _ => StatusCode(StatusCodes.Status500InternalServerError, response)
        };
    }
}
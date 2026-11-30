using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OnlineStore.Application.Reports;
using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.WebApi.Controllers;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController(
    IReportService service) : ControllerBase
{
    [HttpGet("top-customers")]
    public async Task<ActionResult<IReadOnlyList<TopCustomerDto>>> GetTopCustomers(
        [FromQuery, BindRequired] DateOnly from,
        [FromQuery, BindRequired] DateOnly to,
        CancellationToken ct,
        [FromQuery] int top = 10,
        [FromQuery] bool explain = false)
    {
        var result = await service.GetTopCustomersAsync(from, to, top, explain, ct);

        return Ok(result);
    }
}

using Microsoft.AspNetCore.Mvc;
using WebApplication1.Services.Contracts.Responses;
using WebApplication1.Services;

[ApiController]
[Route("v1/[controller]")]
public class CinemaController : ControllerBase
{
    private readonly ICinemaService _service;

    public CinemaController(ICinemaService service) => _service = service;

    [HttpGet("seatmap")]
    public async Task<ActionResult<SeatPlanResponse>> GetSeatMap(CancellationToken ct)
        => Ok(await _service.GetSeatPlan());

    [HttpGet("rows/{row}/seats/{seatNumber}")]
    public async Task<ActionResult<SeatAvailabilityResponse>> CheckSeat(
        string row, int seatNumber, CancellationToken ct)
        => Ok(await _service.SeatAvailability(row, seatNumber));
}

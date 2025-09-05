using WebApplication1.Services.Contracts.Responses;

namespace WebApplication1.Services
{
    public interface ICinemaService
    {
        Task<SeatPlanResponse> GetSeatPlan(CancellationToken ct = default);
        Task<SeatAvailabilityResponse> SeatAvailability(string row, int seatNumber, CancellationToken ct = default);
    }
}

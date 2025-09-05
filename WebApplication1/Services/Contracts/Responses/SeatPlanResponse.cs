namespace WebApplication1.Services.Contracts.Responses
{
    public class SeatPlanResponse
    {
        public string Auditorium { get; set; } = default!;
        public string FilmTitle { get; set; } = default!;
        public string StartTime { get; set; } = default!;
        public List<SeatResponse> Seats { get; set; } = new();
    }
}

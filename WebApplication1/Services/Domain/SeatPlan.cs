namespace WebApplication1.Services.Domain
{
    public class SeatPlan
    {
        public string Auditorium { get; set; } = default!;
        public string FilmTitle { get; set; } = default!;
        public DateTimeOffset StartTime { get; set; }
        public List<Seat> Seats { get; set; } = new();
    }
}

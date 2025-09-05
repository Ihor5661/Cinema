namespace WebApplication1.Services.UpstreamDtos
{
    public class ShowDto
    {
        public string Auditorium { get; set; } = default!;
        public string FilmTitle { get; set; } = default!;
        public string StartTime { get; set; } = default!;
        public Dictionary<string, string> SeatRows { get; set; } = new();
    }
}
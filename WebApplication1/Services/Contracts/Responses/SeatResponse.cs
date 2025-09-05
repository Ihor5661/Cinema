namespace WebApplication1.Services.Contracts.Responses
{
    public class SeatResponse
    {
        public string Row { get; set; } = default!;
        public int Seat { get; set; }
        public string Status { get; set; } = default!;
    }
}

using WebApplication1.Services.Domain.Enums;

namespace WebApplication1.Services.Domain
{
    public class Seat
    {
        public string Row { get; set; } = default!;
        public int Number { get; set; }
        public SeatStatus Status { get; set; }
    }
}

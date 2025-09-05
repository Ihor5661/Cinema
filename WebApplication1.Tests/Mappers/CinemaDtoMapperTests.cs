using FluentAssertions;
using WebApplication1.Services.Mappers;
using WebApplication1.Services.UpstreamDtos;

namespace WebApplication1.Tests.Mappers
{
    public class CinemaDtoMapperTests
    {
        [Fact]
        public void ToDomain_ParsesSeatRows_CorrectStatusAndIndexing()
        {
            var dto = new ShowDto
            {
                Auditorium = "Main-Hall",
                FilmTitle = "Space Odyssey",
                StartTime = "1753804800",
                SeatRows = new Dictionary<string, string>
                {
                    ["A"] = "110",
                    ["B"] = "01"
                }
            };

            var plan = dto.ToDomain();

            plan.Seats.Should().HaveCount(5);
            plan.Seats.Single(s => s.Row == "A" && s.Number == 1).Status.ToString().Should().Be("Booked");
            plan.Seats.Single(s => s.Row == "A" && s.Number == 3).Status.ToString().Should().Be("Available");
            plan.Seats.Single(s => s.Row == "B" && s.Number == 1).Status.ToString().Should().Be("Available");
        }
    }
}

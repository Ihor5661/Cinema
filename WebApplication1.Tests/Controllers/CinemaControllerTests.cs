using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WebApplication1.Services;
using WebApplication1.Services.Contracts.Responses;

namespace WebApplication1.Tests.Controllers
{
    public class CinemaControllerTests
    {
        [Fact]
        public async Task GetSeatMap_ReturnsOkWithPayload()
        {
            // arrange
            var svc = new Mock<ICinemaService>();
            svc.Setup(s => s.GetSeatPlan(It.IsAny<CancellationToken>()))
               .ReturnsAsync(new SeatPlanResponse { Auditorium = "H", FilmTitle = "T", StartTime = "19:00" });

            var ctrl = new CinemaController(svc.Object);

            // act
            var result = await ctrl.GetSeatMap(CancellationToken.None);

            // assert
            var ok = result.Result as OkObjectResult;
            ok.Should().NotBeNull();
            ((SeatPlanResponse)ok!.Value!).Auditorium.Should().Be("H");
        }

        [Fact]
        public async Task CheckSeat_ReturnsOkWithAvailability()
        {
            // arrange
            var svc = new Mock<ICinemaService>();
            svc.Setup(s => s.SeatAvailability("A", 2, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new SeatAvailabilityResponse { Available = true });

            var ctrl = new CinemaController(svc.Object);

            // act
            var result = await ctrl.CheckSeat("A", 2, CancellationToken.None);

            // assert
            var ok = result.Result as OkObjectResult;
            ((SeatAvailabilityResponse)ok!.Value!).Available.Should().BeTrue();
        }
    }
}

using System.Globalization;
using WebApplication1.Services.Contracts.Responses;
using WebApplication1.Services.Domain;
using WebApplication1.Services.Domain.Enums;
using WebApplication1.Services.UpstreamDtos;

namespace WebApplication1.Services.Mappers
{
    public static class CinemaDtoMapper
    {
        public static SeatPlan ToDomain(this ShowDto dto)
        {
            var plan = new SeatPlan
            {
                Auditorium = dto.Auditorium,
                FilmTitle = dto.FilmTitle,
                StartTime = ParseUnixSeconds(dto.StartTime)
            };

            if (dto.SeatRows is null) return plan;

            foreach (var kvp in dto.SeatRows)
            {
                var rowName = kvp.Key;
                var rowBits = kvp.Value ?? string.Empty;

                for (int i = 0; i < rowBits.Length; i++)
                {
                    var status = rowBits[i] == '1' ? SeatStatus.Booked : SeatStatus.Available;

                    plan.Seats.Add(new Seat
                    {
                        Row = rowName,
                        Number = i + 1,
                        Status = status
                    });
                }
            }

            return plan;
        }

        public static SeatPlanResponse ToResponse(this SeatPlan plan)
        {
            var response = new SeatPlanResponse
            {
                Auditorium = plan.Auditorium,
                FilmTitle = plan.FilmTitle,
                StartTime = plan.StartTime.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)
            };

            foreach (var s in plan.Seats)
            {
                response.Seats.Add(new SeatResponse
                {
                    Row = s.Row,
                    Seat = s.Number,
                    Status = s.Status == SeatStatus.Booked ? "booked" : "available"
                });
            }

            return response;
        }

        public static SeatAvailabilityResponse ToAvailabilityResponse(this SeatStatus status)
            => new SeatAvailabilityResponse { Available = status == SeatStatus.Available };

        private static DateTimeOffset ParseUnixSeconds(string value)
        {
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
            {
                try { return DateTimeOffset.FromUnixTimeSeconds(seconds); }
                catch { throw new ArgumentException(); }
            }

            return DateTimeOffset.Now;
        }
    }
}

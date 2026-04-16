namespace SmartTravel.Shared.Models;

public record RouteResponse(
    List<LocationDto> OptimizedRoute,
    List<string> Suggestions,
    decimal TotalCost
);
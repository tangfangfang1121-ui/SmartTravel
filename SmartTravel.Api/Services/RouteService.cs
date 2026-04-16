using SmartTravel.Shared.Models;
using System.Net.Http.Json; // Reference Json extension methods

namespace SmartTravel.Api.Services;

public class RouteService
{
    private readonly HttpClient _httpClient;
    private readonly string _googleApiKey;

    public RouteService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _googleApiKey = configuration["GoogleMaps:ApiKey"] ?? "";
    }

    // Default fallback speed (km/h)
    private const double FallbackSpeedKmH = 30.0;

    public async Task<List<ItineraryItemDto>> GenerateSmartItineraryAsync(
        List<LocationDto> locations, 
        DateTime startTime, 
        DateTime? endTime, 
        TimeSpan dailyStartTime, 
        TimeSpan dailyEndTime, 
        string? startLocationName = null, 
        string? endLocationName = null, 
        string? hotelLocationName = null,
        string travelMode = "driving",
        TimeSpan? lunchTime = null,
        TimeSpan? dinnerTime = null)
    {
        var result = new List<ItineraryItemDto>();

        // First day time is based on start time
        var currentTime = startTime;
        bool lunchScheduled = lunchTime.HasValue && startTime.TimeOfDay > lunchTime.Value;
        bool dinnerScheduled = dinnerTime.HasValue && startTime.TimeOfDay > dinnerTime.Value;

        var unvisited = new List<LocationDto>(locations);

        LocationDto? currentPoint = null;
        LocationDto? hotelLocation = null;

        if (!string.IsNullOrWhiteSpace(hotelLocationName))
        {
            hotelLocation = locations.FirstOrDefault(l => l.Name == hotelLocationName);
            if (hotelLocation != null)
            {
                unvisited.Remove(hotelLocation);
            }
        }

        // 1. Process start location
        LocationDto? startLocation = null;
        if (!string.IsNullOrWhiteSpace(startLocationName))
        {
            startLocation = locations.FirstOrDefault(l => l.Name == startLocationName);
        }

        if (startLocation == null && hotelLocation != null)
        {
            startLocation = hotelLocation;
        }

        if (startLocation != null)
        {
            currentPoint = startLocation;
            result.Add(new ItineraryItemDto
            {
                Name = startLocation.Name,
                ArrivalTime = currentTime,
                StayMinutes = 0,
                DepartureTime = currentTime,
                Notes = "Start",
                Location = startLocation
            });
            unvisited.Remove(startLocation);
        }

        // Process end location so it doesn't participate in intermediate planning
        LocationDto? endLocation = null;
        if (!string.IsNullOrWhiteSpace(endLocationName))
        {
            endLocation = locations.FirstOrDefault(l => l.Name == endLocationName);
            if (endLocation != null)
            {
                unvisited.Remove(endLocation);
            }
        }

        int totalDays = endTime.HasValue ? (endTime.Value.Date - startTime.Date).Days + 1 : 1;
        if (totalDays < 1) totalDays = 1;
        int attractionsVisitedToday = 0;

        // 2. Plan intermediate attractions
        while (unvisited.Count > 0)
        {
            // Find the nearest open point from current location
            var nextPoint = unvisited
                .OrderBy(l => 
                {
                    // Prioritize open attractions
                    var arrivalTime = currentTime.AddHours(GetDistance(currentPoint, l) / FallbackSpeedKmH);
                    bool isOpen = arrivalTime.TimeOfDay >= l.OpenTime && arrivalTime.TimeOfDay.Add(TimeSpan.FromMinutes(l.StayMinutes)) <= l.CloseTime;
                    return isOpen ? 0 : 1;
                })
                .ThenByDescending(l => l.Rating)
                .ThenBy(l => GetDistance(currentPoint, l))
                .FirstOrDefault();

            if (nextPoint == null) break;

            // Get travel time between two locations
            var travelInfo = await GetTravelInfoAsync(currentPoint, nextPoint, travelMode);
            double travelHours = travelInfo.Hours;

            int currentDayIndex = (currentTime.Date - startTime.Date).Days;
            int remainingDays = totalDays - currentDayIndex;
            int targetPerDay = remainingDays > 0 ? (int)Math.Ceiling((double)(unvisited.Count + attractionsVisitedToday) / remainingDays) : int.MaxValue;
            if (targetPerDay < 1) targetPerDay = 1;
            bool forceNextDay = attractionsVisitedToday >= targetPerDay && remainingDays > 1;

            // Check if lunch needs to be scheduled
            if (lunchTime.HasValue && !lunchScheduled)
            {
                var expectedEndTime = currentTime.AddHours(travelHours).AddMinutes(nextPoint.StayMinutes);
                if (currentTime.TimeOfDay >= lunchTime.Value || expectedEndTime.TimeOfDay > lunchTime.Value)
                {
                    var mealResult = await TryInsertMealAsync(result, currentTime, currentPoint, lunchTime.Value, "Lunch", travelMode, dailyStartTime, dailyEndTime, hotelLocation, startLocation, endLocation);
                    if (mealResult.Success)
                    {
                        currentTime = mealResult.CurrentTime;
                        currentPoint = mealResult.CurrentPoint;
                        lunchScheduled = true;
                        // Recalculate travel time to next attraction
                        travelInfo = await GetTravelInfoAsync(currentPoint, nextPoint, travelMode);
                        travelHours = travelInfo.Hours;
                    }
                }
            }

            // Check if dinner needs to be scheduled
            if (dinnerTime.HasValue && !dinnerScheduled)
            {
                var expectedEndTime = currentTime.AddHours(travelHours).AddMinutes(nextPoint.StayMinutes);
                if (currentTime.TimeOfDay >= dinnerTime.Value || expectedEndTime.TimeOfDay > dinnerTime.Value)
                {
                    var mealResult = await TryInsertMealAsync(result, currentTime, currentPoint, dinnerTime.Value, "Dinner", travelMode, dailyStartTime, dailyEndTime, hotelLocation, startLocation, endLocation);
                    if (mealResult.Success)
                    {
                        currentTime = mealResult.CurrentTime;
                        currentPoint = mealResult.CurrentPoint;
                        dinnerScheduled = true;
                        // Recalculate travel time to next attraction
                        travelInfo = await GetTravelInfoAsync(currentPoint, nextPoint, travelMode);
                        travelHours = travelInfo.Hours;
                    }
                }
            }

            bool isClosed = false;
            string notes = nextPoint.RequiresBooking ? "⚠️ Advance booking required" : "No booking required";

            // Determine end time of the day
            DateTime currentDayEndTime;
            bool isLastDay = endTime.HasValue && currentTime.Date >= endTime.Value.Date;
            if (isLastDay && endTime.HasValue)
            {
                currentDayEndTime = endTime.Value;
            }
            else
            {
                currentDayEndTime = currentTime.Date + dailyEndTime;
            }

            // If travel and visit time exceeds end time of the day, postpone to next day
            var arrivalTimeForDayCheck = currentTime.AddHours(travelHours);
            var actualStartTimeForDayCheck = arrivalTimeForDayCheck.TimeOfDay < nextPoint.OpenTime ? arrivalTimeForDayCheck.Date + nextPoint.OpenTime : arrivalTimeForDayCheck;

            DateTime currentLogicalDate = currentDayEndTime.Date;

            if ((actualStartTimeForDayCheck.AddMinutes(nextPoint.StayMinutes) > currentDayEndTime || forceNextDay) && !isLastDay)
            {
                // Return to hotel
                if (hotelLocation != null && currentPoint != null)
                {
                    var hotelTravelInfo = await GetTravelInfoAsync(currentPoint, hotelLocation, travelMode);
                    double hotelTravelHours = hotelTravelInfo.Hours;

                    result.Add(new ItineraryItemDto
                    {
                        Name = $"From {currentPoint.Name} to {hotelLocation.Name}",
                        ArrivalTime = currentTime,
                        DepartureTime = currentTime.AddHours(hotelTravelHours),
                        StayMinutes = (int)(hotelTravelHours * 60),
                        Notes = "Traffic",
                        TravelTimeMinutes = (int)(hotelTravelHours * 60),
                        TravelMode = hotelTravelInfo.Mode
                    });

                    currentTime = currentTime.AddHours(hotelTravelHours);
                    currentPoint = hotelLocation;
                }

                // Check if missed today's dinner (outside of visit time)
                if (dinnerTime.HasValue && !dinnerScheduled)
                {
                    DateTime targetDinnerTime = currentLogicalDate + dinnerTime.Value;
                    if (targetDinnerTime >= currentTime)
                    {
                        if (hotelLocation != null)
                        {
                            result.Add(new ItineraryItemDto
                            {
                                Name = hotelLocation.Name,
                                ArrivalTime = currentTime,
                                StayMinutes = (int)(targetDinnerTime - currentTime).TotalMinutes,
                                DepartureTime = targetDinnerTime,
                                Notes = "Wait at hotel until dinner",
                                Location = hotelLocation
                            });
                        }

                        currentTime = targetDinnerTime;
                        var mealResult = await TryInsertMealAsync(result, currentTime, currentPoint, dinnerTime.Value, "Dinner", travelMode, dailyStartTime, dailyEndTime, hotelLocation, startLocation, endLocation);
                        if (mealResult.Success)
                        {
                            currentTime = mealResult.CurrentTime;
                            currentPoint = mealResult.CurrentPoint;
                        }
                        dinnerScheduled = true;

                        // Return to hotel after dinner
                        if (hotelLocation != null && currentPoint != hotelLocation)
                        {
                            var backToHotelInfo = await GetTravelInfoAsync(currentPoint, hotelLocation, travelMode);
                            result.Add(new ItineraryItemDto
                            {
                                Name = $"From {currentPoint?.Name ?? "Unknown location"} to {hotelLocation.Name}",
                                ArrivalTime = currentTime,
                                DepartureTime = currentTime.AddHours(backToHotelInfo.Hours),
                                StayMinutes = (int)(backToHotelInfo.Hours * 60),
                                Notes = "Traffic",
                                TravelTimeMinutes = (int)(backToHotelInfo.Hours * 60),
                                TravelMode = backToHotelInfo.Mode
                            });
                            currentTime = currentTime.AddHours(backToHotelInfo.Hours);
                            currentPoint = hotelLocation;
                        }
                    }
                }

                if (hotelLocation != null)
                {
                    result.Add(new ItineraryItemDto
                    {
                        Name = hotelLocation.Name,
                        ArrivalTime = currentTime,
                        StayMinutes = 0,
                        DepartureTime = currentTime,
                        Notes = "Return to hotel to rest",
                        Location = hotelLocation
                    });
                }

                // Start next day
                currentTime = currentLogicalDate.AddDays(1) + dailyStartTime;
                lunchScheduled = false;
                dinnerScheduled = false;
                attractionsVisitedToday = 0;

                // Depart from hotel
                if (hotelLocation != null)
                {
                    currentPoint = hotelLocation;
                    result.Add(new ItineraryItemDto
                    {
                        Name = hotelLocation.Name,
                        ArrivalTime = currentTime,
                        StayMinutes = 0,
                        DepartureTime = currentTime,
                        Notes = "Depart from hotel",
                        Location = hotelLocation
                    });

                    // Recalculate travel time to next attraction
                    travelInfo = await GetTravelInfoAsync(currentPoint, nextPoint, travelMode);
                    travelHours = travelInfo.Hours;
                }

                // Redetermine end time of the new day
                isLastDay = endTime.HasValue && currentTime.Date >= endTime.Value.Date;
                if (isLastDay && endTime.HasValue)
                {
                    currentDayEndTime = endTime.Value;
                }
                else
                {
                    currentDayEndTime = currentTime.Date + dailyEndTime;
                }
            }

            // Check if exceeds total end time
            var arrivalTime = currentTime.AddHours(travelHours);
            var actualStartTime = arrivalTime.TimeOfDay < nextPoint.OpenTime ? arrivalTime.Date + nextPoint.OpenTime : arrivalTime;
            if (endTime.HasValue && actualStartTime.AddMinutes(nextPoint.StayMinutes) > endTime.Value)
            {
                result.Add(new ItineraryItemDto
                {
                    Name = nextPoint.Name,
                    ArrivalTime = currentTime,
                    StayMinutes = 0,
                    DepartureTime = currentTime,
                    Notes = "⚠️ Exceeds trip end time, cannot visit",
                    Location = nextPoint
                });

                unvisited.Remove(nextPoint);
                continue;
            }

            // Add traffic info as a separate itinerary item
            if (currentPoint != null && currentPoint != hotelLocation)
            {
                result.Add(new ItineraryItemDto
                {
                    Name = $"From {currentPoint.Name} to {nextPoint.Name}",
                    ArrivalTime = currentTime,
                    DepartureTime = currentTime.AddHours(travelHours),
                    StayMinutes = (int)(travelHours * 60),
                    Notes = "Traffic",
                    TravelTimeMinutes = (int)(travelHours * 60),
                    TravelMode = travelInfo.Mode
                });
            }
            else if (currentPoint != null && currentPoint == hotelLocation)
            {
                // If departing from hotel, traffic info is already added above, no need to add here
                result.Add(new ItineraryItemDto
                {
                    Name = $"From {currentPoint.Name} to {nextPoint.Name}",
                    ArrivalTime = currentTime,
                    DepartureTime = currentTime.AddHours(travelHours),
                    StayMinutes = (int)(travelHours * 60),
                    Notes = "Traffic",
                    TravelTimeMinutes = (int)(travelHours * 60),
                    TravelMode = travelInfo.Mode
                });
            }

            currentTime = currentTime.AddHours(travelHours);

            if (!isClosed)
            {
                // Core logic: check if open
                if (currentTime.TimeOfDay < nextPoint.OpenTime)
                {
                    currentTime = currentTime.Date + nextPoint.OpenTime;
                }

                // Check if can finish visiting before closing
                if (currentTime.TimeOfDay.Add(TimeSpan.FromMinutes(nextPoint.StayMinutes)) > nextPoint.CloseTime || currentTime.TimeOfDay.Add(TimeSpan.FromMinutes(nextPoint.StayMinutes)) > currentDayEndTime.TimeOfDay)
                {
                    // If it's a museum and continuously closed, list separately
                    if (nextPoint.Type?.Contains("museum", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        isClosed = true;
                        notes = "⚠️ Museum continuously closed, cannot visit";
                    }
                    else
                    {
                        bool isLastDayForClose = endTime.HasValue && currentTime.Date >= endTime.Value.Date;
                        if (isLastDayForClose)
                        {
                            isClosed = true;
                            notes = "⚠️ Closed or insufficient time, cannot visit";
                        }
                        else
                        {
                            // Return to hotel logic
                            if (hotelLocation != null && currentPoint != null)
                            {
                                var hotelTravelInfo = await GetTravelInfoAsync(currentPoint, hotelLocation, travelMode);
                                double hotelTravelHours = hotelTravelInfo.Hours;

                                result.Add(new ItineraryItemDto
                                {
                                    Name = $"From {currentPoint.Name} to {hotelLocation.Name}",
                                    ArrivalTime = currentTime,
                                    DepartureTime = currentTime.AddHours(hotelTravelHours),
                                    StayMinutes = (int)(hotelTravelHours * 60),
                                    Notes = "Traffic",
                                    TravelTimeMinutes = (int)(hotelTravelHours * 60),
                                    TravelMode = hotelTravelInfo.Mode
                                });

                                currentTime = currentTime.AddHours(hotelTravelHours);
                                currentPoint = hotelLocation;
                            }

                            // Check if missed today's dinner (outside of visit time)
                            if (dinnerTime.HasValue && !dinnerScheduled && dinnerTime.Value >= currentTime.TimeOfDay)
                            {
                                if (hotelLocation != null)
                                {
                                    result.Add(new ItineraryItemDto
                                    {
                                        Name = hotelLocation.Name,
                                        ArrivalTime = currentTime,
                                        StayMinutes = (int)(dinnerTime.Value - currentTime.TimeOfDay).TotalMinutes,
                                        DepartureTime = currentTime.Date + dinnerTime.Value,
                                        Notes = "Return to hotel to rest",
                                        Location = hotelLocation
                                    });
                                }

                                currentTime = currentTime.Date + dinnerTime.Value;
                                var mealResult = await TryInsertMealAsync(result, currentTime, currentPoint, dinnerTime.Value, "Dinner", travelMode, dailyStartTime, dailyEndTime, hotelLocation, startLocation, endLocation);
                                if (mealResult.Success)
                                {
                                    currentTime = mealResult.CurrentTime;
                                    currentPoint = mealResult.CurrentPoint;
                                }
                                dinnerScheduled = true;

                                // Return to hotel after dinner
                                if (hotelLocation != null)
                                {
                                    var backToHotelInfo = await GetTravelInfoAsync(currentPoint, hotelLocation, travelMode);
                                    result.Add(new ItineraryItemDto
                                    {
                                        Name = $"From {currentPoint?.Name ?? "Unknown location"} to {hotelLocation.Name}",
                                        ArrivalTime = currentTime,
                                        DepartureTime = currentTime.AddHours(backToHotelInfo.Hours),
                                        StayMinutes = (int)(backToHotelInfo.Hours * 60),
                                        Notes = "Traffic",
                                        TravelTimeMinutes = (int)(backToHotelInfo.Hours * 60),
                                        TravelMode = backToHotelInfo.Mode
                                    });
                                    currentTime = currentTime.AddHours(backToHotelInfo.Hours);
                                    currentPoint = hotelLocation;
                                }
                            }

                            if (hotelLocation != null)
                            {
                                result.Add(new ItineraryItemDto
                                {
                                    Name = hotelLocation.Name,
                                    ArrivalTime = currentTime,
                                    StayMinutes = 0,
                                    DepartureTime = currentTime,
                                    Notes = "Return to hotel to rest",
                                    Location = hotelLocation
                                });
                            }

                            var nextDayStart = dailyStartTime;

                            // Postpone to next day
                            currentTime = currentTime.Date.AddDays(1) + nextDayStart;
                            lunchScheduled = false;
                            dinnerScheduled = false;
                            attractionsVisitedToday = 0;

                            // Depart from hotel
                            if (hotelLocation != null)
                            {
                                currentPoint = hotelLocation;
                                result.Add(new ItineraryItemDto
                                {
                                    Name = hotelLocation.Name,
                                    ArrivalTime = currentTime,
                                    StayMinutes = 0,
                                    DepartureTime = currentTime,
                                    Notes = "Depart from hotel",
                                    Location = hotelLocation
                                });

                                // Recalculate travel time to next attraction
                                travelInfo = await GetTravelInfoAsync(currentPoint, nextPoint, travelMode);
                                travelHours = travelInfo.Hours;

                                // Re-add traffic info
                                if (currentPoint != null && currentPoint != hotelLocation)
                                {
                                    result.Add(new ItineraryItemDto
                                    {
                                        Name = $"From {currentPoint.Name} to {nextPoint.Name}",
                                        ArrivalTime = currentTime,
                                        DepartureTime = currentTime.AddHours(travelHours),
                                        StayMinutes = (int)(travelHours * 60),
                                        Notes = "Traffic",
                                        TravelTimeMinutes = (int)(travelHours * 60),
                                        TravelMode = travelInfo.Mode
                                    });
                                }
                                else if (currentPoint != null && currentPoint == hotelLocation)
                                {
                                    result.Add(new ItineraryItemDto
                                    {
                                        Name = $"From {currentPoint.Name} to {nextPoint.Name}",
                                        ArrivalTime = currentTime,
                                        DepartureTime = currentTime.AddHours(travelHours),
                                        StayMinutes = (int)(travelHours * 60),
                                        Notes = "Traffic",
                                        TravelTimeMinutes = (int)(travelHours * 60),
                                        TravelMode = travelInfo.Mode
                                    });
                                }

                                currentTime = currentTime.AddHours(travelHours);
                            }

                            // Redetermine end time of the new day
                            isLastDay = endTime.HasValue && currentTime.Date >= endTime.Value.Date;
                            if (isLastDay && endTime.HasValue)
                            {
                                currentDayEndTime = endTime.Value;
                            }
                            else
                            {
                                currentDayEndTime = currentTime.Date + dailyEndTime;
                            }

                            if (currentTime.TimeOfDay < nextPoint.OpenTime)
                            {
                                currentTime = currentTime.Date + nextPoint.OpenTime;
                            }

                            if (currentTime.TimeOfDay.Add(TimeSpan.FromMinutes(nextPoint.StayMinutes)) > nextPoint.CloseTime || currentTime.TimeOfDay.Add(TimeSpan.FromMinutes(nextPoint.StayMinutes)) > currentDayEndTime.TimeOfDay)
                            {
                                isClosed = true;
                                notes = "⚠️ Closed or insufficient time, cannot visit";
                            }
                        }
                    }
                }
            }

            // Add to itinerary
            result.Add(new ItineraryItemDto
            {
                Name = nextPoint.Name,
                ArrivalTime = currentTime,
                StayMinutes = isClosed ? 0 : nextPoint.StayMinutes,
                DepartureTime = isClosed ? currentTime : currentTime.AddMinutes(nextPoint.StayMinutes),
                Notes = notes,
                Location = nextPoint
            });

            // Update current time (visit ends) and current location
            if (!isClosed)
            {
                currentTime = currentTime.AddMinutes(nextPoint.StayMinutes);
                attractionsVisitedToday++;
            }
            currentPoint = nextPoint;
            unvisited.Remove(nextPoint);
        }

        // 3. Process return location
        if (endLocation != null)
        {
            // If there is a hotel, and the last day is not departing from hotel, return to hotel first
            if (hotelLocation != null && currentPoint != null && currentPoint != hotelLocation)
                {
                    var hotelTravelInfo = await GetTravelInfoAsync(currentPoint, hotelLocation, travelMode);
                    double hotelTravelHours = hotelTravelInfo.Hours;

                    result.Add(new ItineraryItemDto
                    {
                        Name = $"From {currentPoint.Name} to {hotelLocation.Name}",
                        ArrivalTime = currentTime,
                        DepartureTime = currentTime.AddHours(hotelTravelHours),
                        StayMinutes = (int)(hotelTravelHours * 60),
                        Notes = "Traffic",
                        TravelTimeMinutes = (int)(hotelTravelHours * 60),
                        TravelMode = hotelTravelInfo.Mode
                    });

                    currentTime = currentTime.AddHours(hotelTravelHours);

                    result.Add(new ItineraryItemDto
                    {
                        Name = hotelLocation.Name,
                        ArrivalTime = currentTime,
                        StayMinutes = 0,
                        DepartureTime = currentTime,
                        Notes = "Return to hotel to rest",
                        Location = hotelLocation
                    });

                    currentPoint = hotelLocation;
                }

                // If return location is same as start location, or return location is in unvisited list, or return location has been visited
                // We calculate travel time from current point to return location
                var travelInfo = await GetTravelInfoAsync(currentPoint, endLocation, travelMode);
                double travelHours = travelInfo.Hours;

                // Add traffic info as a separate itinerary item
                if (currentPoint != null && currentPoint != endLocation)
                {
                    result.Add(new ItineraryItemDto
                    {
                        Name = $"From {currentPoint.Name} to {endLocation.Name}",
                        ArrivalTime = currentTime,
                        DepartureTime = currentTime.AddHours(travelHours),
                        StayMinutes = (int)(travelHours * 60),
                        Notes = "Traffic",
                        TravelTimeMinutes = (int)(travelHours * 60),
                        TravelMode = travelInfo.Mode
                    });
                }

                currentTime = currentTime.AddHours(travelHours);

                result.Add(new ItineraryItemDto
                {
                    Name = endLocation.Name,
                    ArrivalTime = currentTime,
                    StayMinutes = 0,
                    DepartureTime = currentTime,
                    Notes = "End",
                    Location = endLocation
                });
        }

        return result;
    }

    private async Task<(double Hours, string Mode)> GetTravelInfoAsync(LocationDto? from, LocationDto to, string travelMode = "driving")
    {
        if (from == null) return (0, "None");

        string modeName = travelMode switch
        {
            "transit" => "Transit",
            "walking" => "Walking",
            "bicycling" => "Bicycling",
            _ => "Driving"
        };

        // If real Google API Key is configured, try to get travel time via Google API
        if (!string.IsNullOrEmpty(_googleApiKey))
        {
            try
            {
                var origin = $"{from.Lat},{from.Lon}";
                var dest = $"{to.Lat},{to.Lon}";

                // Try to get travel time
                var url = $"https://maps.googleapis.com/maps/api/distancematrix/json?origins={origin}&destinations={dest}&key={_googleApiKey}&mode={travelMode}&language=en";
                var response = await _httpClient.GetFromJsonAsync<GoogleDistanceMatrixResponse>(url);

                if (response?.Status == "OK" && response.Rows?.Count > 0 && response.Rows[0].Elements?.Count > 0)
                {
                    var element = response.Rows[0].Elements[0];
                    if (element.Status == "OK")
                    {
                        // duration.Value stores time in seconds, convert it to hours
                        return (element.Duration.Value / 3600.0, modeName);
                    }
                }
            }
            catch (Exception ex)
            {
                // When error occurs, fallback to straight-line distance simulation logic
                System.Diagnostics.Debug.WriteLine($"Google Distance Matrix API error: {ex.Message}");
            }
        }

        // Fallback logic: straight-line distance (based on Pythagorean theorem) to simulate travel time
        double distance = GetDistance(from, to);
        double speed = travelMode switch
        {
            "walking" => 5.0,
            "bicycling" => 15.0,
            "transit" => 25.0,
            _ => FallbackSpeedKmH
        };
        return (distance / speed, $"{modeName} (Simulated)");
    }

    private double GetDistance(LocationDto? a, LocationDto b)
    {
        if (a == null) return 0;
        return Math.Sqrt(Math.Pow(a.Lat - b.Lat, 2) + Math.Pow(a.Lon - b.Lon, 2)) * 111;
    }

    private async Task<LocationDto?> GetHighlyRatedRestaurantAsync(double lat, double lng)
    {
        if (string.IsNullOrEmpty(_googleApiKey)) return null;
        try
        {
            var url = $"https://maps.googleapis.com/maps/api/place/nearbysearch/json?location={lat},{lng}&radius=5000&type=restaurant&key={_googleApiKey}&language=en";
            var response = await _httpClient.GetFromJsonAsync<GooglePlacesNearbyResponse>(url);
            if (response?.Status == "OK" && response.Results?.Count > 0)
            {
                var bestRestaurant = response.Results.OrderByDescending(r => r.Rating).FirstOrDefault();
                if (bestRestaurant != null)
                {
                    return new LocationDto(
                        bestRestaurant.Name,
                        bestRestaurant.Geometry.Location.Lat,
                        bestRestaurant.Geometry.Location.Lng,
                        "restaurant",
                        new TimeSpan(11, 0, 0), // Assume open time
                        new TimeSpan(22, 0, 0),
                        60, // Assume meal time 60 minutes
                        bestRestaurant.Rating ?? 0,
                        false,
                        false,
                        bestRestaurant.Photos != null ? bestRestaurant.Photos.Take(5).Select(p => $"https://maps.googleapis.com/maps/api/place/photo?maxwidth=400&photo_reference={p.Photo_Reference}&key={_googleApiKey}").ToList() : new List<string>()
                    );
                }
            }
        }
        catch { }
        return null;
    }

    private async Task<(bool Success, DateTime CurrentTime, LocationDto? CurrentPoint)> TryInsertMealAsync(
        List<ItineraryItemDto> result,
        DateTime currentTime,
        LocationDto? currentPoint,
        TimeSpan mealTime,
        string mealName,
        string travelMode,
        TimeSpan dailyStartTime,
        TimeSpan dailyEndTime,
        LocationDto? hotelLocation,
        LocationDto? startLocation,
        LocationDto? endLocation)
    {
        LocationDto? searchRef = currentPoint;
        if (mealTime < dailyStartTime || mealTime > dailyEndTime)
        {
            searchRef = hotelLocation ?? startLocation ?? endLocation ?? currentPoint;
        }

        var restaurant = await GetHighlyRatedRestaurantAsync(searchRef?.Lat ?? 0, searchRef?.Lon ?? 0);
        if (restaurant != null)
        {
            var travelInfo = await GetTravelInfoAsync(currentPoint, restaurant, travelMode);
            double travelHours = travelInfo.Hours;

            if (currentPoint != null && currentPoint != restaurant)
            {
                result.Add(new ItineraryItemDto
                {
                    Name = $"From {currentPoint.Name} to {restaurant.Name}",
                    ArrivalTime = currentTime,
                    DepartureTime = currentTime.AddHours(travelHours),
                    StayMinutes = (int)(travelHours * 60),
                    Notes = "Traffic",
                    TravelTimeMinutes = (int)(travelHours * 60),
                    TravelMode = travelInfo.Mode
                });
            }

            currentTime = currentTime.AddHours(travelHours);

            if (currentTime.TimeOfDay < mealTime)
            {
                currentTime = currentTime.Date + mealTime;
            }

            result.Add(new ItineraryItemDto
            {
                Name = $"{mealName}: {restaurant.Name}",
                ArrivalTime = currentTime,
                StayMinutes = restaurant.StayMinutes,
                DepartureTime = currentTime.AddMinutes(restaurant.StayMinutes),
                Notes = $"Recommended highly rated restaurant ({restaurant.Rating} stars)",
                Location = restaurant
            });

            currentTime = currentTime.AddMinutes(restaurant.StayMinutes);
            currentPoint = restaurant;
            return (true, currentTime, currentPoint);
        }
        return (false, currentTime, currentPoint);
    }
}
// Google API response structure placeholder (can be put in Models folder)
public class GoogleDistanceMatrixResponse
{
    public string Status { get; set; } = "";
    public List<GoogleRow> Rows { get; set; } = new();
}
public class GoogleRow { public List<GoogleElement> Elements { get; set; } = new(); }
public class GoogleElement { public string Status { get; set; } = ""; public GoogleValue Duration { get; set; } = new(); }
public class GoogleValue { public int Value { get; set; } }
public class GoogleLocation { public double Lat { get; set; } public double Lng { get; set; } }

public class GooglePlacesNearbyResponse
{
    public string Status { get; set; } = "";
    public List<GooglePlaceResult> Results { get; set; } = new();
}
public class GooglePlaceResult
{
    public string Name { get; set; } = "";
    public double? Rating { get; set; }
    public GoogleGeometry Geometry { get; set; } = new();
    public List<GooglePhoto>? Photos { get; set; }
}
public class GooglePhoto { 
    [System.Text.Json.Serialization.JsonPropertyName("photo_reference")]
    public string Photo_Reference { get; set; } 
}
public class GoogleGeometry
{
    public GoogleLocation Location { get; set; } = new();
}


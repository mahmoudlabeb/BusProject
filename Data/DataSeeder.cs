using Bus_Booking_System.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Bus_Booking_System.Data;

namespace Bus_Booking_System.Data
{
    public static class DataSeeder
    {
        public static async Task Seed(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MyAppContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

            // 1. Seed Roles
            string[] roles = { "Admin", "User" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole<int>(role));
                }
            }

            // 2. Seed Users & Fix Fake Hashes
            await CreateOrUpdateUser(userManager, "admin@test.com", "Admin123!", "System Admin", "Admin");
            await CreateOrUpdateUser(userManager, "support@test.com", "Support123!", "Support Team", "Admin");
            await CreateOrUpdateUser(userManager, "user1@test.com", "User123!", "John Doe", "User");
            await CreateOrUpdateUser(userManager, "user2@test.com", "User123!", "Jane Smith", "User");

            // 3. Seed Cities
            var cityNames = new[] { "Cairo", "Alexandria", "Luxor", "Aswan", "Hurghada", "Sharm El Sheikh" };
            foreach (var cityName in cityNames)
            {
                if (!await context.Cities.AnyAsync(c => c.Name == cityName))
                {
                    context.Cities.Add(new City { Name = cityName, CreatedAt = DateTime.UtcNow });
                }
            }
            await context.SaveChangesAsync();

            // 4. Seed Buses
            if (!await context.Buses.AnyAsync(b => b.BusNum == "B-100"))
            {
                var buses = new List<Bus>
                {
                    new Bus { BusNum = "B-100", TotalSeats = 40, Type = "Luxury" },
                    new Bus { BusNum = "B-200", TotalSeats = 40, Type = "Luxury" },
                    new Bus { BusNum = "B-300", TotalSeats = 30, Type = "Standard" },
                    new Bus { BusNum = "B-400", TotalSeats = 20, Type = "VIP" },
                    new Bus { BusNum = "B-500", TotalSeats = 45, Type = "Standard" }
                };
                context.Buses.AddRange(buses);
                await context.SaveChangesAsync();
            }

            // 5. Seed Routes
            var dbCities = await context.Cities.ToListAsync();
            var cairo = dbCities.FirstOrDefault(c => c.Name == "Cairo");
            var alex = dbCities.FirstOrDefault(c => c.Name == "Alexandria");
            var luxor = dbCities.FirstOrDefault(c => c.Name == "Luxor");
            var aswan = dbCities.FirstOrDefault(c => c.Name == "Aswan");
            var hurghada = dbCities.FirstOrDefault(c => c.Name == "Hurghada");

            if (cairo != null && alex != null && !await context.BusRoutes.AnyAsync(r => r.OriginCityId == cairo.Id && r.DestinationCityId == alex.Id))
            {
                var routes = new List<BusRoute>
                {
                    new BusRoute { OriginCityId = cairo.Id, DestinationCityId = alex.Id, Distance = 220, Price = 150, TimeNeeded = TimeSpan.FromHours(3) },
                    new BusRoute { OriginCityId = alex.Id, DestinationCityId = cairo.Id, Distance = 220, Price = 150, TimeNeeded = TimeSpan.FromHours(3) }
                };
                if (luxor != null)
                {
                     routes.Add(new BusRoute { OriginCityId = cairo.Id, DestinationCityId = luxor.Id, Distance = 650, Price = 450, TimeNeeded = TimeSpan.FromHours(9) });
                     if (aswan != null)
                        routes.Add(new BusRoute { OriginCityId = luxor.Id, DestinationCityId = aswan.Id, Distance = 240, Price = 200, TimeNeeded = TimeSpan.FromHours(4) });
                }
                if (hurghada != null)
                    routes.Add(new BusRoute { OriginCityId = cairo.Id, DestinationCityId = hurghada.Id, Distance = 450, Price = 350, TimeNeeded = TimeSpan.FromHours(6) });
                
                context.BusRoutes.AddRange(routes);
                await context.SaveChangesAsync();
            }

            // 6. Seed Trips (for the next 7 days)
            // Force seed some trips for the new routes if they don't have many
            var dbRoutes = await context.BusRoutes.Where(r => r.Price > 10).ToListAsync();
            var dbBuses = await context.Buses.ToListAsync();
            var random = new Random();

            foreach (var route in dbRoutes)
            {
                if (!await context.Trips.AnyAsync(t => t.BusRouteId == route.Id && t.TravelDate >= DateTime.Today))
                {
                    for (int i = 0; i < 7; i++)
                    {
                        var date = DateTime.Today.AddDays(i);
                        var bus = dbBuses[random.Next(dbBuses.Count)];
                        var departureTime = date.AddHours(8 + random.Next(10));
                        
                        context.Trips.Add(new Trip
                        {
                            BusRouteId = route.Id,
                            BusId = bus.Id,
                            TravelDate = date,
                            DepartureTime = departureTime,
                            ArrivalTime = departureTime.Add(route.TimeNeeded),
                            AvailableSeats = bus.TotalSeats,
                            Status = TripStatus.OpenForBooking,
                            IsDeleted = false,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }
            }
            await context.SaveChangesAsync();
        }

        private static async Task CreateOrUpdateUser(UserManager<ApplicationUser> userManager, string email, string password, string fullName, string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }
            else
            {
                // Fix fake password hash if present
                if (user.PasswordHash == "AQAAAAEAACcQAAAAEOgFakeHashExample123456789==" || string.IsNullOrEmpty(user.PasswordHash))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(user);
                    await userManager.ResetPasswordAsync(user, token, password);
                }
            }
        }
    }
}

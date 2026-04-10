using Bus_Booking_System.Data;
using Bus_Booking_System.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Bus_Booking_System.Scratch
{
    public class DbInspector
    {
        public static async Task Inspect(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MyAppContext>();
            
            Console.WriteLine("--- CITITES ---");
            var cities = await context.Cities.ToListAsync();
            foreach (var c in cities) Console.WriteLine($"ID: {c.Id}, Name: {c.Name}");

            Console.WriteLine("\n--- ROUTES ---");
            var routes = await context.BusRoutes.Include(r => r.OriginCity).Include(r => r.DestinationCity).ToListAsync();
            foreach (var r in routes) Console.WriteLine($"ID: {r.Id}, {r.OriginCity.Name} -> {r.DestinationCity.Name}, Price: {r.Price}");

            Console.WriteLine("\n--- TRIPS ---");
            var trips = await context.Trips.Include(t => t.BusRoute).ThenInclude(r => r.OriginCity).Include(t => t.BusRoute).ThenInclude(r => r.DestinationCity).ToListAsync();
            Console.WriteLine($"Total Trips: {trips.Count}");
            foreach (var t in trips.Take(10)) 
                Console.WriteLine($"ID: {t.Id}, Route: {t.BusRoute.OriginCity.Name} -> {t.BusRoute.DestinationCity.Name}, Date: {t.TravelDate:yyyy-MM-dd}");

            Console.WriteLine("\n--- USERS ---");
            var users = await context.Users.ToListAsync();
            foreach (var u in users) Console.WriteLine($"Email: {u.Email}, Hash: {u.PasswordHash?.Substring(0, Math.Min(10, u.PasswordHash.Length))}...");
        }
    }
}

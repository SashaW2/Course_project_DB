using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Volley_Hub.DB;
using System.Device.Location;
using System.Windows;
using System.IO;

namespace Volley_Hub.Services
{
    public interface ILocationService
    {
        Task<IEnumerable<Advert>> GetTopNearestLocationsAsync(IEnumerable<Advert> adverts, User currentUser, string userAddress, int count = 5);
        Task<GeoCoordinate> GetAddressCoordinatesAsync(string userAddress);
    }

    public class YandexLocationService : ILocationService
    {
        private const string YandexMapsApiKey = "dd0b1a20-1033-4b11-a962-635cdd0f5298";
        private readonly HttpClient _httpClient = new HttpClient();

        public async Task<IEnumerable<Advert>> GetTopNearestLocationsAsync(
            IEnumerable<Advert> adverts,
            User currentUser,
            string userAddress,
            int count = 5)
        {
            try
            {
                // Валидация входных параметров
                if (adverts?.Any() != true || string.IsNullOrWhiteSpace(userAddress))
                    return Enumerable.Empty<Advert>();

                // Геокодирование адреса пользователя
                var userCoordinates = await GetAddressCoordinatesAsync(userAddress);
                if (userCoordinates == null)
                {
                    MessageBox.Show("Не удалось определить координаты для указанного адреса");
                    return Enumerable.Empty<Advert>();
                }

                // Фильтрация объявлений
                var filteredAdverts = adverts
                    .Where(advert =>
                        advert.UserId != currentUser?.Id &&
                        !(advert.ParticipatingUserIds ?? "")
                            .Split(',')
                            .Contains(currentUser?.Id.ToString()))
                    .ToList();

                // Параллельное геокодирование адресов объявлений
                var advertTasks = filteredAdverts
                    .Select(async advert =>
                        (advert, coordinates: await GetAddressCoordinatesAsync(advert.Address)))
                    .ToList();

                var advertResults = await Task.WhenAll(advertTasks);

                // Расчет дистанций
                var advertsWithDistance = advertResults
                    .Where(x => x.coordinates != null)
                    .Select(x => new
                    {
                        Advert = x.advert,
                        Distance = CalculateDistance(
                            userCoordinates.Latitude,
                            userCoordinates.Longitude,
                            x.coordinates.Latitude,
                            x.coordinates.Longitude)
                    })
                    .OrderBy(x => x.Distance)
                    .Take(count)
                    .ToList();

                return advertsWithDistance.Select(x => x.Advert);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при поиске ближайших площадок: {ex.Message}");
                return Enumerable.Empty<Advert>();
            }
        }

        public async Task<GeoCoordinate> GetAddressCoordinatesAsync(string address)
        {
            try
            {
                var url = $"https://geocode-maps.yandex.ru/1.x/?format=json&apikey={YandexMapsApiKey}&geocode={Uri.EscapeDataString(address)}";

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);

                var feature = json["response"]?["GeoObjectCollection"]?["featureMember"]?.FirstOrDefault();
                if (feature == null) return null;

                var posString = feature["GeoObject"]?["Point"]?["pos"]?.ToString();
                if (string.IsNullOrEmpty(posString)) return null;

                var coordinates = posString.Split(' ');
                if (coordinates.Length != 2) return null;

                return new GeoCoordinate(
                    double.Parse(coordinates[1], CultureInfo.InvariantCulture),
                    double.Parse(coordinates[0], CultureInfo.InvariantCulture)
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка геокодирования адреса: {ex.Message}");
                return null;
            }
        }

        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371; // Earth radius in km
            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        private double ToRadians(double angle) => angle * (Math.PI / 180);
    }

    public class GeoCoordinate
    {
        public double Latitude { get; }
        public double Longitude { get; }

        public GeoCoordinate(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }
    }
}

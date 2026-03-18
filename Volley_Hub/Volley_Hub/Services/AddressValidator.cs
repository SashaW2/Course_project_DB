using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;

namespace Volley_Hub.Services
{
    public static class AddressValidator
    {
        public class ValidationResult
        {
            public string NormalizedAddress { get; set; }
            public bool IsValid { get; set; }
            public string ErrorMessage { get; set; }
        }

        private const string ApiKey = "dd0b1a20-1033-4b11-a962-635cdd0f5298";
        private const string BaseUrl = "https://geocode-maps.yandex.ru/1.x/";
        private const string ExampleFormat = "Пример: ул. Ленина 10, Минск";

        public static async Task<ValidationResult> ValidateAddressAsync(string inputAddress)
        {
            var result = new ValidationResult();

            try
            {
                if (string.IsNullOrWhiteSpace(inputAddress))
                {
                    result.ErrorMessage = $"Введите адрес. {ExampleFormat}";
                    result.IsValid = false;
                    return result;
                }

                if (!inputAddress.Contains("Минск"))
                {
                    inputAddress = inputAddress + ",Минск";
                }

                var geocodeResponse = await GeocodeAddressAsync(inputAddress);
                var features = geocodeResponse.FeatureMembers;

                foreach (var feature in features)
                {
                    var components = feature.AddressComponents;
                    var formattedAddress = feature.FormattedAddress;

                    // Основные проверки
                    var street = components.Find(c => c.Kind == "street");
                    var house = components.Find(c => c.Kind == "house");
                    var city = components.Find(c => c.Kind == "locality");

                    if (street != null && house != null && city?.Name == "Минск")
                    {
                        // Формируем нормализованный адрес
                        result.NormalizedAddress = $"{street.Name} {house.Name}, Минск";
                        result.IsValid = true;
                        return result;
                    }
                }

                // Если ни один адрес не подошел
                result.ErrorMessage = $"Некорректный формат адреса. {ExampleFormat}";
                result.IsValid = false;
            }
            catch
            {
                result.IsValid = false;
                result.ErrorMessage = $"Адрес не найден. {ExampleFormat}";
            }

            return result;
        }

        private static async Task<GeocodeResponse> GeocodeAddressAsync(string address)
        {
            var client = new HttpClient();
            var response = await client.GetStringAsync(
                $"{BaseUrl}?format=json&apikey={ApiKey}&geocode={Uri.EscapeDataString(address)}&region=by");

            var json = JObject.Parse(response);
            var features = json["response"]["GeoObjectCollection"]["featureMember"];

            return new GeocodeResponse
            {
                FeatureMembers = features.Select(f => new FeatureMember
                {
                    FormattedAddress = f["GeoObject"]["metaDataProperty"]["GeocoderMetaData"]["text"].ToString(),
                    AddressComponents = f["GeoObject"]["metaDataProperty"]["GeocoderMetaData"]["Address"]["Components"]
                        .Select(c => new AddressComponent(
                            c["kind"].ToString(),
                            c["name"].ToString()))
                        .ToList()
                }).ToList()
            };
        }
    }

    public class GeocodeResponse
    {
        public List<FeatureMember> FeatureMembers { get; set; }
    }

    public class FeatureMember
    {
        public string FormattedAddress { get; set; }
        public List<AddressComponent> AddressComponents { get; set; }
    }
    public class AddressComponent
    {
        public string Kind { get; }
        public string Name { get; }

        public AddressComponent(string kind, string name)
        {
            Kind = kind;
            Name = name;
        }
    }
}

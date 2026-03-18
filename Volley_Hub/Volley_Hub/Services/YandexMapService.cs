using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Windows;

namespace Volley_Hub.Services
{
    public class YandexMapService
    {
        private const string ApiKey = "dd0b1a20-1033-4b11-a962-635cdd0f5298";
        private const string GeocodeUrl = "https://geocode-maps.yandex.ru/1.x/";

        public async Task<string> GenerateMapHtmlAsync(string address)
        {
            try
            {
                var (lat, lon) = await GetCoordinatesAsync(address);
                return CreateMapHtml(lat, lon, address);
            }
            catch
            {
                return string.Empty;
            }
        }

        private async Task<(double lat, double lon)> GetCoordinatesAsync(string address)
        {
            try
            {
                var client = new HttpClient();
                var response = await client.GetStringAsync(
                    $"{GeocodeUrl}?format=json&apikey={ApiKey}&geocode={Uri.EscapeDataString(address)}");

                var json = JObject.Parse(response);
                var members = json["response"]["GeoObjectCollection"]["featureMember"];
                if (members == null || !members.Any())
                    throw new Exception("No geocode results");

                var feature = members[0]["GeoObject"];
                var pos = feature["Point"]["pos"].ToString().Split(' ');

                return (
                    lat: double.Parse(pos[1], CultureInfo.InvariantCulture),
                    lon: double.Parse(pos[0], CultureInfo.InvariantCulture)
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Geocoding error: {ex.Message}");
                throw;
            }
        }

        private string CreateMapHtml(double lat, double lon, string address)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta http-equiv='X-UA-Compatible' content='IE=edge'/>
                    <meta charset='UTF-8'>
                    <title>Map</title>
                    <script src='https://api-maps.yandex.ru/2.1/?apikey={ApiKey}&lang=ru_RU'></script>
                    <style>
                        #map {{
                            width: 100%;
                            height: 100%;
                            touch-action: none; /* Важно для тач-устройств */
                        }}
                        html, body {{
                            width: 100%;
                            height: 100%;
                            margin: 0;
                            padding: 0;
                        }}
                    </style>
                </head>
                <body>
                    <div id='map'></div>
                    <script>
                        ymaps.ready(init);
        
                        function init() {{
                            var map = new ymaps.Map('map', {{
                                center: [{lat.ToString(CultureInfo.InvariantCulture)}, {lon.ToString(CultureInfo.InvariantCulture)}],
                                zoom: 16,
                                controls: []
                            }}, {{
                                suppressMapOpenBlock: true,
                                yandexMapDisablePoiInteractivity: true
                            }});

                            // Включаем все базовые поведения
                            map.behaviors.enable([
                                'drag',
                                'scrollZoom',
                                'multiTouch',
                                'rightMouseButtonMagnifier'
                            ]);

                            var placemark = new ymaps.Placemark(
                                [{lat.ToString(CultureInfo.InvariantCulture)}, {lon.ToString(CultureInfo.InvariantCulture)}],
                                {{ 
                                    hintContent: '{EscapeJavaScriptString(address)}' 
                                }},
                                {{
                                    preset: 'islands#redIcon',
                                    draggable: false
                                }}
                            );

                            map.geoObjects.add(placemark);
                        }}
                    </script>
                </body>
                </html>";
        }

        private static string EscapeJavaScriptString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            var sb = new StringBuilder(input.Length);

            foreach (char c in input)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '\'': sb.Append("\\'"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '/': sb.Append("\\/"); break;
                    default:
                        if (c < 32 || c > 127)
                        {
                            // Unicode escape для не-ASCII символов
                            sb.AppendFormat("\\u{0:x4}", (int)c);
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }

            return sb.ToString();
        }
    }
}

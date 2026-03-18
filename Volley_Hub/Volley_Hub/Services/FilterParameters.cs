using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volley_Hub.DB;

namespace Volley_Hub.Services
{
    public class FilterParameters
    {
        public string Street { get; set; }
        public DateTime? SelectedDate { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public List<GameLevel> SelectedLevels { get; set; } = new List<GameLevel>();
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public List<string> SelectedDistricts { get; set; } = new List<string>();
        public bool UseNearestLocations { get; set; }
        public string UserLocation { get; set; }
    }
}

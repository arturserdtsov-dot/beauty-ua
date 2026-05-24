using BeautyJobSite.Models;
using System.Collections.Generic;

namespace BeautyJobSite.Models.ViewModels
{
    public class StatisticsViewModel
    {
        public MasterProfile CheapestMaster { get; set; }
        public decimal LowestPrice { get; set; }
        public string CheapestServiceName { get; set; }

        public MasterProfile MostPopularMaster { get; set; }
        public int ReviewCount { get; set; }

        public MasterProfile BestRatedMaster { get; set; }
        public double AverageRating { get; set; }

        public int TotalBookings2025 { get; set; }

        public List<WeeklyBattle> ActiveBattles { get; set; } = new();
    }
}
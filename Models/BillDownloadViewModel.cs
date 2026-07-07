using System;

namespace MessManagement.Models
{
    public class BillDownloadViewModel
    {
        public string BillId { get; set; }
        public string Month { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string UserName { get; set; }
        public string MemberName { get; set; }
        public int MemberId { get; set; }
        public int BreakfastCount { get; set; }
        public int LunchCount { get; set; }
        public int DinnerCount { get; set; }
        public int MorningTeaCount { get; set; }
        public int EveningTeaCount { get; set; }
        public int SoftDrinkCount { get; set; }
        public int TotalMeals { get; set; }
        public string Status { get; set; }
    }
}
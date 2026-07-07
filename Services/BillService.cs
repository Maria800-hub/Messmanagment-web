// Create BillService.cs in Services folder
using Microsoft.EntityFrameworkCore;
using MessManagement.Data;
using MessManagement.Models;

namespace MessManagement.Services
{
    public interface IBillService
    {
        Task<MonthlyBills> GenerateOrUpdateBillAsync(int memberId, string month);
        Task<MonthlyBills> CalculateBillFromAttendanceAsync(int memberId, string month);
        Task<List<MonthlyBills>> GetAllBillsForMemberAsync(int memberId);
        Task<decimal> CalculateTotalAmount(int breakfastCount, int lunchCount, int dinnerCount,
                                          int morningTea, int eveningTea, int softDrink);
    }

    public class BillService : IBillService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BillService> _logger;

        public BillService(ApplicationDbContext context, ILogger<BillService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<MonthlyBills> GenerateOrUpdateBillAsync(int memberId, string month)
        {
            try
            {
                // Check if bill already exists
                var existingBill = await _context.MonthlyBills
                    .FirstOrDefaultAsync(b => b.MemberId == memberId && b.BillingMonth == month);

                if (existingBill != null)
                {
                    // Recalculate if exists
                    return await CalculateBillFromAttendanceAsync(memberId, month);
                }
                else
                {
                    // Create new bill
                    return await CalculateBillFromAttendanceAsync(memberId, month);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating bill for member {memberId}, month {month}");
                throw;
            }
        }

        public async Task<MonthlyBills> CalculateBillFromAttendanceAsync(int memberId, string month)
        {
            try
            {
                // Parse month string to date range
                if (!DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                    null, System.Globalization.DateTimeStyles.None, out DateTime startDate))
                {
                    startDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                }

                DateTime endDate = startDate.AddMonths(1).AddDays(-1);

                // Get all approved attendance for the month
                var attendanceRecords = await _context.Attendance
                    .Where(a => a.MemberId == memberId
                             && a.Date >= startDate
                             && a.Date <= endDate
                             && a.Status == "Approved")
                    .ToListAsync();

                // Count meals
                int breakfastCount = attendanceRecords.Count(a => a.Breakfast);
                int lunchCount = attendanceRecords.Count(a => a.Lunch);
                int dinnerCount = attendanceRecords.Count(a => a.Dinner);
                int morningTeaCount = attendanceRecords.Count(a => a.MorningTea);
                int eveningTeaCount = attendanceRecords.Count(a => a.EveningTea);
                int softDrinkCount = attendanceRecords.Count(a => a.SoftDrink);

                // Calculate total amount
                decimal totalAmount = await CalculateTotalAmount(
                    breakfastCount, lunchCount, dinnerCount,
                    morningTeaCount, eveningTeaCount, softDrinkCount);

                // Get or create bill
                var bill = await _context.MonthlyBills
                    .FirstOrDefaultAsync(b => b.MemberId == memberId && b.BillingMonth == month);

                if (bill == null)
                {
                    bill = new MonthlyBills
                    {
                        MemberId = memberId,
                        BillingMonth = month,
                        BreakfastCount = breakfastCount,
                        LunchCount = lunchCount,
                        DinnerCount = dinnerCount,
                        MorningTeaCount = morningTeaCount,
                        EveningTeaCount = eveningTeaCount,
                        SoftDrinkCount = softDrinkCount,
                        TotalAmount = totalAmount,
                        DueDate = endDate.AddDays(5), // Due 5 days after month ends
                        IsPaid = false,
                        GeneratedAt = DateTime.Now
                    };
                    _context.MonthlyBills.Add(bill);
                }
                else
                {
                    bill.BreakfastCount = breakfastCount;
                    bill.LunchCount = lunchCount;
                    bill.DinnerCount = dinnerCount;
                    bill.MorningTeaCount = morningTeaCount;
                    bill.EveningTeaCount = eveningTeaCount;
                    bill.SoftDrinkCount = softDrinkCount;
                    bill.TotalAmount = totalAmount;
                    _context.MonthlyBills.Update(bill);
                }

                await _context.SaveChangesAsync();
                return bill;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calculating bill for member {memberId}");
                throw;
            }
        }

        public async Task<List<MonthlyBills>> GetAllBillsForMemberAsync(int memberId)
        {
            return await _context.MonthlyBills
                .Where(b => b.MemberId == memberId)
                .OrderByDescending(b => b.BillingMonth)
                .ToListAsync();
        }

        public async Task<decimal> CalculateTotalAmount(int breakfastCount, int lunchCount, int dinnerCount,
                                                      int morningTea, int eveningTea, int softDrink)
        {
            // Default rates (can be configured)
            decimal breakfastRate = 30.00m;
            decimal lunchRate = 80.00m;
            decimal dinnerRate = 50.00m;
            decimal teaRate = 10.00m;
            decimal softDrinkRate = 20.00m;

            return (breakfastCount * breakfastRate) +
                   (lunchCount * lunchRate) +
                   (dinnerCount * dinnerRate) +
                   ((morningTea + eveningTea) * teaRate) +
                   (softDrink * softDrinkRate);
        }
    }
}
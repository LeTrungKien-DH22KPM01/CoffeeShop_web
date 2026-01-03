using System.Collections.Generic;

namespace CoffeeShop_web.Models
{
    public class PayrollDetailVM
    {
        public int EmployeeId { get; set; }
        public string Username { get; set; }

        // yyyy-MM
        public string Month { get; set; }

        public List<PayrollSummaryRow> Days { get; set; }

        public int TotalShifts { get; set; }
        public int TotalHours { get; set; }

        public decimal HourlyRate { get; set; }
        public decimal Pay { get; set; }

        public PayrollDetailVM()
        {
            Days = new List<PayrollSummaryRow>();
        }
    }
}

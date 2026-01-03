using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using System;
using System.Collections.Generic;

namespace CoffeeShop_web.Models
{
    public class AdminDashboardVM
    {
        public decimal RevenueToday { get; set; }
        public int OrdersToday { get; set; }
        public int TotalEmployees { get; set; }

        public List<string> RevenueLabels { get; set; } = new List<string>();
        public List<decimal> RevenueValues { get; set; } = new List<decimal>();

        public List<AttendanceRow> TodayAttendance { get; set; } = new List<AttendanceRow>();
    }

    public class AttendanceRow
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public double TotalHours { get; set; }
        public string Status { get; set; }
    }

    public class PayrollRow
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public double TotalHours { get; set; }
        public double OtHours { get; set; }

        public decimal HourlyRate { get; set; }
        public decimal Allowance { get; set; }
        public decimal Deduction { get; set; }
        public decimal NetPay { get; set; }
    }
}

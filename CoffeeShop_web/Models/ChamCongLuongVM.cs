using System;
using System.Collections.Generic;

namespace CoffeeShop_web.Models
{
    public class ChamCongLuongVM
    {
        // Chấm công theo ngày
        public DateTime Date { get; set; }
        public int EmployeeId { get; set; }
        public List<EmployeeOption> Employees { get; set; } = new List<EmployeeOption>();

        public bool Sang { get; set; }
        public bool Trua { get; set; }
        public bool Toi { get; set; }

        // Tính lương theo tháng
        public string Month { get; set; } // yyyy-MM
        public int PayrollEmployeeId { get; set; }
        public List<PayrollDayRow> PayrollDays { get; set; } = new List<PayrollDayRow>();
        public int PayrollTotalShifts { get; set; }
        public int PayrollTotalHours { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal PayrollPay { get; set; }
    }

    public class EmployeeOption
    {
        public int EmployeeId { get; set; } // MaTaiKhoan
        public string Username { get; set; }
    }

    public class PayrollDayRow
    {
        public DateTime Date { get; set; }
        public bool Sang { get; set; }
        public bool Trua { get; set; }
        public bool Toi { get; set; }
        public int Shifts { get; set; }
        public int Hours { get; set; }
    }
}

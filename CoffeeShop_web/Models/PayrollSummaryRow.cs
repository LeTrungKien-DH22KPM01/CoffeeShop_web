using System;

namespace CoffeeShop_web.Models
{
    public class PayrollSummaryRow
    {
        public DateTime Date { get; set; }
        public bool Sang { get; set; }
        public bool Trua { get; set; }
        public bool Toi { get; set; }

        public int Shifts { get; set; }
        public int Hours { get; set; }
    }
}

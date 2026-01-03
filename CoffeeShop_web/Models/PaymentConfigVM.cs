using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CoffeeShop_web.Models
{
    public class PaymentConfigVM
    {
        public int Id { get; set; }
        public string BankCode { get; set; }
        public string AccountNo { get; set; }
        public string AccountName { get; set; }
    }
}

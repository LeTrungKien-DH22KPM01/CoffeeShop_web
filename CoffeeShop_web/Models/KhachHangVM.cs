using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CoffeeShop_web.Models
{
    public class KhachHangVM
    {
        public int MaKhachHang { get; set; }
        public string SoDienThoai { get; set; }
        public string TenKhachHang { get; set; }

        // VIP fixed
        public bool IsVip { get; set; }
        public int VipDiscountPercent { get; set; } // default 20
    }
}

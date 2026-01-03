using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;


namespace CoffeeShop_web.Models
{
    public class KhuyenMaiVM
    {
        public int MaKhuyenMai { get; set; }
        public string TenChuongTrinh { get; set; }
        public DateTime NgayApDung { get; set; }   // dùng DateTime để MVC bind ok
        public int PhanTramGiam { get; set; }      // 10/20/30/40/50
        public string MoTa { get; set; }
        public bool TrangThai { get; set; }
    }
}

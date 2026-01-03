namespace CoffeeShop_web.Models
{
    public class SanPhamQuanLyVM
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public decimal Gia { get; set; }
        public string HinhAnh { get; set; }

        public int? MaDanhMuc { get; set; }

        public string TenDanhMuc { get; set; }
    }
}

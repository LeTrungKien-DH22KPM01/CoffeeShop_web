using CoffeeShop_web.Models;
using System.Configuration;
using System.Linq;

namespace CoffeeShop_web.DAO
{
    public class TaiKhoanDAO
    {
        CoffeeShopDataDataContext db;

        public TaiKhoanDAO()
        {
            db = new CoffeeShopDataDataContext(
                ConfigurationManager
                    .ConnectionStrings["CoffeeShopDBConnectionString"]
                    .ConnectionString
            );
        }

        // LẤY DANH SÁCH TÀI KHOẢN
        public IQueryable<TAIKHOAN> LayDanhSach()
        {
            return db.TAIKHOANs;
        }

        // KIỂM TRA TỒN TẠI
        public bool KiemTraTonTai(string tenDangNhap)
        {
            return db.TAIKHOANs.Any(x => x.TenDangNhap == tenDangNhap);
        }

        // THÊM NHÂN VIÊN
        public void ThemNhanVien(string tenDangNhap, string matKhau)
        {
            TAIKHOAN tk = new TAIKHOAN
            {
                TenDangNhap = tenDangNhap,
                MatKhau = matKhau,
                Quyen = "NhanVien"
            };

            db.TAIKHOANs.InsertOnSubmit(tk);
            db.SubmitChanges();
        }

        // XOÁ NHÂN VIÊN
        public void Xoa(int id)
        {
            var tk = db.TAIKHOANs.FirstOrDefault(x => x.MaTaiKhoan == id);
            if (tk != null)
            {
                db.TAIKHOANs.DeleteOnSubmit(tk);
                db.SubmitChanges();
            }
        }
    }
}

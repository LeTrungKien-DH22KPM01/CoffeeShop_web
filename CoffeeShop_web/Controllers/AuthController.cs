using System;
using System.Configuration;
using System.Linq;
using System.Web.Mvc;
using CoffeeShop_web.Models;

namespace CoffeeShop_web.Controllers
{
    public class AuthController : Controller
    {
        CoffeeShopDataDataContext db = new CoffeeShopDataDataContext(
            ConfigurationManager.ConnectionStrings["CoffeeShopDBConnectionString"].ConnectionString
        );

        // ================= LOGIN =================
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Login(string tenDangNhap, string matKhau)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ!";
                return View();
            }

            var tk = db.TAIKHOANs.FirstOrDefault(x =>
                x.TenDangNhap == tenDangNhap && x.MatKhau == matKhau
            );

            if (tk == null)
            {
                ViewBag.Error = "Sai tài khoản hoặc mật khẩu!";
                return View();
            }

            // ✅ Chỉ cho đăng nhập khi đã được duyệt
            if (tk.TrangThai != 1)
            {
                ViewBag.Error = "Tài khoản đang chờ Admin duyệt hoặc đã bị từ chối!";
                return View();
            }

            Session["Username"] = tk.TenDangNhap;
            Session["Quyen"] = tk.Quyen;
            Session["User"] = tk;

            return RedirectToAction("Index", "SanPham");
        }

        // ================= REGISTER =================
        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(string tenDangNhap, string matKhau, string xacNhanMatKhau, string chucVu)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) ||
                string.IsNullOrWhiteSpace(matKhau) ||
                string.IsNullOrWhiteSpace(xacNhanMatKhau) ||
                string.IsNullOrWhiteSpace(chucVu))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                return View();
            }

            if (matKhau != xacNhanMatKhau)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View();
            }

            bool daTonTai = db.TAIKHOANs.Any(x => x.TenDangNhap == tenDangNhap);
            if (daTonTai)
            {
                ViewBag.Error = "Tên đăng nhập đã tồn tại!";
                return View();
            }

            var tkMoi = new TAIKHOAN
            {
                TenDangNhap = tenDangNhap.Trim(),
                MatKhau = matKhau,
                Quyen = "NhanVien",   // ✅ hợp lệ theo DB
                ChucVu = chucVu.Trim(),
                TrangThai = 0         // ✅ chờ duyệt
            };

            db.TAIKHOANs.InsertOnSubmit(tkMoi);
            db.SubmitChanges();

            TempData["Success"] = "Đã gửi yêu cầu đăng ký! Vui lòng chờ Admin duyệt.";
            return RedirectToAction("Login");
        }

        // ================= LOGOUT =================
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }
    }
}

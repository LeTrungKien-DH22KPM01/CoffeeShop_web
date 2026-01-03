using CoffeeShop_web.Models;
using System;
using System.Configuration;
using System.Linq;
using System.Web.Mvc;

namespace CoffeeShop_web.Controllers
{
    public class KhachHangVipController : Controller
    {
        private readonly CoffeeShopDataDataContext db = new CoffeeShopDataDataContext(
            ConfigurationManager.ConnectionStrings["CoffeeShopDBConnectionString"].ConnectionString
        );

        private bool IsLoggedIn()
        {
            return Session["Username"] != null;
        }

        private bool IsAdmin()
        {
            return Session["Quyen"] != null && Session["Quyen"].ToString() == "Admin";
        }

        // =========================
        // GET: Trang VIP
        // - Nhân viên: chỉ form đăng ký
        // - Admin: form + danh sách (và có thể sửa/xoá)
        // =========================
        [HttpGet]
        public ActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");

            ViewBag.IsAdmin = IsAdmin();

            if (IsAdmin())
            {
                var dsVip = db.KHACHHANGs
                    .Where(x => x.IsVip == true)
                    .OrderByDescending(x => x.NgayTao)
                    .ToList();

                return View(dsVip);
            }

            // nhân viên không cần list (hoặc bạn có thể vẫn trả list nhưng view sẽ không hiện nút)
            return View(); // tự lấy đúng view theo tên Action

        }

        // =========================
        // POST: Nhân viên được "Đăng ký VIP" (upsert theo SĐT)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RegisterVip(string phone, string name)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");

            phone = (phone ?? "").Trim();
            name = (name ?? "").Trim();

            if (phone == "" || name == "")
            {
                TempData["vip_err"] = "Vui lòng nhập SĐT và Tên.";
                return RedirectToAction("Index");
            }

            const int VIP_PERCENT = 20;

            try
            {
                var kh = db.KHACHHANGs.FirstOrDefault(x => x.SoDienThoai == phone);
                if (kh == null)
                {
                    kh = new KHACHHANG
                    {
                        SoDienThoai = phone,
                        TenKhachHang = name,
                        IsVip = true,
                        VipDiscountPercent = VIP_PERCENT,
                        NgayTao = DateTime.Now
                    };
                    db.KHACHHANGs.InsertOnSubmit(kh);
                }
                else
                {
                    // Nhân viên chỉ “đăng ký VIP” theo SĐT:
                    // cho phép cập nhật tên trong lúc đăng ký (hợp lý)
                    kh.TenKhachHang = name;
                    kh.IsVip = true;
                    kh.VipDiscountPercent = VIP_PERCENT;
                }

                db.SubmitChanges();
                TempData["vip_ok"] = "✅ Đăng ký VIP thành công (-20%).";
            }
            catch (Exception ex)
            {
                TempData["vip_err"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // =========================
        // ADMIN-ONLY: Xoá VIP
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string phone)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");
            if (!IsAdmin()) return new HttpStatusCodeResult(403);

            phone = (phone ?? "").Trim();
            if (phone == "") return RedirectToAction("Index");

            var kh = db.KHACHHANGs.FirstOrDefault(x => x.SoDienThoai == phone);
            if (kh != null)
            {
                db.KHACHHANGs.DeleteOnSubmit(kh);
                db.SubmitChanges();
            }

            TempData["vip_ok"] = "🗑️ Đã xoá khách VIP.";
            return RedirectToAction("Index");
        }
    }
}

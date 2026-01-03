using CoffeeShop_web.Models;
using System;
using System.Configuration;
using System.Linq;
using System.Web.Mvc;

namespace CoffeeShop_web.Controllers
{
    public class SanPhamController : BaseController
    {
        // DB
        private CoffeeShopDataDataContext db = new CoffeeShopDataDataContext(
            ConfigurationManager.ConnectionStrings["CoffeeShopDBConnectionString"].ConnectionString
        );

        // =========================
        // Helpers for Session
        // =========================
        private int GetIntSess(string key)
        {
            try { return Session[key] == null ? 0 : Convert.ToInt32(Session[key]); }
            catch { return 0; }
        }

        private decimal GetDecimalSess(string key)
        {
            try { return Session[key] == null ? 0m : Convert.ToDecimal(Session[key]); }
            catch { return 0m; }
        }

        // % giảm cuối: lấy cái lớn nhất
        private int GetFinalDiscountPercent()
        {
            int vip = GetIntSess("POS_VipPercent");         // 0 hoặc 20
            int promo = GetIntSess("POS_PromoPercent");     // 0 hoặc 10..50
            int manual = GetIntSess("POS_ManualPercent");   // 0 hoặc 10..50
            return Math.Max(vip, Math.Max(promo, manual));
        }

        // ✅ đảm bảo có NHANVIEN tương ứng username để tránh FK lỗi khi lưu HOADON
        private int EnsureNhanVienForCurrentUser()
        {
            var uname = (Session["Username"] ?? "").ToString().Trim();
            if (uname == "") return 0;

            var nv = db.NHANVIENs.FirstOrDefault(x => x.TenNhanVien == uname);

            if (nv == null)
            {
                nv = new NHANVIEN();
                nv.TenNhanVien = uname;

                // nếu DB có cột ChucVu thì set, không có thì bỏ qua
                try { nv.ChucVu = "NhanVien"; } catch { }

                db.NHANVIENs.InsertOnSubmit(nv);
                db.SubmitChanges(); // để có MaNhanVien
            }

            return nv.MaNhanVien;
        }

        // ✅ Reset toàn bộ giảm giá + khách để bill sau không bị dính
        private void ResetPosDiscountAndCustomer()
        {
            Session["POS_CustomerPhone"] = null;
            Session["POS_CustomerName"] = null;

            Session["POS_VipPercent"] = 0;
            Session["POS_PromoPercent"] = 0;
            Session["POS_ManualPercent"] = 0;

            // nếu bạn có lưu promoId thì reset luôn (nếu không có cũng không sao)
            Session["POS_PromoId"] = null;
        }

        // ================== TRANG BÁN HÀNG ==================
        // ADMIN + NHÂN VIÊN ĐỀU VÀO ĐƯỢC
        public ActionResult Index()
        {
            // đổ thông tin khách/discount ra view
            ViewBag.CustomerPhone = (Session["POS_CustomerPhone"] ?? "").ToString();
            ViewBag.CustomerName = (Session["POS_CustomerName"] ?? "").ToString();
            ViewBag.VipPercent = GetIntSess("POS_VipPercent");
            ViewBag.PromoPercent = GetIntSess("POS_PromoPercent");
            ViewBag.ManualPercent = GetIntSess("POS_ManualPercent");
            ViewBag.FinalDiscountPercent = GetFinalDiscountPercent();

            // list khuyến mãi hôm nay (để show dropdown)
            try
            {
                DateTime today = DateTime.Today;
                var promosToday = db.KHUYENMAIs
                    .Where(x => x.TrangThai == true && x.NgayApDung == today)
                    .OrderByDescending(x => x.PhanTramGiam)
                    .ToList();
                ViewBag.PromosToday = promosToday;
            }
            catch
            {
                ViewBag.PromosToday = null;
            }

            return View(db.SANPHAMs.ToList());
        }

        // ==========================================================
        // ✅ KHÁCH HÀNG (POS - nhân viên)
        // ==========================================================

        // 1) Lookup khách theo SĐT (AJAX)
        [HttpGet]
        public JsonResult LookupCustomer(string phone)
        {
            phone = (phone ?? "").Trim();
            if (phone == "")
                return Json(new { ok = false, msg = "Chưa nhập số điện thoại" }, JsonRequestBehavior.AllowGet);

            var kh = db.KHACHHANGs.FirstOrDefault(x => x.SoDienThoai == phone);

            if (kh == null)
            {
                // chưa có -> lưu sđt để nhân viên đăng ký vip
                Session["POS_CustomerPhone"] = phone;
                Session["POS_CustomerName"] = "";
                Session["POS_VipPercent"] = 0;

                return Json(new { ok = true, found = false, name = "", vip = false, percent = 0 }, JsonRequestBehavior.AllowGet);
            }

            Session["POS_CustomerPhone"] = kh.SoDienThoai;
            Session["POS_CustomerName"] = kh.TenKhachHang;
            Session["POS_VipPercent"] = (kh.IsVip ? kh.VipDiscountPercent : 0);

            return Json(new
            {
                ok = true,
                found = true,
                name = kh.TenKhachHang,
                vip = kh.IsVip,
                percent = (kh.IsVip ? kh.VipDiscountPercent : 0)
            }, JsonRequestBehavior.AllowGet);
        }

        // 2) Đăng ký VIP từ màn POS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RegisterVip(string phone, string name)
        {
            phone = (phone ?? "").Trim();
            name = (name ?? "").Trim();

            if (phone == "" || name == "")
            {
                TempData["pos_err"] = "Vui lòng nhập SĐT và Tên để đăng ký VIP.";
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
                    kh.TenKhachHang = name;
                    kh.IsVip = true;
                    kh.VipDiscountPercent = VIP_PERCENT;
                }

                db.SubmitChanges();

                Session["POS_CustomerPhone"] = phone;
                Session["POS_CustomerName"] = name;
                Session["POS_VipPercent"] = VIP_PERCENT;

                TempData["pos_ok"] = "✅ Đăng ký VIP thành công (giảm 20%).";
            }
            catch (Exception ex)
            {
                TempData["pos_err"] = "Lỗi đăng ký VIP: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // 3) Clear khách + reset giảm (nút reset)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ClearCustomerAndDiscount()
        {
            ResetPosDiscountAndCustomer();
            TempData["pos_ok"] = "✅ Đã xoá khách đang chọn & reset giảm giá.";
            return RedirectToAction("Index");
        }

        // ==========================================================
        // ✅ ÁP DỤNG KHUYẾN MÃI / DISCOUNT (POS)
        // ==========================================================

        // 4) Áp dụng chương trình khuyến mãi theo promoId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApplyPromo(int? promoId)
        {
            int percent = 0;

            try
            {
                if (promoId.HasValue && promoId.Value > 0)
                {
                    DateTime today = DateTime.Today;

                    var km = db.KHUYENMAIs.FirstOrDefault(x =>
                        x.MaKhuyenMai == promoId.Value &&
                        x.TrangThai == true &&
                        x.NgayApDung == today
                    );

                    if (km != null) percent = km.PhanTramGiam;
                }
            }
            catch { }

            Session["POS_PromoPercent"] = percent;
            Session["POS_PromoId"] = promoId;

            return RedirectToAction("Index");
        }

        // 5) Discount manual 10/20/30/40/50
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApplyManualDiscount(int percent)
        {
            int[] allowed = new[] { 0, 10, 20, 30, 40, 50 };
            if (!allowed.Contains(percent)) percent = 0;

            Session["POS_ManualPercent"] = percent;
            return RedirectToAction("Index");
        }

        // ================== QUẢN LÝ MÓN/GIÁ (CHỈ ADMIN) ==================
        [HttpGet]
        public ActionResult QuanLy()
        {
            if (Session["Quyen"] == null || Session["Quyen"].ToString() != "Admin")
                return RedirectToAction("Login", "Auth");

            ViewBag.DanhMuc = db.DANHMUCs.OrderBy(x => x.TenDanhMuc).ToList();
            var ds = (from sp in db.SANPHAMs
                      join dm in db.DANHMUCs on sp.MaDanhMuc equals dm.MaDanhMuc into g
                      from dm in g.DefaultIfEmpty()
                      orderby (dm == null ? "ZZZ" : dm.TenDanhMuc), sp.TenSanPham
                      select new SanPhamQuanLyVM
                      {
                          MaSanPham = sp.MaSanPham,
                          TenSanPham = sp.TenSanPham,
                          Gia = sp.Gia,
                          HinhAnh = sp.HinhAnh,
                          MaDanhMuc = sp.MaDanhMuc,
                          TenDanhMuc = (dm == null ? "(Chưa gán danh mục)" : dm.TenDanhMuc)
                      }).ToList();

            return View(ds);
        }

        // ================== THÊM MÓN (CHỈ ADMIN) ==================
        [HttpGet]
        public ActionResult Create()
        {
            if (Session["Quyen"] == null || Session["Quyen"].ToString() != "Admin")
                return RedirectToAction("Index");

            ViewBag.DanhMuc = db.DANHMUCs.OrderBy(x => x.TenDanhMuc).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string tenSanPham, int? maDanhMuc, decimal gia, string hinhAnh = null)
        {
            if (Session["Quyen"] == null || Session["Quyen"].ToString() != "Admin")
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(tenSanPham) || maDanhMuc == null)
            {
                ViewBag.Error = "Vui lòng nhập đủ thông tin!";
                ViewBag.DanhMuc = db.DANHMUCs.OrderBy(x => x.TenDanhMuc).ToList();
                return View();
            }

            var sp = new SANPHAM
            {
                TenSanPham = tenSanPham.Trim(),
                MaDanhMuc = maDanhMuc,
                Gia = gia,
                HinhAnh = string.IsNullOrWhiteSpace(hinhAnh) ? null : hinhAnh.Trim()
            };

            db.SANPHAMs.InsertOnSubmit(sp);
            db.SubmitChanges();

            return RedirectToAction("QuanLy");
        }

        // ================== SỬA MÓN (CHỈ ADMIN) ==================
        [HttpGet]
        public ActionResult Edit(int id)
        {
            if (Session["Quyen"] == null || Session["Quyen"].ToString() != "Admin")
                return RedirectToAction("Index");

            var sp = db.SANPHAMs.FirstOrDefault(x => x.MaSanPham == id);
            if (sp == null) return HttpNotFound();

            ViewBag.DanhMuc = db.DANHMUCs.OrderBy(x => x.TenDanhMuc).ToList();
            return View(sp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, string tenSanPham, int? maDanhMuc, decimal gia, string hinhAnh = null)
        {
            if (Session["Quyen"] == null || Session["Quyen"].ToString() != "Admin")
                return RedirectToAction("Index");

            var sp = db.SANPHAMs.FirstOrDefault(x => x.MaSanPham == id);
            if (sp == null) return HttpNotFound();

            if (string.IsNullOrWhiteSpace(tenSanPham) || maDanhMuc == null)
            {
                ViewBag.Error = "Vui lòng nhập đủ thông tin!";
                ViewBag.DanhMuc = db.DANHMUCs.OrderBy(x => x.TenDanhMuc).ToList();
                return View(sp);
            }

            sp.TenSanPham = tenSanPham.Trim();
            sp.MaDanhMuc = maDanhMuc;
            sp.Gia = gia;

            if (!string.IsNullOrWhiteSpace(hinhAnh))
                sp.HinhAnh = hinhAnh.Trim();

            db.SubmitChanges();
            return RedirectToAction("QuanLy");
        }

        // ================== XOÁ MÓN (CHỈ ADMIN) ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (Session["Quyen"] == null || Session["Quyen"].ToString() != "Admin")
                return RedirectToAction("Index");

            var sp = db.SANPHAMs.FirstOrDefault(x => x.MaSanPham == id);
            if (sp != null)
            {
                db.SANPHAMs.DeleteOnSubmit(sp);
                db.SubmitChanges();
            }

            return RedirectToAction("QuanLy");
        }

        [HttpGet]
        public ActionResult DeleteGet(int id)
        {
            return RedirectToAction("QuanLy");
        }

        // ================== THANH TOÁN ==================
        // ✅ FIX FK + ✅ RESET giảm/khách sau khi thanh toán
        [HttpPost]
        public ActionResult ThanhToan(decimal tongTien)
        {
            try
            {
                int maNV = EnsureNhanVienForCurrentUser();
                if (maNV <= 0)
                {
                    TempData["pos_err"] = "Không xác định được nhân viên đang đăng nhập.";
                    return RedirectToAction("Index");
                }

                int discountPercent = GetFinalDiscountPercent();
                decimal giam = 0m;

                if (discountPercent > 0)
                    giam = Math.Round(tongTien * discountPercent / 100m, 0);

                decimal thanhTien = tongTien - giam;
                if (thanhTien < 0) thanhTien = 0;

                HOADON hd = new HOADON
                {
                    NgayLap = DateTime.Now,
                    TongTien = thanhTien,
                    MaNhanVien = maNV
                };

                db.HOADONs.InsertOnSubmit(hd);
                db.SubmitChanges();

                // ✅ Bill mới không dính giảm của bill cũ
                ResetPosDiscountAndCustomer();
                
                TempData["pos_ok"] = "✅ Thanh toán thành công. Giảm: " + discountPercent + "%";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["pos_err"] = "Lỗi thanh toán: " + ex.Message;
                return RedirectToAction("Index");
            }
        }
    }
}

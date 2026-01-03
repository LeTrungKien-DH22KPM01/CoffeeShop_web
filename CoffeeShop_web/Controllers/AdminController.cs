using CoffeeShop_web.DAO;
using CoffeeShop_web.Models;
using CoffeeShop_web.Filters;

using System;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Web.Mvc;
using System.Data.Linq; // ✅ thêm để dùng ITable / Mapping

namespace CoffeeShop_web.Controllers
{
    [AdminOnly]
    public class AdminController : Controller
    {
        private readonly CoffeeShopDataDataContext db = new CoffeeShopDataDataContext(
            ConfigurationManager.ConnectionStrings["CoffeeShopDBConnectionString"].ConnectionString
        );

        private bool IsAdmin()
        {
            return Session["Quyen"] != null && Session["Quyen"].ToString() == "Admin";
        }

        // =========================
        // Helpers (C# cũ compatible)
        // =========================
        private static object GetProp(object obj, params string[] names)
        {
            if (obj == null) return null;

            var t = obj.GetType();
            for (int i = 0; i < names.Length; i++)
            {
                var p = t.GetProperty(names[i], BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (p != null) return p.GetValue(obj, null);
            }
            return null;
        }

        private static bool SetProp(object obj, object value, params string[] names)
        {
            if (obj == null) return false;

            var t = obj.GetType();
            for (int i = 0; i < names.Length; i++)
            {
                var p = t.GetProperty(names[i], BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (p == null || !p.CanWrite) continue;

                try
                {
                    var pt = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;

                    if (value == null)
                    {
                        p.SetValue(obj, null, null);
                        return true;
                    }

                    object v = value;

                    if (pt == typeof(int)) v = Convert.ToInt32(value);
                    else if (pt == typeof(decimal)) v = Convert.ToDecimal(value);
                    else if (pt == typeof(double)) v = Convert.ToDouble(value);
                    else if (pt == typeof(bool)) v = Convert.ToBoolean(value);
                    else if (pt == typeof(DateTime))
                    {
                        if (value is DateTime) v = (DateTime)value;
                        else v = DateTime.Parse(value.ToString());
                    }
                    else if (pt == typeof(string)) v = value.ToString();

                    p.SetValue(obj, v, null);
                    return true;
                }
                catch { }
            }
            return false;
        }

        private static DateTime? ToDateTime(object val)
        {
            if (val == null) return null;
            try
            {
                if (val is DateTime) return (DateTime)val;
                DateTime dt;
                if (DateTime.TryParse(val.ToString(), out dt)) return dt;
            }
            catch { }
            return null;
        }

        private static int ToInt(object val)
        {
            if (val == null) return 0;
            try { return Convert.ToInt32(val); } catch { return 0; }
        }

        private static decimal ToDecimal(object val)
        {
            if (val == null) return 0m;
            try { return Convert.ToDecimal(val); } catch { return 0m; }
        }

        // ==========================================================
        // ✅ PAYMENT CONFIG (QR)  (FIX 404 + CRUD)
        // ==========================================================
        private ITable FindPaymentConfigTable()
        {
            // Tự dò bảng trong LINQ-to-SQL mapping để tránh “không nhớ tên bảng”
            // Bạn có thể đổi điều kiện match theo tên bảng bạn dùng thực tế.
            try
            {
                var tables = db.Mapping.GetTables().ToList();
                foreach (var t in tables)
                {
                    string key = ((t.TableName ?? "") + " " + (t.RowType != null ? t.RowType.Name : "")).ToLowerInvariant();

                    // match theo các kiểu tên thường gặp
                    if (key.Contains("paymentconfig") ||
                        (key.Contains("payment") && key.Contains("config")) ||
                        key.Contains("cauhinhthanhtoan") ||
                        (key.Contains("cauhinh") && key.Contains("thanhtoan")) ||
                        (key.Contains("thanh_toan") && key.Contains("config")) ||
                        (key.Contains("qr") && key.Contains("config")))
                    {
                        return db.GetTable(t.RowType.Type);
                    }
                }
            }
            catch { }

            return null;
        }

        private object FindPaymentConfigRow(ITable table, int id)
        {
            // lấy bản ghi theo Id nếu có, còn không thì lấy bản ghi đầu tiên
            var rows = table.Cast<object>().ToList();

            if (id > 0)
            {
                var rowById = rows.FirstOrDefault(x =>
                    ToInt(GetProp(x, "Id", "Ma", "MaCauHinh", "MaCauHinhThanhToan", "PaymentConfigId")) == id
                );
                if (rowById != null) return rowById;
            }

            return rows.FirstOrDefault();
        }

        [HttpGet]
        public ActionResult PaymentConfig()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var vm = new PaymentConfigVM();

            try
            {
                var table = FindPaymentConfigTable();
                if (table == null)
                {
                    ViewBag.Error = "Không tìm thấy bảng cấu hình thanh toán trong DB (PaymentConfig). Hãy kiểm tra LINQ-to-SQL mapping hoặc tên bảng.";
                    return View(vm);
                }

                var row = FindPaymentConfigRow(table, 0);
                if (row != null)
                {
                    vm.Id = ToInt(GetProp(row, "Id", "Ma", "MaCauHinh", "MaCauHinhThanhToan", "PaymentConfigId"));
                    vm.BankCode = (GetProp(row, "BankCode", "MaNganHang", "NganHang", "Bank") ?? "").ToString();
                    vm.AccountNo = (GetProp(row, "AccountNo", "SoTaiKhoan", "STK", "AccountNumber") ?? "").ToString();
                    vm.AccountName = (GetProp(row, "AccountName", "ChuTaiKhoan", "TenTaiKhoan", "AccountHolder") ?? "").ToString();
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi load cấu hình: " + ex.Message;
            }

            return View(vm); // Views/Admin/PaymentConfig.cshtml
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PaymentConfig(PaymentConfigVM model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            model.BankCode = (model.BankCode ?? "").Trim();
            model.AccountNo = (model.AccountNo ?? "").Trim();
            model.AccountName = (model.AccountName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(model.BankCode) ||
                string.IsNullOrWhiteSpace(model.AccountNo) ||
                string.IsNullOrWhiteSpace(model.AccountName))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ BankCode / Số tài khoản / Chủ tài khoản.";
                return View(model);
            }

            try
            {
                var table = FindPaymentConfigTable();
                if (table == null)
                {
                    ViewBag.Error = "Không tìm thấy bảng cấu hình thanh toán trong DB (PaymentConfig).";
                    return View(model);
                }

                // tìm row theo Id hoặc lấy row đầu
                object row = FindPaymentConfigRow(table, model.Id);

                if (row == null)
                {
                    // chưa có bản ghi -> tạo mới
                    var rowType = table.GetType().GetGenericArguments().FirstOrDefault();
                    // ITable thực tế không generic, nên lấy type từ mapping cho chắc:
                    var meta = db.Mapping.GetTables().FirstOrDefault(t =>
                    {
                        string key = ((t.TableName ?? "") + " " + (t.RowType != null ? t.RowType.Name : "")).ToLowerInvariant();
                        return key.Contains("paymentconfig") ||
                               (key.Contains("payment") && key.Contains("config")) ||
                               key.Contains("cauhinhthanhtoan") ||
                               (key.Contains("cauhinh") && key.Contains("thanhtoan")) ||
                               (key.Contains("thanh_toan") && key.Contains("config")) ||
                               (key.Contains("qr") && key.Contains("config"));
                    });

                    if (meta == null)
                    {
                        ViewBag.Error = "Không tạo được bản ghi config vì không xác định được RowType.";
                        return View(model);
                    }

                    row = Activator.CreateInstance(meta.RowType.Type);
                    table.InsertOnSubmit(row);
                }

                // set fields
                SetProp(row, model.BankCode, "BankCode", "MaNganHang", "NganHang", "Bank");
                SetProp(row, model.AccountNo, "AccountNo", "SoTaiKhoan", "STK", "AccountNumber");
                SetProp(row, model.AccountName, "AccountName", "ChuTaiKhoan", "TenTaiKhoan", "AccountHolder");

                // nếu có cột UpdatedAt/ModifiedAt thì set luôn
                SetProp(row, DateTime.Now, "UpdatedAt", "ModifiedAt", "NgayCapNhat", "NgaySua");

                db.SubmitChanges();

                TempData["Success"] = "✅ Lưu cấu hình thanh toán thành công!";
                return RedirectToAction("PaymentConfig");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi lưu cấu hình: " + ex.Message;
                return View(model);
            }
        }

        // =========================
        // Dashboard
        // =========================
        [HttpGet]
        public ActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            var vm = new AdminDashboardVM();
            return View(vm);
        }

        // ==========================================================
        // ✅ NHÂN VIÊN
        // ==========================================================
        [HttpGet]
        public ActionResult NhanVien()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var ds = db.TAIKHOANs
                       .OrderBy(x => x.TrangThai)
                       .ThenBy(x => x.TenDangNhap)
                       .ToList();

            return View(ds); // Views/Admin/NhanVien.cshtml
        }

        [HttpGet]
        public ActionResult ThemNhanVien()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            return View();
        }

        // ✅ Quan trọng: tạo luôn NHANVIEN để CHAM_CONG không bị FK
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemNhanVien(string tenDangNhap, string matKhau, string xacNhanMatKhau, string chucVu)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            tenDangNhap = (tenDangNhap ?? "").Trim();
            chucVu = (chucVu ?? "").Trim();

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
                TenDangNhap = tenDangNhap,
                MatKhau = matKhau,
                Quyen = "NhanVien",
                ChucVu = chucVu,
                TrangThai = 1
            };

            try
            {
                db.TAIKHOANs.InsertOnSubmit(tkMoi);
                db.SubmitChanges();

                // ✅ Tạo NHANVIEN (để MaNhanVien tồn tại cho CHAM_CONG)
                bool nvExists = db.NHANVIENs.Any(x => x.TenNhanVien == tenDangNhap);
                if (!nvExists)
                {
                    var nvNew = new NHANVIEN();
                    nvNew.TenNhanVien = tenDangNhap;

                    // ✅ bắt buộc NOT NULL
                    nvNew.ChucVu = string.IsNullOrWhiteSpace(chucVu) ? "NhanVien" : chucVu;

                    // default nếu DB có cột NOT NULL khác
                    SetProp(nvNew, "", "DiaChi", "Address");
                    SetProp(nvNew, "", "SDT", "SoDienThoai", "DienThoai", "Phone");
                    SetProp(nvNew, 1, "TrangThai", "Status");

                    db.NHANVIENs.InsertOnSubmit(nvNew);
                    db.SubmitChanges();
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Không thể thêm nhân viên: " + ex.Message;
                return View();
            }

            TempData["Success"] = "Thêm nhân viên thành công!";
            return RedirectToAction("NhanVien");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DuyetTaiKhoan(int maTaiKhoan)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var tk = db.TAIKHOANs.FirstOrDefault(x => x.MaTaiKhoan == maTaiKhoan);
            if (tk == null) return HttpNotFound();
            if (tk.Quyen == "Admin") return RedirectToAction("NhanVien");

            tk.TrangThai = 1;
            tk.Quyen = "NhanVien";
            db.SubmitChanges();

            return RedirectToAction("NhanVien");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuChoiTaiKhoan(int maTaiKhoan)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var tk = db.TAIKHOANs.FirstOrDefault(x => x.MaTaiKhoan == maTaiKhoan);
            if (tk == null) return HttpNotFound();
            if (tk.Quyen == "Admin") return RedirectToAction("NhanVien");

            tk.TrangThai = 2;
            db.SubmitChanges();

            return RedirectToAction("NhanVien");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaTaiKhoan(int maTaiKhoan)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var tk = db.TAIKHOANs.FirstOrDefault(x => x.MaTaiKhoan == maTaiKhoan);
            if (tk == null) return HttpNotFound();
            if (tk.Quyen == "Admin") return RedirectToAction("NhanVien");

            db.TAIKHOANs.DeleteOnSubmit(tk);
            db.SubmitChanges();

            return RedirectToAction("NhanVien");
        }

        // ==========================================================
        // ✅ ĐỒNG BỘ NHANVIEN (nếu bạn đã có TAIKHOAN cũ)
        // ==========================================================
        private void EnsureNhanVienFromTaiKhoan()
        {
            var tkNhanVien = db.TAIKHOANs
                .Where(x => x.Quyen == "NhanVien" && x.TrangThai == 1)
                .ToList();

            bool hasInsert = false;

            foreach (var tk in tkNhanVien)
            {
                var uname = (tk.TenDangNhap ?? "").Trim();
                if (uname == "") continue;

                bool exists = db.NHANVIENs.Any(x => x.TenNhanVien == uname);
                if (exists) continue;

                var nvNew = new NHANVIEN();
                nvNew.TenNhanVien = uname;

                nvNew.ChucVu = string.IsNullOrWhiteSpace(tk.ChucVu) ? "NhanVien" : tk.ChucVu;

                SetProp(nvNew, "", "DiaChi", "Address");
                SetProp(nvNew, "", "SDT", "SoDienThoai", "DienThoai", "Phone");
                SetProp(nvNew, 1, "TrangThai", "Status");

                db.NHANVIENs.InsertOnSubmit(nvNew);
                hasInsert = true;
            }

            if (hasInsert)
            {
                try { db.SubmitChanges(); }
                catch { }
            }
        }

        // ==========================================================
        // ✅ CHẤM CÔNG - TÍNH LƯƠNG (GET)
        // ==========================================================
        [HttpGet]
        public ActionResult ChamCongLuong(DateTime? date, int? emp, string month, int? payrollEmp)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            EnsureNhanVienFromTaiKhoan();

            var vm = new ChamCongLuongVM();
            vm.Date = (date ?? DateTime.Today);

            var employees = db.NHANVIENs
                .OrderBy(x => x.TenNhanVien)
                .ToList();

            vm.Employees = employees.Select(x => new EmployeeOption
            {
                EmployeeId = x.MaNhanVien,
                Username = x.TenNhanVien
            }).ToList();

            vm.EmployeeId = emp ?? (vm.Employees.Count > 0 ? vm.Employees[0].EmployeeId : 0);

            var attsObj = db.CHAM_CONGs.Cast<object>().ToList();

            var dayRecords = attsObj.Where(a =>
            {
                var d = ToDateTime(GetProp(a, "Ngay", "NgayChamCong", "NgayTao", "CreatedAt", "ThoiGian"));
                if (!d.HasValue || d.Value.Date != vm.Date.Date) return false;

                var id = ToInt(GetProp(a, "MaNhanVien", "MaNV", "NhanVienId", "IdNhanVien"));
                return id == vm.EmployeeId;
            }).ToList();

            vm.Sang = dayRecords.Any(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == 1);
            vm.Trua = dayRecords.Any(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == 2);
            vm.Toi = dayRecords.Any(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == 3);

            vm.Month = string.IsNullOrWhiteSpace(month) ? DateTime.Now.ToString("yyyy-MM") : month;
            vm.PayrollEmployeeId = payrollEmp ?? vm.EmployeeId;

            var start = DateTime.Parse(vm.Month + "-01");
            int daysInMonth = DateTime.DaysInMonth(start.Year, start.Month);

            vm.PayrollDays.Clear();
            vm.PayrollTotalShifts = 0;
            vm.PayrollTotalHours = 0;

            for (int day = 1; day <= daysInMonth; day++)
            {
                var d0 = new DateTime(start.Year, start.Month, day);

                var recs = attsObj.Where(a =>
                {
                    var d = ToDateTime(GetProp(a, "Ngay", "NgayChamCong", "NgayTao", "CreatedAt", "ThoiGian"));
                    if (!d.HasValue || d.Value.Date != d0.Date) return false;

                    var id = ToInt(GetProp(a, "MaNhanVien", "MaNV", "NhanVienId", "IdNhanVien"));
                    return id == vm.PayrollEmployeeId;
                }).ToList();

                bool sang = recs.Any(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == 1);
                bool trua = recs.Any(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == 2);
                bool toi = recs.Any(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == 3);

                int shifts = (sang ? 1 : 0) + (trua ? 1 : 0) + (toi ? 1 : 0);
                int hours = shifts * 5;

                vm.PayrollDays.Add(new PayrollDayRow
                {
                    Date = d0,
                    Sang = sang,
                    Trua = trua,
                    Toi = toi,
                    Shifts = shifts,
                    Hours = hours
                });

                vm.PayrollTotalShifts += shifts;
                vm.PayrollTotalHours += hours;
            }

            vm.HourlyRate = 25000m;
            try
            {
                var wages = db.LUONGs.Cast<object>().ToList();
                var w = wages.FirstOrDefault(x =>
                    ToInt(GetProp(x, "MaNhanVien", "MaNV", "NhanVienId", "IdNhanVien")) == vm.PayrollEmployeeId);

                if (w != null)
                {
                    var rate = ToDecimal(GetProp(w, "LuongTheoGio", "DonGiaGio", "LuongGio", "HourlyRate"));
                    if (rate > 0) vm.HourlyRate = rate;
                }
            }
            catch { }

            vm.PayrollPay = vm.PayrollTotalHours * vm.HourlyRate;

            return View(vm);
        }

        // ==========================================================
        // ✅ SAVE CHẤM CÔNG (POST)
        // ==========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveChamCong(DateTime date, int? empId, bool? sang, bool? trua, bool? toi, string month, int? payrollEmp)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            if (empId == null || empId <= 0)
            {
                TempData["ok"] = "❌ Vui lòng chọn nhân viên.";
                return RedirectToAction("ChamCongLuong", new
                {
                    date = date.ToString("yyyy-MM-dd"),
                    month = month,
                    payrollEmp = payrollEmp
                });
            }

            int maNhanVien = empId.Value;

            bool isSang = sang ?? false;
            bool isTrua = trua ?? false;
            bool isToi = toi ?? false;

            var all = db.CHAM_CONGs.ToList();
            var records = all.Where(a =>
            {
                var d = ToDateTime(GetProp(a, "Ngay", "NgayChamCong", "NgayTao", "CreatedAt", "ThoiGian"));
                if (!d.HasValue || d.Value.Date != date.Date) return false;

                var id = ToInt(GetProp(a, "MaNhanVien", "MaNV", "NhanVienId", "IdNhanVien"));
                return id == maNhanVien;
            }).ToList();

            Action<int, bool, TimeSpan, TimeSpan> upsertShift = (shiftKey, isWorked, start, end) =>
            {
                var rec = records.FirstOrDefault(r => ToInt(GetProp(r, "MaCa", "Ca", "CaTruc", "Shift")) == shiftKey);

                if (isWorked)
                {
                    if (rec == null)
                    {
                        rec = new CHAM_CONG();

                        SetProp(rec, maNhanVien, "MaNhanVien", "MaNV", "NhanVienId", "IdNhanVien");
                        SetProp(rec, date.Date, "Ngay", "NgayChamCong", "NgayTao", "CreatedAt", "ThoiGian");
                        SetProp(rec, shiftKey, "MaCa", "Ca", "CaTruc", "Shift");

                        var inTime = date.Date.Add(start);
                        var outTime = date.Date.Add(end);

                        SetProp(rec, inTime, "GioVao", "CheckIn", "GioBatDau", "ThoiGianVao");
                        SetProp(rec, outTime, "GioRa", "CheckOut", "GioKetThuc", "ThoiGianRa");

                        db.CHAM_CONGs.InsertOnSubmit(rec);
                    }
                }
                else
                {
                    if (rec != null) db.CHAM_CONGs.DeleteOnSubmit(rec);
                }
            };

            upsertShift(1, isSang, new TimeSpan(7, 0, 0), new TimeSpan(12, 0, 0));
            upsertShift(2, isTrua, new TimeSpan(12, 0, 0), new TimeSpan(17, 0, 0));
            upsertShift(3, isToi, new TimeSpan(17, 0, 0), new TimeSpan(22, 0, 0));

            db.SubmitChanges();

            TempData["ok"] = "✅ Đã lưu chấm công";

            return RedirectToAction("ChamCongLuong", new
            {
                date = date.ToString("yyyy-MM-dd"),
                emp = maNhanVien,
                month = string.IsNullOrWhiteSpace(month) ? date.ToString("yyyy-MM") : month,
                payrollEmp = payrollEmp ?? maNhanVien
            });
        }
        // ==========================================================
        // ✅ KHÁCH HÀNG (VIP - giảm 20%)  CRUD
        // URL: /Admin/KhachHang   | /Admin/KhachHang?id=1
        // ==========================================================
        [HttpGet]
        public ActionResult KhachHang(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            ViewBag.List = db.KHACHHANGs
                .OrderByDescending(x => x.NgayTao)
                .ToList();

            var vm = new CoffeeShop_web.Models.KhachHangVM
            {
                IsVip = true,
                VipDiscountPercent = 20
            };

            if (id.HasValue && id.Value > 0)
            {
                var kh = db.KHACHHANGs.FirstOrDefault(x => x.MaKhachHang == id.Value);
                if (kh != null)
                {
                    vm.MaKhachHang = kh.MaKhachHang;
                    vm.SoDienThoai = kh.SoDienThoai;
                    vm.TenKhachHang = kh.TenKhachHang;
                    vm.IsVip = kh.IsVip;
                    vm.VipDiscountPercent = kh.VipDiscountPercent;
                }
            }

            return View(vm); // Views/Admin/KhachHang.cshtml
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveKhachHang(CoffeeShop_web.Models.KhachHangVM model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            model.SoDienThoai = (model.SoDienThoai ?? "").Trim();
            model.TenKhachHang = (model.TenKhachHang ?? "").Trim();

            if (string.IsNullOrWhiteSpace(model.SoDienThoai) || string.IsNullOrWhiteSpace(model.TenKhachHang))
            {
                TempData["Error"] = "Vui lòng nhập SĐT và Tên khách hàng.";
                return RedirectToAction("KhachHang", new { id = model.MaKhachHang });
            }

            try
            {
                // VIP cố định 20%
                const int VIP_PERCENT = 20;

                if (model.MaKhachHang > 0)
                {
                    // SỬA
                    var kh = db.KHACHHANGs.FirstOrDefault(x => x.MaKhachHang == model.MaKhachHang);
                    if (kh == null)
                    {
                        TempData["Error"] = "Không tìm thấy khách hàng để sửa.";
                        return RedirectToAction("KhachHang");
                    }

                    // Nếu đổi SĐT -> check trùng
                    var dup = db.KHACHHANGs.FirstOrDefault(x => x.SoDienThoai == model.SoDienThoai && x.MaKhachHang != model.MaKhachHang);
                    if (dup != null)
                    {
                        TempData["Error"] = "SĐT đã tồn tại ở khách hàng khác.";
                        return RedirectToAction("KhachHang", new { id = model.MaKhachHang });
                    }

                    kh.SoDienThoai = model.SoDienThoai;
                    kh.TenKhachHang = model.TenKhachHang;

                    // ép VIP
                    kh.IsVip = true;
                    kh.VipDiscountPercent = VIP_PERCENT;

                    db.SubmitChanges();
                    TempData["Success"] = "✅ Đã cập nhật khách hàng VIP (giảm 20%).";
                }
                else
                {
                    // THÊM
                    var existed = db.KHACHHANGs.FirstOrDefault(x => x.SoDienThoai == model.SoDienThoai);
                    if (existed != null)
                    {
                        // Nếu đã có -> update luôn cho tiện
                        existed.TenKhachHang = model.TenKhachHang;
                        existed.IsVip = true;
                        existed.VipDiscountPercent = VIP_PERCENT;

                        db.SubmitChanges();
                        TempData["Success"] = "✅ SĐT đã tồn tại, đã cập nhật thành VIP 20%.";
                    }
                    else
                    {
                        var kh = new KHACHHANG
                        {
                            SoDienThoai = model.SoDienThoai,
                            TenKhachHang = model.TenKhachHang,
                            IsVip = true,
                            VipDiscountPercent = VIP_PERCENT,
                            NgayTao = DateTime.Now
                        };

                        db.KHACHHANGs.InsertOnSubmit(kh);
                        db.SubmitChanges();
                        TempData["Success"] = "✅ Đã thêm khách hàng VIP (giảm 20%).";
                    }
                }

                return RedirectToAction("KhachHang");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi lưu khách hàng: " + ex.Message;
                return RedirectToAction("KhachHang", new { id = model.MaKhachHang });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaKhachHang(int maKhachHang)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var kh = db.KHACHHANGs.FirstOrDefault(x => x.MaKhachHang == maKhachHang);
            if (kh != null)
            {
                db.KHACHHANGs.DeleteOnSubmit(kh);
                db.SubmitChanges();
                TempData["Success"] = "🗑️ Đã xoá khách hàng.";
            }
            return RedirectToAction("KhachHang");
        }



        // ==========================================================
        // ✅ KHUYẾN MÃI (Tên + Ngày áp dụng + % giảm 10..50) CRUD
        // URL: /Admin/KhuyenMai | /Admin/KhuyenMai?id=1
        // ==========================================================
        [HttpGet]
        public ActionResult KhuyenMai(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            ViewBag.List = db.KHUYENMAIs
                .OrderByDescending(x => x.NgayApDung)
                .ThenByDescending(x => x.NgayTao)
                .ToList();

            var vm = new CoffeeShop_web.Models.KhuyenMaiVM
            {
                NgayApDung = DateTime.Today,
                PhanTramGiam = 10,
                TrangThai = true
            };

            if (id.HasValue && id.Value > 0)
            {
                var km = db.KHUYENMAIs.FirstOrDefault(x => x.MaKhuyenMai == id.Value);
                if (km != null)
                {
                    vm.MaKhuyenMai = km.MaKhuyenMai;
                    vm.TenChuongTrinh = km.TenChuongTrinh;
                    vm.NgayApDung = km.NgayApDung;
                    vm.PhanTramGiam = km.PhanTramGiam;
                    vm.MoTa = km.MoTa;
                    vm.TrangThai = km.TrangThai;
                }
            }

            return View(vm); // Views/Admin/KhuyenMai.cshtml
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveKhuyenMai(CoffeeShop_web.Models.KhuyenMaiVM model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            model.TenChuongTrinh = (model.TenChuongTrinh ?? "").Trim();
            model.MoTa = (model.MoTa ?? "").Trim();

            int[] allowed = new[] { 10, 20, 30, 40, 50 };

            if (string.IsNullOrWhiteSpace(model.TenChuongTrinh))
            {
                TempData["Error"] = "Vui lòng nhập tên chương trình.";
                return RedirectToAction("KhuyenMai", new { id = model.MaKhuyenMai });
            }
            if (!allowed.Contains(model.PhanTramGiam))
            {
                TempData["Error"] = "Phần trăm giảm chỉ được chọn: 10/20/30/40/50.";
                return RedirectToAction("KhuyenMai", new { id = model.MaKhuyenMai });
            }

            try
            {
                if (model.MaKhuyenMai > 0)
                {
                    // SỬA
                    var km = db.KHUYENMAIs.FirstOrDefault(x => x.MaKhuyenMai == model.MaKhuyenMai);
                    if (km == null)
                    {
                        TempData["Error"] = "Không tìm thấy khuyến mãi để sửa.";
                        return RedirectToAction("KhuyenMai");
                    }

                    km.TenChuongTrinh = model.TenChuongTrinh;
                    km.NgayApDung = model.NgayApDung.Date;
                    km.PhanTramGiam = model.PhanTramGiam;
                    km.MoTa = model.MoTa;
                    km.TrangThai = model.TrangThai;

                    db.SubmitChanges();
                    TempData["Success"] = "✅ Đã cập nhật khuyến mãi.";
                }
                else
                {
                    // THÊM
                    var km = new KHUYENMAI
                    {
                        TenChuongTrinh = model.TenChuongTrinh,
                        NgayApDung = model.NgayApDung.Date,
                        PhanTramGiam = model.PhanTramGiam,
                        MoTa = model.MoTa,
                        TrangThai = model.TrangThai,
                        NgayTao = DateTime.Now
                    };

                    db.KHUYENMAIs.InsertOnSubmit(km);
                    db.SubmitChanges();
                    TempData["Success"] = "✅ Đã thêm khuyến mãi.";
                }

                return RedirectToAction("KhuyenMai");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi lưu khuyến mãi: " + ex.Message;
                return RedirectToAction("KhuyenMai", new { id = model.MaKhuyenMai });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaKhuyenMai(int maKhuyenMai)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var km = db.KHUYENMAIs.FirstOrDefault(x => x.MaKhuyenMai == maKhuyenMai);
            if (km != null)
            {
                db.KHUYENMAIs.DeleteOnSubmit(km);
                db.SubmitChanges();
                TempData["Success"] = "🗑️ Đã xoá khuyến mãi.";
            }

            return RedirectToAction("KhuyenMai");
        }

        // ==========================================================
        // ✅ XOÁ CHẤM CÔNG CẢ NGÀY
        // ==========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteChamCongDay(DateTime date, int empId, string month, int? payrollEmp)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var all = db.CHAM_CONGs.ToList();
            var del = all.Where(a =>
            {
                var d = ToDateTime(GetProp(a, "Ngay", "NgayChamCong", "NgayTao", "CreatedAt", "ThoiGian"));
                if (!d.HasValue || d.Value.Date != date.Date) return false;

                var id = ToInt(GetProp(a, "MaNhanVien", "MaNV", "NhanVienId", "IdNhanVien"));
                return id == empId;
            }).ToList();

            if (del.Count > 0)
            {
                db.CHAM_CONGs.DeleteAllOnSubmit(del);
                db.SubmitChanges();
            }

            TempData["ok"] = "🗑️ Đã xoá chấm công ngày " + date.ToString("dd/MM/yyyy");
            return RedirectToAction("ChamCongLuong", new
            {
                date = date.ToString("yyyy-MM-dd"),
                emp = empId,
                month = month,
                payrollEmp = payrollEmp ?? empId
            });

        }
    }
}

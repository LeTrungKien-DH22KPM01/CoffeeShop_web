using System.Configuration;
using System.Linq;
using System.Web.Mvc;
using CoffeeShop_web.Models;

namespace CoffeeShop_web.Controllers
{
    public class DanhMucController : Controller
    {
        CoffeeShopDataDataContext db = new CoffeeShopDataDataContext(
            ConfigurationManager.ConnectionStrings["CoffeeShopDBConnectionString"].ConnectionString
        );

        private bool IsAdmin()
        {
            return Session["Quyen"] != null && Session["Quyen"].ToString() == "Admin";
        }

        [HttpGet]
        public ActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var ds = db.DANHMUCs.OrderBy(x => x.TenDanhMuc).ToList();
            return View(ds);
        }

        [HttpGet]
        public ActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string tenDanhMuc)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            if (string.IsNullOrWhiteSpace(tenDanhMuc))
            {
                ViewBag.Error = "Vui lòng nhập tên danh mục!";
                return View();
            }

            bool tonTai = db.DANHMUCs.Any(x => x.TenDanhMuc == tenDanhMuc.Trim());
            if (tonTai)
            {
                ViewBag.Error = "Danh mục đã tồn tại!";
                return View();
            }

            var dm = new DANHMUC { TenDanhMuc = tenDanhMuc.Trim() };
            db.DANHMUCs.InsertOnSubmit(dm);
            db.SubmitChanges();

            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var dm = db.DANHMUCs.FirstOrDefault(x => x.MaDanhMuc == id);
            if (dm == null) return HttpNotFound();

            return View(dm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, string tenDanhMuc)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var dm = db.DANHMUCs.FirstOrDefault(x => x.MaDanhMuc == id);
            if (dm == null) return HttpNotFound();

            if (string.IsNullOrWhiteSpace(tenDanhMuc))
            {
                ViewBag.Error = "Vui lòng nhập tên danh mục!";
                return View(dm);
            }

            dm.TenDanhMuc = tenDanhMuc.Trim();
            db.SubmitChanges();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Auth");

            var dm = db.DANHMUCs.FirstOrDefault(x => x.MaDanhMuc == id);
            if (dm == null) return HttpNotFound();

            // Nếu danh mục đang có món -> không cho xóa (tránh lỗi FK)
            bool dangCoMon = db.SANPHAMs.Any(x => x.MaDanhMuc == id);
            if (dangCoMon)
            {
                TempData["Error"] = "Không thể xóa vì danh mục đang có món!";
                return RedirectToAction("Index");
            }

            db.DANHMUCs.DeleteOnSubmit(dm);
            db.SubmitChanges();

            return RedirectToAction("Index");
        }
    }
}

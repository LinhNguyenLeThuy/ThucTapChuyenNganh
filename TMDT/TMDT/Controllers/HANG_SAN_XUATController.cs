using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using PagedList;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class HANG_SAN_XUATController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: HANG_SAN_XUAT
        public ActionResult Index(string searchString, int? page)
        {
            var hangSanXuat = db.HANG_SAN_XUAT.AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                hangSanXuat  = hangSanXuat.Where(s => s.Ten_Hang_SX.Contains(searchString));
            }
            ViewBag.CurrentSearch = searchString;
            hangSanXuat = hangSanXuat.OrderBy(d => d.Ma_Hang_SX);
            int pageSize = 5;                  // Số lượng dòng hiển thị trên mỗi trang
            int pageNumber = (page ?? 1);
            var model = hangSanXuat.ToPagedList(pageNumber, pageSize);
            if (Request.IsAjaxRequest())
            {
                return PartialView("Index", model);
            }

            return View(model);
        }


        // GET: HANG_SAN_XUAT/Create
        public ActionResult Create()
        {
            string lastMaHSX = db.HANG_SAN_XUAT
                                .OrderByDescending(x => x.Ma_Hang_SX)
                                .Select(x => x.Ma_Hang_SX)
                                .FirstOrDefault();

            string nextMaHSX = AutoGenerateKey.CreateNextCode(lastMaHSX, "HSX", 6);

            HANG_SAN_XUAT moi = new HANG_SAN_XUAT();
            moi.Ma_Hang_SX = nextMaHSX;

            // Trả về PartialView để nhúng vào Tab
            if (Request.IsAjaxRequest())
            {
                return PartialView("_CreatePartial", moi);
            }

            return View(moi);
        }

        // POST: HANG_SAN_XUAT/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Ma_Hang_SX,Ten_Hang_SX")] HANG_SAN_XUAT hANG_SAN_XUAT)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    db.HANG_SAN_XUAT.Add(hANG_SAN_XUAT);
                    db.SaveChanges();

                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = true, message = "Thêm mới hãng sản xuất thành công!" });
                    }

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Đã xảy ra lỗi khi lưu dữ liệu: " + ex.Message);
                }
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_CreatePartial", hANG_SAN_XUAT);
            }

            return View(hANG_SAN_XUAT);
        }

        // GET: HANG_SAN_XUAT/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            HANG_SAN_XUAT hANG_SAN_XUAT = db.HANG_SAN_XUAT.Find(id);
            if (hANG_SAN_XUAT == null)
            {
                return HttpNotFound();
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", hANG_SAN_XUAT);
            }

            return View(hANG_SAN_XUAT);
        }

        // POST: HANG_SAN_XUAT/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Ma_Hang_SX,Ten_Hang_SX")] HANG_SAN_XUAT hANG_SAN_XUAT)
        {
            if (ModelState.IsValid)
            {
                db.Entry(hANG_SAN_XUAT).State = EntityState.Modified;
                db.SaveChanges();

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Cập nhật thành công!" });
                }

                return RedirectToAction("Index");
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", hANG_SAN_XUAT);
            }

            return View(hANG_SAN_XUAT);
        }


        // POST: HANG_SAN_XUAT/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            HANG_SAN_XUAT hANG_SAN_XUAT = db.HANG_SAN_XUAT.Find(id);
            if (hANG_SAN_XUAT == null)
            {
                return HttpNotFound();
            }

            bool hasSanPham = db.SAN_PHAM.Any(x => x.Ma_Hang_SX == id);

            if (hasSanPham)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Không thể xóa hãng sản xuất này vì cửa hàng đang có các sản phẩm liên quan!" });
                }
                TempData["ErrorMessage"] = "Không thể xóa hãng sản xuất này vì cửa hàng đang có các sản phẩm liên quan!";
                return RedirectToAction("Index");
            }

            try
            {
                db.HANG_SAN_XUAT.Remove(hANG_SAN_XUAT);
                db.SaveChanges();

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Xóa hãng sản xuất thành công!" });
                }
                TempData["SuccessMessage"] = "Xóa hãng sản xuất thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa: " + ex.Message });
                }
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa hãng sản xuất: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

using PagedList;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class DUNGLUONGsController : Controller
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: DUNGLUONGs
        public ActionResult Index(string searchString, int? page)
        {
            var dungLuong = db.DUNGLUONG.AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                dungLuong = dungLuong.Where(s => s.Dung_Luong.Contains(searchString));
            }
            ViewBag.CurrentSearch = searchString;
            dungLuong = dungLuong.OrderBy(d => d.Ma_Dung_Luong);
            int pageSize = 5;                  // Số lượng dòng hiển thị trên mỗi trang
            int pageNumber = (page ?? 1);
            var model = dungLuong.ToPagedList(pageNumber, pageSize);
            if (Request.IsAjaxRequest())
            {
                return PartialView("Index", model);
            }

            return View(model);
        }
        // GET: DUNGLUONGs/Create
        public ActionResult Create()
        {
            string lastMaDL = db.DUNGLUONG
                                .OrderByDescending(x => x.Ma_Dung_Luong)
                                .Select(x => x.Ma_Dung_Luong)
                                .FirstOrDefault();

            string nextMaDl = AutoGenerateKey.CreateNextCode(lastMaDL, "DL", 6);

            DUNGLUONG moi = new DUNGLUONG();
            moi.Ma_Dung_Luong = nextMaDl;
            // Trả về PartialView để nhúng vào Tab
            if (Request.IsAjaxRequest())
            {
                return PartialView("_CreatePartial", moi);
            }
            return View(moi);
        }

        // POST: DUNGLUONGs/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Ma_Dung_Luong,Dung_Luong")] DUNGLUONG dUNGLUONG)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    db.DUNGLUONG.Add(dUNGLUONG);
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
                return PartialView("_CreatePartial", dUNGLUONG);
            }

            return View(dUNGLUONG);
        }

        // GET: DUNGLUONGs/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            DUNGLUONG dUNGLUONG = db.DUNGLUONG.Find(id);
            if (dUNGLUONG == null)
            {
                return HttpNotFound();
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", dUNGLUONG);
            }

            return View(dUNGLUONG);
        }

        // POST: DUNGLUONGs/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Ma_Dung_Luong,Dung_Luong")] DUNGLUONG dUNGLUONG)
        {
            if (ModelState.IsValid)
            {
                db.Entry(dUNGLUONG).State = EntityState.Modified;
                db.SaveChanges();

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Cập nhật thành công!" });
                }

                return RedirectToAction("Index");
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", dUNGLUONG);
            }

            return View(dUNGLUONG);
        }

        // POST: DUNGLUONGs/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            DUNGLUONG dUNGLUONG = db.DUNGLUONG.Find(id);
            if (dUNGLUONG == null)
            {
                return HttpNotFound();
            }
            bool hasSanPham = db.BIEN_THE_SP.Any(x => x.Ma_Dung_Luong == id);
            if (hasSanPham)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Không thể xóa dung lượng này vì cửa hàng đang có các sản phẩm liên quan!" });
                }
                TempData["ErrorMessage"] = "Không thể xóa dung lượng này vì cửa hàng đang có các sản phẩm liên quan!";
                return RedirectToAction("Index");
            }
            try
            {
                db.DUNGLUONG.Remove(dUNGLUONG);
                db.SaveChanges();

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Xóa dung lượng thành công!" });
                }
                TempData["SuccessMessage"] = "Xóa dung lượng thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa: " + ex.Message });
                }
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa dung lượng: " + ex.Message;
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

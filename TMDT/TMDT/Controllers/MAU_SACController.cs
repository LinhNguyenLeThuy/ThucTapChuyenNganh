using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TMDT.Models;
using PagedList;

namespace TMDT.Controllers
{
    public class MAU_SACController : Controller
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: MAU_SAC
        public ActionResult Index(string searchString, int? page)
        {
            var mauSac = db.MAU_SAC.AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                mauSac = mauSac.Where(s => s.Ten_Mau.Contains(searchString));
            }
            ViewBag.CurrentSearch = searchString;
            mauSac = mauSac.OrderBy(d => d.Ma_Mau);
            int pageSize = 5;                  // Số lượng dòng hiển thị trên mỗi trang
            int pageNumber = (page ?? 1);
            var model = mauSac.ToPagedList(pageNumber, pageSize);
            if (Request.IsAjaxRequest())
            {
                return PartialView("Index", model);
            }

            return View(model);
        }
        // GET: MAU_SAC/Create
        public ActionResult Create()
        {
            string lastMaMS = db.MAU_SAC
                                .OrderByDescending(x => x.Ma_Mau)
                                .Select(x => x.Ma_Mau)
                                .FirstOrDefault(); // Kết quả ví dụ: "MS0004"
            string nextMaDM = AutoGenerateKey.CreateNextCode(lastMaMS, "MS", 6); // 
            MAU_SAC moi = new MAU_SAC();
            moi.Ma_Mau = nextMaDM;
            // Trả về PartialView để nhúng vào Tab
            if (Request.IsAjaxRequest())
            {
                return PartialView("_CreatePartial", moi);
            }
            return View(moi);
        }
        // POST: MAU_SAC/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Ma_Mau,Ten_Mau,Ma_HEX")] MAU_SAC mAU_SAC)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    db.MAU_SAC.Add(mAU_SAC);
                    db.SaveChanges();
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = true });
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
                return PartialView("_CreatePartial", mAU_SAC);
            }

            return View(mAU_SAC);
        }

        // GET: MAU_SAC/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            MAU_SAC mAU_SAC = db.MAU_SAC.Find(id);
            if (mAU_SAC == null)
            {
                return HttpNotFound();
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", mAU_SAC);
            }
            return View(mAU_SAC);
        }

        // POST: MAU_SAC/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Ma_Mau,Ten_Mau,Ma_HEX")] MAU_SAC mAU_SAC)
        {
            if (ModelState.IsValid)
            {
                db.Entry(mAU_SAC).State = EntityState.Modified;
                db.SaveChanges();
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true });
                }
                return RedirectToAction("Index");
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", mAU_SAC);
            }
            return View(mAU_SAC);
        }

       
        // POST: MAU_SAC/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            MAU_SAC mAU_SAC = db.MAU_SAC.Find(id);
            if (mAU_SAC == null)
            {
                return HttpNotFound();
            }

            bool hasSanPham = db.BIEN_THE_SP.Any(x => x.Ma_Mau == id);

            if (hasSanPham)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Không thể xóa màu này vì cửa hàng đang có các sản phẩm liên quan!" });
                }
                TempData["ErrorMessage"] = "Không thể xóa màu này vì cửa hàng đang có các sản phẩm liên quan!";
                return RedirectToAction("Index");
            }

            try
            {
                db.MAU_SAC.Remove(mAU_SAC);
                db.SaveChanges();

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Xóa màu thành công!" });
                }
                TempData["SuccessMessage"] = "Xóa màu thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa: " + ex.Message });
                }
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa màu: " + ex.Message;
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

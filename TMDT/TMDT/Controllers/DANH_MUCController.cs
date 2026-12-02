using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using PagedList;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class DANH_MUCController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: DANH_MUC
        public ActionResult Index(string searchString, int? page)
        {
            var danhMucs = db.DANH_MUC.AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                danhMucs = danhMucs.Where(s => s.Ten_Danh_Muc.Contains(searchString));
            }
            ViewBag.CurrentSearch = searchString;
            danhMucs = danhMucs.OrderBy(d => d.Ma_Danh_Muc);
            int pageSize = 5;                  // Số lượng dòng hiển thị trên mỗi trang
            int pageNumber = (page ?? 1);
            var model = danhMucs.ToPagedList(pageNumber, pageSize);
            if (Request.IsAjaxRequest())
            {
                return PartialView("Index", model);
            }

            return View(model);
        }
        // GET: DANH_MUC/Create
        public ActionResult Create()
        {
            string lastMaDM = db.DANH_MUC
                                .OrderByDescending(x => x.Ma_Danh_Muc)
                                .Select(x => x.Ma_Danh_Muc)
                                .FirstOrDefault(); // Kết quả ví dụ: "DM0004"
            string nextMaDM = AutoGenerateKey.CreateNextCode(lastMaDM, "DM", 6); // 
            DANH_MUC moi = new DANH_MUC();
            moi.Ma_Danh_Muc = nextMaDM;
            // Trả về PartialView để nhúng vào Tab
            if (Request.IsAjaxRequest())
            {
                return PartialView("_CreatePartial", moi);
            }
            return View(moi);
        }

        // POST: DANH_MUC/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Ma_Danh_Muc,Ten_Danh_Muc,Duong_Dan,Ma_DM_Cha")] DANH_MUC dANH_MUC)
        {
            
            if (ModelState.IsValid)
            {
                try
                {
                    db.DANH_MUC.Add(dANH_MUC);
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
                return PartialView("_CreatePartial", dANH_MUC);
            }

            return View(dANH_MUC);
        }
        // GET: DANH_MUC/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            DANH_MUC dANH_MUC = db.DANH_MUC.Find(id);
            if (dANH_MUC == null)
            {
                return HttpNotFound();
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", dANH_MUC);
            }
            return View(dANH_MUC);
        }

        // POST: DANH_MUC/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Ma_Danh_Muc,Ten_Danh_Muc,Duong_Dan")] DANH_MUC dANH_MUC)
        {
            if (ModelState.IsValid)
            {
                db.Entry(dANH_MUC).State = EntityState.Modified;
                db.SaveChanges();
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true });
                }
                return RedirectToAction("Index");
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditPartial", dANH_MUC);
            }
            return View(dANH_MUC);
        }

       
        

        // POST: DANH_MUC/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            DANH_MUC dANH_MUC = db.DANH_MUC.Find(id);
            if (dANH_MUC == null)
            {
                return HttpNotFound();
            }

            bool hasSanPham = db.SAN_PHAM.Any(x => x.Ma_Danh_Muc == id);

            if (hasSanPham)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Không thể xóa loại sản phẩm này vì cửa hàng đang có các sản phẩm liên quan!" });
                }
                TempData["ErrorMessage"] = "Không thể xóa loại sản phẩm này vì cửa hàng đang có các sản phẩm liên quan!";
                return RedirectToAction("Index");
            }

            try
            {
                db.DANH_MUC.Remove(dANH_MUC);
                db.SaveChanges();

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Xóa loại sản phẩm thành công!" });
                }
                TempData["SuccessMessage"] = "Xóa loại sản phẩm thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Đã xảy ra lỗi hệ thống khi xóa: " + ex.Message });
                }
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa loại sản phẩm: " + ex.Message;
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

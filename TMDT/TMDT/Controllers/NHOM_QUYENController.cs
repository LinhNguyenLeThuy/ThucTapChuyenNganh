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
    public class NHOM_QUYENController : Controller
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();
        // GET: NHOM_QUYEN/Edit/5
        public ActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            var nHOM_QUYEN = db.NHOM_QUYEN.Find(id);
            if (nHOM_QUYEN == null)
            {
                return HttpNotFound();
            }
            // Lấy danh sách mã chức năng thuộc nhóm quyền hiện tại
            var selectedIds = nHOM_QUYEN.CHUC_NANG.Select(x => x.Ma_Chuc_Nang).ToList();

            var viewModel = new NhomQuyenViewModal
            {
                Ma_Nhom_Quyen = nHOM_QUYEN.Ma_Nhom_Quyen,
                Ten_Nhom_Quyen = nHOM_QUYEN.Ten_Nhom_Quyen,
                Mo_Ta = nHOM_QUYEN.Mo_Ta,
                SelectedChucNang = selectedIds,
                ChucNang = db.CHUC_NANG.ToList() // Lấy tất cả chức năng để hiển thị checkbox
            };

            return View(viewModel);
        }

        // POST: NHOM_QUYEN/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(NhomQuyenViewModal model)
        {
            if (ModelState.IsValid)
            {
                var nHOM_QUYEN = db.NHOM_QUYEN
                                   .Include("CHUC_NANG")
                                   .FirstOrDefault(x => x.Ma_Nhom_Quyen == model.Ma_Nhom_Quyen);

                if (nHOM_QUYEN == null) return HttpNotFound();

                nHOM_QUYEN.Ten_Nhom_Quyen = model.Ten_Nhom_Quyen;
                nHOM_QUYEN.Mo_Ta = model.Mo_Ta;

                var selectedIds = model.SelectedChucNang ?? new List<string>();

                // 1. Xóa những chức năng bị bỏ tích
                var itemsToRemove = nHOM_QUYEN.CHUC_NANG
                                             .Where(cn => !selectedIds.Contains(cn.Ma_Chuc_Nang))
                                             .ToList();

                foreach (var cn in itemsToRemove)
                {
                    nHOM_QUYEN.CHUC_NANG.Remove(cn); // EF sẽ tự tạo câu lệnh DELETE trong bảng trung gian
                }

                // 2. Thêm những chức năng mới được tích
                var currentIds = nHOM_QUYEN.CHUC_NANG.Select(cn => cn.Ma_Chuc_Nang).ToList();
                var idsToAdd = selectedIds.Except(currentIds).ToList();

                if (idsToAdd.Any())
                {
                    var newChucNangs = db.CHUC_NANG.Where(cn => idsToAdd.Contains(cn.Ma_Chuc_Nang)).ToList();
                    foreach (var cn in newChucNangs)
                    {
                        nHOM_QUYEN.CHUC_NANG.Add(cn); // EF sẽ tự tạo câu lệnh INSERT vào bảng trung gian
                    }
                }

                db.SaveChanges();
                return RedirectToAction("Index", "CHUC_NANG");
            }

            model.ChucNang = db.CHUC_NANG.ToList();
            return View(model);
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

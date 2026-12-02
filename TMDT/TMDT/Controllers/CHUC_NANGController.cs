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
    public class CHUC_NANGController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: CHUC_NANG
        public ActionResult Index(string searchString, int? page)
        {
            int pageSize = 10;
            int pageNumber = (page ?? 1);
            var query = db.CHUC_NANG
                          .Include(c => c.NHOM_QUYEN)
                          .Include(c => c.MENU);
            if (!String.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(s => s.Ten_Chuc_Nang.Contains(searchString));
            }

            ViewBag.CurrentSearch = searchString;
            var chucNangs = query.ToList();
            var viewModelList = chucNangs.Select(c => new ChucNangViewModal
            {
                Ma_Chuc_Nang = c.Ma_Chuc_Nang,
                Ten_Chuc_Nang = c.Ten_Chuc_Nang,
                DanhSachNhomQuyen = c.NHOM_QUYEN.ToList(),
                DanhSachMenu = c.MENU.ToList()
            })
            .OrderBy(v => v.Ma_Chuc_Nang)
            .ToList();

            var pagedViewModel = viewModelList.ToPagedList(pageNumber, pageSize);
            return View(pagedViewModel);
        }

        // GET: CHUC_NANG/Details/5
        public ActionResult Details(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            CHUC_NANG cHUC_NANG = db.CHUC_NANG.Find(id);
            if (cHUC_NANG == null)
            {
                return HttpNotFound();
            }
            return View(cHUC_NANG);
        }

        // GET: CHUC_NANG/Create
        public ActionResult Create()
        {
            ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();
            ViewBag.ListMenu = db.MENU.ToList();

            return View(new ChucNangViewModal());
        }

        // POST: CHUC_NANG/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ChucNangViewModal modal)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng khóa chính mã chức năng trước khi lưu
                if (db.CHUC_NANG.Any(c => c.Ma_Chuc_Nang == modal.Ma_Chuc_Nang))
                {
                    ModelState.AddModelError("Ma_Chuc_Nang", "Mã chức năng này đã tồn tại trong hệ thống (Do trùng tên chức năng hoặc trùng mã).");
                    ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();
                    ViewBag.ListMenu = db.MENU.ToList();
                    return View(modal);
                }

                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 1. Khởi tạo thực thể gốc CHUC_NANG
                        var newChucNang = new CHUC_NANG
                        {
                            Ma_Chuc_Nang = modal.Ma_Chuc_Nang.Trim(),
                            Ten_Chuc_Nang = modal.Ten_Chuc_Nang.Trim()
                        };

                        // 2. Liên kết dữ liệu sang thực thể NHOM_QUYEN 
                        if (modal.SelectedNhomQuyen != null && modal.SelectedNhomQuyen.Count > 0)
                        {
                            foreach (var maNQ in modal.SelectedNhomQuyen)
                            {
                                var nqInDb = db.NHOM_QUYEN.Find(maNQ);
                                if (nqInDb != null)
                                {
                                    newChucNang.NHOM_QUYEN.Add(nqInDb);
                                }
                            }
                        }

                        // 3. Liên kết dữ liệu sang thực thể MENU 
                        if (modal.SelectedMenu != null && modal.SelectedMenu.Count > 0)
                        {
                            foreach (var maMenu in modal.SelectedMenu)
                            {
                                var menuInDb = db.MENU.Find(maMenu);
                                if (menuInDb != null)
                                {
                                    newChucNang.MENU.Add(menuInDb);
                                }
                            }
                        }

                        db.CHUC_NANG.Add(newChucNang);
                        db.SaveChanges();

                        transaction.Commit();
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình gán ma trận phân quyền: " + ex.Message);
                    }
                }
            }

            // Nếu dữ liệu lỗi, nạp lại danh sách Checkbox
            ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();
            ViewBag.ListMenu = db.MENU.ToList();
            return View(modal);
        }

        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            CHUC_NANG cHUC_NANG = db.CHUC_NANG
                                    .Include(c => c.NHOM_QUYEN)
                                    .Include(c => c.MENU)
                                    .FirstOrDefault(c => c.Ma_Chuc_Nang == id);

            if (cHUC_NANG == null)
            {
                return HttpNotFound();
            }

            var modal = new ChucNangViewModal
            {
                Ma_Chuc_Nang = cHUC_NANG.Ma_Chuc_Nang,
                Ten_Chuc_Nang = cHUC_NANG.Ten_Chuc_Nang,

                // Lấy ra danh sách các ID chuỗi đang gán trong DB để View hiển thị thuộc tính 'checked'
                SelectedNhomQuyen = cHUC_NANG.NHOM_QUYEN.Select(q => q.Ma_Nhom_Quyen).ToList(),
                SelectedMenu = cHUC_NANG.MENU.Select(m => m.Ma_Menu).ToList()
            };

            ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();
            ViewBag.ListMenu = db.MENU.ToList();

            return View(modal);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ChucNangViewModal modal)
        {
            if (ModelState.IsValid)
            {
                var chucNangInDb = db.CHUC_NANG
                                     .Include(c => c.NHOM_QUYEN)
                                     .Include(c => c.MENU)
                                     .FirstOrDefault(c => c.Ma_Chuc_Nang == modal.Ma_Chuc_Nang);

                if (chucNangInDb == null)
                {
                    return HttpNotFound();
                }

                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        chucNangInDb.Ten_Chuc_Nang = modal.Ten_Chuc_Nang.Trim();

                        chucNangInDb.NHOM_QUYEN.Clear(); // Xóa liên kết cũ trong bảng trung gian 
                        if (modal.SelectedNhomQuyen != null)
                        {
                            foreach (var maNQ in modal.SelectedNhomQuyen)
                            {
                                var nqInDb = db.NHOM_QUYEN.Find(maNQ);
                                if (nqInDb != null)
                                {
                                    chucNangInDb.NHOM_QUYEN.Add(nqInDb); 
                                }
                            }
                        }

                        chucNangInDb.MENU.Clear(); // Xóa liên kết cũ trong bảng trung gian 
                        if (modal.SelectedMenu != null)
                        {
                            foreach (var maMenu in modal.SelectedMenu)
                            {
                                var menuInDb = db.MENU.Find(maMenu);
                                if (menuInDb != null)
                                {
                                    chucNangInDb.MENU.Add(menuInDb); 
                                }
                            }
                        }

                        // Đánh dấu thực thể đã được chỉnh sửa và lưu thay đổi
                        db.Entry(chucNangInDb).State = EntityState.Modified;
                        db.SaveChanges();

                        transaction.Commit();
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật lại ma trận phân quyền: " + ex.Message);
                    }
                }
            }

            // Nếu dữ liệu Validation không hợp lệ, nạp lại danh sách Checkbox để render lại giao diện
            ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();
            ViewBag.ListMenu = db.MENU.ToList();
            return View(modal);
        }

        // GET: CHUC_NANG/Delete/5
        public ActionResult Delete(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            CHUC_NANG cHUC_NANG = db.CHUC_NANG
                                    .Include(c => c.NHOM_QUYEN)
                                    .Include(c => c.MENU)
                                    .FirstOrDefault(c => c.Ma_Chuc_Nang == id);

            if (cHUC_NANG == null)
            {
                return HttpNotFound();
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    cHUC_NANG.NHOM_QUYEN.Clear();
                    cHUC_NANG.MENU.Clear();

                    db.CHUC_NANG.Remove(cHUC_NANG);
                    db.SaveChanges();

                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    // Nếu có lỗi, hủy bỏ toàn bộ quá trình xóa dữ liệu
                    transaction.Rollback();
                    TempData["Error"] = "Không thể xóa chức năng: " + ex.Message;
                }
            }

            // Quay trở lại trang danh sách sau khi xóa xong
            return RedirectToAction("Index");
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

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using System.Web.Helpers;
using PagedList;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class QUAN_TRIController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: QUAN_TRI
        public ActionResult Index(int? page)
        {
            int pageSize = 5;
            int pageNumber = (page ?? 1);

            var nv = db.QUAN_TRI.Include(q => q.NHOM_QUYEN).OrderBy(q => q.Ma_Quan_Tri);
            return View(nv.ToPagedList(pageNumber, pageSize));
        }



        // GET: QUAN_TRI/Create
        public ActionResult Create()
        {
            string lastMaQT = db.QUAN_TRI
                          .OrderByDescending(x => x.Ma_Quan_Tri)
                          .Select(x => x.Ma_Quan_Tri)
                          .FirstOrDefault();

            string nextMaQT = AutoGenerateKey.CreateNextCode(lastMaQT, "QT", 7);

            QuanTriViewModal quanTriViewModel = new QuanTriViewModal();
            quanTriViewModel.Ma_Quan_Tri = nextMaQT;

            ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();

            return View(quanTriViewModel);
        }

        // POST: QUAN_TRI/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create( QuanTriViewModal modal)
        {
            if (ModelState.IsValid)
            {
                // Sử dụng Transaction để đảm bảo an toàn dữ liệu cho cả 2 bảng
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        string hashedPassword = Crypto.HashPassword("123456");
                        // 2. Map dữ liệu từ ViewModel sang Entity Model
                        var newQuanTri = new QUAN_TRI
                        {
                            Ma_Quan_Tri = modal.Ma_Quan_Tri,
                            Ho_Va_Ten = modal.Ho_Va_Ten,
                            So_Dien_Thoai = modal.So_Dien_Thoai,
                            Email = modal.Email,
                            Dia_Chi = modal.Dia_Chi,
                            Mat_Khau =  hashedPassword 
                        };

                        db.QUAN_TRI.Add(newQuanTri);
                        //db.SaveChanges(); // Lưu trước để có thực thể trong DB context

                        // 3. Thêm các nhóm quyền được chọn vào bảng trung gian
                        if (modal.SelectedNhomQuyen != null && modal.SelectedNhomQuyen.Count > 0)
                        {
                            foreach (var maNhomQuyen in modal.SelectedNhomQuyen)
                            {
                                var nhomQuyenInDb = db.NHOM_QUYEN.Find(maNhomQuyen);
                                if (nhomQuyenInDb != null)
                                {
                                    // Thêm thẳng đối tượng nhóm quyền vào danh sách tập hợp của nhân viên
                                    newQuanTri.NHOM_QUYEN.Add(nhomQuyenInDb);
                                }
                            }
                            
                        }
                        db.SaveChanges();
                        // Hoàn tất tiến trình thành công
                        transaction.Commit();
                        return RedirectToAction("Index");
                    }

                    catch (Exception ex)
                    {
                        var msg = ex.ToString();

                        if (ex.InnerException != null)
                            msg += "\n\n" + ex.InnerException.ToString();

                        if (ex.InnerException?.InnerException != null)
                            msg += "\n\n" + ex.InnerException.InnerException.ToString();

                        ModelState.AddModelError("", msg);
                    }
                }
            }

            // Nếu dữ liệu không hợp lệ, load lại danh sách nhóm quyền để hiển thị lại View
            ViewBag.ListNhomQuyen = db.NHOM_QUYEN.ToList();
            return View(modal);
        }

        // GET: QUAN_TRI/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // 1. Nạp nhân viên và các nhóm quyền họ đang có từ Database
            QUAN_TRI qUAN_TRI = db.QUAN_TRI.Include(q => q.NHOM_QUYEN).FirstOrDefault(q => q.Ma_Quan_Tri == id);
            if (qUAN_TRI == null)
            {
                return HttpNotFound();
            }

            // 2. MAP dữ liệu từ Entity Model sang ViewModel 
            QuanTriViewModal quanTriViewModel = new QuanTriViewModal
            {
                Ma_Quan_Tri = qUAN_TRI.Ma_Quan_Tri,
                Ho_Va_Ten = qUAN_TRI.Ho_Va_Ten,
                So_Dien_Thoai = qUAN_TRI.So_Dien_Thoai,
                Email = qUAN_TRI.Email,
                Dia_Chi = qUAN_TRI.Dia_Chi,

                // Lấy danh sách mã nhóm quyền đổ vào danh sách chọn
                SelectedNhomQuyen = qUAN_TRI.NHOM_QUYEN.Select(q => q.Ma_Nhom_Quyen).ToList()
            };

            ViewBag.AllNhomQuyen = db.NHOM_QUYEN.ToList();
            return View(quanTriViewModel);
        }

        // POST: QUAN_TRI/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(QuanTriViewModal modal)
        {
            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 1. Tìm bản ghi Entity gốc trong DB dựa vào ID 
                        QUAN_TRI quanTri = db.QUAN_TRI.Include(q => q.NHOM_QUYEN).FirstOrDefault(q => q.Ma_Quan_Tri == modal.Ma_Quan_Tri);
                        if (quanTri == null)
                        {
                            return HttpNotFound();
                        }

                        // 2. Cập nhật thông tin 
                        quanTri.Ho_Va_Ten = modal.Ho_Va_Ten;
                        quanTri.So_Dien_Thoai = modal.So_Dien_Thoai;
                        quanTri.Email = modal.Email;
                        quanTri.Dia_Chi = modal.Dia_Chi;

                        // Xóa các liên kết quyền cũ
                        quanTri.NHOM_QUYEN.Clear();

                        // Thêm lại các quyền mới được chọn từ danh sách SelectedNhomQuyen
                        if (modal.SelectedNhomQuyen != null && modal.SelectedNhomQuyen.Count > 0)
                        {
                            foreach (var maNhomQuyen in modal.SelectedNhomQuyen)
                            {
                                var roleToAdd = db.NHOM_QUYEN.Find(maNhomQuyen);
                                if (roleToAdd != null)
                                {
                                    quanTri.NHOM_QUYEN.Add(roleToAdd);
                                }
                            }
                        }
                        // Lưu tất cả thay đổi
                        db.SaveChanges();
                        transaction.Commit();

                        TempData["SuccessMessage"] = "Cập nhật thông tin và nhóm quyền thành công cho nhân viên: " + quanTri.Ho_Va_Ten;
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        var msg = ex.ToString();
                        if (ex.InnerException != null) msg += "\n\n" + ex.InnerException.ToString();
                        ModelState.AddModelError("", "Có lỗi xảy ra khi lưu: " + msg);
                    }
                }
            }

            // Nếu dữ liệu Validation thất bại hoặc dính lỗi catch, load lại ViewBag và trả lại View giao diện kèm dữ liệu cũ
            ViewBag.AllNhomQuyen = db.NHOM_QUYEN.ToList();
            return View(modal);
        }

        // POST hoặc GET: QUAN_TRI/Delete/QT00001
        public ActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            var quanTri = db.QUAN_TRI.Find(id);
            if (quanTri == null)
            {
                return HttpNotFound();
            }

            try
            {
                // 1. Xóa toàn bộ liên kết quyền của nhân viên này trong bảng trung gian trước
                if (quanTri.NHOM_QUYEN != null)
                {
                    quanTri.NHOM_QUYEN.Clear();
                }

                db.QUAN_TRI.Remove(quanTri);
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Có thể gán thông báo lỗi vào TempData để hiển thị ở trang Index nếu không xóa được (ví dụ vướng lịch sử đơn hàng)
                TempData["Error"] = "Không thể xóa nhân viên này vì tài khoản đã có dữ liệu liên kết trong lịch sử hệ thống.";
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
